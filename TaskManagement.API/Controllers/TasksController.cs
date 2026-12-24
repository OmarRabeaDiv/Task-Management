using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs.Common;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.Application.Services.Tasks;
using TaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/projects/{projectId:guid}/tasks")]
    public class TasksController(
        CreateTaskService createTaskService, 
        ListProjectTasksService listProjectTasksService,
        ChangeTaskStatusService changeTaskStatusService,
        AssignTaskService assignTaskService,
        UnassignTaskService unassignTaskService) : ControllerBase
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
        public async Task<IActionResult> List(Guid projectId, [FromQuery] PagingRequest request)
        {
            var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var result = await listProjectTasksService.ExecuteAsync(
                projectId, actorId, request.Page, request.PageSize);

            return Ok(result);
        }

        [HttpPatch("{taskId:guid}/status")]
        public async Task<IActionResult> ChangeTaskStatus(Guid projectId, Guid taskId, ChangeTaskStatusRequest request)
        {
            var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await changeTaskStatusService.ExecuteAsync(projectId, taskId, actorId, request.TaskStatus!.Value);
            return NoContent();
        }

       [HttpPut("/api/projects/{projectId}/tasks/{taskId}/assignee")]
        public async Task<IActionResult> AssignTask(Guid projectId, Guid taskId, AssignTaskRequest request)
        {
            var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await assignTaskService.ExecuteAsync(projectId, actorId, request.AssigneeId!.Value, taskId);
            return NoContent();
        }
        
        [HttpDelete("/api/projects/{projectId}/tasks/{taskId}/assignee")]
        public async Task<IActionResult> UnassignTask(Guid projectId, Guid taskId)
        {
            var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await unassignTaskService.ExecuteAsync(projectId, actorId, taskId);
            return NoContent();
        }
    }
}
