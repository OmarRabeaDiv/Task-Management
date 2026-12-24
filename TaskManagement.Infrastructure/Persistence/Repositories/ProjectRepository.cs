using System;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Models;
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

    public async Task<PagedResult<ProjectSummaryDto>> GetPageForUserAsync(Guid userId, int page, int pageSize)
    {
        // The data filter is the authorization: only projects the user belongs to.
        var query = context.Projects
            .AsNoTracking()
            .Where(p => p.Members.Any(m => m.UserId == userId));

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProjectSummaryDto(
                p.Id,
                p.Name,
                p.Description,
                p.CreatedAt,
                p.Members.Where(m => m.UserId == userId).Select(m => m.Role).First(),
                p.Members.Count()))
            .ToListAsync();

        return new PagedResult<ProjectSummaryDto>(items, page, pageSize, totalCount);
    }

    public void Remove(Project project) => context.Projects.Remove(project);
}
