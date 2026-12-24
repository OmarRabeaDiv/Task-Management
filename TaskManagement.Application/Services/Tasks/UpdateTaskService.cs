using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Services.Tasks;

public class UpdateTaskService(
    IProjectRepository projectRepository,
    ITaskItemRepository taskItemRepository,
    IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(
        Guid projectId, Guid taskId, Guid actorId,
        string title, string? description, TaskPriority priority, DateTime dueDate)
    {
        var project = await projectRepository.GetByIdWithMembersAsync(projectId)
            ?? throw new NotFoundException("Project not found.");

        project.EnsureIsMember(actorId);

        var task = await taskItemRepository.GetByIdInProjectAsync(projectId, taskId)
            ?? throw new NotFoundException("Task not found.");

        task.UpdateDetails(title, description, priority, dueDate);
        await unitOfWork.SaveChangesAsync();
    }
}
