using RobotStore.Order.Api.Domain;

namespace RobotStore.Order.Api.Tests.Domain;

public class OrderItemTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_ProductIdLessThanOne_ThrowsArgumentOutOfRangeException(int productId)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new OrderItem(productId, 1, 1m));

        Assert.Equal("productId", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_QuantityLessThanOne_ThrowsArgumentOutOfRangeException(int quantity)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new OrderItem(1, quantity, 1m));

        Assert.Equal("quantity", ex.ParamName);
    }

    [Fact]
    public void Constructor_NegativePrice_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new OrderItem(1, 1, -0.01m));

        Assert.Equal("unitPrice", ex.ParamName);
    }

    [Fact]
    public void Constructor_ZeroPrice_Success()
    {
        var item = new OrderItem(1, 1, 0m);

        Assert.Equal(0m, item.UnitPrice);
    }

    [Fact]
    public void Total_ReturnsPriceMultipliedByQuantity()
    {
        var item = new OrderItem(1, 3, 12.5m);

        Assert.Equal(37.5m, item.Total);
    }

    [Fact]
    public void Constructor_ValidValues_SetsProperties()
    {
        var item = new OrderItem(7, 3, 12.5m);

        Assert.Equal(7, item.ProductId);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(12.5m, item.UnitPrice);
    }
}
