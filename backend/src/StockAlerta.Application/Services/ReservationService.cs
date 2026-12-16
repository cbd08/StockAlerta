using StockAlerta.Application.Interfaces;
using StockAlerta.Domain.Entities;

namespace StockAlerta.Application.Services;

public enum CancelResult { Cancelled, NotFound, AlreadyClosed, Conflict }

public sealed class ReservationService(IStockStore store, TimeProvider clock)
{
    public async Task<CancelResult> CancelAsync(Guid id, CancellationToken ct)
    {
        var found = await store.FindReservationAsync(id, ct);
        if (found is null) return CancelResult.NotFound;

        var (reservation, product) = found.Value;
        if (reservation.Status != ReservationStatus.Pending) return CancelResult.AlreadyClosed;

        product.Cancel(reservation, clock.GetUtcNow());
        return await store.TrySaveChangesAsync(ct) ? CancelResult.Cancelled : CancelResult.Conflict;
    }
}
