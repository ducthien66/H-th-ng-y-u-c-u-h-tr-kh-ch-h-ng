using Microsoft.AspNetCore.Mvc;
using Support.Api.Services;
using Support.Contracts.DTOs;
using Support.Contracts.Enums;

namespace Support.Api.Controllers;

[ApiController]
public sealed class TicketsController(ITicketService ticketService) : ControllerBase
{
    [HttpPost("/tickets")]
    [ProducesResponseType(typeof(TicketDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketDto>> CreateTicket(
        [FromBody] CreateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var created = await ticketService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetTicketById), new { id = created.Id }, created);
    }

    [HttpGet("/tickets")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TicketDto>>> GetTickets(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] string? assignedGroup,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var tickets = await ticketService.GetAllAsync(status, priority, assignedGroup, page, pageSize, cancellationToken);
        return Ok(tickets);
    }

    [HttpGet("/tickets/{id:guid}")]
    [ProducesResponseType(typeof(TicketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDto>> GetTicketById(Guid id, CancellationToken cancellationToken)
    {
        var ticket = await ticketService.GetByIdAsync(id, cancellationToken);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    [HttpPatch("/tickets/{id:guid}/status")]
    [ProducesResponseType(typeof(TicketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketDto>> UpdateTicketStatus(
        Guid id,
        [FromBody] UpdateTicketStatusRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await ticketService.UpdateStatusAsync(id, request, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                title: "Invalid status transition",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("/users/{userId}/tickets")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TicketDto>>> GetUserTickets(
        string userId,
        [FromQuery] TicketStatus? status,
        CancellationToken cancellationToken)
    {
        var tickets = await ticketService.GetByUserIdAsync(userId, status, cancellationToken);
        return Ok(tickets);
    }
}
