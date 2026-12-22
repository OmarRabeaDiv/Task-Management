using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs.Projects;
using TaskManagement.Application.Services.Projects;

namespace TaskManagement.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProjectsController(
        CreateProjectService createProjectService, 
        AddProjectMemberService addProjectMemberService,
        RemoveProjectMemberService removeProjectMemberService) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> Create(
            CreateProjectRequest request)
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userId, out var ownerId))
                return Unauthorized();

            var projectId = await createProjectService.ExecuteAsync(
                request.Name,
                request.Description!,
                ownerId);

            return StatusCode(201, new { Id = projectId });
        }

        [HttpPost("{projectId:guid}/members")] //:guid makes ASP.NET reject a malformed id before your code runs
        public async Task<IActionResult> AddMember(Guid projectId, AddMemberRequest request)
        {
            Guid actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await addProjectMemberService.ExecuteAsync(projectId, actorId, request.UserId);
            return NoContent();
        }

        [HttpDelete("{projectId:guid}/members/{userId:guid}")]
        public async Task<IActionResult> RemoveMember(Guid projectId, Guid userId)
        {
            var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await removeProjectMemberService.ExecuteAsync(projectId, actorId, userId);
            return NoContent();
        }
    }
}