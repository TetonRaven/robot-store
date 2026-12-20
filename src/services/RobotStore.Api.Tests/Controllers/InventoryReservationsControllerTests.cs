using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

using RobotStore.Api.Controllers;
using RobotStore.Api.Exceptions;
using RobotStore.Api.Models.Inventory;
using RobotStore.Api.Services.Inventory;

using DomainProductQuantity = RobotStore.Api.Domain.Inventory.ProductQuantity;

namespace RobotStore.Api.Tests.Controllers;

public class InventoryReservationsControllerTests
{
    private readonly Mock<IReserveInventoryService> _service = new();
    private readonly InventoryReservationsController _controller;

    public InventoryReservationsControllerTests()
    {
        _controller = new InventoryReservationsController(_service.Object);
    }

    [Fact]
    public async Task Reserve_ValidRequest_PassesMappedProductsToServiceAndReturnsNoContent()
    {
        int? orderId = null;
        List<DomainProductQuantity>? products = null;
        _service
            .Setup(s => s.ExecuteAsync(It.IsAny<int>(), It.IsAny<IEnumerable<DomainProductQuantity>>()))
            .Callback<int, IEnumerable<DomainProductQuantity>>((id, items) =>
            {
                orderId = id;
                products = items.ToList();
            })
            .Returns(Task.CompletedTask);

        var request = new OrderInventoryReservation
        {
            OrderId = 5,
            Products = [new ProductQuantity { ProductId = 7, Quantity = 2 }, new ProductQuantity { ProductId = 8, Quantity = 1 }]
        };

        var result = await _controller.Reserve(request);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(5, orderId);
        Assert.Equal([7, 8], products!.Select(p => p.ProductId));
        Assert.Equal([2, 1], products!.Select(p => p.Quantity));
    }

    [Fact]
    public async Task Reserve_InsufficientInventory_ReturnsConflictWithProductDetails()
    {
        _service
            .Setup(s => s.ExecuteAsync(It.IsAny<int>(), It.IsAny<IEnumerable<DomainProductQuantity>>()))
            .ThrowsAsync(new InsufficientInventoryException(7, 2));

        var request = new OrderInventoryReservation
        {
            OrderId = 5,
            Products = [new ProductQuantity { ProductId = 7, Quantity = 2 }, new ProductQuantity { ProductId = 8, Quantity = 1 }]
        };

        var result = await _controller.Reserve(request);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal(7, problem.Extensions["productId"]);
        Assert.Equal(2, problem.Extensions["requestedQuantity"]);
        Assert.Equal("InsufficientInventory", problem.Extensions["errorCode"]);
    }

    [Fact]
    public async Task Reserve_ReservationAlreadyExists_ReturnsConflict()
    {
        _service
            .Setup(s => s.ExecuteAsync(It.IsAny<int>(), It.IsAny<IEnumerable<DomainProductQuantity>>()))
            .ThrowsAsync(new ReservationAlreadyExistsException(5));

        var request = new OrderInventoryReservation
        {
            OrderId = 5,
            Products = [new ProductQuantity { ProductId = 7, Quantity = 2 }, new ProductQuantity { ProductId = 8, Quantity = 1 }]
        };

        var result = await _controller.Reserve(request);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal("InventoryReservationAlreadyExists", problem.Extensions["errorCode"]);
    }

    [Fact]
    public async Task Reserve_BusinessValidationFailure_ReturnsBadRequest()
    {
        _service
            .Setup(s => s.ExecuteAsync(It.IsAny<int>(), It.IsAny<IEnumerable<DomainProductQuantity>>()))
            .ThrowsAsync(new BusinessValidationException("At least one product is required."));

        var request = new OrderInventoryReservation
        {
            OrderId = 5,
            Products = [new ProductQuantity { ProductId = 7, Quantity = 2 }, new ProductQuantity { ProductId = 8, Quantity = 1 }]
        };

        var result = await _controller.Reserve(request);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(badRequest.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
        Assert.Equal("InvalidInventoryReservation", problem.Extensions["errorCode"]);
    }

    [Fact]
    public async Task Reserve_InvalidArgument_ReturnsBadRequest()
    {
        _service
            .Setup(s => s.ExecuteAsync(It.IsAny<int>(), It.IsAny<IEnumerable<DomainProductQuantity>>()))
            .ThrowsAsync(new ArgumentOutOfRangeException("orderId"));

        var request = new OrderInventoryReservation
        {
            OrderId = 0,
            Products = [new ProductQuantity { ProductId = 7, Quantity = 2 }, new ProductQuantity { ProductId = 8, Quantity = 1 }]
        };

        var result = await _controller.Reserve(request);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(badRequest.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
        Assert.Equal("InvalidInventoryReservation", problem.Extensions["errorCode"]);
    }
}
