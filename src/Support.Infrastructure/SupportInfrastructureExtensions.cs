using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Support.Infrastructure.Assignment;
using Support.Infrastructure.Messaging;
using Support.Infrastructure.Persistence;

namespace Support.Infrastructure;

public static class SupportInfrastructureExtensions
{
    public static IServiceCollection AddSupportPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<SupportDbContext>((sp, options) =>
        {
            var config = sp.GetService<IConfiguration>() ?? configuration;
            var connectionString = config.GetConnectionString("SupportDb")
                ?? "Data Source=support.db";
            options.UseSqlite(connectionString);
        });

        return services;
    }

    public static IServiceCollection AddSupportMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<RabbitMqOptions>()
            .Configure<IConfiguration>((options, config) =>
            {
                var section = (config ?? configuration).GetSection(RabbitMqOptions.SectionName);
                if (bool.TryParse(section[nameof(RabbitMqOptions.Enabled)], out var enabled))
                    options.Enabled = enabled;
                if (!string.IsNullOrWhiteSpace(section[nameof(RabbitMqOptions.HostName)]))
                    options.HostName = section[nameof(RabbitMqOptions.HostName)]!;
                if (int.TryParse(section[nameof(RabbitMqOptions.Port)], out var port))
                    options.Port = port;
                if (!string.IsNullOrWhiteSpace(section[nameof(RabbitMqOptions.UserName)]))
                    options.UserName = section[nameof(RabbitMqOptions.UserName)]!;
                if (!string.IsNullOrWhiteSpace(section[nameof(RabbitMqOptions.Password)]))
                    options.Password = section[nameof(RabbitMqOptions.Password)]!;
                if (!string.IsNullOrWhiteSpace(section[nameof(RabbitMqOptions.VirtualHost)]))
                    options.VirtualHost = section[nameof(RabbitMqOptions.VirtualHost)]!;
            });

        services.AddSingleton<RabbitMqConnectionProvider>();
        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();

        return services;
    }

    public static IServiceCollection AddSupportAssignmentEngine(this IServiceCollection services)
    {
        services.AddSingleton<ITicketAssignmentRuleEngine, TicketAssignmentRuleEngine>();
        return services;
    }
}
