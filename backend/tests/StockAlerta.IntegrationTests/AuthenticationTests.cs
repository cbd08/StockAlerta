using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockAlerta.API.Authentication;
using StockAlerta.Domain.Entities;

namespace StockAlerta.IntegrationTests;

public sealed class AuthenticationTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string Seller = "vendedor@stockalerta.test";
    private const string SellerPassword = "VentaDemo!2026";
    private const string Admin = "admin@stockalerta.test";
    private const string AdminPassword = "AdminDemo!2026";

    private sealed class DemoApi(string connection, TimeProvider? clock = null) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:StockAlerta", connection);
            builder.UseSetting("Demo:Enabled", "true");
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
            if (clock is not null)
                builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock));
        }
    }

    private sealed class EarlierClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow.AddHours(-1);
    }

    private static async Task<LoginResponse> SignInAsync(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return login;
    }

    [Theory]
    [InlineData(Seller, SellerPassword, "Vendedor")]
    [InlineData(Admin, AdminPassword, "Administrador")]
    public async Task Login_UsesDatabaseRoleAndReturnsCurrentSession(string email, string password, string role)
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        var session = await SignInAsync(client, email.ToUpperInvariant(), password);
        Assert.Equal(role, session.User.Role);
        Assert.Equal(email, session.User.Email);
        Assert.InRange(session.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(29), DateTimeOffset.UtcNow.AddMinutes(31));
        using var response = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(session.User, await response.Content.ReadFromJsonAsync<SessionUser>());
        Assert.DoesNotContain("password", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        await using var check = postgres.CreateContext();
        var saved = await check.Users.SingleAsync(u => u.Email == email);
        Assert.NotEqual(password, saved.PasswordHash);
    }

    [Theory]
    [InlineData(Seller)]
    [InlineData("nadie@example.test")]
    public async Task InvalidCredentials_ReturnSame401(string email)
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "incorrecta" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Correo o contraseña incorrectos.", error.GetProperty("title").GetString());
        Assert.False(error.TryGetProperty("accessToken", out _));
    }

    [Fact]
    public async Task InvalidFields_ReturnOneValidationProblemWithBothErrors()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "x", password = "" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(error.EnumerateObject(), p => p.Name == "errors");
        Assert.Equal(2, error.GetProperty("errors").EnumerateObject().Count());
    }

    [Fact]
    public async Task Login_LimitsRepeatedAttempts()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        for (var i = 0; i < 10; i++)
        {
            using var invalid = await client.PostAsJsonAsync("/api/auth/login", new { email = "", password = "" });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }
        using var limited = await client.PostAsJsonAsync("/api/auth/login", new { email = Seller, password = SellerPassword });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    [Fact]
    public async Task WithoutToken_CannotCancel()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        using var response = await client.PostAsync($"/api/reservations/{Guid.NewGuid()}/cancel", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
    }

    [Fact]
    public async Task ExpiredToken_IsRejected()
    {
        await using var api = new DemoApi(postgres.ConnectionString, new EarlierClock());
        using var client = api.CreateClient();
        var session = await SignInAsync(client, Admin, AdminPassword);
        Assert.True(session.ExpiresAt < DateTimeOffset.UtcNow);
        using var response = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TokenFromAnotherSigningKey_IsRejected()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        var session = await SignInAsync(client, Seller, SellerPassword);
        await using var otherApi = new DemoApi(postgres.ConnectionString);
        using var other = otherApi.CreateClient();
        other.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        using var response = await other.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Cancel_SellerGets403ThenAdministratorReleasesStockExactlyOnce()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        var seller = await SignInAsync(client, Seller, SellerPassword);
        await using var setup = postgres.CreateContext();
        var product = new Product(Guid.NewGuid().ToString("N"), "Audífonos", 5);
        setup.Products.Add(product);
        await setup.SaveChangesAsync();
        var now = DateTimeOffset.UtcNow;
        var reservation = product.Reserve(seller.User.Id, "Sofía", "Tienda", 3, now.AddHours(1), now);
        await setup.SaveNewReservationAsync(reservation);
        var url = $"/api/reservations/{reservation.Id}/cancel";

        using var denied = await client.PostAsync(url, null);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal("application/problem+json", denied.Content.Headers.ContentType?.MediaType);
        await using var before = postgres.CreateContext();
        Assert.Equal(3, (await before.Products.SingleAsync(p => p.Id == product.Id)).ReservedStock);
        Assert.Equal(ReservationStatus.Pending, (await before.Reservations.SingleAsync(r => r.Id == reservation.Id)).Status);

        await SignInAsync(client, Admin, AdminPassword);
        using var allowed = await client.PostAsync(url, null);
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        using var repeated = await client.PostAsync(url, null);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);

        await using var after = postgres.CreateContext();
        var saved = await after.Products.SingleAsync(p => p.Id == product.Id);
        Assert.Equal((5, 0, 3L), (saved.PhysicalStock, saved.ReservedStock, saved.Version));
        Assert.Equal(ReservationStatus.Cancelled, (await after.Reservations.SingleAsync(r => r.Id == reservation.Id)).Status);
    }
}
