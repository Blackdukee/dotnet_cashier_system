# Detailed Phase-by-Phase Implementation Plan

This document serves as the full architectural blueprint for each phase of implementing the **.NET 10 WPF Cashier System**. Each phase details the design patterns, code layouts, styling structures, and hardware interactions needed to meet our target performance constraints (memory < 80MB, 60FPS UI).

---

## Phase 1: Project Initialization & Infrastructure

In this phase, we establish the project structure, compile-time target, NuGet dependencies, global layout configurations, and high-performance design-system overrides.

### 1.1 Project Initialization & Dependencies
We create the project targeting `.NET 10.0` for Windows:
```bash
dotnet new wpf -o DotnetCashierSystem
```
Add the following NuGet dependencies in `DotnetCashierSystem.csproj`:
```xml
<ItemGroup>
  <PackageReference Include="CommunityToolkit.Mvvm" Version="8.2.2" />
  <PackageReference Include="MaterialDesignThemes" Version="5.0.0" />
  <PackageReference Include="MaterialDesignColors" Version="3.0.0" />
  <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="8.0.4" />
  <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="8.0.4">
    <PrivateAssets>all</PrivateAssets>
    <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
  </PackageReference>
  <PackageReference Include="BCrypt.Net-Next" Version="4.0.3" />
  <PackageReference Include="System.IO.Ports" Version="8.0.0" />
</ItemGroup>
```

### 1.2 Performance-Tuned Global Resource Dict (`Resources/Styles.xaml`)
To eliminate the overhead of drop shadows and ripple computations on legacy hardware, we create `Styles.xaml` which imports Material Design with performance overrides:
- Set `ShadowAssist.ShadowDepth` to `Depth0` globally.
- Disable `RippleAssist` on all controls.
- Utilize standard styling templates bound as `StaticResource`.

### 1.3 Software Rendering Configuration (`App.xaml.cs`)
To prevent legacy Intel integrated GPUs from bottlenecking, we force a software-rendering fallback directly in the application startup sequence:
```csharp
using System.Windows;
using System.Windows.Media;

namespace DotnetCashierSystem
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Force Software Rendering for weak GPUs
            RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
            base.OnStartup(e);
        }
    }
}
```

### 1.4 Localization Resources (`Resources/Strings.resx` & `Strings.ar.resx`)
We build standard resx files containing bilingual keys:
- `LoginTitle` / `تسجيل الدخول`
- `Username` / `اسم المستخدم`
- `Password` / `كلمة المرور`
- `Checkout` / `الدفع (F12)`
- `VoidItem` / `حذف العنصر (Del)`
- `Total` / `الإجمالي`
- `Receipt` / `الفاتورة`

---

## Phase 2: Database Schema & Entity Framework Core

We construct our normalized relational model using EF Core. To guarantee data auditing and pricing stability, line-level sale records are snapshot tables decoupled from active catalog records.

```mermaid
classDiagram
    class User {
        +int Id
        +string Username
        +string PasswordHash
        +string Role
    }
    class Product {
        +int Id
        +string Barcode
        +string NameEn
        +string NameAr
        +decimal Price
        +decimal VatRate
        +decimal CurrentStock
    }
    class Shift {
        +int Id
        +int CashierId
        +DateTime OpenedAt
        +DateTime? ClosedAt
        +decimal OpeningCash
        +decimal? ClosingCash
    }
    class Sale {
        +int Id
        +int ShiftId
        +string ReceiptNumber
        +decimal Subtotal
        +decimal VatTotal
        +decimal TotalAmount
        +decimal CashReceived
        +decimal ChangeGiven
        +DateTime CreatedAt
    }
    class SaleItem {
        +int Id
        +int SaleId
        +int ProductId
        +decimal Quantity
        +decimal UnitPrice
        +decimal VatRate
        +decimal Total
    }
    class StockMovement {
        +int Id
        +int ProductId
        +decimal QuantityBefore
        +decimal QuantityAfter
        +decimal QuantityChange
        +string Reason
        +DateTime CreatedAt
    }

    User --> Shift : opens
    Shift --> Sale : records
    Sale *-- SaleItem : contains
    Product --> SaleItem : sold
    Product --> StockMovement : logs
```

### 2.1 EF Core Context & Configurations (`CashierDbContext.cs`)
We enforce indexing, unique constraints, and high-precision decimal representation:
- Add a unique index to `Product.Barcode` for high-speed lookups.
- Add a unique index to `User.Username`.
- Configure decimals to `decimal(18,2)` or `decimal(18,3)` (for fractional stocks).

### 2.2 Seeding System (`DatabaseInitializer.cs`)
On app initialization, `EnsureCreated()` is triggered. If the database is new, we seed:
- `admin` (Role: Admin) -> Password: `admin` (BCrypt hashed).
- `cashier` (Role: Cashier) -> Password: `cashier` (BCrypt hashed).
- Catalog of standard retail products:
  - Milk 1L (`NameAr`: "حليب 1 لتر", `Barcode`: "6221000123456", `Price`: 35.00, `VatRate`: 0.14)
  - Bread (`NameAr`: "خبز", `Barcode`: "6221000789012", `Price`: 5.00, `VatRate`: 0.00)
  - Cheese 500g (`NameAr`: "جبنة 500 جرام", `Barcode`: "6221000987654", `Price`: 45.00, `VatRate`: 0.14)
  - Rice 1kg (`NameAr`: "أرز 1 كجم", `Barcode`: "6221000456789", `Price`: 28.00, `VatRate`: 0.14)

---

## Phase 3: Core MVVM ViewModels

Using `CommunityToolkit.Mvvm`, we implement our reactive logic with source-generated property injection to eliminate boilerplates.

### 3.1 Localization and View Orchestration (`MainViewModel.cs`)
Manages screen transitions and layout swapping:
- `CurrentViewModel`: Property to manage view switching.
- `FlowDirection`: Exposes `RightToLeft` or `LeftToRight` based on active locale.
- `ToggleLanguageCommand`: Re-loads localization resources, flips `FlowDirection`, and notifies active bindings.

### 3.2 Secure Transaction Checkout (`CartViewModel.cs`)
Encapsulates transaction-safe POS purchases. 
- `CartItems`: An `ObservableCollection` representing currently added products.
- Calculations use standard `decimal` variables to avoid floating point errors:
  - `Subtotal` = $\sum (\text{Price} \times \text{Quantity})$
  - `VatTotal` = $\sum (\text{Price} \times \text{Quantity} \times \text{VatRate})$
  - `Total` = `Subtotal` + `VatTotal`
- **Checkout Command Steps**:
  1. Open database connection.
  2. Initiate transaction: `using var transaction = await dbContext.Database.BeginTransactionAsync()`.
  3. Validate active stock levels for every item in the cart.
  4. Generate receipt number (`RCP-YYYYMMDD-NNNN`).
  5. Deduct inventory levels from the product catalog and write to the immutable `StockMovement` table.
  6. Insert `Sale` and `SaleItem` rows.
  7. Save changes and commit transaction.
  8. Call the physical/simulated printer and drawer trigger services.
  9. Clear the cart and refresh localized screen stats.

---

## Phase 4: Bilingual UI & Custom WPF Components

We optimize standard WPF layouts to reduce tree complexity and utilize native virtualization.

### 4.1 Flat Visual Tree & Grid Styling (`CartView.xaml`)
To preserve memory, nesting is strictly constrained. The visual tree utilizes a clean layout:
- Left-side POS Terminal Grid:
  - Custom recycling-enabled `DataGrid` displaying active items:
    ```xml
    <DataGrid VirtualizingStackPanel.IsVirtualizing="True"
              VirtualizingStackPanel.VirtualizationMode="Recycling"
              ScrollViewer.CanContentScroll="True"
              SelectionMode="Single"
              AutoGenerateColumns="False">
    ```
- Right-side Stats & Action Panel:
  - Dynamic display showing Cashier details, active shift figures, large payment numeric controls, and a preview panel for the Virtual Printer.

### 4.2 Keyboard Navigation Binding
Global keyboard hooks bind keys to VM commands:
- `<KeyBinding Key="F12" Command="{Binding CheckoutCommand}" />`
- `<KeyBinding Key="Delete" Command="{Binding VoidItemCommand}" />`

---

## Phase 5: Native Hardware Integrations & Simulation System

This phase encapsulates raw barcode processing, custom serial COM triggers, CP864 Arabic printer glyph translation, and in-app debugging displays.

### 5.1 Keyboard Emulation Barcode Hook (`MainWindow.xaml.cs`)
Most barcode scanners function as keyboard emulators. To capture rapid scans without losing keyboard focus, we implement a background buffer and timing window hook:
- Track intervals between sequential key entries.
- If key intervals are `< 50ms`, they are flagged as incoming scanner codes.
- Accumulate digits. Upon hitting `Enter`, check the buffer length. If it is 13 digits, intercept the event, pass the barcode to `CartViewModel.AddByBarcodeCommand`, clear the buffer, and mark the event as handled (`e.Handled = true`).

```csharp
private DateTime _lastKeyDown = DateTime.MinValue;
private StringBuilder _barcodeBuffer = new StringBuilder();

private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
{
    var now = DateTime.Now;
    var elapsed = now - _lastKeyDown;
    _lastKeyDown = now;

    // Reset buffer if elapsed time is too long (manual typing)
    if (elapsed.TotalMilliseconds > 50)
    {
        _barcodeBuffer.Clear();
    }

    // Capture numeric keys
    if (e.Key >= Key.D0 && e.Key <= Key.D9)
    {
        _barcodeBuffer.Append((char)('0' + (e.Key - Key.D0)));
    }
    else if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9)
    {
        _barcodeBuffer.Append((char)('0' + (e.Key - Key.NumPad0)));
    }
    else if (e.Key == Key.Enter)
    {
        if (_barcodeBuffer.Length >= 8) // Supports EAN-8/13
        {
            var barcode = _barcodeBuffer.ToString();
            _barcodeBuffer.Clear();
            e.Handled = true;
            
            // Execute ViewModel Command
            if (DataContext is MainViewModel mainVm && mainVm.CurrentViewModel is CartViewModel cartVm)
            {
                cartVm.AddByBarcodeCommand.Execute(barcode);
            }
        }
    }
}
```

### 5.2 ESC/POS Serial Port Triggering
The printing service connects directly to Serial ports (`System.IO.Ports.SerialPort`):
- Write native Epson commands to byte streams:
  - Init: `new byte[] { 0x1B, 0x40 }`
  - Drawer Kick: `new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA }`
  - Cut Paper: `new byte[] { 0x1D, 0x56, 0x41, 0x10 }`

### 5.3 Arabic Glyph Shaping & Reversing for CP864
Since legacy receipt printers do not render native Arabic text alignment, our service will shape and reverse the letters before converting them to Arabic Code Page 864:
1. Parse the Arabic word layout.
2. Apply Arabic Glyph Shaping (Presentation Forms-B) to connect letters properly depending on whether they are in Isolated, Initial, Medial, or Final positions.
3. Reverse the order of characters from right-to-left.
4. Encode the output using standard CP864 character sets for the printer hardware buffer.

### 5.4 In-App Virtual Thermal Printer Simulator
For easy local testing, a **Simulated Hardware Interface** displays the exact receipt output as it would appear on real paper.
- A virtual scrollable receipt container with a font simulating dot-matrix printing.
- Integrates visual notifications like: `[HARDWARE DETECTED: Drawer Opened! 💸]` when a drawer pulse command is triggered.

---

## Phase 6: Verification & Profiling

This final phase confirms correctness, security, and the strict < 80MB memory limit under load.

### 6.1 Transaction Security Verifications
We test database rollback states by injecting simulated hardware disconnects or duplicate receipt generation. EF Core transaction logs must confirm complete data rollbacks with zero stock deductions if a crash occurs mid-process.

### 6.2 Bilingual Layout Performance Tests
Verify that switching layout `FlowDirection` executes in < 10ms and UI responsiveness remains active.

### 6.3 Memory Profiling
- Build a release package: `dotnet build -c Release`.
- Profile memory usage under sustained load (e.g. running 100 scans, checkout iterations, and report generations).
- Garbage Collector tracking must verify memory limits do not exceed **80MB** during continuous operations.
