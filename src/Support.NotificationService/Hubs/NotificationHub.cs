using Microsoft.AspNetCore.SignalR;

namespace Support.NotificationService.Hubs;

public sealed class NotificationHub : Hub
{
    public const string HubRoute = "/hubs/notifications";

    public override async Task OnConnectedAsync()
    {
        var userId = Context.GetHttpContext()?.Request.Query["userId"].ToString();
        if (!string.IsNullOrWhiteSpace(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
        }

        await base.OnConnectedAsync();
    }

    public Task SubscribeToUser(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
    }

    public Task SubscribeToTicket(Guid ticketId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, TicketGroup(ticketId));

    public Task SubscribeToAll() =>
        Groups.AddToGroupAsync(Context.ConnectionId, AllTicketsGroup);

    public static string UserGroup(string userId) => $"user:{userId.Trim()}";
    public static string TicketGroup(Guid ticketId) => $"ticket:{ticketId}";
    public const string AllTicketsGroup = "all-tickets";
}
