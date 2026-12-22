using System;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Models;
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

  public async Task<PagedResult<TaskDto>> GetPageByProjectIdAsync(Guid projectId, int page, int pageSize)
    {
        var query = context.Tasks
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId);

        var items = await query
            .OrderBy(t => t.DueDate).ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TaskDto(
                t.Id, t.Title, t.Description, t.Status, t.Priority, t.DueDate, t.AssignedToUserId))
            .ToListAsync();

        var totalCount = items.Count;

        return new PagedResult<TaskDto>(items, page, pageSize, totalCount);
    }
}
