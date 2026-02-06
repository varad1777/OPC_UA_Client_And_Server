using System.Collections.Generic;

namespace OpcUa.Domain.Entities
{
    public class Plant
    {
        public string Name { get; set; }
        public List<Line> Lines { get; set; } = new();
        public DateTime LastUpdate { get; set; }
    }
}