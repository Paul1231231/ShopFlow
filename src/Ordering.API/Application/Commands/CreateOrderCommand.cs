using FluentValidation;
using Ordering.Domain.AggregatesModel.OrderAggregate;
using Ordering.Infrastructure;
using Ordering.Infrastructure.Outbox;
using ShopFlow.Contracts;
using System.Text.Json;

namespace Ordering.API.Application.Commands;

public record OrderItemInput(int ProductId, string ProductName, decimal UnitPrice, int Units);

public record CreateOrderCommand(
    string BuyerId,
    string Street,
    string City,
    string Country,
    string ZipCode,
    List<OrderItemInput> Items);

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.BuyerId).NotEmpty();
        RuleFor(x => x.Street).NotEmpty().MaximumLength(200);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ZipCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Items).NotEmpty().WithMessage("Order must contain at least one item.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).GreaterThan(0);
            item.RuleFor(i => i.ProductName).NotEmpty().MaximumLength(100);
            item.RuleFor(i => i.UnitPrice).GreaterThan(0);
            item.RuleFor(i => i.Units).GreaterThan(0);
        });
    }
}

public sealed class CreateOrderCommandHandler(
    OrderingDbContext db,
    IValidator<CreateOrderCommand> validator)
{
    public async Task<int> HandleAsync(CreateOrderCommand command, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(command, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var address = new Address(command.Street, command.City, command.Country, command.ZipCode);
        var order = new Order(command.BuyerId, address);

        foreach (var item in command.Items)
            order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Units);

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct); // Generates order.Id inside the open transaction

        var evt = new OrderCreatedIntegrationEvent(
            Guid.NewGuid(),
            order.Id,
            order.BuyerId,
            order.OrderItems.Select(i => new OrderItemEventDto(i.ProductId, i.Units)).ToList(),
            DateTimeOffset.UtcNow);

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = evt.EventId,
            Type = nameof(OrderCreatedIntegrationEvent),
            Payload = JsonSerializer.Serialize(evt),
            OccurredOnUtc = evt.OccurredOnUtc
        });

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return order.Id;
    }
}