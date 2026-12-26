using Microsoft.EntityFrameworkCore;
using Ordering.Domain.AggregatesModel.OrderAggregate;

namespace Ordering.Infrastructure.Repositories;

public sealed class OrderRepository(OrderingDbContext db) : IOrderRepository
{
    public Order Add(Order order) => db.Orders.Add(order).Entity;

    public Task<Order?> GetByIdAsync(int orderId, CancellationToken ct = default) =>
        db.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);
}
