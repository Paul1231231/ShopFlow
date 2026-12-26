using System.Text;
using Microsoft.EntityFrameworkCore;
using Ordering.Infrastructure;
using RabbitMQ.Client;

namespace Ordering.API.Infrastructure;

public sealed class OutboxPublisherWorker(
    IServiceScopeFactory scopeFactory,
    IConnection rabbitConnection,
    ILogger<OutboxPublisherWorker> logger) : BackgroundService
{
    private const string QueueName = "order-created";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishPendingMessagesAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Outbox publish cycle failed; will retry shortly.");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task PublishPendingMessagesAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();

        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedOnUtc == null)
            .OrderBy(m => m.OccurredOnUtc)
            .Take(20)
            .ToListAsync(ct);

        if (pending.Count == 0) return;

        await using var channel = await rabbitConnection.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: ct);

        var props = new BasicProperties { Persistent = true, ContentType = "application/json" };

        foreach (var message in pending)
        {
            var body = Encoding.UTF8.GetBytes(message.Payload);
            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: QueueName,
                mandatory: false,
                basicProperties: props,
                body: body,
                cancellationToken: ct);

            message.ProcessedOnUtc = DateTimeOffset.UtcNow;
            message.Error = null;
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Published {Count} outbox message(s) to RabbitMQ.", pending.Count);
    }
}
