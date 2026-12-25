using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.Tests;

// These tests go around the API on purpose: they prove the DATABASE itself refuses bad data,
// even if a bug in the application ever let it through.
[Collection("api")]
public class DatabaseConstraintTests(ApiFactory factory)
{
    [Fact]
    public async Task A_task_cannot_point_at_an_assignee_that_does_not_exist()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();
        var taskId = await owner.CreateTaskAsync(projectId);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await Assert.ThrowsAnyAsync<DbException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE Tasks SET AssignedToUserId = {Guid.NewGuid()} WHERE Id = {taskId}"));
    }

    [Fact]
    public async Task A_member_row_cannot_point_at_a_user_that_does_not_exist()
    {
        var owner = await factory.CreateUserAsync();
        var projectId = await owner.CreateProjectAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await Assert.ThrowsAnyAsync<DbException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO ProjectMembers (Id, ProjectId, UserId, Role, JoinedAt) VALUES ({Guid.NewGuid()}, {projectId}, {Guid.NewGuid()}, 2, {DateTime.UtcNow})"));
    }
}