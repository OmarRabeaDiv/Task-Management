using System;
using System.ComponentModel.DataAnnotations;
using TaskManagement.API.Validation;
using TaskManagement.Domain.Enums;

namespace TaskManagement.API.DTOs.Tasks;

public class CreateTaskRequest
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [EnumDataType(typeof(TaskPriority))]
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    [Required]
    public DateTime? DueDate { get; set; }

    [NotEmptyGuid]
    public Guid? AssignedToUserId { get; set; }
}
