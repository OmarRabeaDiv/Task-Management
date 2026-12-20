using System;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Contracts.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid projectId);
    Task AddAsync(Project project);
}
