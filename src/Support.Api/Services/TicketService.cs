using Microsoft.EntityFrameworkCore;
using Support.Contracts.DTOs;
using Support.Contracts.Enums;
using Support.Contracts.Events;
using Support.Infrastructure.Entities;
using Support.Infrastructure.Mapping;
using Support.Infrastructure.Messaging;
using Support.Infrastructure.Persistence;

namespace Support.Api.Services;

public sealed class TicketService(
    SupportDbContext dbContext,
    IEventPublisher eventPublisher,
    ILogger<TicketService> logger) : ITicketService
{
    public async Task<TicketDto> CreateAsync(CreateTicketRequest request, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var ticket = SupportTicket.Create(
            request.UserId,
            request.SenderName,
            request.Title,
            request.Content,
            request.Priority,
            request.Category,
            now);

        dbContext.Tickets.Add(ticket);
        await dbContext.SaveChangesAsync(cancellationToken);

        var createdEvent = new TicketCreatedEvent(
            ticket.Id,
            ticket.UserId,
            ticket.SenderName,
            ticket.Title,
            ticket.Content,
            ticket.Priority,
            ticket.Category,
            ticket.CreatedAt);

        await eventPublisher.PublishTicketCreatedAsync(createdEvent, cancellationToken);

        logger.LogInformation("Created ticket {TicketId} for user {UserId}.", ticket.Id, ticket.UserId);
        return ticket.ToDto(includeHistories: true);
    }

    public async Task<IReadOnlyList<TicketDto>> GetAllAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? assignedGroup,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 200);

        var query = dbContext.Tickets.AsNoTracking().AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(assignedGroup))
        {
            var groupFilter = assignedGroup.Trim();
            query = query.Where(t => t.AssignedGroup == groupFilter);
        }

        var tickets = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        return tickets.Select(t => t.ToDto()).ToList();
    }

    public async Task<TicketDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .AsNoTracking()
            .Include(t => t.Histories)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        return ticket?.ToDto(includeHistories: true);
    }

    public async Task<IReadOnlyList<TicketDto>> GetByUserIdAsync(
        string userId,
        TicketStatus? status,
        CancellationToken cancellationToken = default)
    {
        var trimmedUserId = userId.Trim();
        var query = dbContext.Tickets
            .AsNoTracking()
            .Where(t => t.UserId == trimmedUserId);

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        var tickets = await query
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        return tickets.Select(t => t.ToDto()).ToList();
    }

    public async Task<TicketDto?> UpdateStatusAsync(
        Guid id,
        UpdateTicketStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .Include(t => t.Histories)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (ticket is null)
        {
            return null;
        }

        var changedBy = string.IsNullOrWhiteSpace(request.ChangedBy)
            ? ticket.Assignee ?? "SupportAgent"
            : request.ChangedBy;

        var (history, changedEvent) = ticket.ChangeStatus(
            request.Status,
            request.AssignedGroup,
            request.Assignee,
            changedBy,
            request.Note,
            DateTimeOffset.UtcNow);

        dbContext.TicketHistories.Add(history);
        await dbContext.SaveChangesAsync(cancellationToken);
        await eventPublisher.PublishTicketChangedAsync(changedEvent, cancellationToken);

        logger.LogInformation(
            "Updated ticket {TicketId} status from {OldStatus} to {NewStatus}.",
            ticket.Id, history.OldStatus, history.NewStatus);

        return ticket.ToDto(includeHistories: true);
    }
}
