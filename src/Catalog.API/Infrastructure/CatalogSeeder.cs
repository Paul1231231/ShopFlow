using Catalog.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Catalog.API.Infrastructure;

public static class CatalogSeeder
{
    public static async Task MigrateAndSeedAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        await db.Database.MigrateAsync();

        if (await db.CatalogItems.AnyAsync())
            return;

        db.CatalogItems.AddRange(
            new CatalogItem { Name = "Mechanical Keyboard", Description = "Hot-swappable 75% tactile", Price = 129.99m, AvailableStock = 25 },
            new CatalogItem { Name = "USB-C Dock", Description = "Dual 4K 100W PD hub", Price = 89.50m, AvailableStock = 40 },
            new CatalogItem { Name = "Ergonomic Mouse", Description = "Wireless vertical mouse", Price = 59.00m, AvailableStock = 60 }
        );

        await db.SaveChangesAsync();
    }
}
