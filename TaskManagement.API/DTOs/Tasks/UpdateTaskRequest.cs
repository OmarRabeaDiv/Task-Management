using System.ComponentModel.DataAnnotations;
using TaskManagement.Domain.Enums;

namespace TaskManagement.API.DTOs.Tasks;

public class UpdateTaskRequest
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required, EnumDataType(typeof(TaskPriority))]
    public TaskPriority? Priority { get; set; }

    [Required]
    public DateTime? DueDate { get; set; }
}