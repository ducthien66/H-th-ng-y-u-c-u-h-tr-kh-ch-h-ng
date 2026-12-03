using Support.Contracts.DTOs;
using Support.Infrastructure.Entities;

namespace Support.Infrastructure.Mapping;

public static class TicketMappings
{
    public static TicketDto ToDto(this SupportTicket ticket, bool includeHistories = false)
    {
        IReadOnlyList<TicketHistoryDto>? histories = null;
        if (includeHistories)
        {
            histories = ticket.Histories
                .OrderBy(h => h.ChangedAt)
                .Select(h => h.ToDto())
                .ToList();
        }

        return new TicketDto(
            ticket.Id,
            ticket.UserId,
            ticket.SenderName,
            ticket.Title,
            ticket.Content,
            ticket.Priority,
            ticket.Category,
            ticket.Status,
            ticket.AssignedGroup,
            ticket.Assignee,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            histories);
    }

    public static TicketHistoryDto ToDto(this TicketHistory history) =>
        new(
            history.Id,
            history.TicketId,
            history.OldStatus,
            history.NewStatus,
            history.OldAssignedGroup,
            history.NewAssignedGroup,
            history.OldAssignee,
            history.NewAssignee,
            history.ChangedBy,
            history.Note,
            history.ChangedAt);
}
