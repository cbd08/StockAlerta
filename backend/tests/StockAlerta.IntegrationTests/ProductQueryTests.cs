using Microsoft.EntityFrameworkCore;
using StockAlerta.Application.Products;
using StockAlerta.Domain.Entities;
using StockAlerta.Infrastructure.Persistence;

namespace StockAlerta.IntegrationTests;

public sealed class ProductQueryTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task List_ExecutesTwoSqlCommandsForOneAndFiftyProducts()
    {
        await using var seed = postgres.CreateContext();
        seed.Products.Add(new Product("TEST-001", "Cable", 4));
        await seed.SaveChangesAsync();
        var one = await CountQueriesAsync(1);

        seed.Products.AddRange(Enumerable.Range(2, 49).Select(i => new Product($"TEST-{i:000}", "Cable", 4)));
        await seed.SaveChangesAsync();
        var fifty = await CountQueriesAsync(50);

        Assert.Equal(2, one);
        Assert.Equal(one, fifty);
    }

    private async Task<int> CountQueriesAsync(int expected)
    {
        var counter = new SqlCounter();
        var options = new DbContextOptionsBuilder<StockAlertaDbContext>()
            .UseNpgsql(postgres.ConnectionString)
            .AddInterceptors(counter)
            .Options;
        await using var db = new StockAlertaDbContext(options);
        var reader = new ProductReader(db);
        var result = await reader.ListAsync(new ProductQuery
        {
            Search = "cable", Availability = "available", SortBy = "availableStock", PageSize = 50
        }, CancellationToken.None);

        Assert.Equal(expected, result.TotalCount);
        Assert.Equal(Enumerable.Range(1, expected).Select(i => $"TEST-{i:000}"), result.Items.Select(p => p.Sku));
        return counter.Count;
    }
}
