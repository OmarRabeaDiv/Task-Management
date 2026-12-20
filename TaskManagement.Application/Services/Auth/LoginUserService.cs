using System;
using TaskManagement.Application.Contracts.Identity;

namespace TaskManagement.Application.Services.Auth;

public class LoginUserService(IIdentityService identityService, ITokenService tokenService)
{
    public async Task<string?> ExecuteAsync(string email, string password)
    {
        var user = await identityService.ValidateCredentialsAsync(email, password);
        if(user is null) return null;

        return tokenService.GenerateToken(user);
    }
}
