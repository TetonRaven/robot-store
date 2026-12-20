using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc;

using RobotStore.Order.Api.Domain;
using RobotStore.Order.Api.Models;

namespace RobotStore.Order.Api.Providers;

public class ExternalInventoryProvider : IInventoryProvider
{
    // The inventory API reports insufficient inventory as a 409 whose problem details carry this error code.
    // Any other 409 (for example, reservation already exists) is an error here.
    private const string ErrorCodeKey = "errorCode";
    private const string InsufficientInventoryErrorCode = "InsufficientInventory";

    private readonly HttpClient _httpClient;

    public ExternalInventoryProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<bool> ReserveAsync(int orderId, IEnumerable<ProductQuantity> products, CancellationToken cancellationToken = default)
    {
        var request = new InventoryReservation
        {
            OrderId = orderId,
            Products = products
                .Select(p => new InventoryReservationProduct { ProductId = p.ProductId, Quantity = p.Quantity })
                .ToList()
        };

        using var response = await _httpClient.PostAsJsonAsync("inventory/reservations", request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Conflict && await IsInsufficientInventoryAsync(response, cancellationToken))
        {
            return false;
        }

        response.EnsureSuccessStatusCode();

        return true;
    }

    private static async Task<bool> IsInsufficientInventoryAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);

            return problem is not null
                && problem.Extensions.TryGetValue(ErrorCodeKey, out var errorCode)
                && errorCode?.ToString() == InsufficientInventoryErrorCode;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return false;
        }
    }
}
