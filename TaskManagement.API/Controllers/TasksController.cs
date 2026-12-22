using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.Application.Services.Tasks;

namespace TaskManagement.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/projects/{projectId:guid}/tasks")]
    public class TasksController(
        CreateTaskService createTaskService, 
        ListProjectTasksService listProjectTasksService) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> Create(Guid projectId, CreateTaskRequest request)
        {
            var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var taskId = await createTaskService.ExecuteAsync(
                projectId, actorId, request.Title, request.Description,
                request.Priority, request.DueDate!.Value, request.AssignedToUserId);

            return StatusCode(201, new { Id = taskId });
        }

         [HttpGet]
        public async Task<IActionResult> List(Guid projectId, [FromQuery] ListTasksRequest request)
        {
            var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var result = await listProjectTasksService.ExecuteAsync(
                projectId, actorId, request.Page, request.PageSize);

            return Ok(result);
        }
    }
}
