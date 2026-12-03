namespace Support.Contracts.Messaging;

public static class RabbitMqTopology
{
    public const string ExchangeName = "support.events";
    public const string TicketCreatedRoutingKey = "ticket.created";
    public const string TicketChangedRoutingKey = "ticket.changed";

    public const string AssignmentQueueName = "support.assignment.ticket-created";
    public const string NotificationQueueName = "support.notification.ticket-changed";
}
