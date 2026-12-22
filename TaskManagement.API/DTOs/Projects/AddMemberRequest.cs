using System;
using System.ComponentModel.DataAnnotations;
using TaskManagement.API.Validation;

namespace TaskManagement.API.DTOs.Projects;

public class AddMemberRequest
{
    [Required, NotEmptyGuid]
    public Guid UserId { get; set; }
}
