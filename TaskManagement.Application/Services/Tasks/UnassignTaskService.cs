using System;
using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Services.Tasks;

public class UnassignTaskService(IProjectRepository projectRepository,
ITaskItemRepository taskItemRepository, IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(Guid projectId, Guid actorId, Guid taskId)
    {
        var project = await projectRepository.GetByIdWithMembersAsync(projectId)
        ?? throw new NotFoundException("Project not found.");

        var task = await taskItemRepository.GetByIdInProjectAsync(projectId, taskId)
        ?? throw new NotFoundException("Task is not found");

        project.EnsureIsMember(actorId);

        task.UnAssign();
        await unitOfWork.SaveChangesAsync();
    }
}
