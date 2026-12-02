using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// One small chip in the banner: just symbols for what is connected (laptop, controller, keyboard, mouse).
// Hover (or A with the controller) opens a list with names, how each is connected and battery where Windows reports it.
public static class DevicesChip
{
    [StructLayout(LayoutKind.Sequential)] struct RawList { public IntPtr Handle; public uint Type; }
    [DllImport("user32.dll")] static extern uint GetRawInputDeviceList([Out] RawList[]? list, ref uint count, uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputDeviceInfo(IntPtr dev, uint cmd, IntPtr data, ref uint size);

    // type 0 = mouse, 1 = keyboard; returns each real (not built-in, not virtual) device once
    static List<(string kind, bool bt, string name)> Peripherals()
    {
        var res = new List<(string, bool, string)>();
        try
        {
            uint n = 0, sz = (uint)Marshal.SizeOf<RawList>();
            GetRawInputDeviceList(null, ref n, sz);
            if (n == 0) return res;
            var list = new RawList[n];
            n = GetRawInputDeviceList(list, ref n, sz);
            var seen = new HashSet<string>();
            for (int i = 0; i < n; i++)
            {
                if (list[i].Type > 1) continue;
                uint len = 0;
                GetRawInputDeviceInfo(list[i].Handle, 0x20000007, IntPtr.Zero, ref len);
                if (len == 0) continue;
                var buf = Marshal.AllocHGlobal((int)len * 2 + 2);
                string path;
                try { GetRawInputDeviceInfo(list[i].Handle, 0x20000007, buf, ref len); path = Marshal.PtrToStringUni(buf) ?? ""; }
                finally { Marshal.FreeHGlobal(buf); }
                var up = path.ToUpperInvariant();
                if (up.Contains("ACPI") || up.Contains("ROOT#") || up.Contains("RDP") || up.Contains("VIGEM") || up.Contains("&COL")) { if (!up.Contains("&COL")) continue; }
                bool bt = up.Contains("BTHENUM") || up.Contains("BTHLE") || up.Contains("00001124-0000-1000-8000");
                var kind = list[i].Type == 1 ? "Keyboard" : "Mouse";
                var vid = up.Contains("VID_") ? up.Substring(up.IndexOf("VID_") + 4, 4) : "";
                var pid = up.Contains("PID_") ? up.Substring(up.IndexOf("PID_") + 4, 4) : "";
                var key = kind + bt + vid + pid;
                if (up.Contains("ACPI")) continue;
                if (!seen.Add(key)) continue;
                res.Add((kind, bt, vid != "" ? "USB device " + vid + ":" + pid : "Connected device"));
            }
        }
        catch (Exception ex) { AppLog.Write("devices: " + ex.Message); }
        return res;
    }

    static bool controllerLow => PadBattery.Level >= 0 && PadBattery.Level <= 1 && !PadBattery.Wired;

    public static Control Chip(bool controllerFocus)
    {
        var icons = new TextBlock { FontSize = 20, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
        var box = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 3), BorderThickness = new Thickness(1), BorderBrush = Ui.B("#558BC4FF"), Background = Ui.B("#22FFFFFF"), VerticalAlignment = VerticalAlignment.Center, Child = icons, Cursor = new Cursor(StandardCursorType.Hand) };
        var list = new StackPanel { Spacing = 6, MinWidth = 330 };
        var pop = new Popup { PlacementTarget = box, Placement = PlacementMode.Bottom, IsLightDismissEnabled = false, Child = new Border { Background = Ui.B("#F2141A24"), BorderBrush = Ui.B("#668BC4FF"), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 12), Margin = new Thickness(0, 8, 0, 0), Child = list } };
        ((ISetLogicalParent)pop).SetParent(box);
        void Line(string icon, string title, string detail, bool warn = false)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            row.Children.Add(new TextBlock { Text = icon, FontSize = 22, Foreground = Brushes.White, Width = 34, VerticalAlignment = VerticalAlignment.Center });
            var t = new StackPanel(); t.Children.Add(Ui.Text(title, 18, true)); t.Children.Add(Ui.Text(detail, 15, false, warn ? "#FF8A7A" : "#B9CDEA"));
            row.Children.Add(t); list.Children.Add(row);
        }
        void Upd()
        {
            list.Children.Clear();
            var ico = new List<string>();
            if (LaptopBattery.Read(out var p, out var ch)) { ico.Add("💻"); Line("💻", "Laptop", p + "%" + (ch ? "  ⚡ charging" : ""), !ch && p <= 20); }
            if (Gamepad.IsConnected) { ico.Add(PadBattery.Charging ? "⚡🎮" : "🎮"); Line("🎮", Gamepad.PadKind + " controller", PadBattery.Text(), controllerLow); }
            var per = Peripherals();
            foreach (var d in per.Where(x => x.kind == "Keyboard").Take(1)) { ico.Add("⌨"); Line("⌨", d.bt ? "Bluetooth keyboard" : "Wired keyboard", d.bt ? "Connected  ·  Battery: unavailable" : "Connected"); }
            foreach (var d in per.Where(x => x.kind == "Mouse").Take(1)) { ico.Add("🖱"); Line("🖱", d.bt ? "Bluetooth mouse" : "Wired mouse", d.bt ? "Connected  ·  Battery: unavailable" : "Connected"); }
            box.IsVisible = ico.Count > 0;
            icons.Text = string.Join(" ", ico);
            icons.Foreground = Ui.B(controllerLow ? "#FF8A7A" : "#FFFFFF");
        }
        box.PointerEntered += (_, _) => { Upd(); pop.IsOpen = true; };
        box.PointerExited += (_, _) => pop.IsOpen = false;
        Action h = () => Dispatcher.UIThread.Post(Upd);
        var tm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        tm.Tick += (_, _) => Upd();
        box.AttachedToVisualTree += (_, _) => { PadBattery.Changed += h; tm.Start(); Upd(); };
        box.DetachedFromVisualTree += (_, _) => { PadBattery.Changed -= h; tm.Stop(); pop.IsOpen = false; };
        if (controllerFocus) GameRowStyle.AddHeaderItem(box, () => { Upd(); pop.IsOpen = !pop.IsOpen; });
        Upd();
        return box;
    }
}
