namespace Catalog.API.Models;

public sealed class ProcessedEvent
{
    public Guid EventId { get; set; }
    public DateTimeOffset ProcessedOnUtc { get; set; } = DateTimeOffset.UtcNow;
}
