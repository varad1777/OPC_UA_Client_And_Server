using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OpcUa.Application.DTOs;

namespace OpcUa.Application.Interfaces
{
    public interface IPubSubService
    {
        Task<SubscriptionDto> SubscribeToSensorAsync(
            string plant,
            string line,
            string machine,
            string sensor,
            Func<SensorReadingDto, Task> onDataReceived);

        Task UnsubscribeAsync(string subscriptionId);

        List<SubscriptionDto> GetActiveSubscriptions();

        Task NotifySubscriptionsAsync(SensorReadingDto reading);

        int GetSubscriptionCount { get; }
    }
}
