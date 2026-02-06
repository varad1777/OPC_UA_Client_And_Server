using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpcUa.Application.Configuration;
using OpcUa.Application.DTOs;
using OpcUa.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OpcUa.Application.Services
{
    public sealed class PollingService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly HierarchyConfig _hierarchy;
        private readonly ILogger<PollingService> _logger;
        private readonly PollingConfig _pollingConfig;

        // Track last poll time per sensor (NodeId as key)
        private readonly Dictionary<string, DateTime> _lastPollTimes = new();

        // Small tick interval for scheduler loop
        private static readonly TimeSpan SchedulerTick = TimeSpan.FromMilliseconds(500);

        public PollingService(
            IServiceScopeFactory scopeFactory,
            HierarchyConfig hierarchy,
            IConfiguration configuration,
            ILogger<PollingService> logger)
        {
            _scopeFactory = scopeFactory;
            _hierarchy = hierarchy;
            _logger = logger;

            _pollingConfig = configuration
                .GetSection("Polling")
                .Get<PollingConfig>() ?? new PollingConfig();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_pollingConfig.Enabled)
            {
                _logger.LogInformation("Polling Service is disabled by configuration");
                return;
            }

            _logger.LogInformation("🔄 Polling Service started");

            // Allow OPC UA client startup
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PollDueSensorsAsync(stoppingToken);
                    await Task.Delay(SchedulerTick, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unhandled polling loop error");
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }

            _logger.LogInformation("🛑 Polling Service stopped");
        }

        private async Task PollDueSensorsAsync(CancellationToken cancellationToken)
        {
            var sensors = GetPollingSensors();
            if (!sensors.Any())
                return;

            using var scope = _scopeFactory.CreateScope();
            var opcUaService = scope.ServiceProvider.GetRequiredService<IOpcUaService>();

            var now = DateTime.UtcNow;

            foreach (var sensor in sensors)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                _lastPollTimes.TryGetValue(sensor.NodeId, out var lastPollTime);

                if ((now - lastPollTime).TotalSeconds < sensor.PollingIntervalSeconds)
                    continue;

                try
                {
                    var value = await opcUaService.ReadNodeAsync(sensor.NodeId);
                    if (value == null)
                        continue;

                    _lastPollTimes[sensor.NodeId] = now;

                    var reading = new SensorReadingDto
                    {
                        Plant = sensor.Plant,
                        Line = sensor.Line,
                        Machine = sensor.Machine,
                        SensorName = sensor.Name,
                        Value = Convert.ToDouble(value),
                        Unit = sensor.Unit,
                        Timestamp = now,
                        Status = "OK",
                        ReadMode = "Polling"
                    };

                    _logger.LogInformation(
                        "📟 {Plant}/{Line}/{Machine}/{Sensor} = {Value} {Unit}",
                        reading.Plant,
                        reading.Line,
                        reading.Machine,
                        reading.SensorName,
                        reading.Value,
                        reading.Unit);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Polling failed for {Sensor} ({NodeId})",
                        sensor.Name,
                        sensor.NodeId);
                }
            }
        }

        private List<SensorInfo> GetPollingSensors()
        {
            var sensors = new List<SensorInfo>();

            foreach (var line in _hierarchy.Lines ?? Enumerable.Empty<LineConfig>())
            {
                foreach (var machine in line.Machines ?? Enumerable.Empty<MachineConfig>())
                {
                    foreach (var sensor in machine.Sensors ?? Enumerable.Empty<SensorConfig>())
                    {
                        if (!string.Equals(sensor.Mode, "Polling",
                            StringComparison.OrdinalIgnoreCase))
                            continue;

                        sensors.Add(new SensorInfo
                        {
                            Plant = _hierarchy.Plant ?? "UnknownPlant",
                            Line = line.Name ?? "UnknownLine",
                            Machine = machine.Name ?? "UnknownMachine",
                            Name = sensor.Name ?? "UnknownSensor",
                            NodeId = sensor.NodeId,
                            Unit = sensor.Unit ?? string.Empty,
                            PollingIntervalSeconds =
                                sensor.PollingIntervalSeconds > 0
                                    ? sensor.PollingIntervalSeconds
                                    : _pollingConfig.DefaultIntervalSeconds
                        });
                    }
                }
            }

            return sensors;
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Polling Service stopping...");
            await base.StopAsync(cancellationToken);
        }

        private sealed class SensorInfo
        {
            public string Plant { get; init; } = string.Empty;
            public string Line { get; init; } = string.Empty;
            public string Machine { get; init; } = string.Empty;
            public string Name { get; init; } = string.Empty;
            public string NodeId { get; init; } = string.Empty;
            public string Unit { get; init; } = string.Empty;
            public int PollingIntervalSeconds { get; init; }
        }
    }
}
