using RobotStore.Api.Domain.Inventory;

namespace RobotStore.Api.Tests.Domain.Inventory;

public class InventoryPoolTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_ProductIdLessThanOne_ThrowsArgumentOutOfRangeException(int productId)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new InventoryPool(productId, 1));

        Assert.Equal("productId", ex.ParamName);
    }

    [Fact]
    public void Constructor_NegativeAvailableQuantity_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new InventoryPool(1, -1));

        Assert.Equal("availableQuantity", ex.ParamName);
    }

    [Fact]
    public void Constructor_ZeroAvailableQuantity_Success()
    {
        var pool = new InventoryPool(1, 0);

        Assert.Equal(0, pool.AvailableQuantity);
    }

    [Fact]
    public void Constructor_ValidValues_SetsProperties()
    {
        var pool = new InventoryPool(7, 3);

        Assert.Equal(7, pool.ProductId);
        Assert.Equal(3, pool.AvailableQuantity);
    }
}
