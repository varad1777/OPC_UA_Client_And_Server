using System;

namespace OpcUa.Application.DTOs
{
    public class SensorReadingDto
    {
        public string Plant { get; set; } = string.Empty;
        public string Line { get; set; } = string.Empty;
        public string Machine { get; set; } = string.Empty;

        // 🔧 REQUIRED by Infrastructure
        public string SensorName { get; set; } = string.Empty;

        // Alias-friendly (Controller uses Sensor)
        public string Sensor
        {
            get => SensorName;
            set => SensorName = value;
        }

        public string NodeId { get; set; } = string.Empty;

        /// <summary>
        /// PubSub | Polling
        /// </summary>
        public string ReadMode { get; set; } = string.Empty;

        public object? Value { get; set; }
        public string? Unit { get; set; }

        /// <summary>
        /// OK | Bad | Disconnected | Stale
        /// </summary>
        public string Status { get; set; } = "OK";

        public int? PollingIntervalSeconds { get; set; }

        public DateTime Timestamp { get; set; }
    }
}
