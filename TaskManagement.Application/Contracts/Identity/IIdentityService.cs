using System;

namespace TaskManagement.Application.Contracts.Identity;

public interface IIdentityService
{
    Task<IdentityResult> RegisterAsync(
        string email, 
        string password, 
        string firstName, 
        string lastName);

    Task<AuthenticatedUser?> ValidateCredentialsAsync(string email, string password);

    Task<bool> UserExists(Guid userId);
}
