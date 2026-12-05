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
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    static void Tap(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 2, UIntPtr.Zero); }
    static readonly ulong[] prevBtn = new ulong[64];
    static readonly long[] nextRep = new long[64];
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

    public static bool On { get; private set; }
    public static float Width = 3.0f, Distance = 2.2f, Height = 1.5f, Curve = 0.2f;
    static CancellationTokenSource? cts;
    static ulong handle;
    static IntPtr hwnd;

    public static Action<string>? Say;
    static bool starting;

    // Starts SteamVR by itself when it is not running, then shows Mega Hub + in the headset.
    public static string Start(IntPtr window)
    {
        if (On) return "Already in VR.";
        if (starting) return "Still starting SteamVR...";
        hwnd = window;
        var first = Setup();
        if (first == null) return "Mega Hub + is in your headset. Point the laser at it and pull the trigger to click.";
        if (!first.StartsWith("NOVR")) return first;
        try
        {
            var sp = GameLibrary.SteamPath();
            if (string.IsNullOrEmpty(sp) || !Directory.Exists(Path.Combine(sp, "steamapps", "common", "SteamVR"))) return "SteamVR is not installed. Open the SteamVR tile to get it from the official page.";
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("steam://run/250820") { UseShellExecute = true });
        }
        catch { return "Could not start SteamVR."; }
        starting = true;
        new Thread(() =>
        {
            try
            {
                for (int i = 0; i < 45; i++)
                {
                    Thread.Sleep(2000);
                    var r = Setup();
                    if (r == null) { Say?.Invoke("Mega Hub + is in your headset now."); return; }
                    if (!r.StartsWith("NOVR")) { Say?.Invoke(r); return; }
                }
                Say?.Invoke("SteamVR did not start in time. Put the headset on, wait for SteamVR, then press A again.");
            }
            finally { starting = false; }
        }) { IsBackground = true }.Start();
        return "Starting SteamVR for you... Mega Hub + will appear in the headset when it is ready.";
    }

    // null = ok, "NOVR..." = SteamVR not running yet, anything else = real error
    static string? Setup()
    {
        try
        {
            var err = EVRInitError.None;
            OpenVR.Init(ref err, EVRApplicationType.VRApplication_Overlay);
            if (err != EVRInitError.None) return "NOVR " + OpenVR.GetStringForHmdError(err);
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
            return null;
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
                Pads();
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

    // Quest / Index / Vive controllers (through SteamVR): A or X = Enter, B or Y = Back (Esc), grip = right click, stick up/down = scroll, stick left/right = arrows. Trigger = click (laser).
    static void Pads()
    {
        var sys = OpenVR.System; if (sys == null) return;
        uint sz = (uint)Marshal.SizeOf(typeof(VRControllerState_t));
        long now = Environment.TickCount64;
        for (uint i = 1; i < 64; i++)
        {
            if (sys.GetTrackedDeviceClass(i) != ETrackedDeviceClass.Controller || !sys.IsTrackedDeviceConnected(i)) continue;
            var st = new VRControllerState_t();
            if (!sys.GetControllerState(i, ref st, sz)) continue;
            ulong b = st.ulButtonPressed, was = prevBtn[i], down = b & ~was, up = was & ~b;
            const ulong A = 1UL << 7, B = 1UL << 1, G = 1UL << 2;
            if ((down & A) != 0) Tap(0x0D);
            if ((down & B) != 0) Tap(0x1B);
            if ((down & G) != 0) mouse_event(0x8, 0, 0, 0, UIntPtr.Zero);
            if ((up & G) != 0) mouse_event(0x10, 0, 0, 0, UIntPtr.Zero);
            prevBtn[i] = b;
            float x = st.rAxis0.x, y = st.rAxis0.y;
            if (now >= nextRep[i])
            {
                if (Math.Abs(y) > 0.6f && Math.Abs(y) >= Math.Abs(x)) { mouse_event(0x0800, 0, 0, y > 0 ? 120 : -120, UIntPtr.Zero); nextRep[i] = now + 90; }
                else if (Math.Abs(x) > 0.7f) { Tap(x > 0 ? (byte)0x27 : (byte)0x25); nextRep[i] = now + 300; }
            }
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
