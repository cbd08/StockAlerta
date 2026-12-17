using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StockAlerta.Application.Products;
using StockAlerta.Application.Reservations;
using StockAlerta.Domain.Entities;
using static StockAlerta.IntegrationTests.DemoApi;

namespace StockAlerta.IntegrationTests;

public sealed class ReservationApiTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private async Task<Product> AddProductAsync()
    {
        await using var db = postgres.CreateContext();
        var product = new Product(Guid.NewGuid().ToString("N"), "Producto de prueba", 5);
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    private static object Input(Product product, int quantity, DateTimeOffset expiry) => new
    {
        productId = product.Id, productVersion = product.Version, customerName = "  Alba  ",
        channel = " Web ", quantity, expiresAt = expiry
    };

    private static async Task<ReservationItem> CreateAsync(HttpClient client, Product product, DateTimeOffset expiry)
    {
        using var response = await client.PostAsJsonAsync("/api/reservations", Input(product, 3, expiry));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal($"/api/reservations/{id}", response.Headers.Location!.AbsolutePath);
        return (await client.GetFromJsonAsync<ReservationItem>(response.Headers.Location))!;
    }

    [Theory]
    [InlineData(Seller, SellerPassword)]
    [InlineData(Admin, AdminPassword)]
    public async Task CreateAndConfirm_SellsOnlyOnce(string email, string password)
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        var session = await SignInAsync(client, email, password);
        var product = await AddProductAsync();
        var expiry = DateTimeOffset.UtcNow.AddHours(2).ToOffset(TimeSpan.FromHours(-5));
        var item = await CreateAsync(client, product, expiry);
        Assert.Equal(("Alba", "Web", "pending", 3), (item.CustomerName, item.Channel, item.Status, item.Quantity));
        Assert.Equal(session.User.Id, item.CreatedById);
        Assert.Equal(product.Sku, item.Sku);
        Assert.Null(item.ClosedAt);
        Assert.Equal(expiry.ToUnixTimeMilliseconds(), item.ExpiresAt.ToUnixTimeMilliseconds());
        var stock = await client.GetFromJsonAsync<ProductItem>($"/api/products/{product.Id}");
        Assert.Equal((5, 3, 2), (stock!.PhysicalStock, stock.ReservedStock, stock.AvailableStock));

        var url = $"/api/reservations/{item.Id}";
        using var sale = await client.PostAsync(url + "/confirm", null);
        Assert.Equal(HttpStatusCode.NoContent, sale.StatusCode);
        using var repeated = await client.PostAsync(url + "/confirm", null);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        var confirmed = await client.GetFromJsonAsync<ReservationItem>(url);
        Assert.Equal("confirmed", confirmed!.Status);
        Assert.NotNull(confirmed.ClosedAt);
        stock = await client.GetFromJsonAsync<ProductItem>($"/api/products/{product.Id}");
        Assert.Equal((2, 0, 2, 3L), (stock!.PhysicalStock, stock.ReservedStock, stock.AvailableStock, stock.Version));
        var page = await client.GetFromJsonAsync<ReservationPage>(
            $"/api/reservations?productId={product.Id}&status=confirmed&channel=web");
        Assert.Equal(item.Id, Assert.Single(page!.Items).Id);
    }

    [Fact]
    public async Task AtExpiry_StockStaysHeldUntilAdministratorCancels()
    {
        var clock = new Clock();
        await using var api = new DemoApi(postgres.ConnectionString, clock);
        using var seller = api.CreateClient();
        using var admin = api.CreateClient();
        await SignInAsync(seller, Seller, SellerPassword);
        await SignInAsync(admin, Admin, AdminPassword);
        var product = await AddProductAsync();
        var item = await CreateAsync(seller, product, clock.Now.AddMinutes(5));
        var url = $"/api/reservations/{item.Id}";
        var filter = $"/api/reservations?productId={product.Id}&status=";
        clock.Now = item.ExpiresAt;

        Assert.Empty((await seller.GetFromJsonAsync<ReservationPage>(filter + "pending"))!.Items);
        var expired = Assert.Single((await seller.GetFromJsonAsync<ReservationPage>(filter + "expired"))!.Items);
        Assert.Equal("expired", expired.Status);
        Assert.Equal("expired", (await seller.GetFromJsonAsync<ReservationItem>(url))!.Status);
        using var sale = await seller.PostAsync(url + "/confirm", null);
        using var denied = await seller.PostAsync(url + "/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, sale.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var stockUrl = $"/api/products/{product.Id}";
        Assert.Equal(2, (await seller.GetFromJsonAsync<ProductItem>(stockUrl))!.AvailableStock);
        using var released = await admin.PostAsync(url + "/cancel", null);
        Assert.Equal(HttpStatusCode.NoContent, released.StatusCode);
        Assert.Equal(5, (await seller.GetFromJsonAsync<ProductItem>(stockUrl))!.AvailableStock);
        var closed = Assert.Single((await admin.GetFromJsonAsync<ReservationPage>(filter + "cancelled"))!.Items);
        Assert.Equal("cancelled", closed.Status);
        Assert.Empty((await admin.GetFromJsonAsync<ReservationPage>(filter + "expired"))!.Items);
        using var afterCancel = await admin.PostAsync(url + "/confirm", null);
        Assert.Equal(HttpStatusCode.Conflict, afterCancel.StatusCode);
    }

    [Fact]
    public async Task StaleVersion_RejectsEvenWhenEnoughStockRemains()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        await SignInAsync(client, Seller, SellerPassword);
        var product = await AddProductAsync();
        var expiry = DateTimeOffset.UtcNow.AddHours(1);
        await CreateAsync(client, product, expiry);
        using var stale = await client.PostAsJsonAsync("/api/reservations", Input(product, 1, expiry));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        await AssertFieldsAsync(stale, "ProductVersion");

        await using var db = postgres.CreateContext();
        Assert.Equal(1, await db.Reservations.CountAsync(r => r.ProductId == product.Id));
        Assert.Equal(3, (await db.Products.SingleAsync(p => p.Id == product.Id)).ReservedStock);
    }

    [Fact]
    public async Task InvalidRequests_ReturnFieldErrorsWithoutWritingStock()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        await SignInAsync(client, Seller, SellerPassword);
        var product = await AddProductAsync();
        using var missing = await client.PostAsJsonAsync("/api/reservations", new { quantity = -1, channel = " " });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        await AssertFieldsAsync(missing, "Quantity", "CustomerName", "Channel", "ProductVersion");
        using var past = await client.PostAsJsonAsync("/api/reservations", Input(product, 1, DateTimeOffset.UtcNow.AddDays(-1)));
        Assert.Equal(HttpStatusCode.BadRequest, past.StatusCode);
        await AssertFieldsAsync(past, "ExpiresAt");
        using var tooMany = await client.PostAsJsonAsync("/api/reservations", Input(product, 6, DateTimeOffset.UtcNow.AddDays(1)));
        Assert.Equal(HttpStatusCode.Conflict, tooMany.StatusCode);
        await AssertFieldsAsync(tooMany, "Quantity");
        using var filters = await client.GetAsync("/api/reservations?status=bad&page=-1&pageSize=101&direction=bad&sortBy=x");
        Assert.Equal(HttpStatusCode.BadRequest, filters.StatusCode);
        await AssertFieldsAsync(filters, "Status", "Page", "PageSize", "Direction", "SortBy");
        await using var db = postgres.CreateContext();
        var saved = await db.Products.SingleAsync(p => p.Id == product.Id);
        Assert.Equal((0, 1L), (saved.ReservedStock, saved.Version));
        Assert.False(await db.Reservations.AnyAsync(r => r.ProductId == product.Id));
    }

    private static async Task AssertFieldsAsync(HttpResponseMessage response, params string[] expected)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)response.StatusCode, problem.GetProperty("status").GetInt32());
        var errors = Assert.Single(problem.EnumerateObject(), p => p.Name == "errors").Value;
        foreach (var field in expected)
            Assert.Contains(errors.EnumerateObject(), p => string.Equals(p.Name, field, StringComparison.OrdinalIgnoreCase)
                                                        && p.Value.GetArrayLength() > 0);
    }

    [Fact]
    public async Task FilteredList_ReturnsOnlyMatchingRowsInRequestedOrder()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        await SignInAsync(client, Seller, SellerPassword);
        var product = await AddProductAsync();
        var expiry = DateTimeOffset.UtcNow.AddHours(2);
        var first = await CreateAsync(client, product, expiry);
        await using var db = postgres.CreateContext();
        var current = await db.Products.SingleAsync(p => p.Id == product.Id);
        using var next = await client.PostAsJsonAsync("/api/reservations", Input(current, 1, expiry.AddMinutes(-20)));
        Assert.Equal(HttpStatusCode.Created, next.StatusCode);
        var query = $"/api/reservations?productId={product.Id}&channel=WEB&search=alba&status=pending&pageSize=1";
        var a = await client.GetFromJsonAsync<ReservationPage>(query + "&sortBy=expiresAt&direction=asc");
        var b = await client.GetFromJsonAsync<ReservationPage>(query + "&sortBy=expiresAt&direction=asc&page=2");
        Assert.Equal((2, 2), (a!.TotalCount, a.TotalPages));
        Assert.Equal(1, Assert.Single(a.Items).Quantity);
        Assert.Equal(first.Id, Assert.Single(b!.Items).Id);
        var c = await client.GetFromJsonAsync<ReservationPage>(query + "&sortBy=quantity&direction=desc");
        Assert.Equal(first.Id, Assert.Single(c!.Items).Id);
        Assert.Empty((await client.GetFromJsonAsync<ReservationPage>(query + "&page=3"))!.Items);
    }

    [Fact]
    public async Task AnonymousRequestsReturn401AndUnknownResourcesReturn404()
    {
        await using var api = new DemoApi(postgres.ConnectionString);
        using var client = api.CreateClient();
        var url = $"/api/reservations/{Guid.NewGuid()}";
        using var list = await client.GetAsync("/api/reservations");
        using var create = await client.PostAsJsonAsync("/api/reservations", new { });
        using var confirm = await client.PostAsync(url + "/confirm", null);
        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, confirm.StatusCode);
        await SignInAsync(client, Admin, AdminPassword);
        using var missing = await client.GetAsync(url);
        using var sale = await client.PostAsync(url + "/confirm", null);
        using var cancel = await client.PostAsync(url + "/cancel", null);
        var unknown = new Product("MISSING", "Teclado", 3);
        using var invalid = await client.PostAsJsonAsync("/api/reservations", Input(unknown, 1, DateTimeOffset.UtcNow.AddHours(1)));
        Assert.All(new[] { missing, sale, cancel, invalid }, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }
}
