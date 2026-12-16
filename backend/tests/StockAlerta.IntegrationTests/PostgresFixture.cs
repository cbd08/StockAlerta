using Microsoft.EntityFrameworkCore;
using StockAlerta.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace StockAlerta.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public string ConnectionString => _database.GetConnectionString();

    public StockAlertaDbContext CreateContext() => new(
        new DbContextOptionsBuilder<StockAlertaDbContext>()
            .UseNpgsql(_database.GetConnectionString())
            .Options);

    public Task DisposeAsync() => _database.DisposeAsync().AsTask();
}
