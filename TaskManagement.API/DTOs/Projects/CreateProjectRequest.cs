using System;

namespace TaskManagement.API.DTOs.Projects;

public class CreateProjectRequest
{
    public string Name { get; set; } = null!;     
    public string Description { get; set; } = null!;
}
