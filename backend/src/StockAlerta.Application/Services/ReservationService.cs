using StockAlerta.Application.Interfaces;
using StockAlerta.Application.Reservations;
using StockAlerta.Domain.Entities;

namespace StockAlerta.Application.Services;

public enum ReservationOutcome
{
    Created, Closed, MissingProduct, ProductNotFound, ReservationNotFound,
    InvalidExpiry, InsufficientStock, AlreadyClosed, Expired, Conflict
}

public sealed record CreateResult(ReservationOutcome Outcome, Guid? Id = null);

public sealed class ReservationService(IStockStore store, TimeProvider clock)
{
    public async Task<CreateResult> CreateAsync(CreateReservationRequest request, Guid sellerId, CancellationToken ct)
    {
        if (request.ProductId == Guid.Empty) return new(ReservationOutcome.MissingProduct);

        var product = await store.FindProductAsync(request.ProductId, ct);
        if (product is null) return new(ReservationOutcome.ProductNotFound);
        if (product.Version != request.ProductVersion) return new(ReservationOutcome.Conflict);

        var now = clock.GetUtcNow();
        if (request.ExpiresAt <= now) return new(ReservationOutcome.InvalidExpiry);
        if (request.Quantity > product.AvailableStock) return new(ReservationOutcome.InsufficientStock);

        var reservation = product.Reserve(sellerId, request.CustomerName, request.Channel,
            request.Quantity, request.ExpiresAt, now);

        return await store.TrySaveNewReservationAsync(reservation, ct)
            ? new(ReservationOutcome.Created, reservation.Id)
            : new(ReservationOutcome.Conflict);
    }

    public Task<ReservationOutcome> ConfirmAsync(Guid id, CancellationToken ct) =>
        CloseAsync(id, ReservationStatus.Confirmed, ct);

    public Task<ReservationOutcome> CancelAsync(Guid id, CancellationToken ct) =>
        CloseAsync(id, ReservationStatus.Cancelled, ct);

    private async Task<ReservationOutcome> CloseAsync(Guid id, ReservationStatus target, CancellationToken ct)
    {
        var found = await store.FindReservationAsync(id, ct);
        if (found is null) return ReservationOutcome.ReservationNotFound;

        var (reservation, product) = found.Value;
        if (reservation.Status != ReservationStatus.Pending) return ReservationOutcome.AlreadyClosed;

        var now = clock.GetUtcNow();
        if (target == ReservationStatus.Confirmed)
        {
            if (reservation.IsExpired(now)) return ReservationOutcome.Expired;
            product.Confirm(reservation, now);
        }
        else
        {
            product.Cancel(reservation, now);
        }

        return await store.TrySaveChangesAsync(ct) ? ReservationOutcome.Closed : ReservationOutcome.Conflict;
    }
}
