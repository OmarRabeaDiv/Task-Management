using System.Net;
using System.Net.Http.Json;

namespace TaskManagement.Tests;

[Collection("api")]
public class TaskAssignmentTests(ApiFactory factory)
{
    // An owner, a project, one member (sam) and one unassigned task.
    private async Task<(TestUser owner, TestUser sam, Guid projectId, Guid taskId)> SetupAsync()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectId, sam);
        var taskId = await owner.CreateTaskAsync(projectId);
        return (owner, sam, projectId, taskId);
    }

    private static async Task<Guid?> AssigneeOfAsync(TestUser viewer, Guid projectId, Guid taskId)
        => (await viewer.GetTasksAsync(projectId)).Items.Single(t => t.Id == taskId).AssignedToUserId;

    // ---------- Assign ----------

    [Fact]
    public async Task A_member_can_be_assigned_to_a_task()
    {
        var (owner, sam, projectId, taskId) = await SetupAsync();

        var response = await owner.AssignAsync(projectId, taskId, sam.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(sam.Id, await AssigneeOfAsync(owner, projectId, taskId));
    }

    [Fact]
    public async Task A_plain_member_can_reassign_a_task_to_someone_else()
    {
        var (owner, sam, projectId, taskId) = await SetupAsync();
        await owner.AssignAsync(projectId, taskId, sam.Id);

        var response = await sam.AssignAsync(projectId, taskId, owner.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(owner.Id, await AssigneeOfAsync(owner, projectId, taskId));
    }

    [Fact]
    public async Task Assigning_the_same_person_again_succeeds()
    {
        var (owner, sam, projectId, taskId) = await SetupAsync();
        await owner.AssignAsync(projectId, taskId, sam.Id);

        var response = await owner.AssignAsync(projectId, taskId, sam.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task A_non_member_cannot_be_assigned()
    {
        var (owner, _, projectId, taskId) = await SetupAsync();
        var stranger = await factory.CreateUserAsync();

        var response = await owner.AssignAsync(projectId, taskId, stranger.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Null(await AssigneeOfAsync(owner, projectId, taskId));
    }

    [Fact]
    public async Task Assigning_the_empty_guid_returns_400()
    {
        var (owner, _, projectId, taskId) = await SetupAsync();

        var response = await owner.AssignAsync(projectId, taskId, Guid.Empty);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Assigning_with_a_missing_assignee_field_returns_400()
    {
        var (owner, _, projectId, taskId) = await SetupAsync();

        var response = await owner.Client.PutAsJsonAsync(
            $"/api/projects/{projectId}/tasks/{taskId}/assignee", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_completed_task_cannot_be_assigned()
    {
        var (owner, sam, projectId, taskId) = await SetupAsync();
        await owner.CompleteTaskAsync(projectId, taskId);

        var response = await owner.AssignAsync(projectId, taskId, sam.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task An_outsider_cannot_assign()
    {
        var (owner, _, projectId, taskId) = await SetupAsync();
        var outsider = await factory.CreateUserAsync();

        var response = await outsider.AssignAsync(projectId, taskId, owner.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Assigning_a_task_of_another_project_returns_404()
    {
        var (owner, _, projectA, _) = await SetupAsync();
        var projectB = await owner.CreateProjectAsync();
        var taskInB = await owner.CreateTaskAsync(projectB);

        var response = await owner.AssignAsync(projectA, taskInB, owner.Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Assigning_an_unknown_task_returns_404()
    {
        var (owner, _, projectId, _) = await SetupAsync();

        var response = await owner.AssignAsync(projectId, Guid.NewGuid(), owner.Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Assigning_without_a_token_returns_401()
    {
        var response = await factory.CreateClient().PutAsJsonAsync(
            $"/api/projects/{Guid.NewGuid()}/tasks/{Guid.NewGuid()}/assignee", new { assigneeId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Unassign ----------

    [Fact]
    public async Task A_task_can_be_unassigned()
    {
        var (owner, sam, projectId, taskId) = await SetupAsync();
        await owner.AssignAsync(projectId, taskId, sam.Id);

        var response = await owner.UnassignAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await AssigneeOfAsync(owner, projectId, taskId));
    }

    [Fact]
    public async Task Unassigning_an_unassigned_task_succeeds()
    {
        var (owner, _, projectId, taskId) = await SetupAsync();

        var response = await owner.UnassignAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task A_completed_task_cannot_be_unassigned()
    {
        var (owner, sam, projectId, taskId) = await SetupAsync();
        await owner.AssignAsync(projectId, taskId, sam.Id);
        await owner.CompleteTaskAsync(projectId, taskId);

        var response = await owner.UnassignAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(sam.Id, await AssigneeOfAsync(owner, projectId, taskId));
    }

    [Fact]
    public async Task An_outsider_cannot_unassign()
    {
        var (owner, sam, projectId, taskId) = await SetupAsync();
        await owner.AssignAsync(projectId, taskId, sam.Id);
        var outsider = await factory.CreateUserAsync();

        var response = await outsider.UnassignAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Unassigning_a_task_of_another_project_returns_404()
    {
        var (owner, _, projectA, _) = await SetupAsync();
        var projectB = await owner.CreateProjectAsync();
        var taskInB = await owner.CreateTaskAsync(projectB);

        var response = await owner.UnassignAsync(projectA, taskInB);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
