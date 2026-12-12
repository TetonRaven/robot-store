using Microsoft.AspNetCore.Mvc;
using Moq;
using RobotStore.Order.Api.Controllers;
using RobotStore.Order.Api.Models;
using RobotStore.Order.Api.Data;
using System.Data.Common;

namespace RobotStore.Order.Api.Tests.Controllers;

public class OrdersControllerTests
{
    private readonly Mock<IOrderRepository> _repository = new();
    private readonly OrdersController _controller;

    public OrdersControllerTests()
    {
        _controller = new OrdersController(_repository.Object);
    }

    [Fact]
    public async Task Get_OrderDoesNotExist_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync(42)).ReturnsAsync((Models.Order?)null);

        var result = await _controller.Get(42);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Get_OrderExists_ReturnsOrder()
    {
        var order = new Models.Order { Id = 7, CustomerId = 1 };
        _repository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(order);

        var result = await _controller.Get(7);

        Assert.Same(order, result.Value);
    }

    [Fact]
    public async Task Create_ClientSuppliesServerFields_IgnoresThemAndReturnsCreated()
    {
        _repository.Setup(r => r.AddAsync(It.IsAny<Models.Order>()))
            .ReturnsAsync((Models.Order o) => { o.Id = 5; return o; });
        var order = new Models.Order
        {
            Id = 99,
            CustomerId = 1,
            Status = OrderStatus.Shipped,
            Items = [
                new OrderItem 
                { 
                    Id = 98, 
                    OrderId = 99, 
                    ProductId = 1, 
                    Quantity = 2, 
                    UnitPrice = 10m 
                }
            ]
        };

        var result = await _controller.Create(order);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(5, created.RouteValues!["id"]);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.NotEqual(default, order.CreatedAt);
        Assert.Equal(0, order.Items[0].Id);
        Assert.Equal(0, order.Items[0].OrderId);
    }

    [Fact]
    public async Task Create_InputHasReadOnlyOrderFieldValues_ServiceValuesUsed()
    {
        Models.Order persistedOrder = default;
        _repository.Setup(r => r.AddAsync(It.IsAny<Models.Order>()))
            .Callback<Models.Order>(o => persistedOrder = o)
            .ReturnsAsync((Models.Order o) => { o.Id = 5; return o; });
        var order = new Models.Order
        {
            Id = 99,
            CustomerId = 1,
            Status = OrderStatus.Shipped,
            Items = [ new OrderItem { ProductId = 1, Quantity = 2 } ]
        };

        await _controller.Create(order);

        Assert.Equal(5, persistedOrder.Id);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.NotEqual(default, order.CreatedAt); // todo: test this
    }

    [Fact]
    public async Task Create_InputHasReadOnlyItemFieldValues_ServiceValuesUsed()
    {
        Models.Order persistedOrder = default;
        _repository.Setup(r => r.AddAsync(It.IsAny<Models.Order>()))
            .Callback<Models.Order>(o => persistedOrder = o)
            .ReturnsAsync((Models.Order o) => { return o; });
        var order = new Models.Order
        {
            CustomerId = 1,
            Items = [
                new OrderItem 
                { 
                    Id = 98, 
                    OrderId = 99, 
                    ProductId = 1, 
                    Quantity = 2, 
                    UnitPrice = 10m 
                }
            ]
        };

        await _controller.Create(order);

        Assert.Equal(0, persistedOrder.Items[0].Id);
        Assert.Equal(0, persistedOrder.Items[0].OrderId);
    }

    [Fact]
    public async Task Create_Success_ReturnsCreated()
    {
        _repository.Setup(r => r.AddAsync(It.IsAny<Models.Order>()))
            .ReturnsAsync((Models.Order o) => { o.Id = 5; return o; });
        var order = new Models.Order
        {
            CustomerId = 1,
            Items = [ new OrderItem { ProductId = 1, Quantity = 2 } ]
        };

        var result = await _controller.Create(order);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(5, created.RouteValues!["id"]);
    }

    [Fact]
    public async Task Update_OrderExists_ReturnsNoContent()
    {
        _repository.Setup(r => r.UpdateAsync(1, It.IsAny<Models.Order>())).ReturnsAsync(true);

        Assert.IsType<NoContentResult>(await _controller.Update(1, new Models.Order()));
    }

    [Fact]
    public async Task Update_OrderDoesNotExist_ReturnsNotFound()
    {
        _repository.Setup(r => r.UpdateAsync(1, It.IsAny<Models.Order>())).ReturnsAsync(false);

        Assert.IsType<NotFoundResult>(await _controller.Update(1, new Models.Order()));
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
