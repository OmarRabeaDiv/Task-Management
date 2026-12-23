using System;
using TaskManagement.Application.Contracts.Repositories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Models;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services.Projects;

public class GetProjectDetailsService(IProjectRepository projectRepository)
{
    public async Task<ProjectDetailsDto> ExecuteAsync(Guid projectId, Guid actorId)
    {
        Project project = await projectRepository.GetByIdWithMembersAsync(projectId)
        ?? throw new NotFoundException("Project not found");

        project.EnsureIsMember(actorId);

        return new ProjectDetailsDto
        (
            Id:   project.Id,
            Name: project.Name,
            Description: project.Description,
            CreatedAt:   project.CreatedAt,
            Members: project.Members
            .Select(m => new ProjectMemberDto(m.UserId,m.Role,m.JoinedAt)).ToList()
        );      
    }
}