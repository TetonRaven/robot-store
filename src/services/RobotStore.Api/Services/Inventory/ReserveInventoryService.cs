using RobotStore.Api.Data;
using RobotStore.Api.Domain.Inventory;
using RobotStore.Api.Exceptions;

namespace RobotStore.Api.Services.Inventory;

public class ReserveInventoryService : IReserveInventoryService
{
    private readonly IInventoryReservationRepository _repository;

    public ReserveInventoryService(IInventoryReservationRepository repository)
    {
        _repository = repository;
    }

    public async Task ExecuteAsync(int orderId, IEnumerable<ProductQuantity> products)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(orderId);
        ArgumentNullException.ThrowIfNull(products);

        var items = products.ToList();

        if (items.Count == 0)
        {
            throw new BusinessValidationException("At least one product is required.");
        }

        if (items.Select(p => p.ProductId).Distinct().Count() != items.Count)
        {
            throw new BusinessValidationException("Each product may only be reserved once per order.");
        }

        var reservations = items
            .Select(p => new InventoryReservation(orderId, p.ProductId, p.Quantity))
            .ToList();

        var existing = await _repository.GetByOrderIdAsync(orderId);
        if (existing.Count > 0)
        {
            throw new ReservationAlreadyExistsException(orderId);
        }

        await _repository.ReserveAsync(reservations);
    }
}
