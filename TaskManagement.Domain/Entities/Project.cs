using System;
using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Domain.Entities;

public class Project
{
    public Guid Id {get;private set;}
    public string Name { get; private set; }
    public string Description { get; private set; }
    public DateTime CreatedAt { get; private set; }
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
        Name = name.Trim();
        Description = description;
        CreatedAt = DateTime.UtcNow;

        if(ownerId == Guid.Empty)
        {
            throw new ArgumentException("OwnerId cannot be empty.");
        }
        // every new project starts with one owner.
        _members.Add(new ProjectMember(Id, ownerId, ProjectRole.Owner));
    }

    public void AddMember(Guid actorId , Guid userId)
    {
        if (userId == Guid.Empty || actorId == Guid.Empty)
            throw new ArgumentException("UserId and ActorId cannot be empty.");

        // authorization
        ProjectMember actor = _members.FirstOrDefault(m => m.UserId == actorId)
        ?? throw new ForbiddenException("You are not a member of this project.");
        if (actor.Role == ProjectRole.Member)
            throw new ForbiddenException("Only owners and admins can add members.");

        if (_members.Any(m => m.UserId == userId))
            throw new DomainException("User is already a member of the project.");

        _members.Add(new ProjectMember(Id, userId, ProjectRole.Member));
    }   

    public void RemoveMember(Guid actorId , Guid userId)
    {
        if(userId == Guid.Empty || actorId == Guid.Empty)
        {
            throw new ArgumentException("UserId and ActorId cannot be empty.");
        }

        ProjectMember actor = _members.FirstOrDefault(m => m.UserId == actorId)
        ?? throw new ForbiddenException("You are not a member of the project.");
        // a member can only remove themselves
        if(actor.Role == ProjectRole.Member && actorId != userId)
        {
            throw new ForbiddenException("Only owners and admins can remove members.");
        }

        ProjectMember member = _members.Find(m => m.UserId == userId) 
        ?? throw new DomainException("User is not a member of this project");

        if(member.Role == ProjectRole.Owner)
        {
            throw new DomainException("Cannot remove the owner of the project. Transfer ownership first.");
        }

        // an admin can't remove an admin(ok if themselves)
        if(actor.Role == ProjectRole.Admin && member.Role == ProjectRole.Admin && actorId != userId)
        {
            throw new ForbiddenException("Admins can only remove members.");
        }

        
        _members.Remove(member);
    }
    public void ChangeMemberRole(Guid userId, ProjectRole newRole)
    {
        var member = _members.SingleOrDefault(m => m.UserId == userId) 
        ?? throw new DomainException("Member not found.");
            

        if (newRole == ProjectRole.Owner || member.Role == ProjectRole.Owner)
        {
            throw new DomainException("Use TransferOwnership to change the Owner.");
        }

        member.ChangeRole(newRole);
    }
    public void TransferOwnership(Guid newOwnerId)
    {
        if(newOwnerId == Guid.Empty)
        {
            throw new ArgumentException("New owner Id cannot be empty.");
        }

        var currentOwner = _members.FirstOrDefault(m => m.Role == ProjectRole.Owner)
        ?? throw new DomainException("Current owner not found.");

        var newOwner = _members.FirstOrDefault(m => m.UserId == newOwnerId)
        ?? throw new DomainException("New owner must be a member of the project.");

        currentOwner.ChangeRole(ProjectRole.Member);
        newOwner.ChangeRole(ProjectRole.Owner);
    }


    public bool IsMember(Guid userId) => _members.Any(m => m.UserId == userId);

    public void EnsureIsMember(Guid userId)
    {
        if (!IsMember(userId))
            throw new ForbiddenException("You are not a member of this project.");
    }

    public void EnsureCanDeleteTasks(Guid actorId)
    {
        var actor = _members.FirstOrDefault(m => m.UserId == actorId)
            ?? throw new ForbiddenException("You are not a member of this project.");

        if (actor.Role == ProjectRole.Member)
            throw new ForbiddenException("Only owners and admins can delete tasks.");
    }

    public void EnsureIsOwner(Guid actorId)
    {
        var actor = _members.FirstOrDefault(m => m.UserId == actorId)
            ?? throw new ForbiddenException("You are not a member of this project.");

        if (actor.Role != ProjectRole.Owner)
            throw new ForbiddenException("Only the owner can delete the project.");
    }
    public void EnsureCanBeAssigned(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("AssigneeId cannot be empty.");

        if (!IsMember(userId))
            throw new DomainException("The assignee must be a member of the project.");
    }
    
}
