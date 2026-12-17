using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StockAlerta.Application.Products;
using static StockAlerta.IntegrationTests.DemoApi;

namespace StockAlerta.IntegrationTests;

public sealed class ProductApiTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static async Task<ProductPage> ListAsync(HttpClient client, string query)
    {
        using var response = await client.GetAsync("/api/products?" + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProductPage>())!;
    }

    [Theory]
    [InlineData(Seller, SellerPassword)]
    [InlineData(Admin, AdminPassword)]
    public async Task BothRoles_CanReadTheSameInventoryAndProductVersion(string email, string password)
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        await SignInAsync(client, email, password);

        var page = await ListAsync(client, "search=tec-001");
        var item = Assert.Single(page.Items);
        Assert.Equal("TEC-001", item.Sku);
        Assert.Equal((5, 3, 2, 2L, "low"),
            (item.PhysicalStock, item.ReservedStock, item.AvailableStock, item.Version, item.StockStatus));

        using var detail = await client.GetAsync($"/api/products/{item.Id}");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var json = await detail.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(item, json.Deserialize<ProductItem>(JsonSerializerOptions.Web));
        Assert.Equal(2, json.GetProperty("availableStock").GetInt32());
        Assert.Equal("low", json.GetProperty("stockStatus").GetString());
        using var missing = await client.GetAsync($"/api/products/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task AnonymousRequests_AreRejected()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        using var list = await client.GetAsync("/api/products");
        using var detail = await client.GetAsync($"/api/products/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, detail.StatusCode);
    }

    [Fact]
    public async Task NameSearch_SortsAndPaginatesWithoutChangingFilteredTotals()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        await SignInAsync(client, Seller, SellerPassword);
        const string query = "search=%20TeCLado%20&availability=available&sortBy=availableStock&direction=desc&pageSize=1";
        var first = await ListAsync(client, query);
        var second = await ListAsync(client, query + "&page=2");
        var beyond = await ListAsync(client, query + "&page=2147483647");

        Assert.Equal("TEC-002", Assert.Single(first.Items).Sku);
        Assert.Equal("TEC-001", Assert.Single(second.Items).Sku);
        Assert.Equal((2, 2, 2), (second.Page, second.TotalPages, second.TotalCount));
        Assert.Equal(new StockSummary(17, 3, 1, 0), first.Summary);
        Assert.Equal(first.Summary, second.Summary);
        Assert.Empty(beyond.Items);
        Assert.Equal(first.Summary, beyond.Summary);
    }

    [Fact]
    public async Task Availability_UsesUnreservedUnitsAndCountsExpiredHolds()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        await SignInAsync(client, Seller, SellerPassword);

        var page = await ListAsync(client, "pageSize=1");
        Assert.Equal(12, page.TotalCount);
        Assert.Equal(new StockSummary(79, 7, 3, 2), page.Summary);
        Assert.Equal(72L, page.Summary.AvailableStock);

        var empty = await ListAsync(client, "availability=outOfStock&sortBy=reservedStock&direction=desc");
        Assert.Equal(new[] { "CAM-001", "MON-002" }, empty.Items.Select(p => p.Sku));
        Assert.All(empty.Items, item => Assert.Equal("outOfStock", item.StockStatus));

        var low = await ListAsync(client, "availability=low&sortBy=sku");
        Assert.Equal(new[] { "HUB-001", "MON-001", "TEC-001" }, low.Items.Select(p => p.Sku));
        var available = await ListAsync(client, "availability=available&sortBy=physicalStock");
        Assert.Equal(10, available.TotalCount);
        Assert.Equal("HUB-001", available.Items[0].Sku);
        Assert.All(available.Items, item => Assert.True(item.AvailableStock > 0));
    }

    [Fact]
    public async Task Search_TreatsWildcardsAsLiteralCharacters()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        await SignInAsync(client, Seller, SellerPassword);

        foreach (var term in new[] { "%25", "_", "!" })
        {
            var page = await ListAsync(client, $"search={term}");
            Assert.Empty(page.Items);
            Assert.Equal((0, 0), (page.TotalCount, page.TotalPages));
            Assert.Equal(new StockSummary(0, 0, 0, 0), page.Summary);
        }
    }

    [Fact]
    public async Task InvalidFilters_ReturnProblemDetailsForEachField()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        await SignInAsync(client, Seller, SellerPassword);
        using var response = await client.GetAsync(
            "/api/products?page=0&pageSize=101&sortBy=other&direction=bad&availability=none");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var fields = problem.GetProperty("errors").EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.True(fields.SetEquals(["Page", "PageSize", "SortBy", "Direction", "Availability"]));
    }

    [Fact]
    public async Task Restart_DoesNotDuplicateOrResetInventory()
    {
        await using (var first = new DemoApi(postgres.ConnectionString))
        using (var initial = first.CreateClient())
            await SignInAsync(initial, Seller, SellerPassword);

        await using var second = new DemoApi(postgres.ConnectionString);
        using var client = second.CreateClient();
        await using var db = postgres.CreateContext();
        Assert.Equal(12, await db.Products.CountAsync());
        Assert.Equal(3, await db.Reservations.CountAsync());
        Assert.Equal(7, await db.Products.SumAsync(p => p.ReservedStock));
    }
}
