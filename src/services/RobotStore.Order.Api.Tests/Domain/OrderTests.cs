using RobotStore.Order.Api.Domain;
using DomainOrder = RobotStore.Order.Api.Domain.Order;

namespace RobotStore.Order.Api.Tests.Domain;

public class OrderTests
{
    private static readonly IEnumerable<OrderItem> ValidItems = [new OrderItem(1, 1, 1m)];

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_CustomerIdLessThanOne_ThrowsArgumentOutOfRangeException(int customerId)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new DomainOrder(customerId, ValidItems));

        Assert.Equal("customerId", ex.ParamName);
    }

    [Fact]
    public void Constructor_NullItems_ThrowsArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new DomainOrder(1, null!));

        Assert.Equal("items", ex.ParamName);
    }

    [Fact]
    public void Constructor_EmptyItems_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => new DomainOrder(1, []));

        Assert.Equal("items", ex.ParamName);
    }

    [Fact]
    public void Constructor_ValidArguments_SetsCustomerIdAndItems()
    {
        var items = new List<OrderItem> { new(7, 2, 3m) };

        var order = new DomainOrder(5, items);

        Assert.Equal(5, order.CustomerId);
        var item = Assert.Single(order.Items);
        Assert.Equal(7, item.ProductId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(3m, item.UnitPrice);
    }

    [Fact]
    public void Constructor_ValidArguments_StatusIsPending()
    {
        var order = new DomainOrder(5, ValidItems);

        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void Constructor_ValidArguments_SetsCreatedAtToCurrentUtcTime()
    {
        var before = DateTimeOffset.UtcNow;

        var order = new DomainOrder(5, ValidItems);

        var after = DateTimeOffset.UtcNow;
        Assert.InRange(order.CreatedAt, before, after);
    }

    [Fact]
    public void MarkReceived_PendingOrder_StatusIsReceived()
    {
        var order = new DomainOrder(5, ValidItems);

        order.MarkReceived();

        Assert.Equal(OrderStatus.Received, order.Status);
    }

    [Fact]
    public void MarkReceived_OrderOnHoldForInventory_ThrowsInvalidOperationException()
    {
        var order = new DomainOrder(5, ValidItems);
        order.HoldForInventory();

        Assert.Throws<InvalidOperationException>(() => order.MarkReceived());

        Assert.Equal(OrderStatus.HoldForInventory, order.Status);
    }

    [Fact]
    public void MarkReceived_OrderAlreadyReceived_ThrowsInvalidOperationException()
    {
        var order = new DomainOrder(5, ValidItems);
        order.MarkReceived();

        Assert.Throws<InvalidOperationException>(() => order.MarkReceived());

        Assert.Equal(OrderStatus.Received, order.Status);
    }

    [Fact]
    public void HoldForInventory_PendingOrder_StatusIsHoldForInventory()
    {
        var order = new DomainOrder(5, ValidItems);

        order.HoldForInventory();

        Assert.Equal(OrderStatus.HoldForInventory, order.Status);
    }

    [Fact]
    public void HoldForInventory_ReceivedOrder_ThrowsInvalidOperationException()
    {
        var order = new DomainOrder(5, ValidItems);
        order.MarkReceived();

        Assert.Throws<InvalidOperationException>(() => order.HoldForInventory());

        Assert.Equal(OrderStatus.Received, order.Status);
    }

    [Fact]
    public void HoldForInventory_OrderAlreadyOnHold_ThrowsInvalidOperationException()
    {
        var order = new DomainOrder(5, ValidItems);
        order.HoldForInventory();

        Assert.Throws<InvalidOperationException>(() => order.HoldForInventory());

        Assert.Equal(OrderStatus.HoldForInventory, order.Status);
    }

    [Fact]
    public void Constructor_ItemsSourceModifiedAfterConstruction_OrderItemsUnchanged()
    {
        var source = new List<OrderItem> { new(1, 1, 1m) };
        var order = new DomainOrder(5, source);

        source.Add(new OrderItem(2, 2, 2m));

        Assert.Single(order.Items);
    }
}
