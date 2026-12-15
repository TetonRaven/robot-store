using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Logs;
using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Providers;
using RobotStore.Order.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Logging
builder.Logging.Configure(options =>
{
    options.ActivityTrackingOptions =
        ActivityTrackingOptions.TraceId |
        ActivityTrackingOptions.SpanId |
        ActivityTrackingOptions.ParentId;
});

builder.Logging.AddOpenTelemetry(options =>
{
    options.IncludeFormattedMessage = true;
    options.IncludeScopes = true;
    options.AddOtlpExporter();
});

// Add services to the container.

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
builder.Services.AddHttpClient<ICustomerProvider, ExternalCustomerProvider>(ConfigureRobotStoreApiClient);
builder.Services.AddHttpClient<IProductProvider, ExternalProductProvider>(ConfigureRobotStoreApiClient);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapGroup("/api")
    .MapControllers();

app.Run();
