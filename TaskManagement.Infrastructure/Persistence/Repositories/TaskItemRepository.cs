using System;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Models;
using TaskManagement.Domain.Entities;
using TaskStatus = TaskManagement.Domain.Enums.TaskStatus;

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

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(t => t.DueDate).ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TaskDto(
                t.Id, t.Title, t.Description, t.Status, t.Priority, t.DueDate, t.AssignedToUserId))
            .ToListAsync();

        return new PagedResult<TaskDto>(items, page, pageSize, totalCount);
    }

    public async Task<TaskItem?> GetByIdInProjectAsync(Guid projectId, Guid taskId)
    => await context.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.ProjectId == projectId);

    public Task<List<TaskItem>> GetNotCompletedTasksForMemberInProjectAsync(Guid projectId, Guid memberId)
    {
        return context.Tasks
        .Where(t => t.AssignedToUserId == memberId && 
                    t.ProjectId == projectId &&
                    t.Status != TaskStatus.Completed).ToListAsync();
    }

    public void Remove(TaskItem task) => context.Tasks.Remove(task);
    
}