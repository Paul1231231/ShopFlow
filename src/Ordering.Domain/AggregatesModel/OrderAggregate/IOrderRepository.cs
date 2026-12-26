namespace Ordering.Domain.AggregatesModel.OrderAggregate;

public interface IOrderRepository
{
    Order Add(Order order);
    Task<Order?> GetByIdAsync(int orderId, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
