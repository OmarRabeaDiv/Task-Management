using System;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Domain.Entities;

public class Project
{
    public Guid Id {get;private set;}
    public string Name { get; private set; }
    public string Description { get; private set; }
    public DateTime CreatedAt { get; private set; }
    private readonly List<TaskItem> _tasks = new();
    public IReadOnlyCollection<TaskItem> Tasks => _tasks.AsReadOnly();
    private readonly List<ProjectMember> _members = new();
    public IReadOnlyCollection<ProjectMember> Members => _members.AsReadOnly();
    private Project() { } // For EF Core
    public Project(string name, string description, Guid ownerId)
    {
        Id = Guid.NewGuid();

        if(string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Project name cannot be empty or null.");
        }
        Name = name;
        Description = description;
        CreatedAt = DateTime.UtcNow;

        if(ownerId == Guid.Empty)
        {
            throw new ArgumentException("OwnerId cannot be empty.");
        }
        // every new project starts with one owner.
        _members.Add(new ProjectMember(Id, ownerId, Enums.ProjectRole.Owner));
    }

    public void AddMember(Guid userId)
    {
        if(userId == Guid.Empty)
        {
            throw new ArgumentException("UserId cannot be empty.");
        }

        if(_members.Any(m => m.UserId == userId))
        {
            throw new InvalidOperationException("User is already a member of the project.");
        }

        ProjectMember newMember = new ProjectMember(Id, userId, ProjectRole.Member);
        _members.Add(newMember);
    }   

    public void RemoveMember(Guid userId)
    {
        if(userId == Guid.Empty)
        {
            throw new ArgumentException("UserId cannot be empty.");
        }

        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if(member == null)
        {
            throw new InvalidOperationException("User is not a member of the project.");
        }

        if(member.Role == ProjectRole.Owner)
        {
            throw new InvalidOperationException("Cannot remove the owner of the project. Transfer ownership first.");
        }

        _members.Remove(member);
    }
    public void ChangeMemberRole(Guid userId, ProjectRole newRole)
    {
        var member = _members
            .SingleOrDefault(m => m.UserId == userId);

        if (member == null)
            throw new InvalidOperationException("Member not found.");

        if (newRole == ProjectRole.Owner ||
            member.Role == ProjectRole.Owner)
            throw new InvalidOperationException(
                "Use TransferOwnership to change the Owner.");

        member.ChangeRole(newRole);
    }
    public void TransferOwnership(Guid newOwnerId)
    {
        if(newOwnerId == Guid.Empty)
        {
            throw new ArgumentException("New owner Id cannot be empty.");
        }

        var currentOwner = _members.FirstOrDefault(m => m.Role == ProjectRole.Owner);
        if(currentOwner == null)
        {
            throw new InvalidOperationException("Current owner not found.");
        }

        var newOwner = _members.FirstOrDefault(m => m.UserId == newOwnerId);
        if(newOwner == null)
        {
            throw new InvalidOperationException("New owner must be a member of the project.");
        }

        currentOwner.ChangeRole(ProjectRole.Member);
        newOwner.ChangeRole(ProjectRole.Owner);
    }


















    public void AddTask(TaskItem task)
    {
        if(task == null)
        {
            throw new ArgumentNullException(nameof(task), "Task cannot be null.");
        }

        if(_tasks.Any(t => t.Id == task.Id))
        {
            throw new InvalidOperationException("Task with the same Id already exists in the project.");
        }

        task.AssignToProject(Id); // Ensure the task's ProjectId is set to this project's Id
        _tasks.Add(task);
    }

    public void RemoveTask(TaskItem task)
    {
        if(task == null)
        {
            throw new ArgumentNullException(nameof(task), "Task cannot be null.");
        }

        if(!_tasks.Any(t => t.Id == task.Id))
        {
            throw new InvalidOperationException("Task does not exist in the project.");
        }

        task.UnassignFromProject(Id); // Optionally, you can unassign the task from the project
        _tasks.Remove(task);
    }

    
}
