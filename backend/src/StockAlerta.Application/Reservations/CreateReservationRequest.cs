using System.ComponentModel.DataAnnotations;

namespace StockAlerta.Application.Reservations;

public sealed class CreateReservationRequest
{
    public Guid ProductId { get; init; }

    [Range(typeof(long), "1", "9223372036854775807", ErrorMessage = "Indica la versión actual del producto.")]
    public long ProductVersion { get; init; }

    [Required(ErrorMessage = "Ingresa el nombre del cliente.")]
    [MaxLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    public string CustomerName { get; init; } = "";

    [Required(ErrorMessage = "Ingresa el canal de venta.")]
    [MaxLength(40, ErrorMessage = "El canal admite hasta 40 caracteres.")]
    public string Channel { get; init; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Reserva al menos una unidad.")]
    public int Quantity { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }
}
