using TaskManagement.Application.Contracts;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Services.Tasks;

public class DeleteTaskService(
    IProjectRepository projectRepository,
    ITaskItemRepository taskItemRepository,
    IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(Guid projectId, Guid taskId, Guid actorId)
    {
        var project = await projectRepository.GetByIdWithMembersAsync(projectId)
            ?? throw new NotFoundException("Project not found.");

        project.EnsureCanDeleteTasks(actorId);

        var task = await taskItemRepository.GetByIdInProjectAsync(projectId, taskId)
            ?? throw new NotFoundException("Task not found.");

        taskItemRepository.Remove(task);
        await unitOfWork.SaveChangesAsync();
    }
}