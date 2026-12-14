using Microsoft.EntityFrameworkCore;

using RobotStore.Order.Api.Data;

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
        var order = new Api.Domain.Order(1,
        [
            new Api.Domain.OrderItem(1, 2, 10m),
            new Api.Domain.OrderItem(2, 1, 5m)
        ]);
        var added = await CreateRepository().AddAsync(order);

        var persisted = await CreateRepository().GetByIdAsync(added.Id);

        Assert.NotNull(persisted);
        Assert.Equal(2, persisted.Items.Count);
    }

    [Fact]
    public async Task DeleteAsync_OrderExists_RemovesOrderAndItems()
    {
        var added = await CreateRepository().AddAsync(new Api.Domain.Order(1, [new Api.Domain.OrderItem(1, 1, 1m)]));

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
