using System;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Interfaces.Repositories;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

public class TaskItemRepository(AppDbContext context) : ITaskItemRepository
{
    public async Task AddAsync(TaskItem task)
    {
        await context.Tasks.AddAsync(task);
    }

    public async Task<TaskItem?> GetByIdAsync(Guid taskId)
    {
        return await context.Tasks.FindAsync(taskId);
    }

    public async Task<IReadOnlyList<TaskItem>> GetByProjectIdAsync(Guid projectId)
    {
        return await context.Tasks.Where(t => t.ProjectId == projectId).ToListAsync();
    }
}
