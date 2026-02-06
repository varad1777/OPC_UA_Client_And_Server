namespace OpcUa.Application.Configuration
{
    public class PubSubConfig
    {
        public bool Enabled { get; set; } = true;
        public int MaxSubscriptions { get; set; } = 100;
    }
}