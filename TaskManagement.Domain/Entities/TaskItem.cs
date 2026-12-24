using System;
using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;
using TaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Domain.Entities;

public class TaskItem
{
    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public string? Description { get; private set; }
    public TaskStatus Status { get; private set;} = TaskStatus.Todo;
    public TaskPriority Priority { get; private set; }
    public DateTime DueDate { get; private set; }
    public Guid? AssignedToUserId { get; private set; }

    public Guid ProjectId { get; private set; }
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 1000;
    private TaskItem() { } // For EF Core: skips validation when loading rows

    public TaskItem(Guid projectId, string title, string? description,
        TaskPriority priority, DateTime dueDate, Guid? assignedToUserId)
    {
        if (projectId == Guid.Empty)
            throw new ArgumentException("ProjectId cannot be empty.");

        Id = Guid.NewGuid();
        ProjectId = projectId;

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be empty or null.");
        Title = title.Trim();
        if (title.Length > MaxTitleLength)
            throw new ArgumentException($"Title cannot exceed {MaxTitleLength} characters.");

        if ((description?.Length ?? 0) > MaxDescriptionLength)
            throw new ArgumentException($"Description cannot exceed {MaxDescriptionLength} characters.");

        Description = description ?? string.Empty;

        if (!Enum.IsDefined(typeof(TaskPriority), priority))
            throw new ArgumentException("Invalid priority value.");
        Priority = priority;

        if (dueDate.Date < DateTime.UtcNow.Date)
            throw new ArgumentException("Due date cannot be in the past.");
        DueDate = dueDate;

        //null is allowed, an empty Guid is not.
        if (assignedToUserId == Guid.Empty)
            throw new ArgumentException("AssignedToUserId cannot be empty.");
        AssignedToUserId = assignedToUserId;
    }

    public void ChangeStatus(TaskStatus newStatus)
    {
        if(!Enum.IsDefined(typeof(TaskStatus), newStatus))
        {
            throw new ArgumentException("Invalid status value.");
        }

        if (Status == TaskStatus.Completed)
            throw new DomainException("A completed task cannot change its status.");

        Status = newStatus;
    }

    public void AssignTo(Guid userId)
    {
        if(userId == Guid.Empty)
        {
            throw new ArgumentException("UserId cannot be empty.");
        }
        if(Status == TaskStatus.Completed)
        {
            throw new DomainException("Cannot assign a completed task to a user.");
        }
        AssignedToUserId = userId;
    }
   
    public void UnAssign()
    {
        if(Status == TaskStatus.Completed)
        {
            throw new DomainException("Cannot update a completed task.");
        }
        AssignedToUserId = null;
    }

    public void UpdateDetails(string title, string? description, TaskPriority priority, DateTime dueDate)
    {
        if (Status == TaskStatus.Completed)
            throw new DomainException("A completed task cannot be edited.");

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be empty or null.");
        title = title.Trim();

        if (title.Length > MaxTitleLength)
            throw new ArgumentException($"Title cannot exceed {MaxTitleLength} characters.");

        if ((description?.Length ?? 0) > MaxDescriptionLength)
            throw new ArgumentException($"Description cannot exceed {MaxDescriptionLength} characters.");

        if (!Enum.IsDefined(typeof(TaskPriority), priority))
            throw new ArgumentException("Invalid priority value.");

        if (dueDate.Date != DueDate.Date && dueDate.Date < DateTime.UtcNow.Date)
            throw new ArgumentException("Due date cannot be in the past.");

        Title = title;
        Description = description ?? string.Empty;
        Priority = priority;
        DueDate = dueDate;
    }
   
    
}