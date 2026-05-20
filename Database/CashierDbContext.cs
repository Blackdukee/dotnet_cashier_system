using Microsoft.EntityFrameworkCore;
using DotnetCashierSystem.Database.Entities;

namespace DotnetCashierSystem.Database;

public class CashierDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<Shift> Shifts { get; set; }
    public DbSet<Sale> Sales { get; set; }
    public DbSet<SaleItem> SaleItems { get; set; }
    public DbSet<StockMovement> StockMovements { get; set; }

    public CashierDbContext()
    {
    }

    public CashierDbContext(DbContextOptions<CashierDbContext> options) : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            // The local SQLite database file
            optionsBuilder.UseSqlite("Data Source=cashier.db");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User constraints
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        // Product constraints
        modelBuilder.Entity<Product>()
            .HasIndex(p => p.Barcode)
            .IsUnique();

        modelBuilder.Entity<Product>()
            .Property(p => p.Price)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<Product>()
            .Property(p => p.VatRate)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<Product>()
            .Property(p => p.CurrentStock)
            .HasColumnType("decimal(18,3)");

        // Shift constraints
        modelBuilder.Entity<Shift>()
            .Property(s => s.OpeningCash)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<Shift>()
            .Property(s => s.ClosingCash)
            .HasColumnType("decimal(18,2)");

        // Sale constraints
        modelBuilder.Entity<Sale>()
            .HasIndex(s => s.ReceiptNumber)
            .IsUnique();

        modelBuilder.Entity<Sale>()
            .Property(s => s.Subtotal)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<Sale>()
            .Property(s => s.VatTotal)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<Sale>()
            .Property(s => s.TotalAmount)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<Sale>()
            .Property(s => s.CashReceived)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<Sale>()
            .Property(s => s.ChangeGiven)
            .HasColumnType("decimal(18,2)");

        // SaleItem constraints
        modelBuilder.Entity<SaleItem>()
            .Property(si => si.Quantity)
            .HasColumnType("decimal(18,3)");

        modelBuilder.Entity<SaleItem>()
            .Property(si => si.UnitPrice)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SaleItem>()
            .Property(si => si.VatRate)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SaleItem>()
            .Property(si => si.Total)
            .HasColumnType("decimal(18,2)");

        // StockMovement constraints
        modelBuilder.Entity<StockMovement>()
            .Property(sm => sm.QuantityBefore)
            .HasColumnType("decimal(18,3)");

        modelBuilder.Entity<StockMovement>()
            .Property(sm => sm.QuantityAfter)
            .HasColumnType("decimal(18,3)");

        modelBuilder.Entity<StockMovement>()
            .Property(sm => sm.QuantityChange)
            .HasColumnType("decimal(18,3)");
    }
}
