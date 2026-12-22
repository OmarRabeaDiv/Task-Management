using System;
using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Services.Tasks;

public class CreateTaskService(
    IProjectRepository projectRepository,
    ITaskItemRepository taskRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<Guid> ExecuteAsync(
        Guid projectId, Guid actorId, string title, string? description,
        TaskPriority priority, DateTime dueDate, Guid? assignedToUserId)
    {
        var project = await projectRepository.GetByIdWithMembersAsync(projectId)
            ?? throw new NotFoundException("Project not found.");

        project.EnsureIsMember(actorId);

        if (assignedToUserId is Guid assigneeId)
            project.EnsureCanBeAssigned(assigneeId);

        var task = new TaskItem(project.Id, title, description, priority, dueDate, assignedToUserId);

        await taskRepository.AddAsync(task);
        await unitOfWork.SaveChangesAsync();
        return task.Id;
    }
}
