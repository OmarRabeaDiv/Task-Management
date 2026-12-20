using System;
using TaskManagement.Application.Contracts.Identity;

namespace TaskManagement.Application.Services.Auth;

public class RegisterUserService(IIdentityService identityService)
{
    public async Task<IdentityResult> ExecuteAsync(
        string email,
        string password,
        string firstName,
        string lastName)
    {
        return await identityService.RegisterAsync(
            email,
            password,
            firstName,
            lastName);
    }
}
