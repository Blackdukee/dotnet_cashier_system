using System;
using System.IO.Ports;
using System.Text;
using System.Threading.Tasks;
using DotnetCashierSystem.Database.Entities;

namespace DotnetCashierSystem.Services;

public class HardwareService : IHardwareService
{
    public bool IsPrinterConnected { get; private set; }
    public bool IsDrawerConnected { get; private set; }
    public string PortName { get; set; } = "COM1";
    public bool UseSimulationMode { get; set; } = true;

    public event Action<string>? OnReceiptPrinted;
    public event Action? OnDrawerKicked;

    public Task<bool> InitializeAsync()
    {
        if (UseSimulationMode)
        {
            IsPrinterConnected = true;
            IsDrawerConnected = true;
            return Task.FromResult(true);
        }

        try
        {
            using var port = new SerialPort(PortName);
            port.Open();
            IsPrinterConnected = true;
            IsDrawerConnected = true;
            return Task.FromResult(true);
        }
        catch
        {
            IsPrinterConnected = false;
            IsDrawerConnected = false;
            return Task.FromResult(false);
        }
    }

    public async Task PrintReceiptAsync(Sale sale)
    {
        // 1. Construct the standard bilingual receipt layout text
        var sb = new StringBuilder();
        sb.AppendLine("========================================");
        sb.AppendLine("          CASHIER TERMINAL POS          ");
        sb.AppendLine("         Cairo, Egypt (VAT 14%)         ");
        sb.AppendLine("========================================");
        sb.AppendLine($"Receipt: {sale.ReceiptNumber}");
        sb.AppendLine($"Date:    {sale.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine("----------------------------------------");
        sb.AppendLine("Item                     Qty    Total   ");
        sb.AppendLine("----------------------------------------");

        foreach (var item in sale.SaleItems)
        {
            var product = item.Product;
            
            // Format item line: support English + shaped Arabic reversed
            string productEn = product?.NameEn ?? "Unknown";
            string productAr = product?.NameAr ?? "غير معروف";
            string displayName = $"{productEn} / {ShapeAndReverseArabic(productAr)}";

            if (displayName.Length > 24)
            {
                displayName = displayName.Substring(0, 24);
            }

            var qtyStr = item.Quantity.ToString("F3");
            var totalStr = item.Total.ToString("F2");

            sb.AppendLine($"{displayName.PadRight(24)}{qtyStr.PadLeft(7)}{totalStr.PadLeft(9)}");
        }

        sb.AppendLine("----------------------------------------");
        sb.AppendLine($"Subtotal:                 {sale.Subtotal.ToString("F2").PadLeft(14)} EGP");
        sb.AppendLine($"VAT (Total):              {sale.VatTotal.ToString("F2").PadLeft(14)} EGP");
        sb.AppendLine($"Grand Total:              {sale.TotalAmount.ToString("F2").PadLeft(14)} EGP");
        sb.AppendLine("----------------------------------------");
        sb.AppendLine($"Paid:                     {sale.CashReceived.ToString("F2").PadLeft(14)} EGP");
        sb.AppendLine($"Change:                   {sale.ChangeGiven.ToString("F2").PadLeft(14)} EGP");
        sb.AppendLine("========================================");
        sb.AppendLine("      Thank you for your visit!         ");
        sb.AppendLine("      " + ShapeAndReverseArabic("شكراً لزيارتكم"));
        sb.AppendLine("========================================");
        sb.AppendLine("\n\n\n"); // Line feeds for paper cut space

        string receiptContent = sb.ToString();

        if (UseSimulationMode)
        {
            // Simulate printing and drawer kick immediately
            OnReceiptPrinted?.Invoke(receiptContent);
            await KickDrawerAsync();
            return;
        }

        // 2. Real ESC/POS Printer Printing
        try
        {
            using var port = new SerialPort(PortName, 9600, Parity.None, 8, StopBits.One);
            port.Open();

            // ESC/POS Initialization sequence: ESC @ (0x1B, 0x40)
            byte[] init = new byte[] { 0x1B, 0x40 };
            port.Write(init, 0, init.Length);

            // Select Arabic Character Table CP864 sequence: ESC t 25 (0x1B, 0x74, 0x25)
            byte[] arabicTable = new byte[] { 0x1B, 0x74, 0x25 };
            port.Write(arabicTable, 0, arabicTable.Length);

            // Enable code page mapping provider in .NET Core/10
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var cp864 = Encoding.GetEncoding(864);

            byte[] bodyBytes = cp864.GetBytes(receiptContent);
            port.Write(bodyBytes, 0, bodyBytes.Length);

            // Epson drawer kick pulse command: ESC p 0 25 250 (0x1B, 0x70, 0x00, 0x19, 0xFA)
            byte[] kickDrawer = new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA };
            port.Write(kickDrawer, 0, kickDrawer.Length);

            // Paper cutting command: GS V 65 16 (0x1D, 0x56, 0x41, 0x10)
            byte[] cutPaper = new byte[] { 0x1D, 0x56, 0x41, 0x10 };
            port.Write(cutPaper, 0, cutPaper.Length);

            OnReceiptPrinted?.Invoke(receiptContent);
            OnDrawerKicked?.Invoke();
        }
        catch (Exception ex)
        {
            // Fallback to simulation printout with warning
            string fallbackContent = $"[HARDWARE WARNING: Failed to print to Port {PortName} ({ex.Message}). Simulated printout below:]\n\n" + receiptContent;
            OnReceiptPrinted?.Invoke(fallbackContent);
            OnDrawerKicked?.Invoke();
        }
    }

    public Task KickDrawerAsync()
    {
        OnDrawerKicked?.Invoke();
        return Task.CompletedTask;
    }

    // A helper method that shapes and reverses Arabic words to render correctly on legacy printers
    public string ShapeAndReverseArabic(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;

        var words = input.Split(' ');
        for (int i = 0; i < words.Length; i++)
        {
            if (ContainsArabic(words[i]))
            {
                words[i] = ReverseWord(ShapeArabicGlyphs(words[i]));
            }
        }

        // To print RTL overall, we also reverse the order of words in the Arabic sentence!
        Array.Reverse(words);
        return string.Join(" ", words);
    }

    private bool ContainsArabic(string text)
    {
        foreach (char c in text)
        {
            if (c >= 0x0600 && c <= 0x06FF) return true;
        }
        return false;
    }

    private string ReverseWord(string word)
    {
        char[] arr = word.ToCharArray();
        Array.Reverse(arr);
        return new string(arr);
    }

    // Shape standard Arabic letters into connected Presentation Forms-B shapes
    private string ShapeArabicGlyphs(string text)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            char current = text[i];
            
            if (current < 0x0600 || current > 0x06FF)
            {
                sb.Append(current);
                continue;
            }

            bool hasPrev = i > 0 && IsArabicConnectableLeft(text[i - 1]);
            bool hasNext = i < text.Length - 1 && IsArabicConnectableRight(text[i + 1]);

            char shaped = ShapeCharacter(current, hasPrev, hasNext);
            sb.Append(shaped);
        }

        return sb.ToString();
    }

    private bool IsArabicConnectableLeft(char c)
    {
        // Letters that don't connect to the left
        string nonConnectors = "أادذرٍزوؤة";
        return !nonConnectors.Contains(c) && (c >= 0x0600 && c <= 0x06FF);
    }

    private bool IsArabicConnectableRight(char c)
    {
        return c >= 0x0600 && c <= 0x06FF;
    }

    private char ShapeCharacter(char c, bool hasPrev, bool hasNext)
    {
        // Map standard characters based on surrounding letters to Arabic Presentation Forms-B
        switch (c)
        {
            case 'ا': return hasPrev ? 'ﺎ' : 'ا';
            case 'أ': return hasPrev ? 'ﺄ' : 'أ';
            case 'ب':
                if (hasPrev && hasNext) return 'ﺒ';
                if (hasPrev) return 'ﺐ';
                if (hasNext) return 'ﺑ';
                return 'ب';
            case 'ت':
                if (hasPrev && hasNext) return 'ﺘ';
                if (hasPrev) return 'ﺖ';
                if (hasNext) return 'ﺗ';
                return 'ت';
            case 'ج':
                if (hasPrev && hasNext) return 'ﺠ';
                if (hasPrev) return 'ﺞ';
                if (hasNext) return 'ﺟ';
                return 'ج';
            case 'ح':
                if (hasPrev && hasNext) return 'ﺤ';
                if (hasPrev) return 'ﺢ';
                if (hasNext) return 'ﺣ';
                return 'ح';
            case 'خ':
                if (hasPrev && hasNext) return 'ﺨ';
                if (hasPrev) return 'ﺦ';
                if (hasNext) return 'ﺧ';
                return 'خ';
            case 'د': return hasPrev ? 'ﺪ' : 'د';
            case 'ذ': return hasPrev ? 'ﺬ' : 'ذ';
            case 'ر': return hasPrev ? 'ﺮ' : 'ر';
            case 'ز': return hasPrev ? 'ﺰ' : 'ز';
            case 'س':
                if (hasPrev && hasNext) return 'ﺴ';
                if (hasPrev) return 'ﺲ';
                if (hasNext) return 'ﺳ';
                return 'س';
            case 'ش':
                if (hasPrev && hasNext) return 'ﺸ';
                if (hasPrev) return 'ﺶ';
                if (hasNext) return 'ﺷ';
                return 'ش';
            case 'ع':
                if (hasPrev && hasNext) return 'ﻌ';
                if (hasPrev) return 'ﻊ';
                if (hasNext) return 'ﻋ';
                return 'ع';
            case 'ف':
                if (hasPrev && hasNext) return 'ﻔ';
                if (hasPrev) return 'ﻒ';
                if (hasNext) return 'ﻓ';
                return 'ف';
            case 'ق':
                if (hasPrev && hasNext) return 'ﻘ';
                if (hasPrev) return 'ﻖ';
                if (hasNext) return 'ﻗ';
                return 'ق';
            case 'ك':
                if (hasPrev && hasNext) return 'ﻜ';
                if (hasPrev) return 'ﻚ';
                if (hasNext) return 'ﻛ';
                return 'ك';
            case 'ل':
                if (hasPrev && hasNext) return 'ﻠ';
                if (hasPrev) return 'ﻞ';
                if (hasNext) return 'ﻟ';
                return 'ل';
            case 'م':
                if (hasPrev && hasNext) return 'ﻤ';
                if (hasPrev) return 'ﻢ';
                if (hasNext) return 'ﻣ';
                return 'م';
            case 'ن':
                if (hasPrev && hasNext) return 'ﻨ';
                if (hasPrev) return 'ﻦ';
                if (hasNext) return 'ﻧ';
                return 'ن';
            case 'ه':
                if (hasPrev && hasNext) return 'ﻬ';
                if (hasPrev) return 'ﻪ';
                if (hasNext) return 'ﻫ';
                return 'ه';
            case 'و': return hasPrev ? 'ﻮ' : 'و';
            case 'ي':
                if (hasPrev && hasNext) return 'ﻴ';
                if (hasPrev) return 'ﻲ';
                if (hasNext) return 'ﻳ';
                return 'ي';
            case 'ة': return hasPrev ? 'ﺔ' : 'ة';
            default: return c;
        }
    }
}
