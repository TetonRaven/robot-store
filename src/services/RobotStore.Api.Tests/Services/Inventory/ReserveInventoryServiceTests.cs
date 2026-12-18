using Moq;

using RobotStore.Api.Data;
using RobotStore.Api.Domain.Inventory;
using RobotStore.Api.Exceptions;
using RobotStore.Api.Services.Inventory;

namespace RobotStore.Api.Tests.Services.Inventory;

public class ReserveInventoryServiceTests
{
    private readonly Mock<IInventoryReservationRepository> _repository = new();
    private readonly ReserveInventoryService _service;

    public ReserveInventoryServiceTests()
    {
        _service = new ReserveInventoryService(_repository.Object);
    }

    [Fact]
    public async Task ExecuteAsync_NoExistingReservation_PersistsReservationForEachProduct()
    {
        List<InventoryReservation> reserved = [];
        _repository
            .Setup(r => r.GetByOrderIdAsync(5))
            .ReturnsAsync([]);
        _repository
            .Setup(r => r.ReserveAsync(It.IsAny<IReadOnlyList<InventoryReservation>>()))
            .Callback<IReadOnlyList<InventoryReservation>>(items => reserved = items.ToList())
            .Returns(Task.CompletedTask);

        await _service.ExecuteAsync(5, [new ProductQuantity(7, 2), new ProductQuantity(8, 1)]);

        Assert.Equal(2, reserved.Count);
        Assert.All(reserved, r => Assert.Equal(5, r.OrderId));
        Assert.Equal([7, 8], reserved.Select(r => r.ProductId));
        Assert.Equal([2, 1], reserved.Select(r => r.Quantity));
        _repository.Verify(r => r.ReserveAsync(It.IsAny<IReadOnlyList<InventoryReservation>>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ExecuteAsync_OrderIdLessThanOne_ThrowsArgumentOutOfRangeException(int orderId)
    {
        var ex = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.ExecuteAsync(orderId, [new ProductQuantity(1, 1)]));

        Assert.Equal("orderId", ex.ParamName);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_NoProducts_ThrowsBusinessValidationException()
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.ExecuteAsync(1, []));

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_DuplicateProductIds_ThrowsBusinessValidationException()
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            _service.ExecuteAsync(1, [new ProductQuantity(7, 1), new ProductQuantity(7, 2)]));

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_ProductWithZeroQuantity_ThrowsArgumentOutOfRangeException()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.ExecuteAsync(1, [new ProductQuantity(7, 1), new ProductQuantity(8, 0)]));

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_ReservationAlreadyExistsForOrder_ThrowsReservationAlreadyExistsException()
    {
        _repository
            .Setup(r => r.GetByOrderIdAsync(5))
            .ReturnsAsync([new InventoryReservation(5, 7, 2)]);

        var ex = await Assert.ThrowsAsync<ReservationAlreadyExistsException>(() =>
            _service.ExecuteAsync(5, [new ProductQuantity(8, 1)]));

        Assert.Equal(5, ex.OrderId);
        Assert.Equal("orderId", ex.ParamName);
        _repository.Verify(r => r.ReserveAsync(It.IsAny<IReadOnlyList<InventoryReservation>>()), Times.Never);
    }
}
