using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DotnetCashierSystem.Database;
using DotnetCashierSystem.Database.Entities;
using DotnetCashierSystem.Services;

namespace DotnetCashierSystem.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public ILocalizationService Localization { get; }
    public IHardwareService Hardware { get; }

    [ObservableProperty]
    private ViewModelBase? _currentViewModel;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoggedIn))]
    [NotifyPropertyChangedFor(nameof(IsAdmin))]
    private User? _currentUser;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShiftActive))]
    private Shift? _activeShift;

    [ObservableProperty]
    private decimal _shiftOpeningCash = 500m; // Default starting float

    [ObservableProperty]
    private decimal _shiftClosingCash;

    [ObservableProperty]
    private bool _showShiftModal;

    [ObservableProperty]
    private string _shiftErrorMessage = string.Empty;

    public bool IsLoggedIn => CurrentUser != null;
    public bool IsAdmin => CurrentUser != null && CurrentUser.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
    public bool IsShiftActive => ActiveShift != null;

    public MainViewModel()
    {
        // 1. Initialize core services
        Localization = new LocalizationService();
        Hardware = new HardwareService { UseSimulationMode = true }; // Simulation by default for testing
        
        // Listen to localization updates to alert the Main Window's FlowDirection
        Localization.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(ILocalizationService.FlowDirection))
            {
                OnPropertyChanged(nameof(FlowDirectionString));
            }
        };

        // 2. Initialize SQLite Database schemas and seed catalog
        using (var db = new CashierDbContext())
        {
            DatabaseInitializer.Initialize(db);
        }

        // 3. Start at Login View
        NavigateToLogin();
    }

    public string FlowDirectionString => Localization.FlowDirection;

    public void SetCurrentUser(User user)
    {
        CurrentUser = user;
        
        // Check if there is an active unclosed shift for this cashier in the database
        using (var db = new CashierDbContext())
        {
            var existingShift = db.Shifts
                .FirstOrDefault(s => s.CashierId == user.Id && s.ClosedAt == null);
            
            if (existingShift != null)
            {
                ActiveShift = existingShift;
                NavigateToCart();
            }
            else
            {
                // Prompt shift start modal
                ShowShiftModal = true;
                NavigateToCart();
            }
        }
    }

    [RelayCommand]
    private void ToggleLanguage()
    {
        var target = Localization.CurrentLanguage == "ar" ? "en" : "ar";
        Localization.SetLanguage(target);
    }

    [RelayCommand]
    private void NavigateToCart()
    {
        if (!IsLoggedIn) return;
        
        // Clean up old viewmodel event hooks if needed
        if (CurrentViewModel is CartViewModel oldCart)
        {
            oldCart.Cleanup();
        }

        CurrentViewModel = new CartViewModel(this, Localization, Hardware);
    }

    [RelayCommand]
    private void NavigateToInventory()
    {
        if (!IsLoggedIn || !IsAdmin) return;
        CurrentViewModel = new InventoryViewModel(this, Localization);
    }

    [RelayCommand]
    private void Logout()
    {
        // Clean up cart listeners
        if (CurrentViewModel is CartViewModel cart)
        {
            cart.Cleanup();
        }

        CurrentUser = null;
        ActiveShift = null;
        ShowShiftModal = false;
        NavigateToLogin();
    }

    private void NavigateToLogin()
    {
        CurrentViewModel = new LoginViewModel(this, Localization);
    }

    [RelayCommand]
    private async Task OpenShiftAsync()
    {
        ShiftErrorMessage = string.Empty;
        if (CurrentUser == null) return;

        try
        {
            var cashierId = CurrentUser.Id;
            Shift? newShift = null;

            await Task.Run(() =>
            {
                using var db = new CashierDbContext();
                
                // Double check no active shift
                var active = db.Shifts.FirstOrDefault(s => s.CashierId == cashierId && s.ClosedAt == null);
                if (active != null)
                {
                    newShift = active;
                    return;
                }

                newShift = new Shift
                {
                    CashierId = cashierId,
                    OpenedAt = DateTime.UtcNow,
                    OpeningCash = ShiftOpeningCash
                };

                db.Shifts.Add(newShift);
                db.SaveChanges();
            });

            ActiveShift = newShift;
            ShowShiftModal = false;
        }
        catch (Exception ex)
        {
            ShiftErrorMessage = $"Failed to open shift: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task CloseShiftAsync()
    {
        ShiftErrorMessage = string.Empty;
        if (ActiveShift == null) return;

        try
        {
            var shiftId = ActiveShift.Id;
            await Task.Run(() =>
            {
                using var db = new CashierDbContext();
                var shift = db.Shifts.FirstOrDefault(s => s.Id == shiftId);
                if (shift != null)
                {
                    shift.ClosedAt = DateTime.UtcNow;
                    shift.ClosingCash = ShiftClosingCash;
                    db.SaveChanges();
                }
            });

            ActiveShift = null;
            ShowShiftModal = true; // Prompt for new shift starts
        }
        catch (Exception ex)
        {
            ShiftErrorMessage = $"Failed to close shift: {ex.Message}";
        }
    }

    [RelayCommand]
    private void CancelShiftPrompt()
    {
        ShowShiftModal = false;
    }

    [RelayCommand]
    private void TriggerOpenShiftPrompt()
    {
        if (IsLoggedIn)
        {
            ShowShiftModal = true;
        }
    }
}
