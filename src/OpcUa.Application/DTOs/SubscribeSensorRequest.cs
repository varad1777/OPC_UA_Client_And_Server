namespace OpcUa.Application.DTOs
{
    public class SubscribeSensorRequest
    {
        public string Plant { get; set; }
        public string Line { get; set; }
        public string Machine { get; set; }
        public string Sensor { get; set; }
        public string NodeId { get; set; }
    }
}