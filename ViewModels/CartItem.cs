using CommunityToolkit.Mvvm.ComponentModel;

namespace DotnetCashierSystem.ViewModels;

public partial class CartItem : ObservableObject
{
    public int ProductId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Total))]
    [NotifyPropertyChangedFor(nameof(VatAmount))]
    private decimal _quantity;

    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; }

    public decimal Total => Quantity * UnitPrice;
    public decimal VatAmount => Total * VatRate;
}
