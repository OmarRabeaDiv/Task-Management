using System;

namespace TaskManagement.Application.Models;

public record ProjectDetailsDto
(
    Guid Id,
    string Name,
    string Description,
    DateTime CreatedAt,
    List<ProjectMemberDto> Members
);