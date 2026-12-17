using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using StockAlerta.API.Authentication;

namespace StockAlerta.IntegrationTests;

internal sealed class DemoApi(string connection, TimeProvider? clock = null) : WebApplicationFactory<Program>
{
    public const string Seller = "vendedor@stockalerta.test";
    public const string SellerPassword = "VentaDemo!2026";
    public const string Admin = "admin@stockalerta.test";
    public const string AdminPassword = "AdminDemo!2026";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:StockAlerta", connection);
        builder.UseSetting("Demo:Enabled", "true");
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
        if (clock is not null)
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock));
    }

    public static async Task<LoginResponse> SignInAsync(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return login;
    }
}
