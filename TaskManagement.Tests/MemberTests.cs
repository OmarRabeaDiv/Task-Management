using System.Net;
using System.Net.Http.Json;

namespace TaskManagement.Tests;

[Collection("api")]
public class MemberTests(ApiFactory factory)
{
    // Builds: an owner, a project, and any number of extra users who are plain members.
    private async Task<(TestUser owner, Guid projectId)> NewProjectAsync()
    {
        var owner = await factory.CreateUserAsync();
        return (owner, await owner.CreateProjectAsync());
    }

    private async Task<TestUser> NewMemberAsync(TestUser owner, Guid projectId)
    {
        var user = await factory.CreateUserAsync();
        await owner.AddMemberAsync(projectId, user);
        return user;
    }

    private async Task<TestUser> NewAdminAsync(TestUser owner, Guid projectId)
    {
        var user = await NewMemberAsync(owner, projectId);
        await factory.MakeAdminAsync(projectId, user);
        return user;
    }

    // ---------- Adding ----------

    [Fact]
    public async Task Owner_can_add_a_member()
    {
        var (owner, projectId) = await NewProjectAsync();
        var sam = await factory.CreateUserAsync();

        var response = await owner.TryAddMemberAsync(projectId, sam.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(2, (await owner.GetProjectDetailsAsync(projectId)).Members.Count);
    }

    [Fact]
    public async Task Admin_can_add_a_member()
    {
        var (owner, projectId) = await NewProjectAsync();
        var alex = await NewAdminAsync(owner, projectId);
        var sam = await factory.CreateUserAsync();

        var response = await alex.TryAddMemberAsync(projectId, sam.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Plain_member_cannot_add_a_member()
    {
        var (owner, projectId) = await NewProjectAsync();
        var sam = await NewMemberAsync(owner, projectId);
        var newcomer = await factory.CreateUserAsync();

        var response = await sam.TryAddMemberAsync(projectId, newcomer.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Outsider_cannot_add_a_member()
    {
        var (_, projectId) = await NewProjectAsync();
        var outsider = await factory.CreateUserAsync();
        var newcomer = await factory.CreateUserAsync();

        var response = await outsider.TryAddMemberAsync(projectId, newcomer.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Adding_the_same_user_twice_returns_422()
    {
        var (owner, projectId) = await NewProjectAsync();
        var sam = await NewMemberAsync(owner, projectId);

        var response = await owner.TryAddMemberAsync(projectId, sam.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Adding_a_user_that_does_not_exist_returns_404()
    {
        var (owner, projectId) = await NewProjectAsync();

        var response = await owner.TryAddMemberAsync(projectId, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(1, await factory.CountMembersInDbAsync(projectId));
    }

    [Fact]
    public async Task Permission_is_checked_before_existence_so_a_member_gets_403_not_404()
    {
        var (owner, projectId) = await NewProjectAsync();
        var sam = await NewMemberAsync(owner, projectId);

        var response = await sam.TryAddMemberAsync(projectId, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Adding_the_empty_guid_returns_400()
    {
        var (owner, projectId) = await NewProjectAsync();

        var response = await owner.TryAddMemberAsync(projectId, Guid.Empty);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Adding_to_an_unknown_project_returns_404()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();

        var response = await owner.TryAddMemberAsync(Guid.NewGuid(), sam.Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Adding_a_member_without_a_token_returns_401()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync($"/api/projects/{Guid.NewGuid()}/members", new { userId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Removing ----------

    [Fact]
    public async Task Plain_member_cannot_remove_another_member()
    {
        var (owner, projectId) = await NewProjectAsync();
        var sam = await NewMemberAsync(owner, projectId);
        var kim = await NewMemberAsync(owner, projectId);

        var response = await sam.RemoveMemberAsync(projectId, kim.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Plain_member_can_leave_the_project()
    {
        var (owner, projectId) = await NewProjectAsync();
        var sam = await NewMemberAsync(owner, projectId);

        var response = await sam.RemoveMemberAsync(projectId, sam.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Single((await owner.GetProjectDetailsAsync(projectId)).Members);
    }

    [Fact]
    public async Task Admin_can_remove_a_plain_member()
    {
        var (owner, projectId) = await NewProjectAsync();
        var alex = await NewAdminAsync(owner, projectId);
        var sam = await NewMemberAsync(owner, projectId);

        var response = await alex.RemoveMemberAsync(projectId, sam.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Admin_cannot_remove_another_admin()
    {
        var (owner, projectId) = await NewProjectAsync();
        var alex = await NewAdminAsync(owner, projectId);
        var jo = await NewAdminAsync(owner, projectId);

        var response = await alex.RemoveMemberAsync(projectId, jo.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_leave_the_project()
    {
        var (owner, projectId) = await NewProjectAsync();
        var alex = await NewAdminAsync(owner, projectId);

        var response = await alex.RemoveMemberAsync(projectId, alex.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Admin_cannot_remove_the_owner()
    {
        var (owner, projectId) = await NewProjectAsync();
        var alex = await NewAdminAsync(owner, projectId);

        var response = await alex.RemoveMemberAsync(projectId, owner.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Owner_can_remove_an_admin()
    {
        var (owner, projectId) = await NewProjectAsync();
        var alex = await NewAdminAsync(owner, projectId);

        var response = await owner.RemoveMemberAsync(projectId, alex.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Owner_cannot_remove_themselves()
    {
        var (owner, projectId) = await NewProjectAsync();

        var response = await owner.RemoveMemberAsync(projectId, owner.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Removing_someone_who_is_not_a_member_returns_422()
    {
        var (owner, projectId) = await NewProjectAsync();
        var stranger = await factory.CreateUserAsync();

        var response = await owner.RemoveMemberAsync(projectId, stranger.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Plain_member_probing_a_non_member_gets_403_so_nothing_leaks()
    {
        var (owner, projectId) = await NewProjectAsync();
        var sam = await NewMemberAsync(owner, projectId);

        var response = await sam.RemoveMemberAsync(projectId, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Outsider_cannot_remove_anyone()
    {
        var (owner, projectId) = await NewProjectAsync();
        var outsider = await factory.CreateUserAsync();

        var response = await outsider.RemoveMemberAsync(projectId, owner.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Removing_from_an_unknown_project_returns_404()
    {
        var owner = await factory.CreateUserAsync();

        var response = await owner.RemoveMemberAsync(Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Removing_a_member_without_a_token_returns_401()
    {
        var response = await factory.CreateClient()
            .DeleteAsync($"/api/projects/{Guid.NewGuid()}/members/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Cleanup of assigned tasks ----------

    [Fact]
    public async Task Removing_a_member_unassigns_their_open_tasks_only_in_that_project()
    {
        var owner = await factory.CreateUserAsync();
        var sam = await factory.CreateUserAsync();
        var projectA = await owner.CreateProjectAsync();
        var projectB = await owner.CreateProjectAsync();
        await owner.AddMemberAsync(projectA, sam);
        await owner.AddMemberAsync(projectB, sam);

        var openInA = await owner.CreateTaskAsync(projectA, sam.Id);
        var doneInA = await owner.CreateTaskAsync(projectA, sam.Id);
        var openInB = await owner.CreateTaskAsync(projectB, sam.Id);
        await owner.CompleteTaskAsync(projectA, doneInA);

        var response = await owner.RemoveMemberAsync(projectA, sam.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var tasksA = (await owner.GetTasksAsync(projectA)).Items;
        var tasksB = (await owner.GetTasksAsync(projectB)).Items;
        Assert.Null(tasksA.Single(t => t.Id == openInA).AssignedToUserId);          // open: cleared
        Assert.Equal(sam.Id, tasksA.Single(t => t.Id == doneInA).AssignedToUserId); // completed: kept as history
        Assert.Equal(sam.Id, tasksB.Single(t => t.Id == openInB).AssignedToUserId); // other project: untouched
    }

    [Fact]
    public async Task A_refused_removal_leaves_the_tasks_untouched()
    {
        var (owner, projectId) = await NewProjectAsync();
        var sam = await NewMemberAsync(owner, projectId);
        var taskId = await owner.CreateTaskAsync(projectId, sam.Id);

        var response = await sam.RemoveMemberAsync(projectId, owner.Id); // refused: a plain member cannot do this

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var task = (await owner.GetTasksAsync(projectId)).Items.Single(t => t.Id == taskId);
        Assert.Equal(sam.Id, task.AssignedToUserId);
    }

    [Fact]
    public async Task Leaving_a_project_also_unassigns_the_members_open_tasks()
    {
        var (owner, projectId) = await NewProjectAsync();
        var sam = await NewMemberAsync(owner, projectId);
        var taskId = await owner.CreateTaskAsync(projectId, sam.Id);

        var response = await sam.RemoveMemberAsync(projectId, sam.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var task = (await owner.GetTasksAsync(projectId)).Items.Single(t => t.Id == taskId);
        Assert.Null(task.AssignedToUserId);
    }
}
