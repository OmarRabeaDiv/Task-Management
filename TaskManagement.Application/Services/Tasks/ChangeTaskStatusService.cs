using System;
using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Entities;
using TaskStatus = TaskManagement.Domain.Enums.TaskStatus;
namespace TaskManagement.Application.Services.Tasks;

public class ChangeTaskStatusService(IProjectRepository projectRepository, 
    ITaskItemRepository taskItemRepository, 
    IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(Guid projectId, Guid taskId, Guid actorId, TaskStatus newStatus)
    {
        Project project = await projectRepository.GetByIdWithMembersAsync(projectId)
        ?? throw new NotFoundException("Project is not found");

        project.EnsureIsMember(actorId);

        var task = await taskItemRepository.GetByIdInProjectAsync(projectId, taskId)
        ?? throw new NotFoundException("Task not found.");
        
        task.ChangeStatus(newStatus);
        await unitOfWork.SaveChangesAsync();
    }
}
