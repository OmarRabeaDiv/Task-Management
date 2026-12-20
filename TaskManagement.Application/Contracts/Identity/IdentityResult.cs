using System;

namespace TaskManagement.Application.Contracts.Identity;

public class IdentityResult
{
    public bool Succeeded { get; }
    public IEnumerable<IdentityError> Errors { get; }

    public IdentityResult(
        bool succeeded,
        IEnumerable<IdentityError> errors)
    {
        Succeeded = succeeded;
        Errors = errors;
    }
}