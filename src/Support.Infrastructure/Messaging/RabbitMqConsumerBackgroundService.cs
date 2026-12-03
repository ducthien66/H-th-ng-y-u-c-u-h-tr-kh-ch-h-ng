using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Support.Infrastructure.Messaging;

public abstract class RabbitMqConsumerBackgroundService<TMessage>(
    RabbitMqConnectionProvider connectionProvider,
    ILogger logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected abstract string QueueName { get; }

    protected abstract Task HandleMessageAsync(TMessage message, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!connectionProvider.IsEnabled)
        {
            logger.LogInformation("RabbitMQ consumer for queue {QueueName} is disabled.", QueueName);
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeLoopAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "RabbitMQ consumer error on queue {QueueName}. Retrying in 5 seconds...", QueueName);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ConsumeLoopAsync(CancellationToken stoppingToken)
    {
        var connection = await connectionProvider.GetConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await RabbitMqConnectionProvider.EnsureTopologyAsync(channel, stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        var channelClosedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        channel.ChannelShutdownAsync += (_, _) =>
        {
            channelClosedTcs.TrySetResult();
            return Task.CompletedTask;
        };

        consumer.ReceivedAsync += async (_, args) =>
        {
            try
            {
                var message = JsonSerializer.Deserialize<TMessage>(args.Body.Span, JsonOptions);
                if (message is null)
                {
                    logger.LogWarning("Received empty or invalid message on queue {QueueName}; discarding.", QueueName);
                    await channel.BasicAckAsync(args.DeliveryTag, multiple: false, stoppingToken);
                    return;
                }

                await HandleMessageAsync(message, stoppingToken);
                await channel.BasicAckAsync(args.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Host is shutting down; leave unacked so broker can redeliver.
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing message on queue {QueueName}. Requeueing.", QueueName);
                await channel.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("Listening for messages on RabbitMQ queue {QueueName}.", QueueName);

        using var reg = stoppingToken.Register(() => channelClosedTcs.TrySetResult());
        await channelClosedTcs.Task;
    }
}
