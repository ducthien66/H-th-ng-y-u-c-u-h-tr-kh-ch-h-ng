using Support.Contracts.Enums;
using Support.Infrastructure.Entities;

namespace Support.Tests;

public sealed class TicketDomainTests
{
    [Fact]
    public void Create_SetsNewStatusAndInitialHistory()
    {
        var now = DateTimeOffset.UtcNow;
        var ticket = SupportTicket.Create("u1", "Alice", "Help", "Need help", TicketPriority.Medium, null, now);

        Assert.Equal(TicketStatus.New, ticket.Status);
        Assert.Single(ticket.Histories);
        Assert.Null(ticket.Histories[0].OldStatus);
        Assert.Equal(TicketStatus.New, ticket.Histories[0].NewStatus);
        Assert.Equal("Alice", ticket.Histories[0].ChangedBy);
    }

    [Fact]
    public void AssignAndChangeStatus_TracksFullHistory()
    {
        var t0 = DateTimeOffset.UtcNow;
        var ticket = SupportTicket.Create("u1", "Alice", "Login issue", "Cannot login", TicketPriority.High, null, t0);

        var (h1, evt1) = ticket.Assign("Identity & Security", "security-oncall", "AssignmentWorker", "Auto", t0.AddSeconds(1));
        Assert.Equal(TicketStatus.Assigned, ticket.Status);
        Assert.Equal("Identity & Security", h1.NewAssignedGroup);
        Assert.Equal("TicketAssigned", evt1.EventType);

        var (_, evt2) = ticket.ChangeStatus(TicketStatus.InProgress, null, null, "security-oncall", "Investigating", t0.AddSeconds(2));
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal("TicketStatusChanged", evt2.EventType);

        var (_, evt3) = ticket.ChangeStatus(TicketStatus.Resolved, null, null, "security-oncall", "Reset MFA", t0.AddSeconds(3));
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.Equal(TicketStatus.Resolved, evt3.NewStatus);
        Assert.Equal(4, ticket.Histories.Count);
    }

    [Theory]
    [InlineData(TicketStatus.Assigned, TicketStatus.New)]
    [InlineData(TicketStatus.InProgress, TicketStatus.New)]
    [InlineData(TicketStatus.Resolved, TicketStatus.New)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Assigned)]
    public void ChangeStatus_InvalidTransition_ThrowsInvalidOperationException(
        TicketStatus current,
        TicketStatus invalidNext)
    {
        var ticket = SupportTicket.Create("u1", "Alice", "Test", "Content", TicketPriority.Low, null, DateTimeOffset.UtcNow);
        ticket.Status = current;

        Assert.Throws<InvalidOperationException>(() =>
            ticket.ChangeStatus(invalidNext, null, null, "Agent", null, DateTimeOffset.UtcNow));
    }
}
