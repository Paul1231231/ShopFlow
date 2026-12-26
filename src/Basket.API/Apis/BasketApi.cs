using System.Security.Claims;
using Basket.API.Models;
using Basket.API.Repositories;
using Microsoft.AspNetCore.Http.HttpResults;
using Basket.API.Clients;

namespace Basket.API.Apis;

public static class BasketApi
{
    public static RouteGroupBuilder MapBasketApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1/basket")
            .WithTags("Basket")
            .RequireAuthorization();

        api.MapGet("/", GetBasketAsync);
        api.MapPost("/", UpdateBasketAsync);
        api.MapDelete("/", DeleteBasketAsync);

        return api;
    }

    private static string? GetUserId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");

    private static async Task<Results<Ok<CustomerBasket>, UnauthorizedHttpResult>> GetBasketAsync(
        ClaimsPrincipal user, IBasketRepository repo)
    {
        var userId = GetUserId(user);
        if (userId is null) return TypedResults.Unauthorized();

        var basket = await repo.GetBasketAsync(userId) ?? new CustomerBasket(userId, []);
        return TypedResults.Ok(basket);
    }

private static async Task<Results<Ok<CustomerBasket>, UnauthorizedHttpResult, ValidationProblem>> UpdateBasketAsync(
    UpdateBasketRequest request,
    ClaimsPrincipal user,
    IBasketRepository repo,
    CatalogClient catalogClient,
    CancellationToken ct)
    {
        var userId = GetUserId(user);
        if (userId is null) return TypedResults.Unauthorized();

        if (request.Items.Count == 0 || request.Items.Any(i => i.Quantity <= 0))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["items"] = ["Basket must contain at least one item with Quantity > 0."]
            });
        }

        // Fetch authoritative product info concurrently from Catalog.API
        var lookupTasks = request.Items.Select(async input => (
            Input: input,
            CatalogItem: await catalogClient.GetItemByIdAsync(input.ProductId, ct)));

        var results = await Task.WhenAll(lookupTasks);
        var errors = new Dictionary<string, string[]>();
        var verifiedItems = new List<BasketItem>();

        foreach (var (input, item) in results)
        {
            if (item is null)
            {
                errors[$"product_{input.ProductId}"] = [$"Product {input.ProductId} does not exist."];
                continue;
            }

            if (item.AvailableStock < input.Quantity)
            {
                errors[$"product_{input.ProductId}"] = [$"Only {item.AvailableStock} units available for '{item.Name}'."];
                continue;
            }

            verifiedItems.Add(new BasketItem(item.Id, item.Name, item.Price, input.Quantity));
        }

        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var updated = await repo.UpdateBasketAsync(new CustomerBasket(userId, verifiedItems));
        return TypedResults.Ok(updated);
    }

    private static async Task<Results<NoContent, UnauthorizedHttpResult>> DeleteBasketAsync(
        ClaimsPrincipal user, IBasketRepository repo)
    {
        var userId = GetUserId(user);
        if (userId is null) return TypedResults.Unauthorized();

        await repo.DeleteBasketAsync(userId);
        return TypedResults.NoContent();
    }
}
