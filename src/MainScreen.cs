using System.Runtime.InteropServices;
using System.Text.Json;

namespace MegaHubPlus;

// Couch mode: makes the chosen screen the Windows main screen (so Windows Security and other prompts show there).
// PC mode: puts the screens back exactly as they were. Windows only.
public static class MainScreen
{
    const int ENUM_CURRENT = -1;
    const uint CDS_UPDATEREGISTRY = 1, CDS_SET_PRIMARY = 0x10, CDS_NORESET = 0x10000000;
    const uint ATTACHED = 1, PRIMARY = 4;
    const int POS = 0x20;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public uint dmFields;
        public int dmPositionX, dmPositionY;
        public uint dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency, dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string? dev, uint i, ref DISPLAY_DEVICE d, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string dev, int mode, ref DEVMODE dm);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string? dev, ref DEVMODE dm, IntPtr hwnd, uint flags, IntPtr p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string? dev, IntPtr dm, IntPtr hwnd, uint flags, IntPtr p);

    public record Disp(string Dev, string Name, int X, int Y, bool Primary);

    public static List<Disp> List()
    {
        var l = new List<Disp>();
        if (!OperatingSystem.IsWindows()) return l;
        try
        {
            for (uint i = 0; ; i++)
            {
                var d = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
                if (!EnumDisplayDevices(null, i, ref d, 0)) break;
                if ((d.StateFlags & ATTACHED) == 0) continue;
                var dm = new DEVMODE { dmSize = (ushort)Marshal.SizeOf<DEVMODE>() };
                if (!EnumDisplaySettings(d.DeviceName, ENUM_CURRENT, ref dm)) continue;
                var m = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
                var name = EnumDisplayDevices(d.DeviceName, 0, ref m, 0) && !string.IsNullOrWhiteSpace(m.DeviceString) ? m.DeviceString : d.DeviceString;
                l.Add(new Disp(d.DeviceName, name + "  (" + dm.dmPelsWidth + "x" + dm.dmPelsHeight + ")", dm.dmPositionX, dm.dmPositionY, (d.StateFlags & PRIMARY) != 0));
            }
        }
        catch { }
        return l;
    }

    // moves the layout so the chosen screen sits at 0,0 and is the main one
    static bool Apply(Dictionary<string, (int x, int y)> pos, string primaryDev)
    {
        try
        {
            var (ox, oy) = pos[primaryDev];
            foreach (var kv in pos)
            {
                var dm = new DEVMODE { dmSize = (ushort)Marshal.SizeOf<DEVMODE>() };
                if (!EnumDisplaySettings(kv.Key, ENUM_CURRENT, ref dm)) return false;
                dm.dmFields |= POS;
                dm.dmPositionX = kv.Value.x - ox; dm.dmPositionY = kv.Value.y - oy;
                uint fl = CDS_UPDATEREGISTRY | CDS_NORESET | (kv.Key == primaryDev ? CDS_SET_PRIMARY : 0);
                if (ChangeDisplaySettingsEx(kv.Key, ref dm, IntPtr.Zero, fl, IntPtr.Zero) != 0) return false;
            }
            return ChangeDisplaySettingsEx(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero) == 0;
        }
        catch { return false; }
    }

    // Couch mode: make `dev` the main screen. Remembers the old layout first (only the first time, so it is never overwritten by a changed one).
    public static bool MakeMain(AppSettings s, string dev)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var now = List();
        var target = now.FirstOrDefault(d => d.Dev == dev);
        if (target == null) return false;        // that screen is not plugged in: change nothing
        if (target.Primary) return true;         // already the main one
        if (string.IsNullOrEmpty(s.SavedLayout)) { s.SavedLayout = JsonSerializer.Serialize(now); s.Save(); }
        return Apply(now.ToDictionary(d => d.Dev, d => (d.X, d.Y)), dev);
    }

    // PC mode: put the screens back as they were
    public static bool Restore(AppSettings s)
    {
        if (!OperatingSystem.IsWindows() || string.IsNullOrEmpty(s.SavedLayout)) return true;
        try
        {
            var saved = JsonSerializer.Deserialize<List<Disp>>(s.SavedLayout);
            var have = List().Select(d => d.Dev).ToHashSet();
            if (saved == null) return true;
            saved = saved.Where(d => have.Contains(d.Dev)).ToList();
            var main = saved.FirstOrDefault(d => d.Primary);
            bool ok = main == null || Apply(saved.ToDictionary(d => d.Dev, d => (d.X, d.Y)), main.Dev);
            if (ok) { s.SavedLayout = ""; s.Save(); }
            return ok;
        }
        catch { return false; }
    }
}
