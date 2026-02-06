using System.Threading;
using System.Threading.Tasks;
using OpcUa.Application.DTOs;
using OpcUa.Application.Interfaces;

namespace OpcUa.Application.Services
{
    public sealed class OpcSubscriptionBridge
    {
        private readonly IOpcClient _opcClient;
        private readonly IPubSubService _pubSub;

        public OpcSubscriptionBridge(
            IOpcClient opcClient,
            IPubSubService pubSub)
        {
            _opcClient = opcClient;
            _pubSub = pubSub;
        }

        public async Task SubscribeAsync(
            string plant,
            string line,
            string machine,
            string sensor,
            string nodeId,
            CancellationToken ct = default)
        {
            await _opcClient.SubscribeToNodeAsync(
                nodeId,
                async (node, value) =>
                {
                    var reading = new SensorReadingDto
                    {
                        Plant = plant,
                        Line = line,
                        Machine = machine,
                        Sensor = sensor,
                        Value = value,
                        Timestamp = DateTime.UtcNow
                    };

                    await _pubSub.NotifySubscriptionsAsync(reading);
                },
                ct
            );
        }
    }
}
