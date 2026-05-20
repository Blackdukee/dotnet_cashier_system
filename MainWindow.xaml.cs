using System;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DotnetCashierSystem.ViewModels;

namespace dotnet_cashier_system;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly StringBuilder _barcodeBuffer = new();
    private DateTime _lastKeyPressTime = DateTime.MinValue;
    private const int MaxKeystrokeDelayMs = 50; // Delay threshold for barcode scanning

    public MainWindow()
    {
        InitializeComponent();

        // 1. Initialize and bind MainViewModel as DataContext
        var mainViewModel = new MainViewModel();
        DataContext = mainViewModel;

        // 2. Register global PreviewKeyDown event handler for barcode scanner and hotkeys
        PreviewKeyDown += MainWindow_PreviewKeyDown;
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // 1. Core verification: only process hotkeys and scans if logged in and MainViewModel is active
        if (DataContext is not MainViewModel mainVM)
        {
            return;
        }

        // 2. Global Hotkeys Handling
        if (mainVM.CurrentViewModel is CartViewModel cartVM)
        {
            // F12: Instant checkout shortcut
            if (e.Key == Key.F12)
            {
                if (cartVM.CheckoutCommand.CanExecute(null))
                {
                    cartVM.CheckoutCommand.Execute(null);
                    e.Handled = true;
                    return;
                }
            }

            // Delete: Void selected cart item (ignored if user is currently typing in an input TextBox)
            if (e.Key == Key.Delete)
            {
                if (FocusManager.GetFocusedElement(this) is not TextBox)
                {
                    if (cartVM.SelectedCartItem != null)
                    {
                        if (cartVM.RemoveItemCommand.CanExecute(cartVM.SelectedCartItem))
                        {
                            cartVM.RemoveItemCommand.Execute(cartVM.SelectedCartItem);
                            e.Handled = true;
                            return;
                        }
                    }
                }
            }
        }

        // 3. Global Barcode Keyboard Emulator Hook
        if (mainVM.CurrentViewModel is CartViewModel activeCartVM)
        {
            // Ignore modifier keys so they don't break sequence timing or clear the buffer
            if (IsModifierKey(e.Key))
            {
                return;
            }

            // Map Key to character
            char ch = GetCharFromKey(e.Key);

            if (ch == '\0')
            {
                // If it is an Enter key, check if we have a scanned barcode
                if (e.Key == Key.Enter)
                {
                    var now = DateTime.UtcNow;
                    var elapsed = (now - _lastKeyPressTime).TotalMilliseconds;

                    // If we have accumulated a valid barcode rapidly, process it
                    if (_barcodeBuffer.Length >= 6 && elapsed <= MaxKeystrokeDelayMs)
                    {
                        string barcode = _barcodeBuffer.ToString().Trim();
                        _barcodeBuffer.Clear();

                        if (activeCartVM.AddByBarcodeCommand.CanExecute(barcode))
                        {
                            activeCartVM.AddByBarcodeCommand.Execute(barcode);
                        }

                        e.Handled = true; // Mark as handled to prevent standard Enter key behavior on active controls
                        return;
                    }

                    // Otherwise, just clear the buffer
                    _barcodeBuffer.Clear();
                }
                return;
            }

            var currentTime = DateTime.UtcNow;
            var timeDiff = (currentTime - _lastKeyPressTime).TotalMilliseconds;
            _lastKeyPressTime = currentTime;

            // If the delay between keys is too long, we assume it's manual typing, so we reset the buffer
            if (timeDiff > MaxKeystrokeDelayMs)
            {
                _barcodeBuffer.Clear();
            }

            _barcodeBuffer.Append(ch);
        }
    }

    /// <summary>
    /// Maps WPF Key enum to char representations for barcode digits and letters.
    /// </summary>
    private char GetCharFromKey(Key key)
    {
        // Standard numeric row (0-9)
        if (key >= Key.D0 && key <= Key.D9)
        {
            return (char)('0' + (key - Key.D0));
        }

        // Numpad numeric row (0-9)
        if (key >= Key.NumPad0 && key <= Key.NumPad9)
        {
            return (char)('0' + (key - Key.NumPad0));
        }

        // Alphanumeric standard letters (A-Z)
        if (key >= Key.A && key <= Key.Z)
        {
            return (char)('A' + (key - Key.A));
        }

        return '\0';
    }

    /// <summary>
    /// Returns true if the key is a standard keyboard modifier (e.g. shift, control).
    /// </summary>
    private bool IsModifierKey(Key key)
    {
        return key == Key.LeftShift || key == Key.RightShift ||
               key == Key.LeftCtrl || key == Key.RightCtrl ||
               key == Key.LeftAlt || key == Key.RightAlt ||
               key == Key.CapsLock;
    }
}