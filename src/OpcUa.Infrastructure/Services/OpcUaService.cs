using OpcUa.Application.Configuration;
using OpcUa.Application.Interfaces;
using OpcUa.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using InfluxDB.Client;
using OpcUa.Application.DTOs;

// using OpcUa.Infrastructure.OPC;
namespace OpcUa.Application.Services
{
    public class OpcUaService : IOpcUaService
    {
        private readonly IOpcClient _opcClient;
        private readonly HierarchyConfig _hierarchy;
        private readonly IConfiguration _configuration;
        private readonly ILogger<OpcUaService> _logger;

        public OpcUaService(
            IOpcClient opcClient,
            HierarchyConfig hierarchy,
            IConfiguration configuration,
            ILogger<OpcUaService> logger)
        {
            _opcClient = opcClient;
            _hierarchy = hierarchy;
            _configuration = configuration;
            _logger = logger;
        }


        public bool IsConnected => _opcClient?.IsConnected ?? false;


        public async Task InitializeAsync()
        {
            _logger.LogInformation("Initializing OPC UA Service...");
            
            try
            {
                // Get OPC UA server configuration
                var opcUaConfig = ConfigurationLoader.LoadOpcUa(_configuration);
                
                // Connect to OPC UA server
                await _opcClient.ConnectAsync(opcUaConfig.ServerUrl , CancellationToken.None);
                
                _logger.LogInformation("✓ Successfully connected to OPC UA server: {ServerUrl}", opcUaConfig.ServerUrl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize OPC UA Service");
                throw;
            }
        }

        public async Task<object?> ReadNodeAsync(string nodeId)
        {
            try
            {
                return await _opcClient.ReadNodeAsync(nodeId , CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read node {NodeId}", nodeId);
                throw;
            }
        }

        public async Task WriteNodeAsync(string nodeId, object value)
        {
            try
            {
               var success = await _opcClient.WriteNodeAsync(nodeId, value, CancellationToken.None);
                if (success)
                {
                    _logger.LogInformation("Successfully wrote value to node {NodeId}", nodeId);
                }
                else
                {
                    _logger.LogWarning("Failed to write value to node {NodeId}", nodeId);
                }
               }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write to node {NodeId}", nodeId);
                throw;
            }
        }

        public async Task<Dictionary<string, object?>> ReadMultipleNodesAsync(IEnumerable<string> nodeIds)
        {
            var results = new Dictionary<string, object?>();
            
            foreach (var nodeId in nodeIds)
            {
                try
                {
                    var value = await ReadNodeAsync(nodeId);
                    results[nodeId] = value;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to read node {NodeId}, skipping", nodeId);
                    results[nodeId] = null;
                }
            }
            
            return results;
        }

        public HierarchyConfig GetHierarchy()
        {
            return _hierarchy;
        }

        public async Task DisconnectAsync()
        {
            try
            {
                await _opcClient.DisconnectAsync();
                _logger.LogInformation("Disconnected from OPC UA server");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during disconnect");
            }
        }


public HierarchyConfig GetHierarchyConfig()
{
    return _hierarchy;
}

public async Task<HierarchyDto> GetHierarchySnapshotAsync()
{
    var plant = new PlantDto
    {
        Name = _hierarchy.Plant??"UnknownPlant",
        LastUpdate = DateTime.UtcNow,
        Lines = new List<LineDto>()
    };

    foreach (var line in _hierarchy.Lines)
    {
        var lineDto = new LineDto
        {
            Name = line.Name ?? "UnknownLine",
            LastUpdate = DateTime.UtcNow,
            Machines = new List<MachineDto>()
        };

        foreach (var machine in line.Machines)
        {
            var machineDto = new MachineDto
            {
                Name = machine.Name,
                LastUpdate = DateTime.UtcNow,
                Sensors = new List<SensorDto>()
            };

            foreach (var sensor in machine.Sensors)
            {
                object? value = null;

                // if (sensor.Mode == "Polling")
                // {
                // }
                    value = await _opcClient.ReadNodeAsync(sensor.NodeId);

                machineDto.Sensors.Add(new SensorDto
                {
                    Name = sensor.Name ?? "UnknownSensor",
                    Unit = sensor.Unit ?? string.Empty,
                    Mode = sensor.Mode ?? "Unknown",
                    PollingIntervalSeconds = sensor.PollingIntervalSeconds,
                    CurrentValue = value != null ? Convert.ToDouble(value) : 0.0,
                    Status = value != null ? "OK" : "NoData",
                    LastUpdate = DateTime.UtcNow
                });
            }

            lineDto.Machines.Add(machineDto);
        }

        plant.Lines.Add(lineDto);
    }

    return new HierarchyDto
    {
        PlantData = plant
    };
}


 public async Task<List<SensorReadingDto>> ReadAllSensorsAsync()
        {
            var readings = new List<SensorReadingDto>();

            foreach (var line in _hierarchy.Lines)
            {
                foreach (var machine in line.Machines)
                {
                    foreach (var sensor in machine.Sensors)
                    {
                        try
                        {
                            var value = await ReadNodeAsync(sensor.NodeId);
                            
                           readings.Add(new SensorReadingDto
                            {
                                Plant = _hierarchy.Plant ?? "UnknownPlant",
                                Line = line.Name ?? "UnknownLine",
                                Machine = machine.Name ?? "UnknownMachine",
                                SensorName = sensor.Name ?? "UnknownSensor",
                                Value = value != null ? Convert.ToDouble(value) : 0.0,
                                Unit = sensor.Unit ?? string.Empty,
                                Timestamp = DateTime.UtcNow,
                                Status = "OK",
                                ReadMode = sensor.Mode ?? "Unknown"
                            });
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to read sensor {Sensor}", sensor.Name);
                        }
                    }
                }
            }

            return readings;
        }



public async Task<SensorReadingDto?> ReadSensorAsync(string plant, string line, string machine, string sensorName)
        {
            var lineConfig = _hierarchy.Lines.FirstOrDefault(l => l.Name == line);
            if (lineConfig == null)
                return null;

            var machineConfig = lineConfig.Machines.FirstOrDefault(m => m.Name == machine);
            if (machineConfig == null)
                return null;

            var sensorConfig = machineConfig.Sensors.FirstOrDefault(s => s.Name == sensorName);
            if (sensorConfig == null)
                return null;

            try
            {
                var value = await ReadNodeAsync(sensorConfig.NodeId);
                
                return new SensorReadingDto
                {
                    Plant = _hierarchy.Plant??"UnknownPlant",
                    Line = line,
                    Machine = machine,
                    SensorName = sensorName,
                    Value = value != null ? Convert.ToDouble(value) : 0.0,
                    Unit = sensorConfig.Unit ?? string.Empty,
                    Timestamp = DateTime.UtcNow,
                    Status = "OK",
                    ReadMode = sensorConfig.Mode ?? "Unknown"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read sensor {Sensor}", sensorName);
                return null;
            }
        }

        public async Task<bool> WriteSensorAsync(string plant, string line, string machine, string sensorName, object value)
        {
            var lineConfig = _hierarchy.Lines.FirstOrDefault(l => l.Name == line);
            if (lineConfig == null)
                return false;

            var machineConfig = lineConfig.Machines.FirstOrDefault(m => m.Name == machine);
            if (machineConfig == null)
                return false;

            var sensorConfig = machineConfig.Sensors.FirstOrDefault(s => s.Name == sensorName);
            if (sensorConfig == null)
                return false;

            try
            {
                await WriteNodeAsync(sensorConfig.NodeId, value);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write sensor {Sensor}", sensorName);
                return false;
            }
        }




    }
}