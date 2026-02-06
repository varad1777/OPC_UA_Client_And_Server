using OpcUa.Application.Configuration;
using OpcUa.Application.DTOs;

namespace OpcUa.Application.Interfaces
{
    public interface IOpcUaService
    {
          bool IsConnected { get; }
        Task InitializeAsync();
        Task<object?> ReadNodeAsync(string nodeId);
        Task WriteNodeAsync(string nodeId, object value);
        Task<Dictionary<string, object?>> ReadMultipleNodesAsync(IEnumerable<string> nodeIds);
        Task<List<SensorReadingDto>> ReadAllSensorsAsync();
        Task<SensorReadingDto?> ReadSensorAsync(string plant, string line, string machine, string sensorName);
        Task<bool> WriteSensorAsync(string plant, string line, string machine, string sensorName, object value);
        HierarchyConfig GetHierarchy();
        Task DisconnectAsync();
        HierarchyConfig GetHierarchyConfig();

    Task<HierarchyDto> GetHierarchySnapshotAsync();
    }
}