using Catalog.API.Infrastructure;
using Catalog.API.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.OutputCaching;

namespace Catalog.API.Apis;

public static class CatalogApi
{
    public static RouteGroupBuilder MapCatalogApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1/catalog")
        .WithTags("Catalog")
        .RequireRateLimiting("fixed");

        api.MapGet("/items", GetItemsAsync).CacheOutput("CatalogList");
        api.MapGet("/items/{id:int}", GetItemByIdAsync).WithName(nameof(GetItemByIdAsync));
        api.MapPost("/items", CreateItemAsync).RequireAuthorization();
        api.MapDelete("/items/{id:int}", DeleteItemAsync).RequireAuthorization();

        return api;
    }

    private static async Task<Ok<PaginatedItems<CatalogItemDto>>> GetItemsAsync(
        [AsParameters] PaginationRequest pagination,
        CatalogDbContext db,
        CancellationToken ct)
    {
        var pageSize = Math.Clamp(pagination.PageSize, 1, 100);
        var pageIndex = Math.Max(pagination.PageIndex, 0);

        var totalItems = await db.CatalogItems.LongCountAsync(ct);

        var items = await db.CatalogItems
            .AsNoTracking()
            .OrderBy(i => i.Name)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .Select(i => new CatalogItemDto(i.Id, i.Name, i.Description, i.Price, i.AvailableStock))
            .ToListAsync(ct);

        return TypedResults.Ok(new PaginatedItems<CatalogItemDto>(pageIndex, pageSize, totalItems, items));
    }

    private static async Task<Results<Ok<CatalogItemDto>, NotFound>> GetItemByIdAsync(
        int id, CatalogDbContext db, CancellationToken ct)
    {
        var item = await db.CatalogItems
            .AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => new CatalogItemDto(i.Id, i.Name, i.Description, i.Price, i.AvailableStock))
            .FirstOrDefaultAsync(ct);

        return item is null ? TypedResults.NotFound() : TypedResults.Ok(item);
    }

    private static async Task<Results<CreatedAtRoute<CatalogItemDto>, ValidationProblem>> CreateItemAsync(
        CreateCatalogItemRequest request,
        CatalogDbContext db,
        CancellationToken ct,
        IOutputCacheStore cache)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Price <= 0)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["request"] = ["Name is required and Price must be greater than 0."]
            });
        }

        var entity = new CatalogItem
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Price = request.Price,
            AvailableStock = request.AvailableStock
        };

        db.CatalogItems.Add(entity);
        await db.SaveChangesAsync(ct);
        await cache.EvictByTagAsync("CatalogList", ct); // Invalidate cached catalog list

        var dto = new CatalogItemDto(entity.Id, entity.Name, entity.Description, entity.Price, entity.AvailableStock);
        return TypedResults.CreatedAtRoute(dto, nameof(GetItemByIdAsync), new { id = entity.Id });
    }

    private static async Task<Results<NoContent, NotFound>> DeleteItemAsync(
        int id, CatalogDbContext db, CancellationToken ct, IOutputCacheStore cache)
    {
        var deleted = await db.CatalogItems
            .Where(i => i.Id == id)
            .ExecuteDeleteAsync(ct);
        await cache.EvictByTagAsync("CatalogList", ct); // Invalidate cached catalog list

        return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }
}
