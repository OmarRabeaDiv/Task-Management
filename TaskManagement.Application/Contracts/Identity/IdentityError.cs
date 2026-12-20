using System;

namespace TaskManagement.Application.Contracts.Identity;

public class IdentityError
{
    public string Code { get; set; } = null!;
    public string Description { get; set; } = null!;
}
