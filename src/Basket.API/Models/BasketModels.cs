using System.ComponentModel.DataAnnotations;

namespace Basket.API.Models;

public record BasketItem(
    int ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);

public record CustomerBasket(
    string BuyerId,
    List<BasketItem> Items)
{
    public decimal TotalPrice => Items.Sum(i => i.UnitPrice * i.Quantity);
}

public record BasketItemInput(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 100)] int Quantity);

public record UpdateBasketRequest(List<BasketItemInput> Items);
