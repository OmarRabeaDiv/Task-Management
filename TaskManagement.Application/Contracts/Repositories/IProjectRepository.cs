using System;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Contracts.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdWithMembersAsync(Guid projectId);
    Task AddAsync(Project project);

    Task<bool> ExistsByNameForOwnerAsync(Guid ownerId, string name);// whether same project exist with same owner
    // Task<IEnumerable<Project>?> GetUserProjects(Guid userId);
}
