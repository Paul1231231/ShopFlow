using Ordering.Domain.Exceptions;

namespace Ordering.Domain.AggregatesModel.OrderAggregate;

public sealed class OrderItem
{
    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Units { get; private set; }

    private OrderItem() { } // Required by EF Core

    internal OrderItem(int productId, string productName, decimal unitPrice, int units)
    {
        if (units <= 0) throw new OrderingDomainException("Units must be greater than zero.");
        if (unitPrice <= 0) throw new OrderingDomainException("Unit price must be greater than zero.");

        ProductId = productId;
        ProductName = productName;
        UnitPrice = unitPrice;
        Units = units;
    }

    internal void AddUnits(int units)
    {
        if (units <= 0) throw new OrderingDomainException("Additional units must be greater than zero.");
        Units += units;
    }
}
