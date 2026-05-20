using System;

namespace DotnetCashierSystem.Database.Entities;

public class Shift
{
    public int Id { get; set; }
    public int CashierId { get; set; }
    public User? Cashier { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal OpeningCash { get; set; }
    public decimal? ClosingCash { get; set; }
}
