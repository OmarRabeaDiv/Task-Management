using System.Net;
using System.Net.Http.Json;

namespace TaskManagement.Tests;

[Collection("api")]
public class AuthTests(ApiFactory factory)
{
    private static string NewEmail() => $"auth-{Guid.NewGuid():N}@test.com";

    private static object Registration(string email, string password = TestHelpers.Password)
        => new { email, password, firstName = "Test", lastName = "User" };

    [Fact]
    public async Task Register_with_valid_data_returns_201()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", Registration(NewEmail()));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Register_with_an_existing_email_returns_400()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        (await client.PostAsJsonAsync("/api/auth/register", Registration(email))).EnsureSuccessStatusCode();

        var again = await client.PostAsJsonAsync("/api/auth/register", Registration(email));

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Register_with_a_weak_password_returns_400()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/register", Registration(NewEmail(), password: "abc"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_correct_credentials_returns_a_token()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        (await client.PostAsJsonAsync("/api/auth/register", Registration(email))).EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = TestHelpers.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.False(string.IsNullOrWhiteSpace(body!.Token));
    }

    [Fact]
    public async Task Login_with_a_wrong_password_returns_401()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        (await client.PostAsJsonAsync("/api/auth/register", Registration(email))).EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Wrong@1234" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_an_unknown_email_returns_the_same_401()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/login", new { email = NewEmail(), password = TestHelpers.Password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}