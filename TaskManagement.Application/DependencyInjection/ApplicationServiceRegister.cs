using System;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Services.Auth;
using TaskManagement.Application.Services.Projects;
using TaskManagement.Application.Services.Tasks;

namespace TaskManagement.Application.DependencyInjection;

public static class ApplicationServiceRegister
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<CreateProjectService>();
        services.AddScoped<RegisterUserService>();
        services.AddScoped<LoginUserService>();
        services.AddScoped<AddProjectMemberService>();
        services.AddScoped<RemoveProjectMemberService>();
        services.AddScoped<CreateTaskService>();
        services.AddScoped<ListProjectTasksService>();
        services.AddScoped<GetProjectDetailsService>();
        services.AddScoped<ChangeTaskStatusService>();
        services.AddScoped<AssignTaskService>();
        services.AddScoped<UnassignTaskService>();
        services.AddScoped<ListMyProjectsService>();
        services.AddScoped<UpdateTaskService>();
        services.AddScoped<DeleteTaskService>();
        services.AddScoped<DeleteProjectService>();
        return services;
    }
}
