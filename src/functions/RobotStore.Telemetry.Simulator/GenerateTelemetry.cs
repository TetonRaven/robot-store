using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace RobotStore.Telemetry.Simulator;

public class GenerateTelemetry
{
    private readonly ILogger _logger;

    public GenerateTelemetry(ILoggerFactory loggerFactory)
    {
        _logger = loggerFactory.CreateLogger<GenerateTelemetry>();
    }

    [Function("GenerateTelemetry")]
    [EventHubOutput("robot-telemetry", Connection = "TelemetryEventHub")]
    public string Run([TimerTrigger("*/5 * * * * *")] TimerInfo myTimer)
    {
        var telemetry = new
        {
            RobotId = "RB-001",
            Timestamp = DateTimeOffset.UtcNow,
            Latitude = 39.82 + Random.Shared.NextDouble() * 0.01,
            Longitude = -105.03 + Random.Shared.NextDouble() * 0.01,
            BatteryLevel = Random.Shared.Next(0, 101)
        };

        return JsonSerializer.Serialize(telemetry);
    }
}