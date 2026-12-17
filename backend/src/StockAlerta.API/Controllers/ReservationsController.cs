using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockAlerta.Application.Interfaces;
using StockAlerta.Application.Reservations;
using StockAlerta.Application.Services;
using StockAlerta.Domain.Entities;

namespace StockAlerta.API.Controllers;

[ApiController]
[Route("api/reservations")]
[Authorize]
public sealed class ReservationsController(ReservationService service, IReservationReader reader) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ReservationPage>> List([FromQuery] ReservationQuery query, CancellationToken ct) =>
        Ok(await reader.ListAsync(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReservationItem>> Get(Guid id, CancellationToken ct)
    {
        var item = await reader.GetAsync(id, ct);
        return item is null ? Problem(statusCode: 404, title: "No se encontró la reserva.") : Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateReservationRequest request, CancellationToken ct)
    {
        var sellerId = Guid.Parse(User.FindFirstValue("sub")!);
        var result = await service.CreateAsync(request, sellerId, ct);
        return result.Outcome switch
        {
            ReservationOutcome.Created => CreatedAtAction(nameof(Get), new { id = result.Id }, new { id = result.Id }),
            ReservationOutcome.MissingProduct => InvalidField(nameof(request.ProductId), "Selecciona un producto."),
            ReservationOutcome.ProductNotFound => Problem(statusCode: 404, title: "No se encontró el producto."),
            ReservationOutcome.InvalidExpiry => InvalidField(nameof(request.ExpiresAt), "El vencimiento debe ser futuro."),
            ReservationOutcome.InsufficientStock => InvalidField(nameof(request.Quantity), "No hay suficientes unidades disponibles.", 409),
            ReservationOutcome.Conflict => InvalidField(nameof(request.ProductVersion), "El inventario cambió. Actualiza el producto.", 409),
            _ => throw new InvalidOperationException()
        };
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct) =>
        CloseResponse(await service.ConfirmAsync(id, ct));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = nameof(UserRole.Administrador))]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct) =>
        CloseResponse(await service.CancelAsync(id, ct));

    private IActionResult CloseResponse(ReservationOutcome outcome) => outcome switch
    {
        ReservationOutcome.Closed => NoContent(),
        ReservationOutcome.ReservationNotFound => Problem(statusCode: 404, title: "No se encontró la reserva."),
        ReservationOutcome.AlreadyClosed => Problem(statusCode: 409, title: "La reserva ya se cerró."),
        ReservationOutcome.Expired => Problem(statusCode: 409, title: "La reserva venció y no se puede confirmar."),
        ReservationOutcome.Conflict => Problem(statusCode: 409, title: "El inventario cambió. Actualiza la lista."),
        _ => throw new InvalidOperationException()
    };

    private IActionResult InvalidField(string field, string message, int status = 400)
    {
        ModelState.AddModelError(field, message);
        return ValidationProblem(statusCode: status, title: message, modelStateDictionary: ModelState);
    }
}
