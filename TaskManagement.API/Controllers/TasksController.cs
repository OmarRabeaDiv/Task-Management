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
        UnassignTaskService unassignTaskService,
        DeleteTaskService deleteTaskService,
        UpdateTaskService updateTaskService) : ControllerBase
    {
         private Guid GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id)? id
            : throw new InvalidOperationException("The token has no valid user id.");
        }

        [HttpPost]
        public async Task<IActionResult> Create(Guid projectId, CreateTaskRequest request)
        {
            var taskId = await createTaskService.ExecuteAsync(
                projectId, GetUserId(), request.Title, request.Description,
                request.Priority, request.DueDate!.Value, request.AssignedToUserId);

            return StatusCode(201, new { Id = taskId });
        }

        [HttpGet]
        public async Task<IActionResult> List(Guid projectId, [FromQuery] PagingRequest request)
        {
            var result = await listProjectTasksService.ExecuteAsync(
                projectId, GetUserId(), request.Page, request.PageSize);

            return Ok(result);
        }

        [HttpPatch("{taskId:guid}/status")]
        public async Task<IActionResult> ChangeTaskStatus(Guid projectId, Guid taskId, ChangeTaskStatusRequest request)
        {
            await changeTaskStatusService.ExecuteAsync(projectId, taskId, GetUserId(), request.TaskStatus!.Value);
            return NoContent();
        }

       [HttpPut("/api/projects/{projectId}/tasks/{taskId}/assignee")]
        public async Task<IActionResult> AssignTask(Guid projectId, Guid taskId, AssignTaskRequest request)
        {
            await assignTaskService.ExecuteAsync(projectId, GetUserId(), request.AssigneeId!.Value, taskId);
            return NoContent();
        }
        
        [HttpDelete("/api/projects/{projectId}/tasks/{taskId}/assignee")]
        public async Task<IActionResult> UnassignTask(Guid projectId, Guid taskId)
        {
            await unassignTaskService.ExecuteAsync(projectId, GetUserId(), taskId);
            return NoContent();
        }

        [HttpPut("{taskId:guid}")]
        public async Task<IActionResult> Update(Guid projectId, Guid taskId, UpdateTaskRequest request)
        {
            await updateTaskService.ExecuteAsync(projectId, taskId, GetUserId(),
                request.Title, request.Description, request.Priority!.Value, request.DueDate!.Value);
            return NoContent();
        }

        [HttpDelete("{taskId:guid}")]
        public async Task<IActionResult> Delete(Guid projectId, Guid taskId)
        {
            await deleteTaskService.ExecuteAsync(projectId, taskId, GetUserId());
            return NoContent();
        }
    }
}
