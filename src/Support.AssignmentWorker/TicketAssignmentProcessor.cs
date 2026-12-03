using Microsoft.EntityFrameworkCore;
using Support.Contracts.Enums;
using Support.Contracts.Events;
using Support.Infrastructure.Assignment;
using Support.Infrastructure.Messaging;
using Support.Infrastructure.Persistence;

namespace Support.AssignmentWorker;

public interface ITicketAssignmentProcessor
{
    Task ProcessAsync(TicketCreatedEvent createdEvent, CancellationToken cancellationToken = default);
}

public sealed class TicketAssignmentProcessor(
    SupportDbContext dbContext,
    ITicketAssignmentRuleEngine ruleEngine,
    IEventPublisher eventPublisher,
    ILogger<TicketAssignmentProcessor> logger) : ITicketAssignmentProcessor
{
    public async Task ProcessAsync(TicketCreatedEvent createdEvent, CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .Include(t => t.Histories)
            .FirstOrDefaultAsync(t => t.Id == createdEvent.TicketId, cancellationToken);

        if (ticket is null)
        {
            logger.LogWarning("Ticket {TicketId} not found in database; skipping assignment.", createdEvent.TicketId);
            return;
        }

        if (ticket.Status != TicketStatus.New || !string.IsNullOrWhiteSpace(ticket.AssignedGroup))
        {
            logger.LogInformation("Ticket {TicketId} already processed (Status={Status}, Group={Group}).",
                ticket.Id, ticket.Status, ticket.AssignedGroup);
            return;
        }

        var decision = ruleEngine.Decide(ticket.Title, ticket.Content, ticket.Priority, ticket.Category);
        var (history, changedEvent) = ticket.Assign(
            decision.AssignedGroup,
            decision.Assignee,
            changedBy: "AssignmentWorker",
            note: $"Auto-assigned via rule '{decision.MatchedRule}'.",
            now: DateTimeOffset.UtcNow);

        dbContext.TicketHistories.Add(history);
        await dbContext.SaveChangesAsync(cancellationToken);
        await eventPublisher.PublishTicketChangedAsync(changedEvent, cancellationToken);

        logger.LogInformation(
            "Assigned ticket {TicketId} to group '{Group}' / assignee '{Assignee}' via {Rule}.",
            ticket.Id, decision.AssignedGroup, decision.Assignee, decision.MatchedRule);
    }
}
