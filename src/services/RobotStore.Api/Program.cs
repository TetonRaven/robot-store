using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using RobotStore.Api.Clients;
using RobotStore.Api.Data;
using RobotStore.Api.Metrics;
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
    ResourceBuilder CreateResourceBuilder() =>
        ResourceBuilder.CreateDefault()
            .AddService(otel["ServiceName"]!)
            .AddAttributes(new Dictionary<string, object>
            {
                ["deployment.environment.name"] =
                    builder.Environment.EnvironmentName
            });

    builder.Logging.AddOpenTelemetry(options =>
    {
        options.IncludeFormattedMessage = true;
        options.IncludeScopes = true;
        options.SetResourceBuilder(CreateResourceBuilder());
        options.AddOtlpExporter("logs", exporter =>
        {
            exporter.Endpoint = new Uri(otel["LogsEndpoint"]!);
            exporter.Headers = otel["Headers"];
            exporter.Protocol = otel.GetValue<OtlpExportProtocol>("Protocol");
        });
    });

    builder.Services.AddOpenTelemetry()
        .WithTracing(tracing => tracing
            .SetResourceBuilder(CreateResourceBuilder())
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSqlClientInstrumentation()
            .AddOtlpExporter("traces", exporter =>
            {
                exporter.Endpoint = new Uri(otel["TracesEndpoint"]!);
                exporter.Headers = otel["Headers"];
                exporter.Protocol = otel.GetValue<OtlpExportProtocol>("Protocol");
            })
        )
        .WithMetrics(metrics => metrics
            .SetResourceBuilder(CreateResourceBuilder())
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSqlClientInstrumentation()
            .AddMeter("System.Runtime")
            .AddMeter("RobotStore.Orders")
            .AddOtlpExporter("metrics", exporter =>
            {
                exporter.Endpoint = new Uri(otel["MetricsEndpoint"]!);
                exporter.Headers = otel["Headers"];
                exporter.Protocol = otel.GetValue<OtlpExportProtocol>("Protocol");
            })
        );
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
builder.Services.AddSingleton<OrderMetrics>();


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
