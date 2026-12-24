using System;
using TaskManagement.Application.Models;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Contracts.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdWithMembersAsync(Guid projectId);
    Task AddAsync(Project project);

    Task<bool> ExistsByNameForOwnerAsync(Guid ownerId, string name);// whether same project exist with same owner
    Task<PagedResult<ProjectSummaryDto>> GetPageForUserAsync(Guid userId, int page, int pageSize);
    void Remove(Project project);
}
