using System.Threading.Tasks;
using DotnetCashierSystem.Database.Entities;

namespace DotnetCashierSystem.Services;

public interface IHardwareService
{
    bool IsPrinterConnected { get; }
    bool IsDrawerConnected { get; }
    string PortName { get; set; }
    bool UseSimulationMode { get; set; }

    // Events for local simulation UI representation
    event System.Action<string>? OnReceiptPrinted;
    event System.Action? OnDrawerKicked;

    Task<bool> InitializeAsync();
    Task PrintReceiptAsync(Sale sale);
    Task KickDrawerAsync();
}
