using System.Net;
using System.Net.Http.Json;

namespace Basket.API.Clients;

public record CatalogItemResponse(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int AvailableStock);

public sealed class CatalogClient(HttpClient httpClient)
{
    public async Task<CatalogItemResponse?> GetItemByIdAsync(int productId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"/api/v1/catalog/items/{productId}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CatalogItemResponse>(cancellationToken: ct);
    }
}
