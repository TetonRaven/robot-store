using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Exceptions;
using RobotStore.Api.Models.Inventory;
using RobotStore.Api.Services.Inventory;

using DomainProductQuantity = RobotStore.Api.Domain.Inventory.ProductQuantity;

namespace RobotStore.Api.Controllers;

[ApiController]
[Route("inventory/reservations")]
public class InventoryReservationsController : ControllerBase
{
    private readonly IReserveInventoryService _reserveInventory;

    public InventoryReservationsController(IReserveInventoryService reserveInventory)
    {
        _reserveInventory = reserveInventory;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reserve(OrderInventoryReservation request)
    {
        var products = request.Products.Select(p => new DomainProductQuantity(p.ProductId, p.Quantity));

        try
        {
            await _reserveInventory.ExecuteAsync(request.OrderId, products);
        }
        catch (InsufficientInventoryException ex)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Insufficient inventory",
                Detail = ex.Message
            };
            problem.Extensions["productId"] = ex.ProductId;
            problem.Extensions["requestedQuantity"] = ex.RequestedQuantity;

            return Conflict(problem);
        }
        catch (ReservationAlreadyExistsException ex)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Reservation already exists",
                Detail = ex.Message
            });
        }
        catch (Exception ex) when (ex is BusinessValidationException or ArgumentException)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid reservation request",
                Detail = ex.Message
            });
        }

        return NoContent();
    }
}
