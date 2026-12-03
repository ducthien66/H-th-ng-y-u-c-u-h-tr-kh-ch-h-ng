using Support.Contracts.Events;

namespace Support.Infrastructure.Messaging;

public interface IEventPublisher
{
    Task PublishTicketCreatedAsync(TicketCreatedEvent @event, CancellationToken cancellationToken = default);
    Task PublishTicketChangedAsync(TicketChangedEvent @event, CancellationToken cancellationToken = default);
}
