using TaskManagement.Application.Models;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Contracts.Repositories;

public interface ITaskItemRepository
{
    Task<TaskItem?> GetByIdAsync(Guid taskId);

    Task<PagedResult<TaskDto>> GetPageByProjectIdAsync(Guid projectId, int page, int pageSize);
    Task AddAsync(TaskItem task);
}