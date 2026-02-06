namespace OpcUa.Application.Configuration
{
    public class InfluxDbConfig
    {
        public string Url { get; set; }
        public string Token { get; set; }
        public string Org { get; set; }
        public string Bucket { get; set; }
    }
}