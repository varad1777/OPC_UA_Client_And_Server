using System.Collections.Generic;

namespace OpcUa.Application.Configuration
{
    public class HierarchyConfig
    {
        public string? Plant { get; set; }
        public List<LineConfig> Lines { get; set; } = new();
    }

    public class LineConfig
    {
        public string? Name { get; set; }
        public List<MachineConfig> Machines { get; set; } = new();
    }

    public class MachineConfig
    {
        public string Name { get; set; }
        public List<SensorConfig> Sensors { get; set; } = new();
    }

    public class SensorConfig
    {
        public string? Name { get; set; }
        public string NodeId { get; set; }
        public string Unit { get; set; }
        public string Mode { get; set; } = "Polling";
        public int PollingIntervalSeconds { get; set; }
        public string? Description { get; set; }
    }
}