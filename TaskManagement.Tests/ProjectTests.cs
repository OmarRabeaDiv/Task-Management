using System.Net;
using System.Net.Http.Json;

namespace TaskManagement.Tests;

[Collection("api")]
public class ProjectTests(ApiFactory factory)
{
    // ---------- Create ----------

    [Fact]
    public async Task Creating_a_project_returns_201()
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.TryCreateProjectAsync($"Alpha {Guid.NewGuid():N}");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Creating_a_project_without_a_token_returns_401()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/projects", new { name = "No token", description = "x" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Creator_becomes_the_only_member_of_a_new_project()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var details = await owner.GetProjectDetailsAsync(projectId);

        Assert.Single(details.Members);
        Assert.Equal(owner.Id, details.Members[0].UserId);
    }

    [Fact]
    public async Task Same_name_for_the_same_owner_returns_409_ignoring_case_and_spaces()
    {
        var owner = await factory.CreateUserAsync();
        var name = $"Alpha-{Guid.NewGuid():N}";
        (await owner.TryCreateProjectAsync(name)).EnsureSuccessStatusCode();

        var duplicate = await owner.TryCreateProjectAsync(name.ToLowerInvariant() + " ");

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Different_owners_can_use_the_same_project_name()
    {
        var first = await factory.CreateUserAsync();
        var second = await factory.CreateUserAsync();
        var name = $"Shared-{Guid.NewGuid():N}";

        var a = await first.TryCreateProjectAsync(name);
        var b = await second.TryCreateProjectAsync(name);

        Assert.Equal(HttpStatusCode.Created, a.StatusCode);
        Assert.Equal(HttpStatusCode.Created, b.StatusCode);
    }

    [Fact]
    public async Task Creating_a_project_with_an_empty_name_returns_400()
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.TryCreateProjectAsync("");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Creating_a_project_with_a_name_over_100_characters_returns_400()
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.TryCreateProjectAsync(new string('a', 101));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Description_is_optional()
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.TryCreateProjectAsync($"NoDescription {Guid.NewGuid():N}", description: null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // ---------- List my projects ----------

    [Fact]
    public async Task My_projects_lists_only_projects_the_user_belongs_to()
    {
        var owner = await factory.CreateUserAsync();
        var other = await factory.CreateUserAsync();
        var mine1 = await owner.CreateProjectAsync();
        var mine2 = await owner.CreateProjectAsync();
        var notMine = await other.CreateProjectAsync();

        var response = await owner.GetMyProjectsAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = (await response.Content.ReadFromJsonAsync<PagedResponse<ProjectSummaryResponse>>())!;
        Assert.Equal(2, page.TotalCount);
        Assert.Contains(page.Items, p => p.Id == mine1);
        Assert.Contains(page.Items, p => p.Id == mine2);
        Assert.DoesNotContain(page.Items, p => p.Id == notMine);
    }

    [Fact]
    public async Task A_member_sees_the_project_they_were_added_to()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectId, sam);

        var page = (await (await sam.GetMyProjectsAsync()).Content
            .ReadFromJsonAsync<PagedResponse<ProjectSummaryResponse>>())!;

        var project = Assert.Single(page.Items);
        Assert.Equal(projectId, project.Id);
        Assert.Equal(2, project.MemberCount);
    }

    [Fact]
    public async Task A_user_with_no_projects_gets_an_empty_list()
    {
        var newcomer = await factory.CreateUserAsync();

        var response = await newcomer.GetMyProjectsAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = (await response.Content.ReadFromJsonAsync<PagedResponse<ProjectSummaryResponse>>())!;
        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
    }

    [Fact]
    public async Task My_projects_paging_returns_one_item_but_the_full_count()
    {
        var owner = await factory.CreateUserAsync();
        await owner.CreateProjectAsync();
        await owner.CreateProjectAsync();

        var response = await owner.GetMyProjectsAsync("?page=1&pageSize=1");

        var page = (await response.Content.ReadFromJsonAsync<PagedResponse<ProjectSummaryResponse>>())!;
        Assert.Single(page.Items);
        Assert.Equal(2, page.TotalCount);
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=0")]
    [InlineData("?pageSize=51")]
    public async Task My_projects_rejects_bad_paging_with_400(string query)
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.GetMyProjectsAsync(query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task My_projects_without_a_token_returns_401()
    {
        var response = await factory.CreateClient().GetAsync("/api/projects");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Details ----------

    [Fact]
    public async Task A_member_can_view_project_details()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectId, sam);

        var details = await sam.GetProjectDetailsAsync(projectId);

        Assert.Equal(2, details.Members.Count);
    }

    [Fact]
    public async Task An_outsider_cannot_view_project_details()
    {
        var owner = await factory.CreateUserAsync();
        var outsider = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        var response = await outsider.GetProjectRawAsync(projectId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Viewing_an_unknown_project_returns_404()
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.GetProjectRawAsync(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task A_member_cannot_delete_the_project()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectId, sam);

        var response = await sam.DeleteProjectAsync(projectId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_admin_cannot_delete_the_project()
    {
        var owner = await factory.CreateUserAsync();
        var alex = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectId, alex);
        await factory.MakeAdminAsync(projectId, alex);

        var response = await alex.DeleteProjectAsync(projectId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task The_owner_can_delete_the_project_and_everything_in_it()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectId, sam);
        await owner.CreateTaskAsync(projectId, assigneeId: sam.Id);
        await owner.CreateTaskAsync(projectId);

        var response = await owner.DeleteProjectAsync(projectId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetProjectRawAsync(projectId)).StatusCode);
        Assert.Equal(0, await factory.CountTasksInDbAsync(projectId));
        Assert.Equal(0, await factory.CountMembersInDbAsync(projectId));
    }

    [Fact]
    public async Task Deleting_a_project_twice_returns_404_the_second_time()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        (await owner.DeleteProjectAsync(projectId)).EnsureSuccessStatusCode();

        var again = await owner.DeleteProjectAsync(projectId);

        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    [Fact]
    public async Task Deleting_a_project_without_a_token_returns_401()
    {
        var response = await factory.CreateClient().DeleteAsync($"/api/projects/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}