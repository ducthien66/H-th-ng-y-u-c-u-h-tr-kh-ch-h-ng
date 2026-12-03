using Support.Contracts.Enums;

namespace Support.Contracts.Events;

public sealed record TicketCreatedEvent(
    Guid TicketId,
    string UserId,
    string SenderName,
    string Title,
    string Content,
    TicketPriority Priority,
    string? Category,
    DateTimeOffset CreatedAt);

public sealed record TicketChangedEvent(
    Guid TicketId,
    string UserId,
    TicketStatus? OldStatus,
    TicketStatus NewStatus,
    string? OldAssignedGroup,
    string? NewAssignedGroup,
    string? OldAssignee,
    string? NewAssignee,
    string ChangedBy,
    string? Note,
    string EventType,
    DateTimeOffset OccurredAt);

public sealed record TicketNotificationMessage(
    Guid TicketId,
    string UserId,
    string EventType,
    TicketStatus Status,
    string? AssignedGroup,
    string? Assignee,
    string Summary,
    DateTimeOffset OccurredAt);
