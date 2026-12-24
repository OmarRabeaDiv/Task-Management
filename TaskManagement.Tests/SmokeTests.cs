using System.Net;

namespace TaskManagement.Tests;

[Collection("api")]
public class SmokeTests(ApiFactory factory)
{
    [Fact]
    public async Task Listing_projects_without_a_token_returns_401()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/projects");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}