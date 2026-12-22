using System;
using System.ComponentModel.DataAnnotations;

namespace TaskManagement.API.Validation;

[AttributeUsage(AttributeTargets.Property)]
public class NotEmptyGuidAttribute : ValidationAttribute
{
    public NotEmptyGuidAttribute() : base("The value cannot be an empty Guid.") 
    {
        
    }
    public override bool IsValid(object? value)
        => value is not Guid id || id != Guid.Empty;
}
