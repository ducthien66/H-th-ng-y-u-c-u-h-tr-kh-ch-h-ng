using Microsoft.AspNetCore.SignalR;
using Support.Contracts.Events;
using Support.NotificationService.Hubs;

namespace Support.NotificationService.Services;

public interface ITicketNotificationDispatcher
{
    Task DispatchAsync(TicketChangedEvent changedEvent, CancellationToken cancellationToken = default);
}

public sealed class SignalRTicketNotificationDispatcher(
    IHubContext<NotificationHub> hubContext,
    ILogger<SignalRTicketNotificationDispatcher> logger) : ITicketNotificationDispatcher
{
    public const string ClientMethodName = "TicketUpdated";

    public async Task DispatchAsync(TicketChangedEvent changedEvent, CancellationToken cancellationToken = default)
    {
        var summary = BuildSummary(changedEvent);
        var notification = new TicketNotificationMessage(
            changedEvent.TicketId,
            changedEvent.UserId,
            changedEvent.EventType,
            changedEvent.NewStatus,
            changedEvent.NewAssignedGroup,
            changedEvent.NewAssignee,
            summary,
            changedEvent.OccurredAt);

        string[] targetGroups =
        [
            NotificationHub.UserGroup(changedEvent.UserId),
            NotificationHub.TicketGroup(changedEvent.TicketId),
            NotificationHub.AllTicketsGroup
        ];

        await hubContext.Clients
            .Groups(targetGroups)
            .SendAsync(ClientMethodName, notification, cancellationToken);

        logger.LogInformation(
            "Dispatched realtime notification for ticket {TicketId} (User={UserId}, Status={Status}).",
            changedEvent.TicketId, changedEvent.UserId, changedEvent.NewStatus);
    }

    private static string BuildSummary(TicketChangedEvent evt)
    {
        var statusPart = evt.OldStatus == evt.NewStatus
            ? $"Status stays {evt.NewStatus}"
            : $"Status changed: {evt.OldStatus?.ToString() ?? "None"} -> {evt.NewStatus}";

        var assignmentPart = !string.IsNullOrWhiteSpace(evt.NewAssignedGroup)
            ? $" | Group: {evt.NewAssignedGroup} ({evt.NewAssignee ?? "unassigned"})"
            : string.Empty;

        return $"Ticket {evt.TicketId.ToString()[..8]}: {statusPart}{assignmentPart}";
    }
}
