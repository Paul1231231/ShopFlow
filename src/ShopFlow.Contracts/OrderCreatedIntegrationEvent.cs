namespace ShopFlow.Contracts;

public record OrderItemEventDto(int ProductId, int Units);

public record OrderCreatedIntegrationEvent(
    Guid EventId,
    int OrderId,
    string BuyerId,
    List<OrderItemEventDto> Items,
    DateTimeOffset OccurredOnUtc);
