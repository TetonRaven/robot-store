using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using RobotStore.Api.Clients;
using RobotStore.Api.Controllers;

namespace RobotStore.Api.Tests.Controllers;

public class OrdersControllerTests
{
    private const string OrderJson = """{"customerId":1,"items":[{"productId":1,"quantity":2,"unitPrice":10}]}""";

    private static OrdersController CreateController(HttpMessageHandler handler, string body = OrderJson)
    {
        var client = new OrderApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://order.test/api/") });
        var httpContext = new DefaultHttpContext();
        httpContext.Request.ContentType = "application/json";
        httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));

        return new OrdersController(client)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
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
    public async Task Create_OrderApiUnreachable_ReturnsBadGateway()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("connection refused"));

        var result = await CreateController(handler).Create(CancellationToken.None);

        var status = Assert.IsType<StatusCodeResult>(result);
        Assert.Equal(StatusCodes.Status502BadGateway, status.StatusCode);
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
