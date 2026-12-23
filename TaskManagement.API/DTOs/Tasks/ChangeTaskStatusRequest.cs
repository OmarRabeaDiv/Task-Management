using System;
using System.ComponentModel.DataAnnotations;
using TaskStatus = TaskManagement.Domain.Enums.TaskStatus;
namespace TaskManagement.API.DTOs.Tasks;


public class ChangeTaskStatusRequest
{
    [Required, EnumDataType(typeof(TaskStatus))]
    public TaskStatus? TaskStatus { get; set; }
}
