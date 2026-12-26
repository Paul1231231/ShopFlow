using Microsoft.EntityFrameworkCore;
using Ordering.Infrastructure;

namespace Ordering.API.Application.Queries;

public record OrderItemSummaryDto(int ProductId, string ProductName, decimal UnitPrice, int Units);

public record OrderSummaryDto(
    int Id,
    string Status,
    DateTimeOffset OrderDate,
    string ShippingCity,
    decimal Total,
    List<OrderItemSummaryDto> Items);

public sealed class OrderQueries(OrderingDbContext db)
{
    public async Task<List<OrderSummaryDto>> GetOrdersByBuyerAsync(string buyerId, CancellationToken ct) =>
        await db.Orders
            .AsNoTracking()
            .Where(o => o.BuyerId == buyerId)
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.Status.ToString(),
                o.OrderDate,
                o.Address.City,
                o.OrderItems.Sum(i => i.UnitPrice * i.Units),
                o.OrderItems.Select(i => new OrderItemSummaryDto(
                    i.ProductId, i.ProductName, i.UnitPrice, i.Units)).ToList()))
            .ToListAsync(ct);
}
