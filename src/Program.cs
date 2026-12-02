using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace MegaHubPlus;

class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        Startup.Smoke = args.Contains("--smoke-test");
        // One copy only: a second start just brings the first window forward.
        // (waits a moment so an update restart can take over from the old copy)
        if (!Startup.Smoke)
        {
            bool created;
            single = new Mutex(true, "MegaHubPlus.SingleInstance", out created);
            if (!created && !single.WaitOne(4000)) { FocusRunning(); return 0; }
        }
        Startup.Begin();
        var lifetime = new ClassicDesktopStyleApplicationLifetime
        {
            Args = args,
            ShutdownMode = ShutdownMode.OnLastWindowClose,
        };
        ShellControl.Detect();
        AppLog.Write("start" + (Startup.SafeMode ? " (safe start)" : "") + (Startup.Smoke ? " (smoke test)" : ""));
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { Startup.Crashed = true; AppLog.Write("unhandled: " + e.ExceptionObject); PcTools.ReleasePointer(); Overlay.ResumeAll(); ShellControl.RestoreDesktopIfNeeded(); };
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            AppLog.Write("exit");
            PcTools.ReleasePointer();   // never leave the pointer fenced in
            Overlay.ResumeAll();        // never leave a game paused
            if (!Startup.Crashed) Startup.MarkOk();   // a normal quit is not a failed start
            ShellControl.RestoreDesktopIfNeeded();
        };
        try
        {
            BuildAvaloniaApp().SetupWithLifetime(lifetime);
            return lifetime.Start(args);
        }
        catch (Exception e)
        {
            Startup.Crashed = true;
            AppLog.Write("crash: " + e);
            ShellControl.RestoreDesktopIfNeeded();
            return 1;
        }
    }

    static Mutex? single;

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr FindWindow(string? cls, string title);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

    static void FocusRunning()
    {
        try { var h = FindWindow(null, "Mega Hub +"); if (h != IntPtr.Zero) { ShowWindow(h, 9); SetForegroundWindow(h); } } catch { }
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();
}
