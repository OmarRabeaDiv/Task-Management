using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs;
using TaskManagement.Application.Services.Projects;

namespace TaskManagement.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProjectController(CreateProjectService createProjectService) : ControllerBase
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
                request.Description,
                ownerId);

            return StatusCode(201, new { Id = projectId });
        }
    }
}
