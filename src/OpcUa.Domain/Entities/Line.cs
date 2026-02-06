using System.Collections.Generic;

namespace OpcUa.Domain.Entities
{
    public class Line
    {
        
        public string? Name { get; set; }
        public List<Machine> Machines { get; set; } = new();
        public DateTime LastUpdate { get; set; }
    }
}