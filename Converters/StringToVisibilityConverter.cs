using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DotnetCashierSystem.Converters;

/// <summary>
/// A universal visibility converter that handles:
/// 1. Booleans (True = Visible)
/// 2. Strings (Not Null/Empty = Visible)
/// 3. Inversion via ConverterParameter='invert'
/// </summary>
public class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isVisible = false;

        if (value is bool b)
        {
            isVisible = b;
        }
        else if (value is string str)
        {
            isVisible = !string.IsNullOrWhiteSpace(str);
        }
        else if (value != null)
        {
            isVisible = true;
        }

        // Handle inversion
        if (parameter?.ToString()?.ToLower() == "invert")
        {
            isVisible = !isVisible;
        }

        return isVisible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
