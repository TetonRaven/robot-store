using Microsoft.AspNetCore.Mvc;

using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Services;

namespace RobotStore.Order.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderRepository _repository;
    private readonly IPlaceOrderService _placeOrderService;

    public OrdersController(IOrderRepository repository, IPlaceOrderService placeOrderService)
    {
        _repository = repository;
        _placeOrderService = placeOrderService;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Models.Order>> GetById(int id)
    {
        var order = await _repository.GetByIdAsync(id);

        if (order is null)
        {
            return NotFound();
        }

        var model = ToModel(order);
        
        return Ok(model);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Models.Order>>> Get()
    {
        var orders = await _repository.GetAllAsync();

        return Ok(orders.Select(ToModel));
    }    

    [HttpPost]
    public async Task<ActionResult<Models.Order>> Create(Models.Order order)
    {
        // todo: try/catch

        var created = await _placeOrderService.ExecuteAsync(
            order.CustomerId,
            order.Items.Select(i => new Domain.ProductQuantity(i.ProductId, i.Quantity)));

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToModel(created));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        return await _repository.DeleteAsync(id) ? NoContent() : NotFound();
    }

    private static Models.Order ToModel(Domain.Order order)
    {
        return new Models.Order
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            Status = ToModel(order.Status),
            CreatedAt = order.CreatedAt,
            Items = order.Items.Select(item => new Models.OrderItem
            {
                Id = item.Id,
                OrderId = item.OrderId,
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            }).ToList()
        };
    }

    private static Models.OrderStatus ToModel(Domain.OrderStatus status)
    {
        return status switch
        {
            Domain.OrderStatus.Pending => Models.OrderStatus.Pending,
            Domain.OrderStatus.Processing => Models.OrderStatus.Processing,
            Domain.OrderStatus.Shipped => Models.OrderStatus.Shipped,
            Domain.OrderStatus.Delivered => Models.OrderStatus.Delivered,
            Domain.OrderStatus.Cancelled => Models.OrderStatus.Cancelled,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }
}
