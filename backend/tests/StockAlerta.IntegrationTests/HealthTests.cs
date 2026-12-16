using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace StockAlerta.IntegrationTests;

public class HealthTests
{
    [Fact]
    public async Task GetHealth_WhenApiStarts_ReturnsOk()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
