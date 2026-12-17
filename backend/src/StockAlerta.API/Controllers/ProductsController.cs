using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockAlerta.Application.Interfaces;
using StockAlerta.Application.Products;

namespace StockAlerta.API.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public sealed class ProductsController(IProductReader products) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ProductPage>> List([FromQuery] ProductQuery query, CancellationToken ct) =>
        Ok(await products.ListAsync(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductItem>> Get(Guid id, CancellationToken ct)
    {
        var product = await products.GetAsync(id, ct);
        return product is null ? Problem(statusCode: 404, title: "No se encontró el producto.") : Ok(product);
    }
}
