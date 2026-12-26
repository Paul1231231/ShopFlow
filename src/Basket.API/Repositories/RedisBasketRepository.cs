using System.Text.Json;
using Basket.API.Models;
using StackExchange.Redis;

namespace Basket.API.Repositories;

public interface IBasketRepository
{
    Task<CustomerBasket?> GetBasketAsync(string buyerId);
    Task<CustomerBasket> UpdateBasketAsync(CustomerBasket basket);
    Task<bool> DeleteBasketAsync(string buyerId);
}

public sealed class RedisBasketRepository(IConnectionMultiplexer redis) : IBasketRepository
{
    private readonly IDatabase _database = redis.GetDatabase();
    private static readonly TimeSpan BasketTtl = TimeSpan.FromDays(7);

    private static RedisKey GetKey(string buyerId) => $"basket:{buyerId}";

    public async Task<CustomerBasket?> GetBasketAsync(string buyerId)
    {
        var data = await _database.StringGetAsync(GetKey(buyerId));
        if (data.IsNullOrEmpty)
            return null;

        return JsonSerializer.Deserialize<CustomerBasket>(data.ToString());
    }

    public async Task<CustomerBasket> UpdateBasketAsync(CustomerBasket basket)
    {
        var payload = JsonSerializer.Serialize(basket);
        var created = await _database.StringSetAsync(GetKey(basket.BuyerId), payload, BasketTtl);

        if (!created)
            throw new InvalidOperationException("Failed to persist basket in Redis.");

        return basket;
    }

    public Task<bool> DeleteBasketAsync(string buyerId)
        => _database.KeyDeleteAsync(GetKey(buyerId));
}
