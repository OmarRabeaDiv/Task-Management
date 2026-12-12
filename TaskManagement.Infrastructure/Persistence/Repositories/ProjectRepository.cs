using System;
using TaskManagement.Application.Interfaces.Repositories;
using TaskManagement.Domain.Entities;
namespace TaskManagement.Infrastructure.Persistence.Repositories;

public class ProjectRepository(AppDbContext context) : IProjectRepository
{
    public async Task AddAsync(Project project)
    {
        await context.Projects.AddAsync(project);
    }

    public async Task<Project?> GetByIdAsync(Guid projectId)
    {
        return await context.Projects.FindAsync(projectId);
    }
}
