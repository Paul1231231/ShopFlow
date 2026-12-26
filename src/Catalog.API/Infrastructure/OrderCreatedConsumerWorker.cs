using System.Text;
using System.Text.Json;
using Catalog.API.Models;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ShopFlow.Contracts;

namespace Catalog.API.Infrastructure;

public sealed class OrderCreatedConsumerWorker(
    IServiceScopeFactory scopeFactory,
    IConnection rabbitConnection,
    ILogger<OrderCreatedConsumerWorker> logger) : BackgroundService
{
    private const string QueueName = "order-created";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await rabbitConnection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var evt = JsonSerializer.Deserialize<OrderCreatedIntegrationEvent>(json);

                if (evt is not null)
                    await HandleOrderCreatedAsync(evt, stoppingToken);

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed processing OrderCreated event; requeuing.");
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleOrderCreatedAsync(OrderCreatedIntegrationEvent evt, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        // Idempotency check: skip if already processed
        if (await db.ProcessedEvents.AnyAsync(e => e.EventId == evt.EventId, ct))
        {
            logger.LogInformation("Event {EventId} already processed; skipping.", evt.EventId);
            return;
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var productIds = evt.Items.Select(i => i.ProductId).ToList();
        var products = await db.CatalogItems
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var item in evt.Items)
        {
            if (products.TryGetValue(item.ProductId, out var product))
                product.AvailableStock = Math.Max(0, product.AvailableStock - item.Units);
        }

        db.ProcessedEvents.Add(new ProcessedEvent { EventId = evt.EventId });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        logger.LogInformation("Deducted stock for Order {OrderId} (Event {EventId}).", evt.OrderId, evt.EventId);
    }
}
