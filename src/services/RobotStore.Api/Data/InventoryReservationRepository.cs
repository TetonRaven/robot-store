using Microsoft.EntityFrameworkCore;

using RobotStore.Api.Domain.Inventory;
using RobotStore.Api.Exceptions;

namespace RobotStore.Api.Data;

public class InventoryReservationRepository : IInventoryReservationRepository
{
    private readonly RobotStoreContext _context;

    public InventoryReservationRepository(RobotStoreContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<InventoryReservation>> GetByOrderIdAsync(int orderId)
    {
        return await _context.InventoryReservations
            .AsNoTracking()
            .Where(r => r.OrderId == orderId)
            .OrderBy(r => r.ProductId)
            .ToListAsync();
    }

    public async Task ReserveAsync(IReadOnlyList<InventoryReservation> reservations)
    {
        // An explicit transaction must run inside the execution strategy because connection resiliency is enabled.
        var strategy = _context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Consistent lock order prevents deadlocks between concurrent reservations.
            foreach (var reservation in reservations.OrderBy(r => r.ProductId))
            {
                var quantity = reservation.Quantity;

                // The check and decrement are one statement, so concurrent requests cannot oversell.
                var updated = await _context.InventoryPools
                    .Where(p => p.ProductId == reservation.ProductId && p.AvailableQuantity >= quantity)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.AvailableQuantity, p => p.AvailableQuantity - quantity));

                if (updated == 0)
                {
                    throw new InsufficientInventoryException(reservation.ProductId, quantity);
                }
            }

            _context.InventoryReservations.AddRange(reservations);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        });
    }
}
