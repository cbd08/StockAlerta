using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using StockAlerta.API.Authentication;
using StockAlerta.Domain.Entities;
using StockAlerta.Infrastructure.Persistence;
using static StockAlerta.IntegrationTests.DemoApi;

namespace StockAlerta.IntegrationTests;

public sealed class ReservationConcurrencyTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private sealed class TwoWriters : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _writers;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<Product>().Any(p => p.State == EntityState.Modified))
            {
                if (Interlocked.Increment(ref _writers) == 2) _ready.TrySetResult();
                await _ready.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            }
            return result;
        }
    }

    [Fact]
    public async Task TwoSellersAtSameVersion_OneGets201AndTheOther409()
    {
        var gate = new TwoWriters();
        await using var demo = new DemoApi(postgres.ConnectionString);
        await using var api = demo.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureDbContext<StockAlertaDbContext>(options => options.AddInterceptors(gate))));
        using var first = api.CreateClient();
        using var second = api.CreateClient();
        var firstSession = await SignInAsync(first, Seller, SellerPassword);
        const string email = "segundo@stockalerta.test";
        var product = new Product("PRUEBA-DOS", "Última unidad", 1);
        await using (var setup = postgres.CreateContext())
        {
            var hash = new AccountPasswords().Hash(email, SellerPassword);
            setup.AddRange(product, new User(email, hash, UserRole.Vendedor));
            await setup.SaveChangesAsync();
        }

        var secondSession = await SignInAsync(second, email, SellerPassword);
        var input = new
        {
            productId = product.Id, productVersion = product.Version, quantity = 1,
            customerName = "Luis", channel = "Web", expiresAt = DateTimeOffset.UtcNow.AddHours(1)
        };
        var responses = await Task.WhenAll(
            first.PostAsJsonAsync("/api/reservations", input),
            second.PostAsJsonAsync("/api/reservations", input));
        using var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        using var conflict = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Contains("ProductVersion", await conflict.Content.ReadAsStringAsync());

        await using var check = postgres.CreateContext();
        var saved = await check.Products.SingleAsync(p => p.Id == product.Id);
        Assert.Equal((1, 0, 2L), (saved.ReservedStock, saved.AvailableStock, saved.Version));
        var reservation = await check.Reservations.SingleAsync(r => r.ProductId == product.Id);
        var seller = winner == responses[0] ? firstSession.User.Id : secondSession.User.Id;
        Assert.Equal(seller, reservation.CreatedById);
    }
}
