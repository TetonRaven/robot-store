using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Clients;

namespace RobotStore.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController : ControllerBase
{
    // Hop-by-hop headers apply to a single connection and must not be relayed. Content-Length
    // and Content-Type are emitted by ContentResult/Kestrel for the body actually being sent.
    private static readonly HashSet<string> NotRelayedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Keep-Alive", "Proxy-Authenticate", "Proxy-Authorization", "TE", "Trailer",
        "Transfer-Encoding", "Upgrade", "Content-Length", "Content-Type"
    };

    private readonly OrderApiClient _orderApi;

    public OrdersController(OrderApiClient orderApi)
    {
        _orderApi = orderApi;
    }

    // Passthrough: the Order API owns the order contract and validation, so the
    // request body and the resulting status, headers, and body are relayed unchanged.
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

            return await RelayResponseAsync(response, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _orderApi.GetOrderAsync(id, cancellationToken);

            return await RelayResponseAsync(response, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    private async Task<ContentResult> RelayResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        foreach (var header in response.Headers.Concat(response.Content.Headers))
        {
            if (NotRelayedHeaders.Contains(header.Key))
            {
                continue;
            }

            if (header.Key.Equals("Location", StringComparison.OrdinalIgnoreCase)
                && response.Headers.Location is { IsAbsoluteUri: true } location)
            {
                Response.Headers.Location = location.PathAndQuery;
                continue;
            }

            Response.Headers.Append(header.Key, header.Value.ToArray());
        }

        return new ContentResult
        {
            StatusCode = (int)response.StatusCode,
            ContentType = response.Content.Headers.ContentType?.ToString(),
            Content = await response.Content.ReadAsStringAsync(cancellationToken)
        };
    }
}
