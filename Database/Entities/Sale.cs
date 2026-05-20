using System;
using System.Collections.Generic;

namespace DotnetCashierSystem.Database.Entities;

public class Sale
{
    public int Id { get; set; }
    public int ShiftId { get; set; }
    public Shift? Shift { get; set; }
    public required string ReceiptNumber { get; set; } // Unique, Indexed (RCP-YYYYMMDD-NNNN)
    public decimal Subtotal { get; set; } // decimal(18,2)
    public decimal VatTotal { get; set; } // decimal(18,2)
    public decimal TotalAmount { get; set; } // decimal(18,2)
    public decimal CashReceived { get; set; } // decimal(18,2)
    public decimal ChangeGiven { get; set; } // decimal(18,2)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<SaleItem> SaleItems { get; set; } = new();
}
