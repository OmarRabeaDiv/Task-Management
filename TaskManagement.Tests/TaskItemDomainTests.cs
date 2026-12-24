using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;
using TaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Tests;

// Pure domain tests: no database, no HTTP.
public class TaskItemDomainTests
{
    private static TaskItem NewTask(Guid? assignee = null, DateTime? dueDate = null)
        => new(Guid.NewGuid(), "Write docs", "Description", TaskPriority.Medium,
               dueDate ?? DateTime.UtcNow.AddDays(5), assignee);

    private static TaskItem CompletedTask()
    {
        var task = NewTask();
        task.ChangeStatus(TaskStatus.Completed);
        return task;
    }

    // ---------- Creation ----------

    [Fact]
    public void A_new_task_starts_as_todo()
    {
        Assert.Equal(TaskStatus.Todo, NewTask().Status);
    }

    [Fact]
    public void The_title_is_trimmed()
    {
        var task = new TaskItem(Guid.NewGuid(), "  Write docs  ", null, TaskPriority.Low,
            DateTime.UtcNow.AddDays(1), null);

        Assert.Equal("Write docs", task.Title);
    }

    [Fact]
    public void A_missing_description_becomes_an_empty_string()
    {
        var task = new TaskItem(Guid.NewGuid(), "Title", null, TaskPriority.Low, DateTime.UtcNow.AddDays(1), null);

        Assert.Equal(string.Empty, task.Description);
    }

    [Fact]
    public void A_task_needs_a_project()
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new TaskItem(Guid.Empty, "Title", "d", TaskPriority.Low, DateTime.UtcNow.AddDays(1), null));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_title_is_rejected(string title)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new TaskItem(Guid.NewGuid(), title, "d", TaskPriority.Low, DateTime.UtcNow.AddDays(1), null));
    }

    [Fact]
    public void A_due_date_in_the_past_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => NewTask(dueDate: DateTime.UtcNow.AddDays(-2)));
    }

    [Fact]
    public void A_due_date_of_today_is_accepted()
    {
        var task = NewTask(dueDate: DateTime.UtcNow);

        Assert.Equal(DateTime.UtcNow.Date, task.DueDate.Date);
    }

    [Fact]
    public void An_undefined_priority_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new TaskItem(Guid.NewGuid(), "Title", "d", (TaskPriority)99, DateTime.UtcNow.AddDays(1), null));
    }

    [Fact]
    public void The_assignee_is_optional()
    {
        Assert.Null(NewTask(assignee: null).AssignedToUserId);
    }

    [Fact]
    public void An_empty_guid_assignee_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => NewTask(assignee: Guid.Empty));
    }

    // ---------- Status ----------

    [Fact]
    public void A_task_can_move_from_todo_to_in_progress_to_completed()
    {
        var task = NewTask();

        task.ChangeStatus(TaskStatus.InProgress);
        Assert.Equal(TaskStatus.InProgress, task.Status);

        task.ChangeStatus(TaskStatus.Completed);
        Assert.Equal(TaskStatus.Completed, task.Status);
    }

    [Theory]
    [InlineData(TaskStatus.Todo)]
    [InlineData(TaskStatus.InProgress)]
    [InlineData(TaskStatus.Completed)]
    public void A_completed_task_cannot_change_status(TaskStatus newStatus)
    {
        var task = CompletedTask();

        Assert.Throws<DomainException>(() => task.ChangeStatus(newStatus));
        Assert.Equal(TaskStatus.Completed, task.Status);
    }

    [Fact]
    public void An_undefined_status_is_rejected_as_bad_input()
    {
        var task = NewTask();

        Assert.ThrowsAny<ArgumentException>(() => task.ChangeStatus((TaskStatus)99));
    }

    // ---------- Assigning ----------

    [Fact]
    public void A_task_can_be_assigned_and_unassigned()
    {
        var task = NewTask();
        var user = Guid.NewGuid();

        task.AssignTo(user);
        Assert.Equal(user, task.AssignedToUserId);

        task.UnAssign();
        Assert.Null(task.AssignedToUserId);
    }

    [Fact]
    public void Assigning_the_empty_guid_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => NewTask().AssignTo(Guid.Empty));
    }

    [Fact]
    public void A_completed_task_cannot_be_assigned()
    {
        var task = CompletedTask();

        Assert.Throws<DomainException>(() => task.AssignTo(Guid.NewGuid()));
    }

    [Fact]
    public void A_completed_task_cannot_be_unassigned()
    {
        var task = NewTask(assignee: Guid.NewGuid());
        task.ChangeStatus(TaskStatus.Completed);

        Assert.Throws<DomainException>(() => task.UnAssign());
    }

    // ---------- Editing ----------

    [Fact]
    public void Details_can_be_edited()
    {
        var task = NewTask();
        var newDate = DateTime.UtcNow.AddDays(20);

        task.UpdateDetails("  New title  ", "New description", TaskPriority.High, newDate);

        Assert.Equal("New title", task.Title);
        Assert.Equal("New description", task.Description);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Equal(newDate, task.DueDate);
    }

    [Fact]
    public void A_completed_task_cannot_be_edited()
    {
        var task = CompletedTask();

        Assert.Throws<DomainException>(() =>
            task.UpdateDetails("Title", "d", TaskPriority.Low, DateTime.UtcNow.AddDays(3)));
    }

    [Fact]
    public void Editing_to_an_empty_title_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            NewTask().UpdateDetails("", "d", TaskPriority.Low, DateTime.UtcNow.AddDays(3)));
    }

    [Fact]
    public void Editing_to_a_title_over_200_characters_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            NewTask().UpdateDetails(new string('t', 201), "d", TaskPriority.Low, DateTime.UtcNow.AddDays(3)));
    }

    [Fact]
    public void Editing_to_a_new_past_due_date_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            NewTask().UpdateDetails("Title", "d", TaskPriority.Low, DateTime.UtcNow.AddDays(-3)));
    }
}
