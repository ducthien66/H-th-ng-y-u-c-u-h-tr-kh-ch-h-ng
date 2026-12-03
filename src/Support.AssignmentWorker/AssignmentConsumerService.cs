using Support.Contracts.Events;
using Support.Contracts.Messaging;
using Support.Infrastructure.Messaging;

namespace Support.AssignmentWorker;

public sealed class AssignmentConsumerService(
    RabbitMqConnectionProvider connectionProvider,
    IServiceScopeFactory scopeFactory,
    ILogger<AssignmentConsumerService> logger)
    : RabbitMqConsumerBackgroundService<TicketCreatedEvent>(connectionProvider, logger)
{
    protected override string QueueName => RabbitMqTopology.AssignmentQueueName;

    protected override async Task HandleMessageAsync(TicketCreatedEvent message, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<ITicketAssignmentProcessor>();
        await processor.ProcessAsync(message, cancellationToken);
    }
}
