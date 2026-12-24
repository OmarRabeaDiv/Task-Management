using System.Net;
using System.Net.Http.Json;

namespace TaskManagement.Tests;

[Collection("api")]
public class TaskEditDeleteTests(ApiFactory factory)
{
    private async Task<(TestUser owner, Guid projectId, Guid taskId)> NewTaskAsync()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        return (owner, projectId, await owner.CreateTaskAsync(projectId));
    }

    private async Task<TestUser> NewMemberAsync(TestUser owner, Guid projectId)
    {
        var user = await factory.CreateUserAsync();
        await owner.AddMemberAsync(projectId, user);
        return user;
    }

    // ---------- Edit ----------

    [Fact]
    public async Task A_plain_member_can_edit_a_task()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        var sam = await NewMemberAsync(owner, projectId);

        var response = await sam.EditTaskAsync(projectId, taskId, title: "Renamed by Sam");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var task = (await owner.GetTasksAsync(projectId)).Items.Single(t => t.Id == taskId);
        Assert.Equal("Renamed by Sam", task.Title);
    }

    [Fact]
    public async Task A_completed_task_cannot_be_edited()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        await owner.CompleteTaskAsync(projectId, taskId);

        var response = await owner.EditTaskAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task A_new_due_date_in_the_past_returns_400()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();

        var response = await owner.EditTaskAsync(projectId, taskId, dueDate: DateTime.UtcNow.AddDays(-5));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_overdue_task_can_still_be_edited_if_its_due_date_is_unchanged()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        await factory.MakeTaskOverdueAsync(taskId);

        var response = await owner.EditTaskAsync(projectId, taskId,
            title: "Fixed a typo", dueDate: TestHelpers.OverdueDate);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task An_empty_title_returns_400()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();

        var response = await owner.EditTaskAsync(projectId, taskId, title: "");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_missing_priority_returns_400()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();

        var response = await owner.Client.PutAsJsonAsync($"/api/projects/{projectId}/tasks/{taskId}",
            new { title = "No priority", dueDate = DateTime.UtcNow.AddDays(10) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_outsider_cannot_edit_a_task()
    {
        var (_, projectId, taskId) = await NewTaskAsync();
        var outsider = await factory.CreateUserAsync();

        var response = await outsider.EditTaskAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Editing_a_task_of_another_project_returns_404()
    {
        var (owner, projectA, _) = await NewTaskAsync();
        var projectB = await owner.CreateProjectAsync();
        var taskInB = await owner.CreateTaskAsync(projectB);

        var response = await owner.EditTaskAsync(projectA, taskInB);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Editing_without_a_token_returns_401()
    {
        var response = await factory.CreateClient().PutAsJsonAsync(
            $"/api/projects/{Guid.NewGuid()}/tasks/{Guid.NewGuid()}",
            new { title = "x", priority = 1, dueDate = DateTime.UtcNow.AddDays(5) });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task A_plain_member_cannot_delete_a_task()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        var sam = await NewMemberAsync(owner, projectId);

        var response = await sam.DeleteTaskAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains((await owner.GetTasksAsync(projectId)).Items, t => t.Id == taskId);
    }

    [Fact]
    public async Task An_admin_can_delete_a_task()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        var alex = await NewMemberAsync(owner, projectId);
        await factory.MakeAdminAsync(projectId, alex);

        var response = await alex.DeleteTaskAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task The_owner_can_delete_a_task()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();

        var response = await owner.DeleteTaskAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain((await owner.GetTasksAsync(projectId)).Items, t => t.Id == taskId);
    }

    [Fact]
    public async Task Deleting_the_same_task_twice_returns_404_the_second_time()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        (await owner.DeleteTaskAsync(projectId, taskId)).EnsureSuccessStatusCode();

        var again = await owner.DeleteTaskAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    [Fact]
    public async Task A_completed_task_can_be_deleted()
    {
        var (owner, projectId, taskId) = await NewTaskAsync();
        await owner.CompleteTaskAsync(projectId, taskId);

        var response = await owner.DeleteTaskAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task An_outsider_cannot_delete_a_task()
    {
        var (_, projectId, taskId) = await NewTaskAsync();
        var outsider = await factory.CreateUserAsync();

        var response = await outsider.DeleteTaskAsync(projectId, taskId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Deleting_a_task_of_another_project_returns_404_and_keeps_it()
    {
        var (owner, projectA, _) = await NewTaskAsync();
        var projectB = await owner.CreateProjectAsync();
        var taskInB = await owner.CreateTaskAsync(projectB);

        var response = await owner.DeleteTaskAsync(projectA, taskInB);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains((await owner.GetTasksAsync(projectB)).Items, t => t.Id == taskInB);
    }

    [Fact]
    public async Task Deleting_without_a_token_returns_401()
    {
        var response = await factory.CreateClient()
            .DeleteAsync($"/api/projects/{Guid.NewGuid()}/tasks/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
