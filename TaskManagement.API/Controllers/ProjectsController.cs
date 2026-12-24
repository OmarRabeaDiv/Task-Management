using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs.Common;
using TaskManagement.API.DTOs.Projects;
using TaskManagement.Application.Models;
using TaskManagement.Application.Services.Projects;

namespace TaskManagement.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProjectsController(
        CreateProjectService createProjectService, 
        AddProjectMemberService addProjectMemberService,
        RemoveProjectMemberService removeProjectMemberService,
        GetProjectDetailsService getProjectDetails,
        DeleteProjectService deleteProjectService) : ControllerBase
    {
        private Guid GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id)? id
            : throw new InvalidOperationException("The token has no valid user id.");
        }
        
        [HttpPost]
        public async Task<IActionResult> Create(
            CreateProjectRequest request)
        {
            var ownerId = GetUserId();

            var projectId = await createProjectService.ExecuteAsync(
                request.Name,
                request.Description!,
                ownerId);

            return StatusCode(201, new { Id = projectId });
        }

        [HttpPost("{projectId:guid}/members")] //:guid makes ASP.NET reject a malformed id before your code runs
        public async Task<IActionResult> AddMember(Guid projectId, AddMemberRequest request)
        {
            Guid actorId = GetUserId();
            await addProjectMemberService.ExecuteAsync(projectId, actorId, request.UserId);
            return NoContent();
        }

        [HttpDelete("{projectId:guid}/members/{userId:guid}")]
        public async Task<IActionResult> RemoveMember(Guid projectId, Guid userId)
        {
            var actorId = GetUserId();
            await removeProjectMemberService.ExecuteAsync(projectId, actorId, userId);
            return NoContent();
        }

        [HttpGet("{projectId:guid}")]
        public async Task<IActionResult> GetProjectDetails(Guid projectId)
        {
            var actorId = GetUserId();
            return Ok(await getProjectDetails.ExecuteAsync(projectId, actorId));
        }

        [HttpGet]
        public async Task<IActionResult> ListMine([FromQuery] PagingRequest request, [FromServices] ListMyProjectsService listMyProjectsService)
        {
            var result = await listMyProjectsService.ExecuteAsync(GetUserId(), request.Page, request.PageSize);
            return Ok(result);
        }

        [HttpDelete("{projectId:guid}")]
        public async Task<IActionResult> Delete(Guid projectId)
        {
            await deleteProjectService.ExecuteAsync(projectId, GetUserId());
            return NoContent();
        }
    }
}