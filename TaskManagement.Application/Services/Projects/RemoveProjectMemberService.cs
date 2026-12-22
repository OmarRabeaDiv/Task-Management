using System;
using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Identity;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services.Projects;

public class RemoveProjectMemberService(
    IProjectRepository projectRepository,
    IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(Guid projectId, Guid actorId, Guid userToRemove)
    {
        Project project = await projectRepository.GetByIdWithMembersAsync(projectId)
        ?? throw new NotFoundException("Project is not found");

        project.RemoveMember(actorId, userToRemove);

        await unitOfWork.SaveChangesAsync();
    }
}
