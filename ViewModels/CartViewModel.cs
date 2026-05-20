using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using DotnetCashierSystem.Database;
using DotnetCashierSystem.Database.Entities;
using DotnetCashierSystem.Services;

namespace DotnetCashierSystem.ViewModels;

public partial class CartViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;
    private readonly ILocalizationService _localizationService;
    private readonly IHardwareService _hardwareService;

    [ObservableProperty]
    private ObservableCollection<CartItem> _cartItems = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChangeGiven))]
    private decimal _cashReceived;

    [ObservableProperty]
    private decimal _subtotal;

    [ObservableProperty]
    private decimal _vatTotal;

    [ObservableProperty]
    private decimal _totalAmount;

    [ObservableProperty]
    private string _virtualPrinterOutput = string.Empty;

    [ObservableProperty]
    private bool _showDrawerOpenPopup;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private CartItem? _selectedCartItem;

    public decimal ChangeGiven => CashReceived > TotalAmount ? CashReceived - TotalAmount : 0m;

    public CartViewModel(MainViewModel mainViewModel, ILocalizationService localizationService, IHardwareService hardwareService)
    {
        _mainViewModel = mainViewModel;
        _localizationService = localizationService;
        _hardwareService = hardwareService;

        _cartItems.CollectionChanged += CartItems_CollectionChanged;

        // Connect simulated hardware listeners
        _hardwareService.OnReceiptPrinted += Hardware_OnReceiptPrinted;
        _hardwareService.OnDrawerKicked += Hardware_OnDrawerKicked;
    }

    private void CartItems_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null)
        {
            foreach (CartItem item in e.NewItems)
            {
                item.PropertyChanged += Item_PropertyChanged;
            }
        }
        if (e.OldItems != null)
        {
            foreach (CartItem item in e.OldItems)
            {
                item.PropertyChanged -= Item_PropertyChanged;
            }
        }
        UpdateTotals();
    }

    private void Item_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CartItem.Quantity))
        {
            UpdateTotals();
        }
    }

    private void UpdateTotals()
    {
        Subtotal = CartItems.Sum(i => i.Total);
        VatTotal = CartItems.Sum(i => i.VatAmount);
        TotalAmount = Subtotal + VatTotal;
        OnPropertyChanged(nameof(ChangeGiven));
    }

    [RelayCommand]
    private async Task AddByBarcodeAsync(string barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode)) return;

        ErrorMessage = string.Empty;
        try
        {
            Product? product = null;

            // Search product Catalog with AsNoTracking for fast low-memory lookup
            await Task.Run(() =>
            {
                using var db = new CashierDbContext();
                product = db.Products.AsNoTracking().FirstOrDefault(p => p.Barcode == barcode && p.IsActive);
            });

            if (product != null)
            {
                var existing = CartItems.FirstOrDefault(i => i.ProductId == product.Id);
                if (existing != null)
                {
                    existing.Quantity += 1m;
                }
                else
                {
                    CartItems.Add(new CartItem
                    {
                        ProductId = product.Id,
                        Barcode = product.Barcode,
                        NameEn = product.NameEn,
                        NameAr = product.NameAr,
                        UnitPrice = product.Price,
                        VatRate = product.VatRate,
                        Quantity = 1m
                    });
                }
                SearchText = string.Empty;
            }
            else
            {
                ErrorMessage = $"Barcode {barcode} not found.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SearchAndAddAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchText)) return;

        // Try direct barcode first
        var barcode = SearchText.Trim();
        Product? product = null;

        await Task.Run(() =>
        {
            using var db = new CashierDbContext();
            product = db.Products.AsNoTracking().FirstOrDefault(p => 
                p.Barcode == barcode || 
                p.NameEn.ToLower() == barcode.ToLower() ||
                p.NameAr == barcode);
        });

        if (product != null)
        {
            var existing = CartItems.FirstOrDefault(i => i.ProductId == product.Id);
            if (existing != null)
            {
                existing.Quantity += 1m;
            }
            else
            {
                CartItems.Add(new CartItem
                {
                    ProductId = product.Id,
                    Barcode = product.Barcode,
                    NameEn = product.NameEn,
                    NameAr = product.NameAr,
                    UnitPrice = product.Price,
                    VatRate = product.VatRate,
                    Quantity = 1m
                });
            }
            SearchText = string.Empty;
        }
        else
        {
            await AddByBarcodeAsync(barcode);
        }
    }

    [RelayCommand]
    private void RemoveItem(CartItem item)
    {
        if (item != null)
        {
            CartItems.Remove(item);
        }
    }

    [RelayCommand]
    private void ClearCart()
    {
        CartItems.Clear();
        CashReceived = 0m;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private async Task CheckoutAsync()
    {
        ErrorMessage = string.Empty;

        if (!CartItems.Any())
        {
            ErrorMessage = "Cart is empty.";
            return;
        }

        if (_mainViewModel.ActiveShift == null)
        {
            ErrorMessage = _localizationService.GetString("ShiftRequired");
            return;
        }

        if (CashReceived < TotalAmount)
        {
            ErrorMessage = "Cash received is less than total amount.";
            return;
        }

        try
        {
            var activeShiftId = _mainViewModel.ActiveShift.Id;
            Sale? savedSale = null;

            await Task.Run(async () =>
            {
                using var db = new CashierDbContext();

                // Open atomic Database Transaction for complete checkout security
                using var transaction = await db.Database.BeginTransactionAsync();
                try
                {
                    // 1. Generate unique sequential Receipt ID (RCP-YYYYMMDD-NNNN)
                    var todayStr = DateTime.UtcNow.ToString("yyyyMMdd");
                    var todaySalesCount = db.Sales.Count(s => s.ReceiptNumber.StartsWith($"RCP-{todayStr}")) + 1;
                    var receiptNumber = $"RCP-{todayStr}-{todaySalesCount:D4}";

                    // Create Sale Header
                    var sale = new Sale
                    {
                        ShiftId = activeShiftId,
                        ReceiptNumber = receiptNumber,
                        Subtotal = Subtotal,
                        VatTotal = VatTotal,
                        TotalAmount = TotalAmount,
                        CashReceived = CashReceived,
                        ChangeGiven = ChangeGiven,
                        CreatedAt = DateTime.UtcNow
                    };

                    db.Sales.Add(sale);
                    await db.SaveChangesAsync(); // Generates Sale.Id

                    // 2. Perform Stock Adjustments and write ledger StockMovements
                    foreach (var item in CartItems)
                    {
                        var dbProduct = db.Products.FirstOrDefault(p => p.Id == item.ProductId);
                        if (dbProduct == null)
                        {
                            throw new InvalidOperationException($"Product ID {item.ProductId} not found.");
                        }

                        // Check stock levels
                        if (dbProduct.CurrentStock < item.Quantity)
                        {
                            throw new InvalidOperationException($"Insufficient stock for {dbProduct.NameEn}. Available: {dbProduct.CurrentStock}");
                        }

                        decimal before = dbProduct.CurrentStock;
                        dbProduct.CurrentStock -= item.Quantity;
                        decimal after = dbProduct.CurrentStock;

                        // Insert immutable ledger log
                        var movement = new StockMovement
                        {
                            ProductId = dbProduct.Id,
                            QuantityBefore = before,
                            QuantityAfter = after,
                            QuantityChange = -item.Quantity,
                            Reason = "Sale",
                            CreatedAt = DateTime.UtcNow
                        };
                        db.StockMovements.Add(movement);

                        // Save SaleItem Snapshot
                        var saleItem = new SaleItem
                        {
                            SaleId = sale.Id,
                            ProductId = dbProduct.Id,
                            Quantity = item.Quantity,
                            UnitPrice = item.UnitPrice,
                            VatRate = item.VatRate,
                            Total = item.Total
                        };
                        db.SaleItems.Add(saleItem);
                    }

                    await db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    // Re-query the sale with loaded relations for printing
                    savedSale = db.Sales
                        .Include(s => s.SaleItems)
                        .ThenInclude(si => si.Product)
                        .FirstOrDefault(s => s.Id == sale.Id);
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });

            if (savedSale != null)
            {
                // Trigger receipt printer & cash drawer RJ11 kicks
                await _hardwareService.PrintReceiptAsync(savedSale);

                // Reset Cart state
                CartItems.Clear();
                CashReceived = 0m;
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Checkout Failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private void CloseDrawerPopup()
    {
        ShowDrawerOpenPopup = false;
    }

    private void Hardware_OnReceiptPrinted(string receipt)
    {
        // Pipe the receipt output back to the Virtual Receipt monitor in the View
        VirtualPrinterOutput = receipt;
    }

    private void Hardware_OnDrawerKicked()
    {
        ShowDrawerOpenPopup = true;
    }

    // Clean up event handlers
    public void Cleanup()
    {
        _hardwareService.OnReceiptPrinted -= Hardware_OnReceiptPrinted;
        _hardwareService.OnDrawerKicked -= Hardware_OnDrawerKicked;
    }
}
