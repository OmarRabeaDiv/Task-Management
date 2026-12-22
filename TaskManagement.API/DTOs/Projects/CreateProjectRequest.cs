using System;
using System.ComponentModel.DataAnnotations;

namespace TaskManagement.API.DTOs.Projects;

public class CreateProjectRequest
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }
}
