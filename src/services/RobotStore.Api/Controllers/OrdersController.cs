using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Clients;

namespace RobotStore.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController : ControllerBase
{
    private readonly OrderApiClient _orderApi;

    public OrdersController(OrderApiClient orderApi)
    {
        _orderApi = orderApi;
    }

    // Passthrough: the Order API owns the order contract and validation, so the
    // request body and the resulting status and body are relayed unchanged.
    [HttpPost]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        using var content = new StreamContent(Request.Body);
        content.Headers.ContentType = MediaTypeHeaderValue.TryParse(Request.ContentType, out var contentType)
            ? contentType
            : new MediaTypeHeaderValue("application/json");

        try
        {
            using var response = await _orderApi.CreateOrderAsync(content, cancellationToken);

            return new ContentResult
            {
                StatusCode = (int)response.StatusCode,
                ContentType = response.Content.Headers.ContentType?.ToString(),
                Content = await response.Content.ReadAsStringAsync(cancellationToken)
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }
}
