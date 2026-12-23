using System;
using System.ComponentModel.DataAnnotations;
using TaskManagement.API.Validation;

namespace TaskManagement.API.DTOs.Tasks;

public class AssignTaskRequest
{
    [NotEmptyGuid, Required]
    public Guid? AssigneeId { get; set; }
}
