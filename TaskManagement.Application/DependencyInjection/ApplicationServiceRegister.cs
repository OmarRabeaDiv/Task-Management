using System;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Services.Auth;
using TaskManagement.Application.Services.Projects;

namespace TaskManagement.Application.DependencyInjection;

public static class ApplicationServiceRegister
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<CreateProjectService>();
        services.AddScoped<RegisterUserService>();
        services.AddScoped<LoginUserService>();
        return services;
    }
}
