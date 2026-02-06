using System;

namespace OpcUa.Application.DTOs
{
    public class SubscriptionDto
    {
        public string SubscriptionId { get; set; } = string.Empty;

        public string Plant { get; set; } = string.Empty;
        public string Line { get; set; } = string.Empty;
        public string Machine { get; set; } = string.Empty;
        public string Sensor { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
