namespace OpcUa.Application.Configuration
{
    public class OpcUaConfig
    {
        public string ServerUrl { get; set; }
        public int ConnectTimeout { get; set; }
        public int KeepAliveInterval { get; set; }
    }
}