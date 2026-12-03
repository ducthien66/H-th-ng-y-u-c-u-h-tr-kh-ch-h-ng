using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Support.Api;
using Support.AssignmentWorker;
using Support.Contracts.DTOs;
using Support.Contracts.Enums;
using Support.Contracts.Events;
using Support.Infrastructure;
using Support.Infrastructure.Assignment;
using Support.Infrastructure.Messaging;
using Support.Infrastructure.Persistence;
using Support.NotificationService;
using Support.NotificationService.Hubs;
using Support.NotificationService.Services;

namespace Support.Tests;

public sealed class EndToEndWorkflowIntegrationTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"support-test-{Guid.NewGuid():N}.db");
    private NotificationAppFactory _notificationFactory = null!;
    private SupportApiAppFactory _apiFactory = null!;
    private InMemoryBridgeEventPublisher _eventBridge = null!;

    public async Task InitializeAsync()
    {
        _notificationFactory = new NotificationAppFactory();
        _ = _notificationFactory.CreateClient();

        _eventBridge = new InMemoryBridgeEventPublisher(
            $"Data Source={_dbPath}",
            _notificationFactory.Services);

        _apiFactory = new SupportApiAppFactory($"Data Source={_dbPath}", _eventBridge);
    }

    public async Task DisposeAsync()
    {
        await _apiFactory.DisposeAsync();
        await _notificationFactory.DisposeAsync();

        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            var file = _dbPath + suffix;
            if (File.Exists(file))
            {
                try { File.Delete(file); } catch { /* best-effort cleanup */ }
            }
        }
    }

    [Fact]
    public async Task FullTicketLifecycle_CreatesAssignsUpdatesAndNotifiesRealtime()
    {
        var receivedNotifications = new ConcurrentQueue<TicketNotificationMessage>();
        var notificationSignal = new SemaphoreSlim(0);

        await using var hubConnection = new HubConnectionBuilder()
            .WithUrl(
                new Uri(_notificationFactory.Server.BaseAddress, $"{NotificationHub.HubRoute}?userId=user-e2e"),
                options =>
                {
                    options.HttpMessageHandlerFactory = _ => _notificationFactory.Server.CreateHandler();
                })
            .AddJsonProtocol(options =>
            {
                options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            })
            .Build();

        hubConnection.On<TicketNotificationMessage>(
            SignalRTicketNotificationDispatcher.ClientMethodName,
            msg =>
            {
                receivedNotifications.Enqueue(msg);
                notificationSignal.Release();
            });

        await hubConnection.StartAsync();

        var client = _apiFactory.CreateClient();

        // 1. POST /tickets -> creates ticket (New) -> triggers AssignmentWorker -> triggers SignalR Assigned notification
        var createRequest = new CreateTicketRequest(
            UserId: "user-e2e",
            SenderName: "Trần Thị B",
            Title: "Lỗi thanh toán đơn hàng",
            Content: "Bị trừ tiền nhưng hóa đơn chưa cập nhật",
            Priority: TicketPriority.High,
            Category: "Billing");

        var createResponse = await client.PostAsJsonAsync("/tickets", createRequest, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdTicket = await createResponse.Content.ReadFromJsonAsync<TicketDto>(JsonOptions);
        Assert.NotNull(createdTicket);
        Assert.Equal(TicketStatus.New, createdTicket.Status);

        Assert.True(await notificationSignal.WaitAsync(TimeSpan.FromSeconds(5)));

        // 2. GET /tickets/{id} -> verify Worker assigned group/assignee and recorded history
        var detail = await client.GetFromJsonAsync<TicketDto>($"/tickets/{createdTicket.Id}", JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal(TicketStatus.Assigned, detail.Status);
        Assert.Equal("Billing Support", detail.AssignedGroup);
        Assert.Equal("billing-lead", detail.Assignee);
        Assert.NotNull(detail.Histories);
        Assert.Equal(2, detail.Histories.Count);

        // 3. GET /tickets and GET /users/{userId}/tickets
        var allTickets = await client.GetFromJsonAsync<List<TicketDto>>("/tickets?status=Assigned", JsonOptions);
        Assert.NotNull(allTickets);
        Assert.Contains(allTickets, t => t.Id == createdTicket.Id);

        var userTickets = await client.GetFromJsonAsync<List<TicketDto>>("/users/user-e2e/tickets", JsonOptions);
        Assert.NotNull(userTickets);
        Assert.Single(userTickets);

        // 4. PATCH /tickets/{id}/status -> InProgress -> Resolved
        var inProgressRes = await client.PatchAsJsonAsync(
            $"/tickets/{createdTicket.Id}/status",
            new UpdateTicketStatusRequest(TicketStatus.InProgress, "billing-lead", Note: "Đang kiểm tra giao dịch"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.OK, inProgressRes.StatusCode);
        Assert.True(await notificationSignal.WaitAsync(TimeSpan.FromSeconds(5)));

        var resolvedRes = await client.PatchAsJsonAsync(
            $"/tickets/{createdTicket.Id}/status",
            new UpdateTicketStatusRequest(TicketStatus.Resolved, "billing-lead", Note: "Đã hoàn tiền thành công"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.OK, resolvedRes.StatusCode);
        Assert.True(await notificationSignal.WaitAsync(TimeSpan.FromSeconds(5)));

        var finalDetail = await client.GetFromJsonAsync<TicketDto>($"/tickets/{createdTicket.Id}", JsonOptions);
        Assert.NotNull(finalDetail);
        Assert.Equal(TicketStatus.Resolved, finalDetail.Status);
        Assert.Equal(4, finalDetail.Histories!.Count);
        Assert.Equal(
            [TicketStatus.New, TicketStatus.Assigned, TicketStatus.InProgress, TicketStatus.Resolved],
            finalDetail.Histories.Select(h => h.NewStatus).ToArray());

        // 5. Invalid transition Resolved -> New returns 400 BadRequest
        var invalidRes = await client.PatchAsJsonAsync(
            $"/tickets/{createdTicket.Id}/status",
            new UpdateTicketStatusRequest(TicketStatus.New, "user-e2e"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);

        // 6. Missing ticket returns 404 NotFound
        var missingRes = await client.GetAsync($"/tickets/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);

        // 7. Verify all 3 realtime notifications arrived via SignalR
        var statusesNotified = receivedNotifications.Select(n => n.Status).ToList();
        Assert.Equal([TicketStatus.Assigned, TicketStatus.InProgress, TicketStatus.Resolved], statusesNotified);
    }

    private sealed class SupportApiAppFactory(string connectionString, IEventPublisher eventPublisher)
        : WebApplicationFactory<SupportApiEntryPoint>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:SupportDb"] = connectionString,
                    ["RabbitMq:Enabled"] = "false"
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IEventPublisher>();
                services.AddSingleton(eventPublisher);
            });
        }
    }

    private sealed class NotificationAppFactory : WebApplicationFactory<NotificationServiceEntryPoint>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RabbitMq:Enabled"] = "false"
                });
            });
        }
    }

    private sealed class InMemoryBridgeEventPublisher(
        string connectionString,
        IServiceProvider notificationServices) : IEventPublisher
    {
        public async Task PublishTicketCreatedAsync(TicketCreatedEvent @event, CancellationToken cancellationToken = default)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSupportPersistence(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:SupportDb"] = connectionString
                })
                .Build());
            services.AddSupportAssignmentEngine();
            services.AddSingleton<IEventPublisher>(this);
            services.AddScoped<ITicketAssignmentProcessor, TicketAssignmentProcessor>();

            await using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<ITicketAssignmentProcessor>();
            await processor.ProcessAsync(@event, cancellationToken);
        }

        public async Task PublishTicketChangedAsync(TicketChangedEvent @event, CancellationToken cancellationToken = default)
        {
            var dispatcher = notificationServices.GetRequiredService<ITicketNotificationDispatcher>();
            await dispatcher.DispatchAsync(@event, cancellationToken);
        }
    }
}
