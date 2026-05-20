using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DotnetCashierSystem.Database;
using DotnetCashierSystem.Database.Entities;
using DotnetCashierSystem.Services;

namespace DotnetCashierSystem.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;
    private readonly ILocalizationService _localizationService;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public LoginViewModel(MainViewModel mainViewModel, ILocalizationService localizationService)
    {
        _mainViewModel = mainViewModel;
        _localizationService = localizationService;
    }

    [RelayCommand]
    private async Task LoginAsync(object? passwordBox)
    {
        ErrorMessage = string.Empty;

        if (passwordBox is System.Windows.Controls.PasswordBox pb)
        {
            Password = pb.Password;
        }

        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = _localizationService.GetString("LoginError");
            return;
        }

        try
        {
            // Execute DB credentials check on background thread to prevent UI freezing
            await Task.Run(() =>
            {
                using var db = new CashierDbContext();
                var user = db.Users.FirstOrDefault(u => u.Username.ToLower() == Username.ToLower());
                
                if (user != null && BCrypt.Net.BCrypt.Verify(Password, user.PasswordHash))
                {
                    // Success! Switch screen on UI thread
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        _mainViewModel.SetCurrentUser(user);
                    });
                }
                else
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        ErrorMessage = _localizationService.GetString("LoginError");
                    });
                }
            });
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }
    }
}
