using System;
using TaskManagement.Domain.Enums;
using TaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Domain.Entities;

public class TaskItem
{
    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public TaskStatus Status { get; private set;} = TaskStatus.Todo;
    public TaskPriority Priority { get; private set; }
    public DateTime DueDate { get; private set; }
    public Guid? AssignedToUserId { get; private set; }

    public Guid? ProjectId { get; private set; }
    public TaskItem(string title, string description, 
        TaskPriority priority, DateTime dueDate, Guid? assignedToUserId)
    {
        Id = Guid.NewGuid();

        CheckTitle(title);
        Title = title;

        Description = description;

        CheckTaskPriority(priority);
        Priority = priority;

        DueDate = dueDate;

        CheckAssignedToUserId(assignedToUserId);
        AssignedToUserId = assignedToUserId;
    }

    private bool IsTaskStatus(TaskStatus status) 
        => Enum.IsDefined(typeof(TaskStatus), status);
    private bool IsTaskPriority(TaskPriority priority) 
        => Enum.IsDefined(typeof(TaskPriority), priority);
    private void CheckTaskStatus(TaskStatus status)
    {
        if(!IsTaskStatus(status))
        {
            throw new ArgumentException("Invalid status value.");
        }
    }
    private void CheckTaskPriority(TaskPriority priority)
    {
        if(!IsTaskPriority(priority))
        {
            throw new ArgumentException("Invalid priority value.");
        }
    }
    private void CheckTitle(string title)
    {
        if(string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be empty or null.");
        }
    }
    private void CheckAssignedToUserId(Guid? assignedToUserId)
    {
        if(assignedToUserId.HasValue && assignedToUserId.Value == Guid.Empty)
        {
            throw new ArgumentException("AssignedToUserId cannot be empty.");
        }
    }
 
    public void Complete()
    {
        if(Status == TaskStatus.Completed)
        {
            throw new InvalidOperationException("Task is already completed.");
        }
        Status = TaskStatus.Completed;
    }

    public void ChangeStatus(TaskStatus newStatus)
    {
        CheckTaskStatus(newStatus);
        if(Status == TaskStatus.Completed && newStatus == TaskStatus.InProgress)
        {
            throw new InvalidOperationException("Cannot change status of a completed task to In Progress.");
        }

        if(newStatus == TaskStatus.Completed)
        {
            Complete();
            return;
        }

        Status = newStatus;
    }

    public void UpdateTitle(string newTitle)
    {
        CheckTitle(newTitle);
        Title = newTitle;
    }

    public void UpdatePriority(TaskPriority newPriority)
    {
        CheckTaskPriority(newPriority);
        Priority = newPriority;
    }

    public void AssignTo(Guid userId)
    {
        CheckAssignedToUserId(userId);
        if(Status == TaskStatus.Completed)
        {
            throw new InvalidOperationException("Cannot assign a completed task to a user.");
        }
        AssignedToUserId = userId;
    }
   
    public void UnAssign()
    {
        if(Status == TaskStatus.Completed)
        {
            throw new InvalidOperationException("Cannot update a completed task.");
        }
        AssignedToUserId = null;
    }

    internal void AssignToProject(Guid projId)
    {
        if(projId == Guid.Empty)
        {
            throw new ArgumentException("ProjectId cannot be empty.");
        }
        if(ProjectId != null)
        {
            throw new InvalidOperationException("Task already belongs to a different project.");
        }
        ProjectId = projId;
    }

    internal void UnassignFromProject(Guid projId)
    {
        if(ProjectId != projId)
        {
            throw new InvalidOperationException("Task does not belong to the specified project.");
        }
        ProjectId = null;
    }
    
}