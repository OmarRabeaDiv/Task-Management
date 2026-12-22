using System;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.API.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            NotFoundException  => (StatusCodes.Status404NotFound, "Not found"),
            ConflictException  => (StatusCodes.Status409Conflict, "Conflict"),
            DomainException    => (StatusCodes.Status422UnprocessableEntity, "Business rule violated"),
            ArgumentException  => (StatusCodes.Status400BadRequest, "Invalid request"),
            _ => (0, "")
        };

        if (status == 0)
            return false;   // not ours, so it stays a normal 500

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = exception.Message
        }, cancellationToken);

        return true;
    }
}
