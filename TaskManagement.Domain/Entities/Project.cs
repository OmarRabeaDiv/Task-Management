using System;

namespace TaskManagement.Domain.Entities;

public class Project
{
    public Guid Id {get;private set;}
    public string Name { get; private set; }
    public string Description { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public Guid OwnerId { get; private set; }
    private readonly List<TaskItem> _tasks = new();
    public IReadOnlyCollection<TaskItem> Tasks => _tasks.AsReadOnly();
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
        OwnerId = ownerId;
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
