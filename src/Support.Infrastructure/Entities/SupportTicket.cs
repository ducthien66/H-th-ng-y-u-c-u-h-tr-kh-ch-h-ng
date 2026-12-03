using Support.Contracts.Enums;
using Support.Contracts.Events;

namespace Support.Infrastructure.Entities;

public sealed class SupportTicket
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public string? Category { get; set; }
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public string? AssignedGroup { get; set; }
    public string? Assignee { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public List<TicketHistory> Histories { get; set; } = [];

    public static SupportTicket Create(
        string userId,
        string? senderName,
        string title,
        string content,
        TicketPriority priority,
        string? category,
        DateTimeOffset now)
    {
        var ticketId = Guid.NewGuid();
        var effectiveSender = string.IsNullOrWhiteSpace(senderName) ? userId.Trim() : senderName.Trim();

        var ticket = new SupportTicket
        {
            Id = ticketId,
            UserId = userId.Trim(),
            SenderName = effectiveSender,
            Title = title.Trim(),
            Content = content.Trim(),
            Priority = priority,
            Category = string.IsNullOrWhiteSpace(category) ? null : category.Trim(),
            Status = TicketStatus.New,
            CreatedAt = now,
            UpdatedAt = now
        };

        ticket.Histories.Add(new TicketHistory
        {
            Id = Guid.NewGuid(),
            TicketId = ticketId,
            OldStatus = null,
            NewStatus = TicketStatus.New,
            ChangedBy = effectiveSender,
            Note = "Ticket created and queued for assignment.",
            ChangedAt = now
        });

        return ticket;
    }

    public (TicketHistory History, TicketChangedEvent Event) Assign(
        string assignedGroup,
        string assignee,
        string changedBy,
        string? note,
        DateTimeOffset now)
    {
        var nextStatus = Status == TicketStatus.New ? TicketStatus.Assigned : Status;
        return ApplyChange(
            nextStatus,
            assignedGroup,
            assignee,
            changedBy,
            note,
            eventType: "TicketAssigned",
            now);
    }

    public (TicketHistory History, TicketChangedEvent Event) ChangeStatus(
        TicketStatus newStatus,
        string? assignedGroup,
        string? assignee,
        string changedBy,
        string? note,
        DateTimeOffset now)
    {
        TicketStatusTransitions.EnsureValid(Status, newStatus);

        var targetGroup = string.IsNullOrWhiteSpace(assignedGroup) ? AssignedGroup : assignedGroup.Trim();
        var targetAssignee = string.IsNullOrWhiteSpace(assignee) ? Assignee : assignee.Trim();

        var eventType = Status != newStatus
            ? "TicketStatusChanged"
            : "TicketAssignmentUpdated";

        return ApplyChange(
            newStatus,
            targetGroup,
            targetAssignee,
            changedBy,
            note,
            eventType,
            now);
    }

    private (TicketHistory History, TicketChangedEvent Event) ApplyChange(
        TicketStatus nextStatus,
        string? nextGroup,
        string? nextAssignee,
        string changedBy,
        string? note,
        string eventType,
        DateTimeOffset now)
    {
        var oldStatus = Status;
        var oldGroup = AssignedGroup;
        var oldAssignee = Assignee;

        Status = nextStatus;
        AssignedGroup = nextGroup;
        Assignee = nextAssignee;
        UpdatedAt = now;

        var history = new TicketHistory
        {
            Id = Guid.NewGuid(),
            TicketId = Id,
            OldStatus = oldStatus,
            NewStatus = nextStatus,
            OldAssignedGroup = oldGroup,
            NewAssignedGroup = nextGroup,
            OldAssignee = oldAssignee,
            NewAssignee = nextAssignee,
            ChangedBy = string.IsNullOrWhiteSpace(changedBy) ? "System" : changedBy.Trim(),
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            ChangedAt = now
        };

        Histories.Add(history);

        var changedEvent = new TicketChangedEvent(
            TicketId: Id,
            UserId: UserId,
            OldStatus: oldStatus,
            NewStatus: nextStatus,
            OldAssignedGroup: oldGroup,
            NewAssignedGroup: nextGroup,
            OldAssignee: oldAssignee,
            NewAssignee: nextAssignee,
            ChangedBy: history.ChangedBy,
            Note: history.Note,
            EventType: eventType,
            OccurredAt: now);

        return (history, changedEvent);
    }
}
