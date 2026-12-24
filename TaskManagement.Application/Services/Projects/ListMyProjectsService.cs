using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Models;

namespace TaskManagement.Application.Services.Projects;

public class ListMyProjectsService(IProjectRepository projectRepository)
{
    public Task<PagedResult<ProjectSummaryDto>> ExecuteAsync(Guid actorId, int page, int pageSize)
        => projectRepository.GetPageForUserAsync(actorId, page, pageSize);
}

