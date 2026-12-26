using Ordering.Domain.AggregatesModel.OrderAggregate;

namespace Ordering.API.Application.Commands;

public sealed class CancelOrderCommandHandler(IOrderRepository repository)
{
    public async Task<bool> HandleAsync(int orderId, string buyerId, CancellationToken ct)
    {
        var order = await repository.GetByIdAsync(orderId, ct);
        if (order is null || order.BuyerId != buyerId)
            return false;

        order.Cancel(); // Domain enforces whether cancellation is legal!
        await repository.SaveChangesAsync(ct);
        return true;
    }
}
