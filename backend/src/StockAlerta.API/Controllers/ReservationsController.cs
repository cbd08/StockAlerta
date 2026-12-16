using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockAlerta.Application.Services;
using StockAlerta.Domain.Entities;

namespace StockAlerta.API.Controllers;

[ApiController]
[Route("api/reservations")]
[Authorize]
public sealed class ReservationsController(ReservationService reservations) : ControllerBase
{
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = nameof(UserRole.Administrador))]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct) =>
        await reservations.CancelAsync(id, ct) switch
        {
            CancelResult.Cancelled => NoContent(),
            CancelResult.NotFound => Problem(statusCode: 404, title: "No se encontró la reserva."),
            CancelResult.AlreadyClosed => Problem(statusCode: 409, title: "La reserva ya se cerró."),
            CancelResult.Conflict => Problem(statusCode: 409, title: "El inventario cambió. Actualiza la lista."),
            _ => throw new InvalidOperationException()
        };
}
