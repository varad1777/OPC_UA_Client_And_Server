using OpcUa.Domain.Enums;

namespace OpcUa.Domain.Entities
{
    public class Sensor
    {
        public string? Name { get; set; }
        public string NodeId { get; set; }
        public string Unit { get; set; }
        public DataReadMode Mode { get; set; }
        public int PollingIntervalSeconds { get; set; }
        public string? Description { get; set; }
        public double? CurrentValue { get; set; }
        public DateTime LastUpdate { get; set; }
        public string Status { get; set; }
    }
}