using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.Tests;

// Response shapes the tests read back. Extra JSON fields are ignored.
public record TestUser(Guid Id, string Email, HttpClient Client);
public record IdResponse(Guid Id);
public record TokenResponse(string Token);
public record TaskItemResponse(Guid Id, string Title, Guid? AssignedToUserId);
public record PagedResponse<T>(List<T> Items, int Page, int PageSize, int TotalCount);
public record ProjectSummaryResponse(Guid Id, string Name, int MemberCount);
public record MemberResponse(Guid UserId);
public record ProjectDetailsResponse(Guid Id, string Name, List<MemberResponse> Members);

// Numeric values of TaskStatus as they travel in JSON.
public static class TaskState
{
    public const int Todo = 0;
    public const int InProgress = 1;
    public const int Completed = 2;
}

public static class TestHelpers
{
    public const string Password = "Test@1234";

    // ---------- Users ----------

    // Registers a brand-new user, logs in, and returns a client that sends the token.
    public static async Task<TestUser> CreateUserAsync(this ApiFactory factory)
    {
        var email = $"user-{Guid.NewGuid():N}@test.com";
        var client = factory.CreateClient();

        var register = await client.PostAsJsonAsync("/api/auth/register",
            new { email, password = Password, firstName = "Test", lastName = "User" });
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!.Token;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return new TestUser(UserIdFromToken(token), email, client);
    }

    // ---------- Projects ----------

    public static async Task<Guid> CreateProjectAsync(this TestUser owner)
    {
        var response = await owner.TryCreateProjectAsync($"Project {Guid.NewGuid():N}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    public static Task<HttpResponseMessage> TryCreateProjectAsync(this TestUser owner, string name, string? description = "test")
        => owner.Client.PostAsJsonAsync("/api/projects", new { name, description });

    public static Task<HttpResponseMessage> GetMyProjectsAsync(this TestUser user, string query = "")
        => user.Client.GetAsync($"/api/projects{query}");

    public static Task<HttpResponseMessage> GetProjectRawAsync(this TestUser user, Guid projectId)
        => user.Client.GetAsync($"/api/projects/{projectId}");

    public static async Task<ProjectDetailsResponse> GetProjectDetailsAsync(this TestUser user, Guid projectId)
    {
        var response = await user.GetProjectRawAsync(projectId);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProjectDetailsResponse>())!;
    }

    public static Task<HttpResponseMessage> DeleteProjectAsync(this TestUser actor, Guid projectId)
        => actor.Client.DeleteAsync($"/api/projects/{projectId}");

    // ---------- Members ----------

    public static async Task AddMemberAsync(this TestUser actor, Guid projectId, TestUser newMember)
    {
        var response = await actor.TryAddMemberAsync(projectId, newMember.Id);
        response.EnsureSuccessStatusCode();
    }

    public static Task<HttpResponseMessage> TryAddMemberAsync(this TestUser actor, Guid projectId, Guid userId)
        => actor.Client.PostAsJsonAsync($"/api/projects/{projectId}/members", new { userId });

    public static Task<HttpResponseMessage> RemoveMemberAsync(this TestUser actor, Guid projectId, Guid userId)
        => actor.Client.DeleteAsync($"/api/projects/{projectId}/members/{userId}");

    // ---------- Tasks ----------
    // If a route or field name differs in your API, fix it here, once.

    public static async Task<Guid> CreateTaskAsync(this TestUser actor, Guid projectId, Guid? assigneeId = null)
    {
        var response = await actor.PostTaskAsync(projectId, assigneeId);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    public static Task<HttpResponseMessage> PostTaskAsync(this TestUser actor, Guid projectId, Guid? assigneeId = null)
        => actor.Client.PostAsJsonAsync($"/api/projects/{projectId}/tasks", new
        {
            title = "Test task",
            priority = 1,
            dueDate = DateTime.UtcNow.AddDays(30),
            assignedToUserId = assigneeId
        });

    public static Task<HttpResponseMessage> GetTasksRawAsync(this TestUser actor, Guid projectId, string query = "")
        => actor.Client.GetAsync($"/api/projects/{projectId}/tasks{query}");

    public static async Task<PagedResponse<TaskItemResponse>> GetTasksAsync(this TestUser actor, Guid projectId, int page = 1, int pageSize = 20)
    {
        var response = await actor.GetTasksRawAsync(projectId, $"?page={page}&pageSize={pageSize}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PagedResponse<TaskItemResponse>>())!;
    }

    public static Task<HttpResponseMessage> ChangeStatusAsync(this TestUser actor, Guid projectId, Guid taskId, int status)
        => actor.SendJsonAsync(HttpMethod.Patch, $"/api/projects/{projectId}/tasks/{taskId}/status", new { taskStatus = status });

    public static async Task CompleteTaskAsync(this TestUser actor, Guid projectId, Guid taskId)
    {
        var response = await actor.ChangeStatusAsync(projectId, taskId, TaskState.Completed);
        response.EnsureSuccessStatusCode();
    }

    public static Task<HttpResponseMessage> EditTaskAsync(this TestUser actor, Guid projectId, Guid taskId,
        string title = "Edited", int priority = 2, DateTime? dueDate = null)
        => actor.Client.PutAsJsonAsync($"/api/projects/{projectId}/tasks/{taskId}",
            new { title, description = "edited", priority, dueDate = dueDate ?? DateTime.UtcNow.AddDays(40) });

    public static Task<HttpResponseMessage> AssignAsync(this TestUser actor, Guid projectId, Guid taskId, Guid assigneeId)
        => actor.Client.PutAsJsonAsync($"/api/projects/{projectId}/tasks/{taskId}/assignee", new { assigneeId });

    public static Task<HttpResponseMessage> UnassignAsync(this TestUser actor, Guid projectId, Guid taskId)
        => actor.Client.DeleteAsync($"/api/projects/{projectId}/tasks/{taskId}/assignee");

    public static Task<HttpResponseMessage> DeleteTaskAsync(this TestUser actor, Guid projectId, Guid taskId)
        => actor.Client.DeleteAsync($"/api/projects/{projectId}/tasks/{taskId}");

    // ---------- Direct database changes (for states the API cannot create yet) ----------

    // There is no change-role endpoint yet, so tests promote a member to Admin directly.
    public static async Task MakeAdminAsync(this ApiFactory factory, Guid projectId, TestUser user)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ProjectMembers SET Role = 1 WHERE ProjectId = {projectId} AND UserId = {user.Id}");
    }

    // The API refuses past due dates at creation, so overdue tasks are made directly.
    public static async Task MakeTaskOverdueAsync(this ApiFactory factory, Guid taskId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE Tasks SET DueDate = {OverdueDate} WHERE Id = {taskId}");
    }

    public static readonly DateTime OverdueDate = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static async Task<int> CountTasksInDbAsync(this ApiFactory factory, Guid projectId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM Tasks WHERE ProjectId = {projectId}")
            .SingleAsync();
    }

    public static async Task<int> CountMembersInDbAsync(this ApiFactory factory, Guid projectId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM ProjectMembers WHERE ProjectId = {projectId}")
            .SingleAsync();
    }

    // ---------- Internals ----------

    // HttpClient has no PATCH-with-JSON shortcut that works everywhere, so build the request by hand.
    private static Task<HttpResponseMessage> SendJsonAsync(this TestUser actor, HttpMethod method, string url, object body)
        => actor.Client.SendAsync(new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) });

    // Reads the user id out of the token, the same thing you did on jwt.io.
    private static Guid UserIdFromToken(string token)
    {
        var payload = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

        using var doc = JsonDocument.Parse(Convert.FromBase64String(payload));
        foreach (var claim in doc.RootElement.EnumerateObject())
        {
            if (claim.Name.EndsWith("nameidentifier") || claim.Name == "nameid" || claim.Name == "sub")
                return Guid.Parse(claim.Value.GetString()!);
        }
        throw new InvalidOperationException("The token has no user id claim.");
    }
}