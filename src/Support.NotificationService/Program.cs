using System.Text.Json.Serialization;
using Support.Infrastructure;
using Support.NotificationService.Hubs;
using Support.NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .SetIsOriginAllowed(_ => true)
            .AllowCredentials());
});

builder.Services.AddSupportMessaging(builder.Configuration);
builder.Services.AddSingleton<ITicketNotificationDispatcher, SignalRTicketNotificationDispatcher>();
builder.Services.AddHostedService<NotificationConsumerService>();

var app = builder.Build();

app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Support.NotificationService" }));
app.MapHub<NotificationHub>(NotificationHub.HubRoute);

app.Run();

namespace Support.NotificationService
{
    public sealed class NotificationServiceEntryPoint;
}
