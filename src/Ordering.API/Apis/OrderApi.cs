using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Ordering.API.Application.Commands;
using Ordering.API.Application.Queries;

namespace Ordering.API.Apis;

public record CreateOrderRequest(
    string Street,
    string City,
    string Country,
    string ZipCode,
    List<OrderItemInput> Items);

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1/orders")
            .WithTags("Orders")
            .RequireAuthorization();

        api.MapGet("/", GetMyOrdersAsync);
        api.MapPost("/", CreateOrderAsync);
        api.MapPut("/{id:int}/cancel", CancelOrderAsync);

        return api;
    }

    private static string? GetUserId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");

    private static async Task<Results<Ok<List<OrderSummaryDto>>, UnauthorizedHttpResult>> GetMyOrdersAsync(
        ClaimsPrincipal user, OrderQueries queries, CancellationToken ct)
    {
        var userId = GetUserId(user);
        if (userId is null) return TypedResults.Unauthorized();

        return TypedResults.Ok(await queries.GetOrdersByBuyerAsync(userId, ct));
    }

    private static async Task<Results<Created<object>, UnauthorizedHttpResult>> CreateOrderAsync(
        CreateOrderRequest request,
        ClaimsPrincipal user,
        CreateOrderCommandHandler handler,
        CancellationToken ct)
    {
        var userId = GetUserId(user);
        if (userId is null) return TypedResults.Unauthorized();

        var cmd = new CreateOrderCommand(userId, request.Street, request.City, request.Country, request.ZipCode, request.Items);
        var orderId = await handler.HandleAsync(cmd, ct);

        return TypedResults.Created($"/api/v1/orders/{orderId}", (object)new { OrderId = orderId });
    }

    private static async Task<Results<NoContent, NotFound, UnauthorizedHttpResult>> CancelOrderAsync(
        int id,
        ClaimsPrincipal user,
        CancelOrderCommandHandler handler,
        CancellationToken ct)
    {
        var userId = GetUserId(user);
        if (userId is null) return TypedResults.Unauthorized();

        var cancelled = await handler.HandleAsync(id, userId, ct);
        return cancelled ? TypedResults.NoContent() : TypedResults.NotFound();
    }
}
