using System;

namespace TaskManagement.Application.Contracts.Identity;

public record AuthenticatedUser(Guid Id, string Email);