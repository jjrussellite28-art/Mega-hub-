using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Valve.VR;

namespace MegaHubPlus;

// Shows the Mega Hub + window inside the headset as a SteamVR overlay (like the SteamVR desktop view).
// Uses Valve's OpenVR (BSD-3). The laser of the VR controller works as the mouse. Needs SteamVR running.
public static class VrOverlay
{
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, int data, UIntPtr extra);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

    public static bool On { get; private set; }
    public static float Width = 3.0f, Distance = 2.2f, Height = 1.5f, Curve = 0.2f;
    static CancellationTokenSource? cts;
    static ulong handle;
    static IntPtr hwnd;

    public static string Start(IntPtr window)
    {
        if (On) return "Already in VR.";
        try
        {
            hwnd = window;
            var err = EVRInitError.None;
            OpenVR.Init(ref err, EVRApplicationType.VRApplication_Overlay);
            if (err != EVRInitError.None) { return "SteamVR is not running yet. Start SteamVR (VR tab) and put the headset on, then try again. (" + OpenVR.GetStringForHmdError(err) + ")"; }
            var ov = OpenVR.Overlay;
            if (ov == null) { OpenVR.Shutdown(); return "Could not reach the SteamVR overlay."; }
            var oe = ov.CreateOverlay("megahubplus.screen", "Mega Hub +", ref handle);
            if (oe != EVROverlayError.None) { OpenVR.Shutdown(); return "Could not create the overlay: " + oe; }
            ov.SetOverlayInputMethod(handle, VROverlayInputMethod.Mouse);
            Apply();
            ov.ShowOverlay(handle);
            On = true; cts = new CancellationTokenSource();
            var t = cts.Token;
            new Thread(() => Loop(t)) { IsBackground = true, Name = "vr-overlay" }.Start();
            return "Mega Hub + is in your headset. Point the laser at it and pull the trigger to click.";
        }
        catch (DllNotFoundException) { return "openvr_api.dll is missing. Reinstall Mega Hub + from Settings > Update."; }
        catch (Exception e) { try { OpenVR.Shutdown(); } catch { } return "VR overlay failed: " + e.Message; }
    }

    public static void Stop()
    {
        if (!On) return;
        On = false; cts?.Cancel();
    }

    public static void Apply()
    {
        var ov = OpenVR.Overlay; if (ov == null || handle == 0) return;
        Width = Math.Clamp(Width, 0.8f, 8f); Distance = Math.Clamp(Distance, 0.8f, 8f); Height = Math.Clamp(Height, 0.3f, 3f); Curve = Math.Clamp(Curve, 0f, 1f);
        var m = new HmdMatrix34_t { m0 = 1, m5 = 1, m10 = 1, m3 = 0, m7 = Height, m11 = -Distance };
        ov.SetOverlayWidthInMeters(handle, Width);
        ov.SetOverlayCurvature(handle, Curve);
        ov.SetOverlayTransformAbsolute(handle, ETrackingUniverseOrigin.TrackingUniverseStanding, ref m);
    }

    static void Loop(CancellationToken t)
    {
        var ov = OpenVR.Overlay!; int w = 0, h = 0; int tick = 0;
        var ev = new VREvent_t(); uint sz = (uint)Marshal.SizeOf(typeof(VREvent_t));
        bool left = false;
        try
        {
            while (!t.IsCancellationRequested)
            {
                while (ov.PollNextOverlayEvent(handle, ref ev, sz))
                {
                    var et = (EVREventType)ev.eventType;
                    if (et == EVREventType.VREvent_Quit) { On = false; return; }
                    if (!GetWindowRect(hwnd, out var r)) continue;
                    int px = (int)ev.data.mouse.x, py = h - (int)ev.data.mouse.y;
                    switch (et)
                    {
                        case EVREventType.VREvent_MouseMove: SetCursorPos(r.L + px, r.T + py); break;
                        case EVREventType.VREvent_MouseButtonDown:
                            SetCursorPos(r.L + px, r.T + py);
                            if (ev.data.mouse.button == 2) mouse_event(0x8, 0, 0, 0, UIntPtr.Zero); else { mouse_event(0x2, 0, 0, 0, UIntPtr.Zero); left = true; }
                            break;
                        case EVREventType.VREvent_MouseButtonUp:
                            if (ev.data.mouse.button == 2) mouse_event(0x10, 0, 0, 0, UIntPtr.Zero); else { mouse_event(0x4, 0, 0, 0, UIntPtr.Zero); left = false; }
                            break;
                        case EVREventType.VREvent_ScrollDiscrete:
                        case EVREventType.VREvent_ScrollSmooth:
                            mouse_event(0x0800, 0, 0, (int)(ev.data.scroll.ydelta * 120), UIntPtr.Zero); break;
                    }
                }
                if (tick++ % 2 == 0 && GetWindowRect(hwnd, out var rr))
                {
                    int nw = rr.R - rr.L, nh = rr.B - rr.T;
                    if (nw > 16 && nh > 16)
                    {
                        if (nw != w || nh != h) { w = nw; h = nh; var sc = new HmdVector2_t { v0 = w, v1 = h }; ov.SetOverlayMouseScale(handle, ref sc); }
                        Push(ov, w, h);
                    }
                }
                Thread.Sleep(16);
            }
        }
        catch { }
        finally
        {
            if (left) mouse_event(0x4, 0, 0, 0, UIntPtr.Zero);
            try { ov.DestroyOverlay(handle); } catch { }
            try { OpenVR.Shutdown(); } catch { }
            handle = 0; On = false;
        }
    }

    static void Push(CVROverlay ov, int w, int h)
    {
        using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            var dc = g.GetHdc();
            try { PrintWindow(hwnd, dc, 2); } finally { g.ReleaseHdc(dc); }
        }
        var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            unsafe
            {
                byte* p = (byte*)d.Scan0; int n = d.Stride * h;
                for (int i = 0; i < n; i += 4) { byte b = p[i]; p[i] = p[i + 2]; p[i + 2] = b; p[i + 3] = 255; }
            }
            ov.SetOverlayRaw(handle, d.Scan0, (uint)w, (uint)h, 4);
        }
        finally { bmp.UnlockBits(d); }
    }
}
