using System;
using Microsoft.AspNetCore.Identity;
using TaskManagement.Application.Contracts.Identity;
using IdentityError = TaskManagement.Application.Contracts.Identity.IdentityError;
using IdentityResult = TaskManagement.Application.Contracts.Identity.IdentityResult;


namespace TaskManagement.Infrastructure.Identity;

public class IdentityService(UserManager<ApplicationUser> userManager) : IIdentityService
{
    public async Task<IdentityResult>  RegisterAsync(
        string email,
        string password,
        string firstName,
        string lastName)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName
        };

        var result = await userManager.CreateAsync(user, password);

        var errors = result.Errors.Select(error => new IdentityError
        {
            Code = error.Code, 
            Description = error.Description
        });

        return new IdentityResult(result.Succeeded, errors);
    }

    public async Task<bool> UserExists(Guid userId)
    {
        return await userManager.FindByIdAsync(userId.ToString()) is not null;
    }

    public async Task<AuthenticatedUser?> ValidateCredentialsAsync(string email, string password)
    {
        ApplicationUser? user = await userManager.FindByEmailAsync(email);
        if(user is null) return null;
        
        bool passwordIsValid = await userManager.CheckPasswordAsync(user, password);
        if(!passwordIsValid) return null;

        return new AuthenticatedUser(user.Id, user.Email!);
    }
}