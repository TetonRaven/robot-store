using Microsoft.AspNetCore.Mvc;

using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Exceptions;
using RobotStore.Order.Api.Services;

namespace RobotStore.Order.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderRepository _repository;
    private readonly IPlaceOrderService _placeOrderService;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        IOrderRepository repository,
        IPlaceOrderService placeOrderService,
        ILogger<OrdersController> logger)
    {
        _repository = repository;
        _placeOrderService = placeOrderService;
        _logger = logger;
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

    /// <summary>Places an order for a customer.</summary>
    /// <remarks>
    /// Failures are returned as problem details. Callers must branch on the <c>errorCode</c> extension
    /// (see <see cref="Models.ErrorCodes"/>), not on the title or detail text.
    /// <list type="bullet">
    /// <item>201: the order was placed. Its status is <c>Received</c> when inventory was reserved,
    /// or <c>HoldForInventory</c> when there was insufficient inventory.</item>
    /// <item>400, <c>InvalidOrder</c>: the customer or a product was not found, or the order has no products.</item>
    /// <item>502, <c>DownstreamServiceFailure</c>: the customer, product or inventory service failed. A failure
    /// reserving inventory occurs after the order is persisted, so the order may exist with status <c>Pending</c>.</item>
    /// </list>
    /// </remarks>
    [HttpPost]
    [ProducesResponseType<Models.Order>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<Models.Order>> Create(Models.Order order)
    {
        try
        {
            var created = await _placeOrderService.ExecuteAsync(
                order.CustomerId,
                order.Items.Select(i => new Domain.ProductQuantity(i.ProductId, i.Quantity)));

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToModel(created));
        }
        catch (BusinessValidationException ex)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid order",
                Detail = ex.Message
            };
            problem.Extensions["errorCode"] = Models.ErrorCodes.InvalidOrder;

            return BadRequest(problem);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Placing an order for customer {CustomerId} failed because a downstream service failed.", order.CustomerId);

            // The exception message can expose internal service details, so it is logged but not returned.
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status502BadGateway,
                Title = "Downstream service failure",
                Detail = "A service required to place the order failed."
            };
            problem.Extensions["errorCode"] = Models.ErrorCodes.DownstreamServiceFailure;

            return StatusCode(StatusCodes.Status502BadGateway, problem);
        }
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
            Domain.OrderStatus.Received => Models.OrderStatus.Received,
            Domain.OrderStatus.HoldForInventory => Models.OrderStatus.HoldForInventory,
            Domain.OrderStatus.Processing => Models.OrderStatus.Processing,
            Domain.OrderStatus.Shipped => Models.OrderStatus.Shipped,
            Domain.OrderStatus.Delivered => Models.OrderStatus.Delivered,
            Domain.OrderStatus.Cancelled => Models.OrderStatus.Cancelled,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }
}
