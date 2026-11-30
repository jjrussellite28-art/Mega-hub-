using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace MegaHubPlus;

// Background music: one mpv process with no window keeps playing while you move around the app.
static class MusicPlayer
{
    static Process? proc;
    static NamedPipeClientStream? pipe;
    static StreamReader? reader;
    static readonly object gate = new();
    static readonly string pipeName = "megahubplus-music-" + Environment.ProcessId;
    static int req;

    public static List<(string Title, string Src)> Queue = new();
    public static bool Active => proc != null && !proc.HasExited;

    // ---- keep the music process from outliving the app (Windows job object)
    [DllImport("kernel32.dll")] static extern IntPtr CreateJobObject(IntPtr a, string? n);
    [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr job, int cls, IntPtr info, int len);
    [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr proc);
    [StructLayout(LayoutKind.Sequential)] struct BasicLimit { public long a, b; public uint Flags; public UIntPtr c, d; public uint e; public UIntPtr f; public uint g, h; }
    [StructLayout(LayoutKind.Sequential)] struct IoCounters { public ulong a, b, c, d, e, f; }
    [StructLayout(LayoutKind.Sequential)] struct ExtLimit { public BasicLimit Basic; public IoCounters Io; public UIntPtr p, j, pk, jk; }
    static IntPtr job;

    static void KillWithApp(Process p)
    {
        try
        {
            if (job == IntPtr.Zero)
            {
                job = CreateJobObject(IntPtr.Zero, null);
                var info = new ExtLimit { Basic = new BasicLimit { Flags = 0x2000 } };
                int len = Marshal.SizeOf<ExtLimit>();
                var ptr = Marshal.AllocHGlobal(len);
                Marshal.StructureToPtr(info, ptr, false);
                SetInformationJobObject(job, 9, ptr, len);
                Marshal.FreeHGlobal(ptr);
            }
            AssignProcessToJobObject(job, p.Handle);
        }
        catch (Exception ex) { AppLog.Write("job: " + ex.Message); }
    }

    static bool Start()
    {
        if (Active && pipe is { IsConnected: true }) return true;
        if (!Mpv.Available) return false;
        try
        {
            if (!Active)
            {
                var psi = new ProcessStartInfo(Mpv.Exe) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Mpv.Dir };
                var args = new List<string> { "--no-video", "--idle=yes", "--force-window=no", "--no-terminal", "--input-ipc-server=\\\\.\\pipe\\" + pipeName, "--volume=70", "--ytdl-format=bestaudio/best", "--no-input-default-bindings" };
                args.AddRange(YtDlp.MpvArgs());
                foreach (var a in args) psi.ArgumentList.Add(a);
                proc = Process.Start(psi);
                if (proc != null) KillWithApp(proc);
            }
            pipe?.Dispose();
            pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut);
            pipe.Connect(6000);
            reader = new StreamReader(pipe, Encoding.UTF8);
            return true;
        }
        catch (Exception ex) { AppLog.Write("music start: " + ex.Message); pipe = null; return false; }
    }

    // sends a command; returns the reply's "data" (as JSON text) or null
    static string? Cmd(params object[] cmd)
    {
        lock (gate)
        {
            try
            {
                if (!Start()) return null;
                int id = ++req;
                var json = JsonSerializer.Serialize(new { command = cmd, request_id = id }) + "\n";
                var b = Encoding.UTF8.GetBytes(json);
                pipe!.Write(b, 0, b.Length); pipe.Flush();
                for (int i = 0; i < 50; i++)
                {
                    var line = reader!.ReadLine();
                    if (line == null) { pipe.Dispose(); pipe = null; return null; }
                    using var d = JsonDocument.Parse(line);
                    if (d.RootElement.TryGetProperty("request_id", out var r) && r.GetInt32() == id)
                        return d.RootElement.TryGetProperty("data", out var data) ? data.GetRawText() : "";
                }
            }
            catch (Exception ex) { AppLog.Write("music cmd: " + ex.Message); try { pipe?.Dispose(); } catch { } pipe = null; }
            return null;
        }
    }

    // plays the list from item "start"; the rest follow, then the earlier ones
    public static void PlayList(List<(string Title, string Src)> list, int start)
    {
        if (list.Count == 0) return;
        var rotated = list.Skip(start).Concat(list.Take(start)).ToList();
        Queue = rotated;
        Task.Run(() =>
        {
            Cmd("loadfile", rotated[0].Src, "replace");
            for (int i = 1; i < rotated.Count; i++) Cmd("loadfile", rotated[i].Src, "append");
            Cmd("set", "pause", "no");
        });
    }

    public static void TogglePause() => Task.Run(() => Cmd("cycle", "pause"));
    public static void Next() => Task.Run(() => Cmd("playlist-next", "weak"));
    public static void Prev() => Task.Run(() => Cmd("playlist-prev", "weak"));
    public static void Volume(int d) => Task.Run(() => Cmd("add", "volume", d));
    public static void Seek(int s) => Task.Run(() => Cmd("seek", s));
    public static void Stop() { Queue = new(); Task.Run(() => Cmd("stop")); }

    public static void Shutdown()
    {
        try { Cmd("quit"); } catch { }
        try { if (proc != null && !proc.WaitForExit(500)) proc.Kill(true); } catch { }
    }

    public record Status(double Pos, double Dur, int Index, bool Paused, bool Idle);

    public static Status? Poll()
    {
        if (!Active) return null;
        double D(string? s) => double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
        var idle = Cmd("get_property", "idle-active");
        if (idle == null) return null;
        var pos = D(Cmd("get_property", "time-pos")); var dur = D(Cmd("get_property", "duration"));
        var pl = (int)D(Cmd("get_property", "playlist-pos")); var paused = Cmd("get_property", "pause") == "true";
        return new Status(pos, dur, pl, paused, idle == "true");
    }
}
