using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Exceptions;
using RobotStore.Api.Models;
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

    /// <summary>Reserves inventory for every product in an order.</summary>
    /// <remarks>
    /// Failures are returned as problem details. Callers must branch on the <c>errorCode</c> extension
    /// (see <see cref="ErrorCodes"/>), not on the title or detail text.
    /// <list type="bullet">
    /// <item>204: the inventory was reserved.</item>
    /// <item>400, <c>InvalidInventoryReservation</c>: the request is invalid.</item>
    /// <item>409, <c>InsufficientInventory</c>: a product's requested quantity exceeds available inventory.
    /// Also carries <c>productId</c> and <c>requestedQuantity</c>. Nothing is reserved.</item>
    /// <item>409, <c>InventoryReservationAlreadyExists</c>: inventory has already been reserved for the order.</item>
    /// </list>
    /// </remarks>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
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
            problem.Extensions["errorCode"] = ErrorCodes.InsufficientInventory;

            return Conflict(problem);
        }
        catch (ReservationAlreadyExistsException ex)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Reservation already exists",
                Detail = ex.Message
            };
            problem.Extensions["errorCode"] = ErrorCodes.InventoryReservationAlreadyExists;

            return Conflict(problem);
        }
        catch (Exception ex) when (ex is BusinessValidationException or ArgumentException)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid reservation request",
                Detail = ex.Message
            };
            problem.Extensions["errorCode"] = ErrorCodes.InvalidInventoryReservation;

            return BadRequest(problem);
        }

        return NoContent();
    }
}
