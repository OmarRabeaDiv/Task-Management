using TaskManagement.Domain.Enums;

namespace TaskManagement.Domain.Entities;

public class ProjectMember
{
    public Guid Id { get; private set; }
    public Guid ProjectId { get; private set; }
    public Guid UserId { get; private set; }
    public ProjectRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; }

    private ProjectMember() { } // For EF Core
    internal ProjectMember(Guid projectId, Guid userId, ProjectRole role)
    {
        if (projectId == Guid.Empty)
            throw new ArgumentException("ProjectId cannot be empty.");

        if (userId == Guid.Empty)
            throw new ArgumentException("UserId cannot be empty.");

        if (!Enum.IsDefined(typeof(ProjectRole), role))
            throw new ArgumentException("Invalid project role.");

        Id = Guid.NewGuid();
        ProjectId = projectId;
        UserId = userId;
        Role = role;
        JoinedAt = DateTime.UtcNow;
    }

    internal void ChangeRole(ProjectRole newRole)
    {
        if (!Enum.IsDefined(typeof(ProjectRole), newRole))
            throw new ArgumentException("Invalid project role.");

        Role = newRole;
    }

 


}
