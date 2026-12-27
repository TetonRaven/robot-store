using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Providers;
using RobotStore.Order.Api.Security;
using RobotStore.Order.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.Configure(options =>
{
    options.ActivityTrackingOptions =
        ActivityTrackingOptions.TraceId |
        ActivityTrackingOptions.SpanId |
        ActivityTrackingOptions.ParentId;
});

var otel = builder.Configuration.GetSection("OpenTelemetry");
// TODO: Added null check to make CI build migrations happy. Investigate IDesignTimeDbContextFactory as alternative.
if (otel["ServiceName"] != null)
{
    builder.Logging.AddOpenTelemetry(options =>
    {
        options.IncludeFormattedMessage = true;
        options.IncludeScopes = true;

        options.SetResourceBuilder(
            ResourceBuilder.CreateDefault()
                .AddService(otel["ServiceName"])
                .AddAttributes(new Dictionary<string, object>
                {
                    ["deployment_environment_name"] = builder.Environment.EnvironmentName
                }));

        options.AddOtlpExporter(exporter =>
        {
            exporter.Endpoint = new Uri(otel["Endpoint"]!);
            exporter.Headers = otel["Headers"];
            exporter.Protocol = otel.GetValue<OtlpExportProtocol>("Protocol");
        });
    });
}

// Add services to the container.

var authenticationEnabled = builder.AddApiAuthentication();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<OrderContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("RobotStoreOrder"), sql =>
    {
        sql.EnableRetryOnFailure(
            maxRetryCount: 10,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
    }));

void ConfigureRobotStoreApiClient(HttpClient client)
{
    var baseUrl = builder.Configuration["RobotStoreApi:BaseUrl"]
        ?? throw new InvalidOperationException("RobotStoreApi:BaseUrl is not configured.");
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
}

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IPlaceOrderService, PlaceOrderService>();
builder.Services.AddHttpClient<ICustomerProvider, ExternalCustomerProvider>(ConfigureRobotStoreApiClient)
    .AddServiceAuthentication(builder, "RobotStoreApi:Scope");
builder.Services.AddHttpClient<IProductProvider, ExternalProductProvider>(ConfigureRobotStoreApiClient)
    .AddServiceAuthentication(builder, "RobotStoreApi:Scope");
builder.Services.AddHttpClient<IInventoryProvider, ExternalInventoryProvider>(ConfigureRobotStoreApiClient)
    .AddServiceAuthentication(builder, "RobotStoreApi:Scope");

builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health").AllowAnonymous();

if (!authenticationEnabled)
{
    app.Logger.LogWarning("Authentication is not configured. API endpoints are not protected (Local environment only).");
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapGroup("/api")
    .MapControllers();

app.Run();
