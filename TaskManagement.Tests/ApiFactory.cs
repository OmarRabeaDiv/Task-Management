using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    // CI will provide TEST_DB_CONNECTION. Locally we use the Docker container.
    private static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
        ?? "Server=localhost,14333;Database=TaskManagementDb_Tests;User Id=sa;Password=Test_Passw0rd_123;TrustServerCertificate=True";

    public ApiFactory()
    {
        // Safety: this factory DROPS the database. Never let it point at a real one.
        if (!ConnectionString.Contains("_Tests", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The test database name must contain '_Tests'.");

        // Environment variables override appsettings and user-secrets,
        // so the tests never touch your development database.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", ConnectionString);
        Environment.SetEnvironmentVariable("Jwt__SecretKey", "test-only-secret-key-with-at-least-32-characters!");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "TaskManagement");
        Environment.SetEnvironmentVariable("Jwt__Audience", "TaskManagementClient");
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // A fresh database on every run, built from your real migrations.
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureDeleted();
        db.Database.Migrate();

        return host;
    }
}