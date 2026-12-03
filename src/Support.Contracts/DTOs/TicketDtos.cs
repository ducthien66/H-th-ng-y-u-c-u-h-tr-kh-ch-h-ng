using System.ComponentModel.DataAnnotations;
using Support.Contracts.Enums;

namespace Support.Contracts.DTOs;

public sealed record CreateTicketRequest(
    [Required, MaxLength(100)] string UserId,
    [MaxLength(150)] string? SenderName,
    [Required, MaxLength(200)] string Title,
    [Required, MaxLength(4000)] string Content,
    TicketPriority Priority = TicketPriority.Medium,
    [MaxLength(100)] string? Category = null);

public sealed record UpdateTicketStatusRequest(
    [Required] TicketStatus Status,
    [MaxLength(150)] string? ChangedBy = null,
    [MaxLength(150)] string? Assignee = null,
    [MaxLength(150)] string? AssignedGroup = null,
    [MaxLength(1000)] string? Note = null);

public sealed record TicketHistoryDto(
    Guid Id,
    Guid TicketId,
    TicketStatus? OldStatus,
    TicketStatus NewStatus,
    string? OldAssignedGroup,
    string? NewAssignedGroup,
    string? OldAssignee,
    string? NewAssignee,
    string ChangedBy,
    string? Note,
    DateTimeOffset ChangedAt);

public sealed record TicketDto(
    Guid Id,
    string UserId,
    string SenderName,
    string Title,
    string Content,
    TicketPriority Priority,
    string? Category,
    TicketStatus Status,
    string? AssignedGroup,
    string? Assignee,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<TicketHistoryDto>? Histories = null);
