using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Models;

public record ProjectSummaryDto(
    Guid Id,
    string Name,
    string Description,
    DateTime CreatedAt,
    ProjectRole MyRole,
    int MemberCount);