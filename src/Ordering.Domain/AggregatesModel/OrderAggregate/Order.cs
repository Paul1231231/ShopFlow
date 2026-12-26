using Ordering.Domain.Exceptions;

namespace Ordering.Domain.AggregatesModel.OrderAggregate;

public sealed class Order
{
    public int Id { get; private set; }
    public string BuyerId { get; private set; } = string.Empty;
    public Address Address { get; private set; } = null!;
    public OrderStatus Status { get; private set; }
    public DateTimeOffset OrderDate { get; private set; }

    private readonly List<OrderItem> _orderItems = [];
    public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();

    private Order() { } // Required by EF Core

    public Order(string buyerId, Address address)
    {
        if (string.IsNullOrWhiteSpace(buyerId))
            throw new OrderingDomainException("BuyerId is required.");

        BuyerId = buyerId;
        Address = address ?? throw new OrderingDomainException("Shipping address is required.");
        Status = OrderStatus.Submitted;
        OrderDate = DateTimeOffset.UtcNow;
    }

    public void AddOrderItem(int productId, string productName, decimal unitPrice, int units)
    {
        if (Status != OrderStatus.Submitted)
            throw new OrderingDomainException("Cannot modify items once an order is no longer Submitted.");

        var existing = _orderItems.FirstOrDefault(i => i.ProductId == productId);
        if (existing is not null)
        {
            existing.AddUnits(units);
            return;
        }

        _orderItems.Add(new OrderItem(productId, productName, unitPrice, units));
    }

    public void MarkAsPaid()
    {
        if (Status != OrderStatus.Submitted)
            throw new OrderingDomainException($"Cannot mark order as Paid from status {Status}.");

        Status = OrderStatus.Paid;
    }

    public void MarkAsShipped()
    {
        if (Status != OrderStatus.Paid)
            throw new OrderingDomainException($"Order must be Paid before shipping (current: {Status}).");

        Status = OrderStatus.Shipped;
    }

    public void Cancel()
    {
        if (Status is OrderStatus.Shipped or OrderStatus.Cancelled)
            throw new OrderingDomainException($"Cannot cancel an order in {Status} status.");

        Status = OrderStatus.Cancelled;
    }

    public decimal GetTotal() => _orderItems.Sum(i => i.UnitPrice * i.Units);
}
