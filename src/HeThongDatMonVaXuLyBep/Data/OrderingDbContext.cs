using HeThongDatMonVaXuLyBep.Models;
using Microsoft.EntityFrameworkCore;

namespace HeThongDatMonVaXuLyBep.Data;

public class OrderingDbContext(DbContextOptions<OrderingDbContext> options) : DbContext(options)
{
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.ToTable("MenuItems", table => table.HasCheckConstraint("CK_MenuItems_Price", "CAST(Price AS NUMERIC) > 0"));
            entity.Property(item => item.Name).IsRequired().HasMaxLength(150);
            entity.Property(item => item.Description).IsRequired().HasMaxLength(500);
            entity.Property(item => item.Category).IsRequired().HasMaxLength(100);
        });
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders", table => table.HasCheckConstraint("CK_Orders_Status",
                "Status IN ('Pending', 'Preparing', 'Ready', 'Cancelled')"));
            entity.Property(order => order.CustomerName).IsRequired().HasMaxLength(150);
            entity.Property(order => order.CustomerPhone).IsRequired().HasMaxLength(30);
            entity.Property(order => order.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(order => order.CreatedAtUtc);
            entity.HasMany(order => order.Items).WithOne(item => item.Order)
                .HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems", table =>
            {
                table.HasCheckConstraint("CK_OrderItems_Quantity", "Quantity > 0");
                table.HasCheckConstraint("CK_OrderItems_UnitPrice", "CAST(UnitPrice AS NUMERIC) > 0");
            });
            entity.Property(item => item.MenuItemName).IsRequired().HasMaxLength(150);
            entity.HasOne(item => item.MenuItem).WithMany()
                .HasForeignKey(item => item.MenuItemId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
