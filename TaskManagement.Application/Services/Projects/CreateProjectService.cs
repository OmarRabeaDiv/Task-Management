using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services.Projects;
public class CreateProjectService(IProjectRepository projectRepository, IUnitOfWork unitOfWork)
{
    public async Task<Guid> ExecuteAsync(string name, string description, Guid ownerId)
    {
        //The Application layer doesn't need to know how that internal membership is created. 
        // That's the Domain's responsibility.
        // Also, notice that the service doesn't reference AppDbContext, EF Core, or SQL Server.
        // The domain validates and normalizes first (blank check, trim)...
        var project = new Project(name, description ?? string.Empty, ownerId);

        // ...then we check the rule that needs the database.
        if (await projectRepository.ExistsByNameForOwnerAsync(ownerId, project.Name))
            throw new ConflictException($"You already have a project named '{project.Name}'.");

        await projectRepository.AddAsync(project);
        await unitOfWork.SaveChangesAsync();
        return project.Id;
    }
}
