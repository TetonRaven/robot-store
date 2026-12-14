using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using RobotStore.Order.Api.Controllers;
using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Domain;
using RobotStore.Order.Api.Services;

namespace RobotStore.Order.Api.Tests.Controllers;

public class OrdersControllerTests
{
    private readonly OrdersController _controller;
    private readonly Mock<IOrderRepository> _repository = new();
    private readonly Mock<IPlaceOrderService> _placeOrderService = new();

    public OrdersControllerTests()
    {
        _controller = new OrdersController(_repository.Object, _placeOrderService.Object);
    }

    [Fact]
    public async Task Get_OrderDoesNotExist_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync(42)).ReturnsAsync((Api.Domain.Order?)null);

        var result = await _controller.GetById(42);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetById_OrderExists_ReturnsOrder()
    {
        var order = new Api.Domain.Order(1, [new OrderItem(3, 2, 10m)]) { Id = 7};
        _repository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(order);

        var response = await _controller.GetById(7);

        var result = Assert.IsType<OkObjectResult>(response.Result);
        var model = Assert.IsType<Models.Order>(result.Value);
        Assert.Equal(7, model.Id);
        Assert.Equal(1, model.CustomerId);
        Assert.Equal(order.Status.ToString(), model.Status.ToString());
        Assert.Equal(order.CreatedAt, model.CreatedAt);
        var item = Assert.Single(model.Items);
        Assert.Equal(3, item.ProductId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(10m, item.UnitPrice);
    }

    [Fact]
    public async Task GetAll_ReturnsOrders()
    {
        var orders = new[] 
        { 
            new Api.Domain.Order(1, [new OrderItem(3, 2, 10m)]) { Id = 7 },
            new Api.Domain.Order(1, [new OrderItem(1, 1, 15m)]) { Id = 11 } 
        };
        _repository.Setup(r => r.GetAllAsync())
            .ReturnsAsync(orders);

        var response = await _controller.Get();

        var result = Assert.IsType<OkObjectResult>(response.Result);
        var models = Assert.IsType<IEnumerable<Models.Order>>(result.Value, exactMatch: false);
        Assert.NotNull(models);
        Assert.Equal(2, models.Count());
        Assert.Equal(7, models.ElementAt(0).Id);
        Assert.Equal(11, models.ElementAt(1).Id);
        Assert.Equal(1, models.ElementAt(0).CustomerId);
        Assert.Equal(orders[0].Status.ToString(), models.ElementAt(0).Status.ToString());
        Assert.Equal(orders[0].CreatedAt, models.ElementAt(0).CreatedAt);
        var item = Assert.Single(models.ElementAt(0).Items);
        Assert.Equal(3, item.ProductId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(10m, item.UnitPrice);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, Models.OrderStatus.Pending)]
    [InlineData(OrderStatus.Processing, Models.OrderStatus.Processing)]
    [InlineData(OrderStatus.Shipped, Models.OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered, Models.OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled, Models.OrderStatus.Cancelled)]
    public async Task Get_MapsStatus(OrderStatus domain, Models.OrderStatus expected)
    {
        var order = new Api.Domain.Order(1, [new OrderItem(3, 2, 10m)]) { Id = 7 };
        typeof(Api.Domain.Order).GetProperty(nameof(Api.Domain.Order.Status))!.SetValue(order, domain);
        _repository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(order);

        var response = await _controller.GetById(7);

        var result = Assert.IsType<OkObjectResult>(response.Result);
        var model = Assert.IsType<Models.Order>(result.Value);
        Assert.Equal(expected, model.Status);
    }

    [Fact]
    public async Task Create_ValidOrder_PlacesOrder()
    {
        int? placedCustomerId = null;
        IEnumerable<ProductQuantity> placedItems = null;
        _placeOrderService.Setup(s => s.ExecuteAsync(It.IsAny<int>(), It.IsAny<IEnumerable<ProductQuantity>>()))
            .Callback<int, IEnumerable<ProductQuantity>>((c, i) => { placedCustomerId = c; placedItems = i; })
            .ReturnsAsync(new Api.Domain.Order(1, [ new OrderItem(1, 2, 10m) ]) { Id = 5 });

        var order = new Models.Order
        {
            CustomerId = 1,
            Items = [ 
                new Models.OrderItem { ProductId = 1, Quantity = 2 },
                new Models.OrderItem { ProductId = 3, Quantity = 6 }
            ]
        };

        var result = await _controller.Create(order);

        _placeOrderService
            .Verify(s => s.ExecuteAsync(It.IsAny<int>(), It.IsAny<IEnumerable<ProductQuantity>>()), 
                Times.Once);
        Assert.Equal(1, placedCustomerId);
        var items = placedItems.ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal(1, items[0].ProductId);
        Assert.Equal(2, items[0].Quantity);
        Assert.Equal(3, items[1].ProductId);
        Assert.Equal(6, items[1].Quantity);
    }

    [Fact]
    public async Task Create_ValidOrder_ReturnsCreated()
    {
        _placeOrderService.Setup(s => s.ExecuteAsync(1, It.IsAny<IEnumerable<ProductQuantity>>()))
            .ReturnsAsync(new Api.Domain.Order(1, [ new OrderItem(1, 2, 10m) ]) { Id = 5 });

        var order = new Models.Order
        {
            CustomerId = 1,
            Items = [ new Models.OrderItem { ProductId = 1, Quantity = 2 } ]
        };

        var result = await _controller.Create(order);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(5, created.RouteValues!["id"]);
    }

    [Fact]
    public async Task Delete_OrderDoesNotExist_ReturnsNotFound()
    {
        _repository.Setup(r => r.DeleteAsync(1)).ReturnsAsync(false);

        Assert.IsType<NotFoundResult>(await _controller.Delete(1));
    }

    [Fact]
    public async Task Delete_OrderExists_ReturnsNoContent()
    {
        _repository.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        Assert.IsType<NoContentResult>(await _controller.Delete(1));
    }
}
