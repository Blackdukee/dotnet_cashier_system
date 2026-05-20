namespace DotnetCashierSystem.Database.Entities;

public class SaleItem
{
    public int Id { get; set; }
    public int SaleId { get; set; }
    public Sale? Sale { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; } // decimal(18,3) for weight metrics
    public decimal UnitPrice { get; set; } // Snapshot price at moment of sale
    public decimal VatRate { get; set; } // Snapshot VAT rate at moment of sale
    public decimal Total { get; set; } // Snapshot total (Quantity * UnitPrice)
}
