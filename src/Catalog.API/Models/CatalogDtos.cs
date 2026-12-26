using System.ComponentModel.DataAnnotations;

namespace Catalog.API.Models;

public record CatalogItemDto(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int AvailableStock);

public record CreateCatalogItemRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string? Description,
    [Range(0.01, 1_000_000)] decimal Price,
    [Range(0, 100_000)] int AvailableStock);
