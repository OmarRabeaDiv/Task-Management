using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Services.Projects;

public class DeleteProjectService(IProjectRepository projectRepository, IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(Guid projectId, Guid actorId)
    {
        var project = await projectRepository.GetByIdWithMembersAsync(projectId)
            ?? throw new NotFoundException("Project not found.");

        project.EnsureIsOwner(actorId);

        projectRepository.Remove(project); // on delete cascade, so members are deleted with project
        await unitOfWork.SaveChangesAsync();
    }
}