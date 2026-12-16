namespace StockAlerta.Domain.Entities;

public sealed class Product
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Sku { get; private set; }
    public string Name { get; private set; }
    public int PhysicalStock { get; private set; }
    public int ReservedStock { get; private set; }
    public int AvailableStock => PhysicalStock - ReservedStock;
    public long Version { get; private set; } = 1;

    public Product(string sku, string name, int physicalStock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(physicalStock);

        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        PhysicalStock = physicalStock;
    }

    public Reservation Reserve(Guid createdById, string customerName, string channel,
        int quantity, DateTimeOffset expiresAt, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (quantity > AvailableStock)
            throw new InvalidOperationException("No hay suficientes unidades disponibles.");

        var reservation = new Reservation(Id, createdById, customerName, channel, quantity, expiresAt, now);
        ReservedStock += quantity;
        Version++;
        return reservation;
    }

    public void Confirm(Reservation reservation, DateTimeOffset now)
    {
        EnsureCanClose(reservation);
        if (reservation.IsExpired(now))
            throw new InvalidOperationException("La reserva ya venció.");

        reservation.Close(ReservationStatus.Confirmed, now);
        PhysicalStock -= reservation.Quantity;
        ReservedStock -= reservation.Quantity;
        Version++;
    }

    public void Cancel(Reservation reservation, DateTimeOffset now)
    {
        EnsureCanClose(reservation);
        reservation.Close(ReservationStatus.Cancelled, now);
        ReservedStock -= reservation.Quantity;
        Version++;
    }

    private void EnsureCanClose(Reservation reservation)
    {
        if (reservation.ProductId != Id)
            throw new InvalidOperationException("La reserva pertenece a otro producto.");
        if (reservation.Status != ReservationStatus.Pending)
            throw new InvalidOperationException("La reserva ya se cerró.");
        if (ReservedStock < reservation.Quantity)
            throw new InvalidOperationException("El stock reservado es insuficiente.");
    }
}
