using RobotStore.Api.Domain.Inventory;

namespace RobotStore.Api.Tests.Domain.Inventory;

public class InventoryReservationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_OrderIdLessThanOne_ThrowsArgumentOutOfRangeException(int orderId)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new InventoryReservation(orderId, 1, 1));

        Assert.Equal("orderId", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_ProductIdLessThanOne_ThrowsArgumentOutOfRangeException(int productId)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new InventoryReservation(1, productId, 1));

        Assert.Equal("productId", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_QuantityLessThanOne_ThrowsArgumentOutOfRangeException(int quantity)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new InventoryReservation(1, 1, quantity));

        Assert.Equal("quantity", ex.ParamName);
    }

    [Fact]
    public void Constructor_ValidValues_SetsProperties()
    {
        var reservation = new InventoryReservation(5, 7, 3);

        Assert.Equal(5, reservation.OrderId);
        Assert.Equal(7, reservation.ProductId);
        Assert.Equal(3, reservation.Quantity);
    }
}
