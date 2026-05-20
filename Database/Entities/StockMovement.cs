using System;

namespace DotnetCashierSystem.Database.Entities;

public class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal QuantityBefore { get; set; } // Quantity before change
    public decimal QuantityAfter { get; set; } // Quantity after change
    public decimal QuantityChange { get; set; } // The change in stock
    public required string Reason { get; set; } // e.g. "Sale", "Restock", "Return"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
