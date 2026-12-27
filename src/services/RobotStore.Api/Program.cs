using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using RobotStore.Api.Clients;
using RobotStore.Api.Data;
using RobotStore.Api.Security;
using RobotStore.Api.Services.Inventory;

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
                .AddService(otel["ServiceName"] ?? builder.Environment.ApplicationName)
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
builder.AddAnonymousRateLimiting();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddDbContext<RobotStoreContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("RobotStore"), sql =>
    {
        sql.EnableRetryOnFailure(
            maxRetryCount: 10,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
    }));

builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IInventoryReservationRepository, InventoryReservationRepository>();
builder.Services.AddScoped<IReserveInventoryService, ReserveInventoryService>();

builder.Services.AddHttpClient<OrderApiClient>(client =>
{
    var baseUrl = builder.Configuration["OrderApi:BaseUrl"]
        ?? throw new InvalidOperationException("OrderApi:BaseUrl is not configured.");
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
}).AddServiceAuthentication(builder, "OrderApi:Scope");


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

app.UseCors();

app.UseAuthentication();

// After authentication, so authorized callers can be exempted from anonymous rate limits.
app.UseRateLimiter();

app.UseAuthorization();

app.MapGroup("/api")
    .MapControllers();

app.Run();
