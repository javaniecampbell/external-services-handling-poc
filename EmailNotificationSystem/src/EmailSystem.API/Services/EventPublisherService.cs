using Azure.Messaging.ServiceBus;
using SharedServices.Email.Abstractions;
using System.Text.Json;

namespace EmailSystem.API.Services;

public class EventPublisherService : IEventPublisher, IDisposable
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _sender;
    private readonly ILogger<EventPublisherService> _logger;

    public EventPublisherService(ServiceBusClient client, IConfiguration configuration, ILogger<EventPublisherService> logger)
    {
        _client = client;
        _logger = logger;
        var queueName = configuration.GetConnectionString("EmailQueueName") ?? "email-queue";
        _sender = _client.CreateSender(queueName);
    }

    public async Task PublishAsync<T>(T eventData, string eventType, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var json = JsonSerializer.Serialize(eventData);
            var message = new ServiceBusMessage(json)
            {
                Subject = eventType,
                ContentType = "application/json"
            };

            await _sender.SendMessageAsync(message, cancellationToken);
            _logger.LogInformation("Published event {EventType} to service bus", eventType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType}", eventType);
            throw;
        }
    }

    public async Task PublishManyAsync<T>(IEnumerable<T> events, string eventType, CancellationToken cancellationToken = default) where T : class
    {
        var messages = events.Select(eventData =>
        {
            var json = JsonSerializer.Serialize(eventData);
            return new ServiceBusMessage(json)
            {
                Subject = eventType,
                ContentType = "application/json"
            };
        }).ToList();

        if (messages.Any())
        {
            await _sender.SendMessagesAsync(messages, cancellationToken);
            _logger.LogInformation("Published {Count} events of type {EventType} to service bus", messages.Count, eventType);
        }
    }

    public void Dispose()
    {
        _sender?.DisposeAsync().AsTask().Wait();
        _client?.DisposeAsync().AsTask().Wait();
    }
}
