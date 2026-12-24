using System.Net;
using System.Net.Http.Json;

namespace TaskManagement.Tests;

[Collection("api")]
public class TaskStatusTests(ApiFactory factory)
{
    private async Task<(TestUser owner, Guid projectId, Guid taskId)> NewTaskAsync()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        return (owner, projectId, await owner.CreateTaskAsync(projectId));
    }

    [Fact]
    public async Task Owner_can_move_a_task_to_in_progress()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();

        var response = await owner.ChangeStatusAsync(projectId, taskId, TaskState.InProgress);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task A_plain_member_can_complete_a_task()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        var sam = await factory.CreateUserAsync();
        await owner.AddMemberAsync(projectId, sam);

        var response = await sam.ChangeStatusAsync(projectId, taskId, TaskState.Completed);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Setting_the_same_status_again_is_allowed()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();

        var response = await owner.ChangeStatusAsync(projectId, taskId, TaskState.Todo);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Theory]
    [InlineData(TaskState.Todo)]
    [InlineData(TaskState.InProgress)]
    [InlineData(TaskState.Completed)]
    public async Task A_completed_task_cannot_change_status_again(int newStatus)
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        await owner.CompleteTaskAsync(projectId, taskId);

        var response = await owner.ChangeStatusAsync(projectId, taskId, newStatus);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task An_undefined_status_number_returns_400()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();

        var response = await owner.ChangeStatusAsync(projectId, taskId, 99);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_missing_status_returns_400_and_does_not_reset_the_task()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/projects/{projectId}/tasks/{taskId}/status")
        {
            Content = JsonContent.Create(new { })
        };

        var response = await owner.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_outsider_cannot_change_status()
    {
        var (_, projectId, taskId) = await NewTaskAsync();
        var outsider = await factory.CreateUserAsync();

        var response = await outsider.ChangeStatusAsync(projectId, taskId, TaskState.InProgress);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_task_of_another_project_returns_404()
    {
        var (owner, projectA, _) = await NewTaskAsync();
        var projectB = await owner.CreateProjectAsync();
        var taskInB = await owner.CreateTaskAsync(projectB);

        var response = await owner.ChangeStatusAsync(projectA, taskInB, TaskState.InProgress);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_task_returns_404()
    {
        var (owner, projectId, _) = await NewTaskAsync();

        var response = await owner.ChangeStatusAsync(projectId, Guid.NewGuid(), TaskState.InProgress);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_project_returns_404()
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.ChangeStatusAsync(Guid.NewGuid(), Guid.NewGuid(), TaskState.InProgress);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Changing_status_without_a_token_returns_401()
    {
        var request = new HttpRequestMessage(HttpMethod.Patch,
            $"/api/projects/{Guid.NewGuid()}/tasks/{Guid.NewGuid()}/status")
        {
            Content = JsonContent.Create(new { taskStatus = 1 })
        };

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
