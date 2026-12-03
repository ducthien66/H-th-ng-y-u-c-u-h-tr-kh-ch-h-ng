using System.Text.Json;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Support.Contracts.Events;
using Support.Contracts.Messaging;

namespace Support.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher(
    RabbitMqConnectionProvider connectionProvider,
    ILogger<RabbitMqEventPublisher> logger) : IEventPublisher
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task PublishTicketCreatedAsync(TicketCreatedEvent @event, CancellationToken cancellationToken = default) =>
        PublishAsync(RabbitMqTopology.TicketCreatedRoutingKey, @event, cancellationToken);

    public Task PublishTicketChangedAsync(TicketChangedEvent @event, CancellationToken cancellationToken = default) =>
        PublishAsync(RabbitMqTopology.TicketChangedRoutingKey, @event, cancellationToken);

    private async Task PublishAsync<TEvent>(
        string routingKey,
        TEvent @event,
        CancellationToken cancellationToken)
    {
        if (!connectionProvider.IsEnabled)
        {
            logger.LogDebug("RabbitMQ publishing is disabled; skipping {RoutingKey}.", routingKey);
            return;
        }

        var connection = await connectionProvider.GetConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await RabbitMqConnectionProvider.EnsureTopologyAsync(channel, cancellationToken);

        var payload = JsonSerializer.SerializeToUtf8Bytes(@event, JsonOptions);
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = Guid.NewGuid().ToString("N"),
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        };

        await channel.BasicPublishAsync(
            exchange: RabbitMqTopology.ExchangeName,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: properties,
            body: payload,
            cancellationToken: cancellationToken);

        logger.LogInformation("Published {EventType} to exchange {Exchange} with routing key {RoutingKey}.",
            typeof(TEvent).Name, RabbitMqTopology.ExchangeName, routingKey);
    }
}
