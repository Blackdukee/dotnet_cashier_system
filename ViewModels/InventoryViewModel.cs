using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using DotnetCashierSystem.Database;
using DotnetCashierSystem.Database.Entities;
using DotnetCashierSystem.Services;

namespace DotnetCashierSystem.ViewModels;

public partial class InventoryViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;
    private readonly ILocalizationService _localizationService;

    [ObservableProperty]
    private ObservableCollection<Product> _products = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private Product? _selectedProduct;

    // Input fields for Add / Edit
    [ObservableProperty]
    private string _barcode = string.Empty;

    [ObservableProperty]
    private string _nameEn = string.Empty;

    [ObservableProperty]
    private string _nameAr = string.Empty;

    [ObservableProperty]
    private decimal _price;

    [ObservableProperty]
    private decimal _vatRate = 0.14m; // Default 14% VAT

    [ObservableProperty]
    private decimal _currentStock;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    public InventoryViewModel(MainViewModel mainViewModel, ILocalizationService localizationService)
    {
        _mainViewModel = mainViewModel;
        _localizationService = localizationService;
        
        // Initial load
        var task = LoadProductsAsync();
    }

    [RelayCommand]
    public async Task LoadProductsAsync()
    {
        ErrorMessage = string.Empty;
        try
        {
            await Task.Run(() =>
            {
                using var db = new CashierDbContext();
                
                // Low-Memory AsNoTracking reading of catalog
                var list = db.Products
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.NameEn)
                    .ToList();

                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    Products = new ObservableCollection<Product>(list);
                });
            });
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load products: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SearchProductsAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            await LoadProductsAsync();
            return;
        }

        ErrorMessage = string.Empty;
        try
        {
            var q = SearchQuery.ToLower().Trim();
            await Task.Run(() =>
            {
                using var db = new CashierDbContext();
                var list = db.Products
                    .AsNoTracking()
                    .Where(p => p.IsActive && 
                               (p.Barcode.Contains(q) || 
                                p.NameEn.ToLower().Contains(q) || 
                                p.NameAr.Contains(q)))
                    .OrderBy(p => p.NameEn)
                    .ToList();

                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    Products = new ObservableCollection<Product>(list);
                });
            });
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Search failed: {ex.Message}";
        }
    }

    partial void OnSelectedProductChanged(Product? value)
    {
        if (value != null)
        {
            Barcode = value.Barcode;
            NameEn = value.NameEn;
            NameAr = value.NameAr;
            Price = value.Price;
            VatRate = value.VatRate;
            CurrentStock = value.CurrentStock;
        }
        else
        {
            ClearInputs();
        }
    }

    [RelayCommand]
    private void ClearForm()
    {
        SelectedProduct = null;
        ClearInputs();
    }

    private void ClearInputs()
    {
        Barcode = string.Empty;
        NameEn = string.Empty;
        NameAr = string.Empty;
        Price = 0m;
        VatRate = 0.14m;
        CurrentStock = 0m;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    [RelayCommand]
    private async Task SaveProductAsync()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Barcode) || string.IsNullOrWhiteSpace(NameEn) || string.IsNullOrWhiteSpace(NameAr))
        {
            ErrorMessage = "Please fill in Barcode and Product Names.";
            return;
        }

        if (Price <= 0)
        {
            ErrorMessage = "Price must be greater than zero.";
            return;
        }

        try
        {
            await Task.Run(() =>
            {
                using var db = new CashierDbContext();

                if (SelectedProduct == null)
                {
                    // Check duplicate barcode
                    if (db.Products.Any(p => p.Barcode == Barcode))
                    {
                        throw new InvalidOperationException($"Product with Barcode {Barcode} already exists.");
                    }

                    // ADD NEW PRODUCT
                    var product = new Product
                    {
                        Barcode = Barcode,
                        NameEn = NameEn,
                        NameAr = NameAr,
                        Price = Price,
                        VatRate = VatRate,
                        CurrentStock = CurrentStock,
                        IsActive = true
                    };

                    db.Products.Add(product);
                    db.SaveChanges(); // Generates ID

                    // Add Stock Movement audit
                    db.StockMovements.Add(new StockMovement
                    {
                        ProductId = product.Id,
                        QuantityBefore = 0m,
                        QuantityAfter = CurrentStock,
                        QuantityChange = CurrentStock,
                        Reason = "Product Creation / Initial Stock",
                        CreatedAt = DateTime.UtcNow
                    });
                    db.SaveChanges();
                }
                else
                {
                    // EDIT EXISTING PRODUCT
                    var product = db.Products.FirstOrDefault(p => p.Id == SelectedProduct.Id);
                    if (product != null)
                    {
                        // Check if barcode changed and conflicts
                        if (product.Barcode != Barcode && db.Products.Any(p => p.Barcode == Barcode))
                        {
                            throw new InvalidOperationException($"Product with Barcode {Barcode} already exists.");
                        }

                        decimal oldStock = product.CurrentStock;
                        decimal newStock = CurrentStock;

                        product.Barcode = Barcode;
                        product.NameEn = NameEn;
                        product.NameAr = NameAr;
                        product.Price = Price;
                        product.VatRate = VatRate;
                        product.CurrentStock = CurrentStock;

                        // If stock level has changed, write a stock movement log
                        if (oldStock != newStock)
                        {
                            db.StockMovements.Add(new StockMovement
                            {
                                ProductId = product.Id,
                                QuantityBefore = oldStock,
                                QuantityAfter = newStock,
                                QuantityChange = newStock - oldStock,
                                Reason = newStock > oldStock ? "Restock adjustment" : "Write-off adjustment",
                                CreatedAt = DateTime.UtcNow
                            });
                        }

                        db.SaveChanges();
                    }
                }
            });

            SuccessMessage = "Product saved successfully!";
            ClearInputs();
            await LoadProductsAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Save failed: {ex.Message}";
        }
    }
}
