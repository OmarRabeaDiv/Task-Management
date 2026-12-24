using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Tests;

// Pure domain tests: no database, no HTTP. They run in milliseconds.
public class ProjectDomainTests
{
    private static (Project project, Guid owner) NewProject()
    {
        var owner = Guid.NewGuid();
        return (new Project("Alpha", "Description", owner), owner);
    }

    private static (Project project, Guid owner, Guid member) NewProjectWithMember()
    {
        var (project, owner) = NewProject();
        var member = Guid.NewGuid();
        project.AddMember(owner, member);
        return (project, owner, member);
    }

    // ---------- Creation ----------

    [Fact]
    public void The_creator_becomes_the_owner()
    {
        var (project, owner) = NewProject();

        var member = Assert.Single(project.Members);
        Assert.Equal(owner, member.UserId);
        Assert.Equal(ProjectRole.Owner, member.Role);
    }

    [Fact]
    public void The_name_is_trimmed()
    {
        var project = new Project("  Alpha  ", "Description", Guid.NewGuid());

        Assert.Equal("Alpha", project.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_name_is_rejected(string name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Project(name, "Description", Guid.NewGuid()));
    }

    [Fact]
    public void An_empty_owner_id_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => new Project("Alpha", "Description", Guid.Empty));
    }

    // ---------- Adding members ----------

    [Fact]
    public void The_owner_can_add_a_member_who_joins_as_a_plain_member()
    {
        var (project, _, member) = NewProjectWithMember();

        Assert.Equal(ProjectRole.Member, project.Members.Single(m => m.UserId == member).Role);
    }

    [Fact]
    public void A_plain_member_cannot_add_members()
    {
        var (project, _, member) = NewProjectWithMember();

        Assert.Throws<ForbiddenException>(() => project.AddMember(member, Guid.NewGuid()));
    }

    [Fact]
    public void A_non_member_cannot_add_members()
    {
        var (project, _) = NewProject();

        Assert.Throws<ForbiddenException>(() => project.AddMember(Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public void The_same_user_cannot_be_added_twice()
    {
        var (project, owner, member) = NewProjectWithMember();

        Assert.Throws<DomainException>(() => project.AddMember(owner, member));
    }

    [Fact]
    public void An_empty_user_id_cannot_be_added()
    {
        var (project, owner) = NewProject();

        Assert.ThrowsAny<ArgumentException>(() => project.AddMember(owner, Guid.Empty));
    }

    // ---------- Removing members ----------

    [Fact]
    public void The_owner_cannot_be_removed_not_even_by_themselves()
    {
        var (project, owner) = NewProject();

        Assert.Throws<DomainException>(() => project.RemoveMember(owner, owner));
    }

    [Fact]
    public void The_owner_can_remove_a_member()
    {
        var (project, owner, member) = NewProjectWithMember();

        project.RemoveMember(owner, member);

        Assert.DoesNotContain(project.Members, m => m.UserId == member);
    }

    [Fact]
    public void A_plain_member_can_remove_themselves()
    {
        var (project, _, member) = NewProjectWithMember();

        project.RemoveMember(member, member);

        Assert.DoesNotContain(project.Members, m => m.UserId == member);
    }

    [Fact]
    public void A_plain_member_cannot_remove_someone_else()
    {
        var (project, owner, member) = NewProjectWithMember();

        Assert.Throws<ForbiddenException>(() => project.RemoveMember(member, owner));
    }

    [Fact]
    public void Removing_someone_who_is_not_a_member_is_a_domain_error()
    {
        var (project, owner) = NewProject();

        Assert.Throws<DomainException>(() => project.RemoveMember(owner, Guid.NewGuid()));
    }

    [Fact]
    public void A_non_member_cannot_remove_anyone()
    {
        var (project, owner) = NewProject();

        Assert.Throws<ForbiddenException>(() => project.RemoveMember(Guid.NewGuid(), owner));
    }

    // ---------- Permission questions the services ask ----------

    [Fact]
    public void EnsureIsMember_rejects_non_members_and_accepts_members()
    {
        var (project, owner) = NewProject();

        project.EnsureIsMember(owner);
        Assert.Throws<ForbiddenException>(() => project.EnsureIsMember(Guid.NewGuid()));
    }

    [Fact]
    public void EnsureCanBeAssigned_accepts_members_only()
    {
        var (project, _, member) = NewProjectWithMember();

        project.EnsureCanBeAssigned(member);
        Assert.Throws<DomainException>(() => project.EnsureCanBeAssigned(Guid.NewGuid()));
    }

    [Fact]
    public void EnsureCanBeAssigned_rejects_the_empty_guid_as_bad_input()
    {
        var (project, _) = NewProject();

        Assert.ThrowsAny<ArgumentException>(() => project.EnsureCanBeAssigned(Guid.Empty));
    }

    [Fact]
    public void Only_owners_and_admins_can_delete_tasks()
    {
        var (project, owner, member) = NewProjectWithMember();

        project.EnsureCanDeleteTasks(owner);
        Assert.Throws<ForbiddenException>(() => project.EnsureCanDeleteTasks(member));
    }

    [Fact]
    public void Only_the_owner_can_delete_the_project()
    {
        var (project, owner, member) = NewProjectWithMember();

        project.EnsureIsOwner(owner);
        Assert.Throws<ForbiddenException>(() => project.EnsureIsOwner(member));
    }
}
