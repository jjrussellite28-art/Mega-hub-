using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Laptop battery chip for the banners. Windows reports "no battery" on a desktop PC, so the chip hides itself there.
public static class LaptopBattery
{
    [StructLayout(LayoutKind.Sequential)] struct PowerStatus { public byte AC, Flag, Percent, Saver; public int LifeTime, FullLifeTime; }
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out PowerStatus s);

    public static bool Read(out int percent, out bool charging)
    {
        percent = 0; charging = false;
        try
        {
            if (!GetSystemPowerStatus(out var s) || (s.Flag & 128) != 0 || s.Percent > 100) return false;   // 128 = no battery (desktop PC)
            percent = s.Percent; charging = s.AC == 1;
            return true;
        }
        catch { return false; }
    }

    public static Control Chip()
    {
        var txt = Ui.Text("", 18, true, "#FFFFFF");
        var box = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 3), BorderThickness = new Thickness(1.5), BorderBrush = Ui.B("#668BC4FF"), Background = Ui.B("#22FFFFFF"), VerticalAlignment = VerticalAlignment.Center, Child = txt };
        void Upd()
        {
            if (!Read(out var p, out var ch)) { box.IsVisible = false; return; }
            box.IsVisible = true;
            txt.Text = (ch ? "⚡ " : "💻 ") + p + "%";
            txt.Foreground = Ui.B(!ch && p <= 20 ? "#FF8A7A" : "#FFFFFF");
        }
        var tm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        tm.Tick += (_, _) => Upd();
        box.AttachedToVisualTree += (_, _) => { tm.Start(); Upd(); };
        box.DetachedFromVisualTree += (_, _) => tm.Stop();
        Upd();
        return box;
    }
}
