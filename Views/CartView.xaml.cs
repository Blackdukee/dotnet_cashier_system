using System.Windows.Controls;

namespace DotnetCashierSystem.Views;

public partial class CartView : UserControl
{
    public CartView()
    {
        InitializeComponent();

        // Proactively set keyboard focus to the search bar upon screen load,
        // allowing the cashier to immediately type or scan manually without mouse clicks.
        Loaded += (s, e) => TxtSearch.Focus();
    }
}
