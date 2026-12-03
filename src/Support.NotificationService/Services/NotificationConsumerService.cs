using Support.Contracts.Events;
using Support.Contracts.Messaging;
using Support.Infrastructure.Messaging;

namespace Support.NotificationService.Services;

public sealed class NotificationConsumerService(
    RabbitMqConnectionProvider connectionProvider,
    ITicketNotificationDispatcher dispatcher,
    ILogger<NotificationConsumerService> logger)
    : RabbitMqConsumerBackgroundService<TicketChangedEvent>(connectionProvider, logger)
{
    protected override string QueueName => RabbitMqTopology.NotificationQueueName;

    protected override Task HandleMessageAsync(TicketChangedEvent message, CancellationToken cancellationToken) =>
        dispatcher.DispatchAsync(message, cancellationToken);
}
