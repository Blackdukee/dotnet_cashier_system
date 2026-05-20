using System;
using System.Linq;
using DotnetCashierSystem.Database;
using DotnetCashierSystem.Database.Entities;
using BCrypt.Net;

namespace DotnetCashierSystem.Services;

public static class DatabaseInitializer
{
    public static void Initialize(CashierDbContext context)
    {
        // Automatically create the SQLite database and its schemas
        context.Database.EnsureCreated();

        // Seed Users if empty
        if (!context.Users.Any())
        {
            var adminUser = new User
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin"),
                Role = "Admin",
                Name = "System Administrator"
            };

            var cashierUser = new User
            {
                Username = "cashier",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("cashier"),
                Role = "Cashier",
                Name = "Cashier One"
            };

            context.Users.AddRange(adminUser, cashierUser);
            context.SaveChanges();
        }

        // Seed Products if empty
        if (!context.Products.Any())
        {
            var products = new[]
            {
                new Product
                {
                    Barcode = "6221000123456",
                    NameEn = "Milk 1L",
                    NameAr = "حليب 1 لتر",
                    Price = 35.00m,
                    VatRate = 0.14m,
                    CurrentStock = 100.000m,
                    IsActive = true
                },
                new Product
                {
                    Barcode = "6221000789012",
                    NameEn = "Bread Pack",
                    NameAr = "حزمة خبز",
                    Price = 5.00m,
                    VatRate = 0.00m,
                    CurrentStock = 150.000m,
                    IsActive = true
                },
                new Product
                {
                    Barcode = "6221000987654",
                    NameEn = "Cheese 500g",
                    NameAr = "جبنة 500 جرام",
                    Price = 45.00m,
                    VatRate = 0.14m,
                    CurrentStock = 80.000m,
                    IsActive = true
                },
                new Product
                {
                    Barcode = "6221000456789",
                    NameEn = "Rice 1kg",
                    NameAr = "أرز 1 كجم",
                    Price = 28.00m,
                    VatRate = 0.14m,
                    CurrentStock = 200.000m,
                    IsActive = true
                },
                new Product
                {
                    Barcode = "6221000222222",
                    NameEn = "Apple 1kg (Weight Item)",
                    NameAr = "تفاح 1 كجم (وزن)",
                    Price = 60.00m,
                    VatRate = 0.05m,
                    CurrentStock = 50.000m,
                    IsActive = true
                }
            };

            context.Products.AddRange(products);
            context.SaveChanges();

            // Insert initial stock movement audit logs
            foreach (var product in context.Products.ToList())
            {
                context.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    QuantityBefore = 0m,
                    QuantityAfter = product.CurrentStock,
                    QuantityChange = product.CurrentStock,
                    Reason = "Initial Seeding",
                    CreatedAt = DateTime.UtcNow
                });
            }
            context.SaveChanges();
        }
    }
}
