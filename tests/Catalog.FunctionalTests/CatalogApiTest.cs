using System.Net;
using System.Net.Http.Json;
using Catalog.API.Models;

namespace Catalog.FunctionalTests;

public sealed class CatalogApiTests(CatalogApiFactory factory) : IClassFixture<CatalogApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task HealthEndpoint_WithRealPostgresAndRabbitMq_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", body);
    }

    [Fact]
    public async Task GetItems_ReturnsSeededPaginatedItems()
    {
        var response = await _client.GetAsync("/api/v1/catalog/items?pageIndex=0&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<PaginatedItems<CatalogItemDto>>();

        Assert.NotNull(payload);
        Assert.True(payload.Count >= 3); // Seeded by CatalogSeeder
    }

    [Fact]
    public async Task CreateItem_WithoutAuthHeader_Returns401Unauthorized()
    {
        var request = new CreateCatalogItemRequest("Test Monitor", "4K IPS", 399.99m, 10);

        var response = await _client.PostAsJsonAsync("/api/v1/catalog/items", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateAndDeleteItem_WhenAuthenticated_PersistsAndDeletesInPostgres()
    {
        using var authedClient = factory.CreateClient();
        authedClient.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, "admin-user-1");

        // 1. Create
        var createReq = new CreateCatalogItemRequest("Standing Desk", "Dual motor", 499.00m, 15);
        var createRes = await authedClient.PostAsJsonAsync("/api/v1/catalog/items", createReq);

        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<CatalogItemDto>();
        Assert.NotNull(created);
        Assert.Equal("Standing Desk", created.Name);

        // 2. Read back from real PostgreSQL
        var getRes = await _client.GetAsync($"/api/v1/catalog/items/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        // 3. Delete
        var deleteRes = await authedClient.DeleteAsync($"/api/v1/catalog/items/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        // 4. Verify gone
        var missingRes = await _client.GetAsync($"/api/v1/catalog/items/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);
    }
}
