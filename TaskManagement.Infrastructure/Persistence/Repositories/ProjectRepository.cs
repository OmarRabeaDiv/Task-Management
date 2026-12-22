using System;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
namespace TaskManagement.Infrastructure.Persistence.Repositories;

public class ProjectRepository(AppDbContext context) : IProjectRepository
{
    public async Task AddAsync(Project project)
    {
        await context.Projects.AddAsync(project);
    }

    public async Task<bool> ExistsByNameForOwnerAsync(Guid ownerId, string name)
    {
        return await context.Projects.AnyAsync(p => 
            p.Name == name &&
            p.Members.Any(m => m.UserId == ownerId && m.Role == ProjectRole.Owner)
        );
    }

    public async Task<Project?> GetByIdWithMembersAsync(Guid projectId)
    {
        return await context.Projects
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == projectId);
    }
}
