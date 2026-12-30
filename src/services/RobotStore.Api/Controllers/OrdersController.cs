using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Clients;
using RobotStore.Api.Metrics;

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
    private readonly ILogger<OrdersController> _logger;
    private readonly OrderMetrics _orderMetrics;

    public OrdersController(OrderApiClient orderApi, ILogger<OrdersController> logger, OrderMetrics orderMetrics)
    {
        _orderApi = orderApi;
        _logger = logger;
        _orderMetrics = orderMetrics;
    }

    // Passthrough: the Order API owns the order contract and validation, so the
    // request body and the resulting status, headers, and body are relayed unchanged.
    [HttpPost]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received order creation request; relaying it to the Order API.");
        _orderMetrics.OrderRequested();

        using var content = new StreamContent(Request.Body);
        content.Headers.ContentType = MediaTypeHeaderValue.TryParse(Request.ContentType, out var contentType)
            ? contentType
            : new MediaTypeHeaderValue("application/json");

        try
        {
            using var response = await _orderApi.CreateOrderAsync(content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var detail = await TryGetProblemDetailAsync(response, cancellationToken);

                _logger.LogError(
                    LogEvents.OrderCreationFailed,
                    "Order creation failed with status {StatusCode}. {Message}",
                    (int)response.StatusCode, detail);
            }

            return await RelayResponseAsync(response, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(
                LogEvents.OrderCreationFailed, 
                ex, 
                "Relaying the order creation request to the Order API failed.");

            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received request for order {OrderId}; relaying it to the Order API.", id);

        try
        {
            using var response = await _orderApi.GetOrderAsync(id, cancellationToken);

            return await RelayResponseAsync(response, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Relaying the request for order {OrderId} to the Order API failed.", id);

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

    private static async Task<string?> TryGetProblemDetailAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var content = response.Content;
        var mediaType = content.Headers.ContentType?.MediaType;

        if (!string.Equals(mediaType, "application/problem+json", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var body = await content.ReadAsByteArrayAsync(cancellationToken);

        if (body.Length == 0)
            return null;

        try
        {
            var problem = JsonSerializer.Deserialize<ProblemDetails>(body, JsonSerializerOptions.Web);

            return problem?.Detail;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
