using System;
using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Identity;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services.Projects;

public partial class RemoveProjectMemberService(
    IProjectRepository projectRepository,
    ITaskItemRepository taskItemRepository,
    IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(Guid projectId, Guid actorId, Guid userToRemove)
    {
        Project project = await projectRepository.GetByIdWithMembersAsync(projectId)
        ?? throw new NotFoundException("Project is not found");

        project.RemoveMember(actorId, userToRemove);

        var openTasks = await taskItemRepository.GetNotCompletedTasksForMemberInProjectAsync(projectId, userToRemove);

        foreach (var task in openTasks)
        {
            task.UnAssign();
        }

        await unitOfWork.SaveChangesAsync();
    }
}
