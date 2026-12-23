using System;
using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services.Tasks;

public class AssignTaskService(IProjectRepository projectRepository,
ITaskItemRepository taskItemRepository, IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(Guid projectId, Guid actorId, Guid assigneeId, Guid taskId)
    {
        var project = await projectRepository.GetByIdWithMembersAsync(projectId)
        ?? throw new NotFoundException("Project not found.");

        var task = await taskItemRepository.GetByIdInProjectAsync(projectId, taskId)
        ?? throw new NotFoundException("Task is not found");
        
        project.EnsureIsMember(actorId);

        project.EnsureCanBeAssigned(assigneeId);

        task.AssignTo(assigneeId);
        await unitOfWork.SaveChangesAsync();
    }
}
