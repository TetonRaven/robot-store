using Microsoft.AspNetCore.Mvc;

using RobotStore.Order.Api.Models;
using RobotStore.Order.Api.Data;

namespace RobotStore.Order.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderRepository _repository;

    public OrdersController(IOrderRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<IEnumerable<Models.Order>> GetAll()
    {
        return await _repository.GetAllAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Models.Order>> Get(int id)
    {
        var order = await _repository.GetByIdAsync(id);

        return order is null ? NotFound() : order;
    }

    [HttpPost]
    public async Task<ActionResult<Models.Order>> Create(Models.Order order)
    {
        // Server-controlled fields are never taken from the client.
        order.Id = 0;
        order.Status = OrderStatus.Pending;
        order.CreatedAt = DateTimeOffset.UtcNow;
        foreach (var item in order.Items)
        {
            item.Id = 0;
            item.OrderId = 0;
        }

        // Get customer by id
        // Get products by id
        // Process
            // Verify customer and product ids
            // Calculate price
        // Persist
        // Notify inventory

        var created = await _repository.AddAsync(order);
        
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Models.Order order)
    {
        return await _repository.UpdateAsync(id, order) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        return await _repository.DeleteAsync(id) ? NoContent() : NotFound();
    }
}
