namespace DotnetCashierSystem.Database.Entities;

public class Product
{
    public int Id { get; set; }
    public required string Barcode { get; set; } // Unique, Indexed (e.g. EAN-13)
    public required string NameEn { get; set; }
    public required string NameAr { get; set; }
    public decimal Price { get; set; } // decimal(18,2)
    public decimal VatRate { get; set; } // decimal(18,2) - e.g. 0.14
    public decimal CurrentStock { get; set; } // decimal(18,3) to support fractional weights (e.g. 1.500 kg)
    public bool IsActive { get; set; } = true;
}
