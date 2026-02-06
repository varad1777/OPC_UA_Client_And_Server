using System;
using System.Collections.Generic;
using OpcUa.Domain.Enums;

namespace OpcUa.Application.DTOs
{
    public class SensorDto
    {
        public string Name { get; set; }
        public double? CurrentValue { get; set; }
        public string Unit { get; set; }
        public DateTime LastUpdate { get; set; }
        public string Status { get; set; }
        public string Mode { get; set; }
        public int PollingIntervalSeconds { get; set; }
    }

    public class MachineDto
    {
        public string Name { get; set; }
        public List<SensorDto> Sensors { get; set; } = new();
        public DateTime LastUpdate { get; set; }
    }

    public class LineDto
    {
        public string Name { get; set; }
        public List<MachineDto> Machines { get; set; } = new();
        public DateTime LastUpdate { get; set; }
    }

    public class PlantDto
    {
        public string Name { get; set; }
        public List<LineDto> Lines { get; set; } = new();
        public DateTime LastUpdate { get; set; }
    }

    public class HierarchyDto
    {
        public PlantDto PlantData { get; set; }
    }
}