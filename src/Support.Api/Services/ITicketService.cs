using Support.Contracts.DTOs;
using Support.Contracts.Enums;

namespace Support.Api.Services;

public interface ITicketService
{
    Task<TicketDto> CreateAsync(CreateTicketRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TicketDto>> GetAllAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? assignedGroup,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<TicketDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TicketDto>> GetByUserIdAsync(
        string userId,
        TicketStatus? status,
        CancellationToken cancellationToken = default);
    Task<TicketDto?> UpdateStatusAsync(
        Guid id,
        UpdateTicketStatusRequest request,
        CancellationToken cancellationToken = default);
}
