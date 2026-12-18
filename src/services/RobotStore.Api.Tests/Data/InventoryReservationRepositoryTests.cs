using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using RobotStore.Api.Data;
using RobotStore.Api.Domain.Inventory;
using RobotStore.Api.Exceptions;

namespace RobotStore.Api.Tests.Data;

public sealed class InventoryReservationRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly DbContextOptions<RobotStoreContext> _options;

    public InventoryReservationRepositoryTests()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<RobotStoreContext>().UseSqlite(_connection).Options;

        using var context = new RobotStoreContext(_options);
        context.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private RobotStoreContext CreateContext() => new(_options);

    private void SeedPools(params InventoryPool[] pools)
    {
        using var context = CreateContext();
        context.InventoryPools.AddRange(pools);
        context.SaveChanges();
    }

    private Dictionary<int, int> AvailableByProduct()
    {
        using var context = CreateContext();
        return context.InventoryPools.ToDictionary(p => p.ProductId, p => p.AvailableQuantity);
    }

    private int ReservationCount()
    {
        using var context = CreateContext();
        return context.InventoryReservations.Count();
    }

    [Fact]
    public async Task GetByOrderIdAsync_OrderHasReservations_ReturnsOnlyThatOrdersReservationsOrderedByProduct()
    {
        SeedPools(new InventoryPool(1, 10), new InventoryPool(2, 10));
        await new InventoryReservationRepository(CreateContext()).ReserveAsync(
            [new InventoryReservation(100, 2, 1), new InventoryReservation(100, 1, 1)]);
        await new InventoryReservationRepository(CreateContext()).ReserveAsync([new InventoryReservation(101, 1, 1)]);

        var result = await new InventoryReservationRepository(CreateContext()).GetByOrderIdAsync(100);

        Assert.Equal([1, 2], result.Select(r => r.ProductId));
        Assert.All(result, r => Assert.Equal(100, r.OrderId));
    }

    [Fact]
    public async Task GetByOrderIdAsync_NoReservationsForOrder_ReturnsEmpty()
    {
        var result = await new InventoryReservationRepository(CreateContext()).GetByOrderIdAsync(999);

        Assert.Empty(result);
    }

    [Fact]
    public async Task ReserveAsync_SufficientInventory_DecrementsPoolsAndPersistsReservations()
    {
        SeedPools(new InventoryPool(1, 10), new InventoryPool(2, 5));

        await new InventoryReservationRepository(CreateContext()).ReserveAsync(
            [new InventoryReservation(100, 1, 4), new InventoryReservation(100, 2, 5)]);

        var available = AvailableByProduct();
        Assert.Equal(6, available[1]);
        Assert.Equal(0, available[2]);
        Assert.Equal(2, ReservationCount());
    }

    [Fact]
    public async Task ReserveAsync_InsufficientInventoryForOneProduct_ThrowsAndChangesNothing()
    {
        SeedPools(new InventoryPool(1, 10), new InventoryPool(2, 2));

        var ex = await Assert.ThrowsAsync<InsufficientInventoryException>(() =>
            new InventoryReservationRepository(CreateContext()).ReserveAsync(
                [new InventoryReservation(100, 1, 4), new InventoryReservation(100, 2, 3)]));

        Assert.Equal(2, ex.ProductId);
        Assert.Equal(3, ex.RequestedQuantity);
        var available = AvailableByProduct();
        Assert.Equal(10, available[1]);
        Assert.Equal(2, available[2]);
        Assert.Equal(0, ReservationCount());
    }

    [Fact]
    public async Task ReserveAsync_NoInventoryPoolForProduct_ThrowsAndChangesNothing()
    {
        SeedPools(new InventoryPool(1, 10));

        var ex = await Assert.ThrowsAsync<InsufficientInventoryException>(() =>
            new InventoryReservationRepository(CreateContext()).ReserveAsync(
                [new InventoryReservation(100, 1, 1), new InventoryReservation(100, 99, 1)]));

        Assert.Equal(99, ex.ProductId);
        Assert.Equal(10, AvailableByProduct()[1]);
        Assert.Equal(0, ReservationCount());
    }

    [Fact]
    public async Task ReserveAsync_SecondReservationExceedsRemainingInventory_Throws()
    {
        SeedPools(new InventoryPool(1, 5));

        await new InventoryReservationRepository(CreateContext()).ReserveAsync([new InventoryReservation(100, 1, 3)]);

        var ex = await Assert.ThrowsAsync<InsufficientInventoryException>(() =>
            new InventoryReservationRepository(CreateContext()).ReserveAsync([new InventoryReservation(101, 1, 3)]));

        Assert.Equal(3, ex.RequestedQuantity);
        Assert.Equal(2, AvailableByProduct()[1]);
        Assert.Equal(1, ReservationCount());
    }

    [Fact]
    public async Task ReserveAsync_ReservationInsertFails_RollsBackInventoryDecrement()
    {
        SeedPools(new InventoryPool(1, 10));
        await new InventoryReservationRepository(CreateContext()).ReserveAsync([new InventoryReservation(100, 1, 2)]);

        // Same (OrderId, ProductId) violates the unique index after the decrement has already run.
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new InventoryReservationRepository(CreateContext()).ReserveAsync([new InventoryReservation(100, 1, 2)]));

        Assert.Equal(8, AvailableByProduct()[1]);
        Assert.Equal(1, ReservationCount());
    }
}
