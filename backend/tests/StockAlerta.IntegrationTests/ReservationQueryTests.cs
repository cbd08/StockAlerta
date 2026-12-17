using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockAlerta.Application.Reservations;
using StockAlerta.Domain.Entities;
using StockAlerta.Infrastructure.Persistence;
using static StockAlerta.IntegrationTests.DemoApi;

namespace StockAlerta.IntegrationTests;

public sealed class ReservationQueryTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task FilteredHttpList_UsesTwoSqlCommandsWithOneAndFiftyDistinctProducts()
    {
        var counter = new SqlCounter();
        await using var demo = new DemoApi(postgres.ConnectionString);
        await using var api = demo.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureDbContext<StockAlertaDbContext>(options => options.AddInterceptors(counter))));
        using var client = api.CreateClient();
        var session = await SignInAsync(client, Seller, SellerPassword);
        var now = DateTimeOffset.UtcNow;
        await using var db = postgres.CreateContext();

        void AddRow(int i)
        {
            var product = new Product($"PERF-{i:000}", $"Cable {i:000}", 5);
            var reservation = product.Reserve(session.User.Id, "Ana", "Pruebas", 1, now.AddHours(1), now);
            db.AddRange(product, reservation);
        }

        const string url = "/api/reservations?channel=pruebas&status=pending&search=perf-" +
                           "&sortBy=productName&direction=asc&pageSize=50";
        AddRow(1);
        await db.SaveChangesAsync();
        var initial = counter.Count;
        var one = await client.GetFromJsonAsync<ReservationPage>(url);
        var sqlForOne = counter.Count - initial;
        Assert.Single(one!.Items);
        Assert.Equal("PERF-001", one.Items[0].Sku);

        for (var i = 2; i <= 50; i++) AddRow(i);
        await db.SaveChangesAsync();
        initial = counter.Count;
        var fifty = await client.GetFromJsonAsync<ReservationPage>(url);
        var sqlForFifty = counter.Count - initial;
        Assert.Equal(50, fifty!.TotalCount);
        Assert.Equal(Enumerable.Range(1, 50).Select(i => $"PERF-{i:000}"), fifty.Items.Select(r => r.Sku));
        Assert.Equal(2, sqlForOne);
        Assert.Equal(sqlForOne, sqlForFifty);
    }
}
