using Support.Contracts.Enums;

namespace Support.Infrastructure.Entities;

public static class TicketStatusTransitions
{
    private static readonly IReadOnlyDictionary<TicketStatus, TicketStatus[]> AllowedTargets =
        new Dictionary<TicketStatus, TicketStatus[]>
        {
            [TicketStatus.New] = [TicketStatus.Assigned, TicketStatus.InProgress, TicketStatus.Resolved],
            [TicketStatus.Assigned] = [TicketStatus.Assigned, TicketStatus.InProgress, TicketStatus.Resolved],
            [TicketStatus.InProgress] = [TicketStatus.Assigned, TicketStatus.InProgress, TicketStatus.Resolved],
            [TicketStatus.Resolved] = [TicketStatus.InProgress, TicketStatus.Resolved]
        };

    public static bool IsAllowed(TicketStatus current, TicketStatus next) =>
        AllowedTargets.TryGetValue(current, out var allowed) && allowed.Contains(next);

    public static void EnsureValid(TicketStatus current, TicketStatus next)
    {
        if (!IsAllowed(current, next))
        {
            throw new InvalidOperationException(
                $"Invalid ticket status transition from '{current}' to '{next}'.");
        }
    }
}
