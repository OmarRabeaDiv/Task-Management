using System.Net;
using System.Net.Http.Json;

namespace TaskManagement.Tests;

// Replaces the earlier TaskTests.cs. The first four tests are the ones you already had.
[Collection("api")]
public class TaskTests(ApiFactory factory)
{
    // ---------- Create ----------

    [Fact]
    public async Task Outsider_cannot_create_a_task()
    {
        var owner = await factory.CreateUserAsync();
        var outsider = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await outsider.PostTaskAsync(projectId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Member_can_create_a_task_without_an_assignee()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectId, sam);

        var response = await sam.PostTaskAsync(projectId);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Assignee_must_be_a_project_member()
    {
        var owner = await factory.CreateUserAsync();
        var stranger = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await owner.PostTaskAsync(projectId, assigneeId: stranger.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Task_of_another_project_is_not_reachable_through_this_project()
    {
        var owner = await factory.CreateUserAsync();
        var projectA = await owner.CreateProjectAsync();
        var projectB = await owner.CreateProjectAsync();
        var taskInB = await owner.CreateTaskAsync(projectB);

        // Owner IS a member of A, but the task belongs to B.
        var response = await owner.Client.PutAsJsonAsync(
            $"/api/projects/{projectA}/tasks/{taskInB}/assignee", new { assigneeId = owner.Id });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_new_task_has_no_assignee_when_none_was_given()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        var taskId = await owner.CreateTaskAsync(projectId);

        var task = (await owner.GetTasksAsync(projectId)).Items.Single(t => t.Id == taskId);

        Assert.Null(task.AssignedToUserId);
    }

    [Fact]
    public async Task A_task_can_be_created_for_a_member_assignee()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectId, sam);

        var taskId = await owner.CreateTaskAsync(projectId, assigneeId: sam.Id);

        var task = (await owner.GetTasksAsync(projectId)).Items.Single(t => t.Id == taskId);
        Assert.Equal(sam.Id, task.AssignedToUserId);
    }

    [Fact]
    public async Task An_empty_guid_assignee_returns_400()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await owner.PostTaskAsync(projectId, assigneeId: Guid.Empty);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Creating_a_task_in_an_unknown_project_returns_404()
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.PostTaskAsync(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Creating_a_task_without_a_token_returns_401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            $"/api/projects/{Guid.NewGuid()}/tasks",
            new { title = "x", priority = 1, dueDate = DateTime.UtcNow.AddDays(3) });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_due_date_in_the_past_returns_400()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await owner.Client.PostAsJsonAsync($"/api/projects/{projectId}/tasks",
            new { title = "Late", priority = 1, dueDate = DateTime.UtcNow.AddDays(-3) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_missing_due_date_returns_400()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await owner.Client.PostAsJsonAsync($"/api/projects/{projectId}/tasks",
            new { title = "No date", priority = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_title_returns_400(string title)
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await owner.Client.PostAsJsonAsync($"/api/projects/{projectId}/tasks",
            new { title, priority = 1, dueDate = DateTime.UtcNow.AddDays(3) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_title_over_200_characters_returns_400()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await owner.Client.PostAsJsonAsync($"/api/projects/{projectId}/tasks",
            new { title = new string('t', 201), priority = 1, dueDate = DateTime.UtcNow.AddDays(3) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- List ----------

    [Fact]
    public async Task Listing_pages_through_the_tasks_and_reports_the_total()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.CreateTaskAsync(projectId);
        await owner.CreateTaskAsync(projectId);
        await owner.CreateTaskAsync(projectId);

        var first = await owner.GetTasksAsync(projectId, page: 1, pageSize: 2);
        var second = await owner.GetTasksAsync(projectId, page: 2, pageSize: 2);

        Assert.Equal(2, first.Items.Count);
        Assert.Single(second.Items);
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(3, second.TotalCount);
        Assert.Empty(first.Items.Select(t => t.Id).Intersect(second.Items.Select(t => t.Id)));
    }

    [Fact]
    public async Task Listing_returns_only_the_tasks_of_the_requested_project()
    {
        var owner = await factory.CreateUserAsync();
        var projectA = await owner.CreateProjectAsync();
        var projectB = await owner.CreateProjectAsync();
        var inA = await owner.CreateTaskAsync(projectA);
        await owner.CreateTaskAsync(projectB);

        var tasks = (await owner.GetTasksAsync(projectA)).Items;

        Assert.Equal(inA, Assert.Single(tasks).Id);
    }

    [Fact]
    public async Task A_member_can_list_tasks()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectId, sam);
        await owner.CreateTaskAsync(projectId);

        var response = await sam.GetTasksRawAsync(projectId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_outsider_cannot_list_tasks()
    {
        var owner = await factory.CreateUserAsync();
        var outsider = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await outsider.GetTasksRawAsync(projectId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Listing_tasks_of_an_unknown_project_returns_404()
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.GetTasksRawAsync(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Listing_tasks_without_a_token_returns_401()
    {
        var response = await factory.CreateClient().GetAsync($"/api/projects/{Guid.NewGuid()}/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=0")]
    [InlineData("?pageSize=51")]
    public async Task Listing_with_bad_paging_returns_400(string query)
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await owner.GetTasksRawAsync(projectId, query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
