using StockAlerta.Domain.Entities;

namespace StockAlerta.IntegrationTests;

public sealed class ProductTests
{
    [Theory]
    [InlineData(0, 60, typeof(ArgumentOutOfRangeException))]
    [InlineData(-1, 60, typeof(ArgumentOutOfRangeException))]
    [InlineData(6, 60, typeof(InvalidOperationException))]
    [InlineData(1, 0, typeof(ArgumentException))]
    public void InvalidReservation_LeavesStockAndVersionUnchanged(int quantity, int minutes, Type error)
    {
        var product = new Product("TEC-01", "Teclado", 5);
        var now = DateTimeOffset.UtcNow;

        Assert.Throws(error, () => product.Reserve(Guid.NewGuid(), "Ana", "Web", quantity, now.AddMinutes(minutes), now));

        Assert.Equal((5, 0, 1L), (product.AvailableStock, product.ReservedStock, product.Version));
    }
}
