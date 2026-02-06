using System;
using Microsoft.Extensions.Configuration;
using OpcUa.Application.Configuration;

namespace OpcUa.Infrastructure.Persistence
{
    public class ConfigurationLoader
    {
        public static HierarchyConfig LoadHierarchy(IConfiguration config)
        {
            return config.GetSection("Hierarchy").Get<HierarchyConfig>()
                ?? throw new InvalidOperationException("Hierarchy configuration not found");
        }

        public static OpcUaConfig LoadOpcUa(IConfiguration config)
        {
            return config.GetSection("OpcUa").Get<OpcUaConfig>()
                ?? throw new InvalidOperationException("OPC UA configuration not found");
        }

        public static InfluxDbConfig LoadInfluxDb(IConfiguration config)
        {
            return config.GetSection("InfluxDb").Get<InfluxDbConfig>()
                ?? throw new InvalidOperationException("InfluxDB configuration not found");
        }
    }
}