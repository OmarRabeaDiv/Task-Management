using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Interfaces.Repositories;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services.Projects;
public class CreateProjectService(IProjectRepository projectRepository, IUnitOfWork unitOfWork)
{
    public async Task<Guid> ExecuteAsync(string name, string description, Guid ownerId)
    {
        //The Application layer doesn't need to know how that internal membership is created. 
        // That's the Domain's responsibility.
        // Also, notice that the service doesn't reference AppDbContext, EF Core, or SQL Server.
        Project project = new Project(name, description, ownerId); 
        await projectRepository.AddAsync(project);
        await unitOfWork.SaveChangesAsync();
        return project.Id;
    }
}
