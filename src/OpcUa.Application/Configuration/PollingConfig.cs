namespace OpcUa.Application.Configuration
{
    public class PollingConfig
    {
        public bool Enabled { get; set; } = true;
        public int DefaultIntervalSeconds { get; set; } = 5;
    }
}