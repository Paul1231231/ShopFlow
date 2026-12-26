public record PaginationRequest(int PageSize = 10, int PageIndex = 0);

public record PaginatedItems<TEntity>(
    int PageIndex,
    int PageSize,
    long Count,
    IEnumerable<TEntity> Data) where TEntity : class;
