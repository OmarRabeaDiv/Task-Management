using System;

namespace TaskManagement.Application.Contracts.Identity;

public interface ITokenService
{
    string GenerateToken(AuthenticatedUser user);
}
