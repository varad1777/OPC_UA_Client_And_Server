using Microsoft.Extensions.Logging;
using OpcUa.Application.DTOs;
using OpcUa.Application.Interfaces;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OpcUa.Application.Services
{
    public sealed class PubSubService : IPubSubService
    {
        private readonly ILogger<PubSubService> _logger;

        private readonly ConcurrentDictionary<string, SubscriptionInternal> _subscriptions
            = new();

        public PubSubService(ILogger<PubSubService> logger)
        {
            _logger = logger;
        }

        public int GetSubscriptionCount => _subscriptions.Count;

        public Task<SubscriptionDto> SubscribeToSensorAsync(
            string plant,
            string line,
            string machine,
            string sensor,
            Func<SensorReadingDto, Task> onDataReceived)
        {
            var subscriptionId = Guid.NewGuid().ToString();

            var internalSub = new SubscriptionInternal
            {
                SubscriptionId = subscriptionId,
                Plant = plant,
                Line = line,
                Machine = machine,
                Sensor = sensor,
                Callback = onDataReceived,
                CreatedAt = DateTime.UtcNow
            };

            _subscriptions.TryAdd(subscriptionId, internalSub);

            _logger.LogInformation(
                "Subscribed → {Plant}/{Line}/{Machine}/{Sensor} ({SubscriptionId})",
                plant, line, machine, sensor, subscriptionId);

            return Task.FromResult(new SubscriptionDto
            {
                SubscriptionId = subscriptionId,
                Plant = plant,
                Line = line,
                Machine = machine,
                Sensor = sensor,
                CreatedAt = internalSub.CreatedAt
            });
        }

        public Task UnsubscribeAsync(string subscriptionId)
        {
            if (_subscriptions.TryRemove(subscriptionId, out var sub))
            {
                _logger.LogInformation(
                    "Unsubscribed → {SubscriptionId} ({Sensor})",
                    subscriptionId, sub.Sensor);
                return Task.CompletedTask;
            }

            throw new KeyNotFoundException($"Subscription {subscriptionId} not found");
        }

        public List<SubscriptionDto> GetActiveSubscriptions()
        {
            return _subscriptions.Values
                .Select(s => new SubscriptionDto
                {
                    SubscriptionId = s.SubscriptionId,
                    Plant = s.Plant,
                    Line = s.Line,
                    Machine = s.Machine,
                    Sensor = s.Sensor,
                    CreatedAt = s.CreatedAt
                })
                .ToList();
        }

        public async Task NotifySubscriptionsAsync(SensorReadingDto reading)
        {
            var targets = _subscriptions.Values.Where(s =>
                s.Plant == reading.Plant &&
                s.Line == reading.Line &&
                s.Machine == reading.Machine &&
                s.Sensor == reading.Sensor);

            foreach (var sub in targets)
            {
                try
                {
                    await sub.Callback(reading);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Error notifying subscription {SubscriptionId}",
                        sub.SubscriptionId);
                }
            }
        }

        private sealed class SubscriptionInternal
        {
            public string SubscriptionId { get; set; } = string.Empty;
            public string Plant { get; set; } = string.Empty;
            public string Line { get; set; } = string.Empty;
            public string Machine { get; set; } = string.Empty;
            public string Sensor { get; set; } = string.Empty;
            public Func<SensorReadingDto, Task> Callback { get; set; } = null!;
            public DateTime CreatedAt { get; set; }
        }
    }
}
