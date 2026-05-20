using System.ComponentModel;

namespace DotnetCashierSystem.Services;

public interface ILocalizationService : INotifyPropertyChanged
{
    string CurrentLanguage { get; }
    string FlowDirection { get; } // Returns "LeftToRight" or "RightToLeft"
    void SetLanguage(string lang);
    string GetString(string key);

    string LoginTitle { get; }
    string Username { get; }
    string Password { get; }
    string LoginButton { get; }
    string LoginError { get; }
    string Logout { get; }
    string ShiftActive { get; }
    string OpenShift { get; }
    string CloseShift { get; }
    string OpeningBalance { get; }
    string ClosingBalance { get; }
    string Cart { get; }
    string SearchProducts { get; }
    string Barcode { get; }
    string ProductName { get; }
    string Price { get; }
    string Quantity { get; }
    string Vat { get; }
    string Total { get; }
    string Subtotal { get; }
    string VatTotal { get; }
    string TotalAmount { get; }
    string CashReceived { get; }
    string Change { get; }
    string Checkout { get; }
    string VoidItem { get; }
    string ClearCart { get; }
    string PrinterStatus { get; }
    string CashDrawerStatus { get; }
    string SystemSettings { get; }
    string AdminPanel { get; }
    string ProductsCatalog { get; }
    string CurrentStock { get; }
    string AddProduct { get; }
    string EditProduct { get; }
    string Save { get; }
    string Cancel { get; }
    string Role { get; }
    string English { get; }
    string Arabic { get; }
    string ProductSearchTitle { get; }
    string VirtualReceipt { get; }
    string ShiftRequired { get; }
}
