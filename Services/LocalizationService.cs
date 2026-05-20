using System;
using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Threading;

namespace DotnetCashierSystem.Services;

public class LocalizationService : ILocalizationService
{
    private readonly ResourceManager _resourceManager;
    private CultureInfo _currentCulture;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string CurrentLanguage => _currentCulture.Name.StartsWith("ar") ? "ar" : "en";
    public string FlowDirection => CurrentLanguage == "ar" ? "RightToLeft" : "LeftToRight";

    public LocalizationService()
    {
        // Load bilingual resources - ensure root namespace matches project name (dotnet_cashier_system)
        _resourceManager = new ResourceManager("dotnet_cashier_system.Resources.Strings", typeof(LocalizationService).Assembly);
        
        // Match default environment locale (fallback to English)
        var sysCulture = CultureInfo.CurrentUICulture;
        _currentCulture = sysCulture.Name.StartsWith("ar") ? sysCulture : new CultureInfo("en-US");
    }

    public void SetLanguage(string lang)
    {
        _currentCulture = new CultureInfo(lang == "ar" ? "ar-EG" : "en-US");
        
        // Update thread contexts
        Thread.CurrentThread.CurrentCulture = _currentCulture;
        Thread.CurrentThread.CurrentUICulture = _currentCulture;

        // Alert ViewModels and WPF bindings to redraw and shift directions
        OnPropertyChanged(nameof(CurrentLanguage));
        OnPropertyChanged(nameof(FlowDirection));
        OnPropertyChanged(nameof(LoginTitle));
        OnPropertyChanged(nameof(Username));
        OnPropertyChanged(nameof(Password));
        OnPropertyChanged(nameof(LoginButton));
        OnPropertyChanged(nameof(LoginError));
        OnPropertyChanged(nameof(Logout));
        OnPropertyChanged(nameof(ShiftActive));
        OnPropertyChanged(nameof(OpenShift));
        OnPropertyChanged(nameof(CloseShift));
        OnPropertyChanged(nameof(OpeningBalance));
        OnPropertyChanged(nameof(ClosingBalance));
        OnPropertyChanged(nameof(Cart));
        OnPropertyChanged(nameof(SearchProducts));
        OnPropertyChanged(nameof(Barcode));
        OnPropertyChanged(nameof(ProductName));
        OnPropertyChanged(nameof(Price));
        OnPropertyChanged(nameof(Quantity));
        OnPropertyChanged(nameof(Vat));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(VatTotal));
        OnPropertyChanged(nameof(TotalAmount));
        OnPropertyChanged(nameof(CashReceived));
        OnPropertyChanged(nameof(Change));
        OnPropertyChanged(nameof(Checkout));
        OnPropertyChanged(nameof(VoidItem));
        OnPropertyChanged(nameof(ClearCart));
        OnPropertyChanged(nameof(PrinterStatus));
        OnPropertyChanged(nameof(CashDrawerStatus));
        OnPropertyChanged(nameof(SystemSettings));
        OnPropertyChanged(nameof(AdminPanel));
        OnPropertyChanged(nameof(ProductsCatalog));
        OnPropertyChanged(nameof(CurrentStock));
        OnPropertyChanged(nameof(AddProduct));
        OnPropertyChanged(nameof(EditProduct));
        OnPropertyChanged(nameof(Save));
        OnPropertyChanged(nameof(Cancel));
        OnPropertyChanged(nameof(Role));
        OnPropertyChanged(nameof(English));
        OnPropertyChanged(nameof(Arabic));
        OnPropertyChanged(nameof(ProductSearchTitle));
        OnPropertyChanged(nameof(VirtualReceipt));
        OnPropertyChanged(nameof(ShiftRequired));
    }

    public string GetString(string key)
    {
        try
        {
            return _resourceManager.GetString(key, _currentCulture) ?? key;
        }
        catch
        {
            return key;
        }
    }

    public string LoginTitle => GetString("LoginTitle");
    public string Username => GetString("Username");
    public string Password => GetString("Password");
    public string LoginButton => GetString("LoginButton");
    public string LoginError => GetString("LoginError");
    public string Logout => GetString("Logout");
    public string ShiftActive => GetString("ShiftActive");
    public string OpenShift => GetString("OpenShift");
    public string CloseShift => GetString("CloseShift");
    public string OpeningBalance => GetString("OpeningBalance");
    public string ClosingBalance => GetString("ClosingBalance");
    public string Cart => GetString("Cart");
    public string SearchProducts => GetString("SearchProducts");
    public string Barcode => GetString("Barcode");
    public string ProductName => GetString("ProductName");
    public string Price => GetString("Price");
    public string Quantity => GetString("Quantity");
    public string Vat => GetString("Vat");
    public string Total => GetString("Total");
    public string Subtotal => GetString("Subtotal");
    public string VatTotal => GetString("VatTotal");
    public string TotalAmount => GetString("TotalAmount");
    public string CashReceived => GetString("CashReceived");
    public string Change => GetString("Change");
    public string Checkout => GetString("Checkout");
    public string VoidItem => GetString("VoidItem");
    public string ClearCart => GetString("ClearCart");
    public string PrinterStatus => GetString("PrinterStatus");
    public string CashDrawerStatus => GetString("CashDrawerStatus");
    public string SystemSettings => GetString("SystemSettings");
    public string AdminPanel => GetString("AdminPanel");
    public string ProductsCatalog => GetString("ProductsCatalog");
    public string CurrentStock => GetString("CurrentStock");
    public string AddProduct => GetString("AddProduct");
    public string EditProduct => GetString("EditProduct");
    public string Save => GetString("Save");
    public string Cancel => GetString("Cancel");
    public string Role => GetString("Role");
    public string English => GetString("English");
    public string Arabic => GetString("Arabic");
    public string ProductSearchTitle => GetString("ProductSearchTitle");
    public string VirtualReceipt => GetString("VirtualReceipt");
    public string ShiftRequired => GetString("ShiftRequired");

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
