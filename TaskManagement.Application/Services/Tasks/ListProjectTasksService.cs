using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Models;

namespace TaskManagement.Application.Services.Tasks;

public class ListProjectTasksService(
    IProjectRepository projectRepository,
    ITaskItemRepository taskRepository)
{
    public async Task<PagedResult<TaskDto>> ExecuteAsync(
        Guid projectId, Guid actorId, int page, int pageSize)
    {
        var project = await projectRepository.GetByIdWithMembersAsync(projectId)
            ?? throw new NotFoundException("Project not found.");

        project.EnsureIsMember(actorId);

        return await taskRepository.GetPageByProjectIdAsync(projectId, page, pageSize);
    }
}