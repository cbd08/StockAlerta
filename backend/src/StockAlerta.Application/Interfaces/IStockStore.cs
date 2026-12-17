using StockAlerta.Domain.Entities;

namespace StockAlerta.Application.Interfaces;

public interface IStockStore
{
    Task<Product?> FindProductAsync(Guid id, CancellationToken ct);
    Task<bool> TrySaveNewReservationAsync(Reservation reservation, CancellationToken ct);
    Task<User?> FindUserAsync(string normalizedEmail, CancellationToken ct);
    Task<(Reservation Reservation, Product Product)?> FindReservationAsync(Guid id, CancellationToken ct);
    Task<bool> TrySaveChangesAsync(CancellationToken ct);
}
