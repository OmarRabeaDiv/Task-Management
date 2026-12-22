using System;
using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Identity;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services.Projects;

public class AddProjectMemberService(
    IProjectRepository projectRepository, 
    IUnitOfWork unitOfWork,
    IIdentityService identityService)
{
    public async Task ExecuteAsync(Guid projectId, Guid actorId, Guid userIdToAdd)
    {
        Project project = await projectRepository.GetByIdWithMembersAsync(projectId)
        ?? throw new NotFoundException("Project not found.");

        // Permission and domain rules first: in-memory, no extra queries
        project.AddMember(actorId, userIdToAdd);

        // Only an authorized caller reaches the lookup
        if (!await identityService.UserExists(userIdToAdd))
            throw new NotFoundException("This user doesn't exist.");

        // Keep this last: nothing is saved unless every check passed
        await unitOfWork.SaveChangesAsync();
    }
}
