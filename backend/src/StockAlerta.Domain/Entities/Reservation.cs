namespace StockAlerta.Domain.Entities;

public enum ReservationStatus { Pending, Confirmed, Cancelled }

public sealed class Reservation
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProductId { get; private set; }
    public Guid CreatedById { get; private set; }
    public string CustomerName { get; private set; } = null!;
    public string Channel { get; private set; } = null!;
    public int Quantity { get; private set; }
    public ReservationStatus Status { get; private set; } = ReservationStatus.Pending;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    private Reservation() { } // EF Core

    internal Reservation(Guid productId, Guid createdById, string customerName, string channel,
        int quantity, DateTimeOffset expiresAt, DateTimeOffset now)
    {
        if (createdById == Guid.Empty) throw new ArgumentException("Falta el usuario.", nameof(createdById));
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(channel);
        if (expiresAt <= now)
            throw new ArgumentException("El vencimiento debe ser futuro.", nameof(expiresAt));

        ProductId = productId;
        CreatedById = createdById;
        CustomerName = customerName.Trim();
        Channel = channel.Trim();
        Quantity = quantity;
        CreatedAt = now.ToUniversalTime();
        ExpiresAt = expiresAt.ToUniversalTime();
    }

    // El vencimiento se calcula al consultar y no libera stock por sí solo.
    public bool IsExpired(DateTimeOffset now) =>
        Status == ReservationStatus.Pending && ExpiresAt <= now;

    internal void Close(ReservationStatus status, DateTimeOffset now)
    {
        if (now < CreatedAt)
            throw new ArgumentException("El cierre no puede preceder a la creación.", nameof(now));

        Status = status;
        ClosedAt = now.ToUniversalTime();
    }
}
