using System.Collections.Generic;

namespace OpcUa.Domain.Entities
{
    public class Machine
    {
        public string? Name { get; set; }
        public List<Sensor> Sensors { get; set; } = new();
        public DateTime LastUpdate { get; set; }
    }
}