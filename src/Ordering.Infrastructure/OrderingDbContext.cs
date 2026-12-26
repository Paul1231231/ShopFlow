using Microsoft.EntityFrameworkCore;
using Ordering.Domain.AggregatesModel.OrderAggregate;
using Ordering.Infrastructure.Outbox;

namespace Ordering.Infrastructure;

public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(o => o.Id);

            entity.Property(o => o.BuyerId).IsRequired().HasMaxLength(100);
            entity.Property(o => o.Status).HasConversion<string>().HasMaxLength(30);

            entity.OwnsOne(o => o.Address, addr =>
            {
                addr.Property(a => a.Street).HasColumnName("street").HasMaxLength(200).IsRequired();
                addr.Property(a => a.City).HasColumnName("city").HasMaxLength(100).IsRequired();
                addr.Property(a => a.Country).HasColumnName("country").HasMaxLength(100).IsRequired();
                addr.Property(a => a.ZipCode).HasColumnName("zip_code").HasMaxLength(20).IsRequired();
            });

            entity.HasMany(o => o.OrderItems)
                .WithOne()
                .HasForeignKey("OrderId")
                .OnDelete(DeleteBehavior.Cascade);

            entity.Navigation(o => o.OrderItems)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            entity.HasIndex(o => o.BuyerId);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("order_items");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.ProductName).IsRequired().HasMaxLength(100);
            entity.Property(i => i.UnitPrice).HasPrecision(18, 2);
        });
        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("outbox_messages");
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Type).IsRequired().HasMaxLength(200);
            entity.Property(m => m.Payload).IsRequired();
            entity.HasIndex(m => m.ProcessedOnUtc); // Fast polling for unprocessed rows
        });
    }
}
