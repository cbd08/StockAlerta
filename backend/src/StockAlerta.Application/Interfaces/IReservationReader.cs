using StockAlerta.Application.Reservations;

namespace StockAlerta.Application.Interfaces;

public interface IReservationReader
{
    Task<ReservationPage> ListAsync(ReservationQuery query, CancellationToken ct);
    Task<ReservationItem?> GetAsync(Guid id, CancellationToken ct);
}
