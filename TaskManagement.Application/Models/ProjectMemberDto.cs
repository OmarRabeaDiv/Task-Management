using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Models;

public record ProjectMemberDto
(
    Guid UserId,
    ProjectRole Role,
    DateTime JoinedAt
);