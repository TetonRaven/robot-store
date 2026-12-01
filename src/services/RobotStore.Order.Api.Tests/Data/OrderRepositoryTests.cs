using Microsoft.EntityFrameworkCore;

using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Models;

namespace RobotStore.Order.Api.Tests.Repositories;

public class OrderRepositoryTests
{
    private readonly DbContextOptions<OrderContext> _options = new DbContextOptionsBuilder<OrderContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

    private OrderRepository CreateRepository() => new(new OrderContext(_options));

    [Fact]
    public async Task AddAsync_OrderWithItems_OrderPersisted()
    {
        var order = new Models.Order
        {
            CustomerId = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            Items =
            [
                new OrderItem { ProductId = 1, Quantity = 2, UnitPrice = 10m },
                new OrderItem { ProductId = 2, Quantity = 1, UnitPrice = 5m }
            ]
        };
        var added = await CreateRepository().AddAsync(order);

        var persisted = await CreateRepository().GetByIdAsync(added.Id);

        Assert.NotNull(persisted);
        Assert.Equal(2, persisted.Items.Count);
    }

    [Fact]
    public async Task UpdateAsync_OrderExists_ReplacesFieldsAndItems()
    {
        var order = new Models.Order
        {
            CustomerId = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            Items =
            [
                new OrderItem { ProductId = 1, Quantity = 2, UnitPrice = 10m },
                new OrderItem { ProductId = 2, Quantity = 1, UnitPrice = 5m }
            ]
        };
        var added = await CreateRepository().AddAsync(order);
        var update = new Models.Order
        {
            Status = OrderStatus.Paid,
            Items = [new OrderItem { ProductId = 3, Quantity = 4, UnitPrice = 1m }]
        };

        Assert.True(await CreateRepository().UpdateAsync(added.Id, update));

        var updated = await CreateRepository().GetByIdAsync(added.Id);
        Assert.NotNull(updated);
        Assert.Equal(OrderStatus.Paid, updated.Status);
        var item = Assert.Single(updated.Items);
        Assert.Equal(3, item.ProductId);
        Assert.Equal(1, await new OrderContext(_options).OrderItems.CountAsync());
    }

    [Fact]
    public async Task UpdateAsync_OrderDoesNotExist_ReturnsFalse()
    {
        Assert.False(await CreateRepository().UpdateAsync(123, new Models.Order() { Id = 666 }));
    }

    [Fact]
    public async Task DeleteAsync_OrderExists_RemovesOrderAndItems()
    {
        var added = await CreateRepository().AddAsync(new Models.Order());

        Assert.True(await CreateRepository().DeleteAsync(added.Id));

        Assert.Null(await CreateRepository().GetByIdAsync(added.Id));
        Assert.Equal(0, await new OrderContext(_options).OrderItems.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_OrderDoesNotExist_ReturnsFalse()
    {
        Assert.False(await CreateRepository().DeleteAsync(123));
    }
}
