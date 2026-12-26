namespace Ordering.Domain.AggregatesModel.OrderAggregate;

public enum OrderStatus
{
    Submitted = 1,
    Paid = 2,
    Shipped = 3,
    Cancelled = 4
}
