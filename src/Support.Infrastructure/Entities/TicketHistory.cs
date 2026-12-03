using Support.Contracts.Enums;

namespace Support.Infrastructure.Entities;

public sealed class TicketHistory
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public TicketStatus? OldStatus { get; set; }
    public TicketStatus NewStatus { get; set; }
    public string? OldAssignedGroup { get; set; }
    public string? NewAssignedGroup { get; set; }
    public string? OldAssignee { get; set; }
    public string? NewAssignee { get; set; }
    public string ChangedBy { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTimeOffset ChangedAt { get; set; }

    public SupportTicket? Ticket { get; set; }
}
