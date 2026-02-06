namespace OpcUa.Application.Interfaces
{
    public interface IPollingService
    {
        void StartPolling();
        void StopPolling();
        bool IsRunning { get; }
    }
}