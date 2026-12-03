using System.Runtime.InteropServices;
using System.Text;

namespace MegaHubPlus;

// The pad only works while Mega Hub + has focus. This notices when focus fell to "nothing" (the desktop or the taskbar, for example after a click on empty space) so it can be taken back.
public static class FocusKeeper
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int max);

    public static bool FocusLostToNothing()
    {
        try
        {
            var h = GetForegroundWindow();
            if (h == IntPtr.Zero) return true;
            var sb = new StringBuilder(64); GetClassName(h, sb, 64);
            var c = sb.ToString();
            return c is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";
        }
        catch { return false; }
    }
}
