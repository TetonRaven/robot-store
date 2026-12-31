using System.Diagnostics.Metrics;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using Moq;

using RobotStore.Api.Clients;
using RobotStore.Api.Controllers;
using RobotStore.Api.Metrics;

namespace RobotStore.Api.Tests.Controllers;

public class OrdersControllerTests : IDisposable
{
    private const string OrderJson = """{"customerId":1,"items":[{"productId":1,"quantity":2,"unitPrice":10}]}""";

    private readonly Mock<ILogger<OrdersController>> _logger = new();
    private readonly ServiceProvider _metricsServices = new ServiceCollection().AddMetrics().BuildServiceProvider();
    private readonly IMeterFactory _meterFactory;

    public OrdersControllerTests()
    {
        _meterFactory = _metricsServices.GetRequiredService<IMeterFactory>();
    }

    public void Dispose() => _metricsServices.Dispose();

    private OrdersController CreateController(HttpMessageHandler handler, string body = OrderJson)
    {
        var client = new OrderApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://order.test/api/") });
        var httpContext = new DefaultHttpContext();
        httpContext.Request.ContentType = "application/json";
        httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));

        return new OrdersController(client, _logger.Object, new OrderMetrics(_meterFactory))
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    private void VerifyLogged(LogLevel level)
    {
        _logger.Verify(
            l => l.Log(
                level,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((_, _) => true),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Create_ValidRequest_ForwardsBodyToOrderApi()
    {
        const string orderJson = """{"customerId":1,"items":[{"productId":1,"quantity":2,"unitPrice":10}]}""";

        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Created));

        await CreateController(handler, orderJson).Create(CancellationToken.None);

        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("http://order.test/api/orders", handler.Request.RequestUri!.ToString());
        Assert.Equal(orderJson, handler.RequestBody);
        VerifyLogged(LogLevel.Information);
    }

    [Fact]
    public async Task Create_ValidRequest_RecordsOrderRequestedOnce()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Created));
        using var collector = new MetricCollector<long>(_meterFactory, "RobotStore.Orders", "robotstore.orders.requested");

        await CreateController(handler).Create(CancellationToken.None);

        var measurement = Assert.Single(collector.GetMeasurementSnapshot());
        Assert.Equal(1, measurement.Value);
    }

    [Fact]
    public async Task Create_OrderApiUnreachable_StillRecordsOrderRequested()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("connection refused"));
        using var collector = new MetricCollector<long>(_meterFactory, "RobotStore.Orders", "robotstore.orders.requested");

        await CreateController(handler).Create(CancellationToken.None);

        var measurement = Assert.Single(collector.GetMeasurementSnapshot());
        Assert.Equal(1, measurement.Value);
    }

    [Fact]
    public async Task Create_OrderApiReturnsCreated_RelaysStatusAndBody()
    {
        const string responseBody = """{"id":5}""";
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Created)
        {
            Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
        });

        var result = await CreateController(handler).Create(CancellationToken.None);

        var content = Assert.IsType<ContentResult>(result);
        Assert.Equal(StatusCodes.Status201Created, content.StatusCode);
        Assert.Equal(responseBody, content.Content);
        Assert.StartsWith("application/json", content.ContentType);
    }

    [Fact]
    public async Task Create_OrderApiReturnsValidationError_RelaysStatusAndBody()
    {
        const string responseBody = """{"title":"One or more validation errors occurred."}""";
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(responseBody, Encoding.UTF8, "application/problem+json")
        });

        var result = await CreateController(handler, "{}").Create(CancellationToken.None);

        var content = Assert.IsType<ContentResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, content.StatusCode);
        Assert.Equal(responseBody, content.Content);
    }

    [Fact]
    public async Task Create_OrderApiReturnsHeaders_RelaysResponseAndContentHeaders()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent("""{"id":5}""", Encoding.UTF8, "application/json")
            };
            response.Headers.Location = new Uri("http://order.test/api/orders/5");
            response.Headers.Add("X-Correlation-Id", "abc-123");
            response.Headers.Add("X-Multi", ["one", "two"]);
            response.Content.Headers.Add("X-Content-Header", "content-value");
            return response;
        });
        var controller = CreateController(handler);

        var result = await controller.Create(CancellationToken.None);

        Assert.IsType<ContentResult>(result);
        var headers = controller.Response.Headers;
        Assert.Equal("/api/orders/5", headers.Location.ToString());
        Assert.Equal("abc-123", headers["X-Correlation-Id"].ToString());
        Assert.Equal(new StringValues(["one", "two"]), headers["X-Multi"]);
        Assert.Equal("content-value", headers["X-Content-Header"].ToString());
    }

    [Fact]
    public async Task Create_OrderApiReturnsHopByHopAndBodyHeaders_DoesNotRelayThem()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent("""{"id":5}""", Encoding.UTF8, "application/json")
            };
            response.Headers.Add("Keep-Alive", "timeout=5");
            response.Headers.TransferEncodingChunked = true;
            response.Headers.Connection.Add("close");
            return response;
        });
        var controller = CreateController(handler);

        await controller.Create(CancellationToken.None);

        var headers = controller.Response.Headers;
        Assert.False(headers.ContainsKey("Keep-Alive"));
        Assert.False(headers.ContainsKey("Transfer-Encoding"));
        Assert.False(headers.ContainsKey("Connection"));
        Assert.False(headers.ContainsKey("Content-Length"));
        Assert.False(headers.ContainsKey("Content-Type"));
    }

    [Fact]
    public async Task Create_OrderApiReturnsAbsoluteLocation_RewritesToPathAndQuery()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.Created);
            response.Headers.Location = new Uri("http://order.test/api/orders/5?expand=items");
            return response;
        });
        var controller = CreateController(handler);

        await controller.Create(CancellationToken.None);

        Assert.Equal("/api/orders/5?expand=items", controller.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task Create_OrderApiReturnsRelativeLocation_RelaysUnchanged()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.Created);
            response.Headers.Location = new Uri("/api/orders/5", UriKind.Relative);
            return response;
        });
        var controller = CreateController(handler);

        await controller.Create(CancellationToken.None);

        Assert.Equal("/api/orders/5", controller.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task Create_OrderApiUnreachable_ReturnsBadGateway()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("connection refused"));

        var result = await CreateController(handler).Create(CancellationToken.None);

        var status = Assert.IsType<StatusCodeResult>(result);
        Assert.Equal(StatusCodes.Status502BadGateway, status.StatusCode);
        VerifyLogged(LogLevel.Error);
    }

    [Fact]
    public async Task GetById_ValidId_ForwardsGetToOrderApi()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));

        await CreateController(handler).GetById(5, CancellationToken.None);

        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal("http://order.test/api/orders/5", handler.Request.RequestUri!.ToString());
        VerifyLogged(LogLevel.Information);
    }

    [Fact]
    public async Task GetById_OrderExists_RelaysStatusAndBody()
    {
        const string responseBody = """{"id":5,"customerId":1,"status":"Received"}""";
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
        });

        var result = await CreateController(handler).GetById(5, CancellationToken.None);

        var content = Assert.IsType<ContentResult>(result);
        Assert.Equal(StatusCodes.Status200OK, content.StatusCode);
        Assert.Equal(responseBody, content.Content);
        Assert.StartsWith("application/json", content.ContentType);
    }

    [Fact]
    public async Task GetById_OrderNotFound_RelaysOrderApiNotFoundResponse()
    {
        const string responseBody = """{"title":"Not Found","status":404}""";
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent(responseBody, Encoding.UTF8, "application/problem+json")
        });

        var result = await CreateController(handler).GetById(5, CancellationToken.None);

        var content = Assert.IsType<ContentResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, content.StatusCode);
        Assert.Equal(responseBody, content.Content);
    }

    [Fact]
    public async Task GetById_OrderApiUnreachable_ReturnsBadGateway()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("connection refused"));

        var result = await CreateController(handler).GetById(5, CancellationToken.None);

        var status = Assert.IsType<StatusCodeResult>(result);
        Assert.Equal(StatusCodes.Status502BadGateway, status.StatusCode);
        VerifyLogged(LogLevel.Error);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        {
            _respond = respond;
        }

        public HttpRequestMessage? Request { get; private set; }
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return _respond(request);
        }
    }
}
