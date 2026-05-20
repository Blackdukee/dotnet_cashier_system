using System;
using System.Windows;
using System.Windows.Media;

namespace dotnet_cashier_system;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Enforce software rendering fallback to eliminate GPU bottlenecks on weak integrated chips
        System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        
        base.OnStartup(e);
    }
}
