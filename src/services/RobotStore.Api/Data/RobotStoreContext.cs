using Microsoft.EntityFrameworkCore;
using RobotStore.Api.Models;
using RobotStore.Api.Domain.Inventory;

namespace RobotStore.Api.Data;

public class RobotStoreContext : DbContext
{
    public RobotStoreContext(DbContextOptions<RobotStoreContext> options) : base(options)
    {
        
    }

    public virtual DbSet<Product> Products { get; set; }
    public virtual DbSet<Customer> Customers { get; set; }
    public virtual DbSet<InventoryPool> InventoryPools { get; set; }
    public virtual DbSet<InventoryReservation> InventoryReservations { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<InventoryPool>()
            .HasIndex(p => p.ProductId)
            .IsUnique();

        modelBuilder.Entity<InventoryReservation>()
            .HasIndex(r => new { r.OrderId, r.ProductId })
            .IsUnique();
    }
}