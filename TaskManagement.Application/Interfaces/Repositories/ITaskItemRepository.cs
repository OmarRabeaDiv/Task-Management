using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Interfaces.Repositories;

public interface ITaskItemRepository
{
    Task<TaskItem?> GetByIdAsync(Guid taskId);

    Task<IReadOnlyList<TaskItem>> GetByProjectIdAsync(Guid projectId);

    Task AddAsync(TaskItem task);
}