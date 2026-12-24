using TaskManagement.Application.Models;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Contracts.Repositories;

public interface ITaskItemRepository
{
    Task<TaskItem?> GetByIdAsync(Guid taskId);

    Task<PagedResult<TaskDto>> GetPageByProjectIdAsync(Guid projectId, int page, int pageSize);
    Task AddAsync(TaskItem task);

    Task<TaskItem?> GetByIdInProjectAsync(Guid projectId, Guid taskId);

    Task<List<TaskItem>> GetNotCompletedTasksForMemberInProjectAsync(Guid projectId, Guid memberId);

    void Remove(TaskItem task);
}