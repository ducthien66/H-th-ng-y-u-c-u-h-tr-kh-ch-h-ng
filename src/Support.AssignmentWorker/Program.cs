using Support.AssignmentWorker;
using Support.Infrastructure;
using Support.Infrastructure.Persistence;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSupportPersistence(builder.Configuration);
builder.Services.AddSupportMessaging(builder.Configuration);
builder.Services.AddSupportAssignmentEngine();
builder.Services.AddScoped<ITicketAssignmentProcessor, TicketAssignmentProcessor>();
builder.Services.AddHostedService<AssignmentConsumerService>();

var host = builder.Build();

await SupportDbInitializer.InitializeAsync(host.Services);

await host.RunAsync();
