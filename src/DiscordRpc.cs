using System.IO.Pipes;
using System.Text;
using Avalonia.Threading;

namespace MegaHubPlus;

// Discord Rich Presence: shows "Playing <game>" on your Discord profile while a game runs.
// You make your own free Application ID at discord.com/developers and paste it in Settings. Nothing is shipped with the app.
public static class DiscordRpc
{
    static NamedPipeClientStream? pipe;
    static string? shownGame;
    static long since;

    public static void Start(AppSettings s)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        t.Tick += (_, _) => { var id = s.DiscordAppId; if (!string.IsNullOrWhiteSpace(id)) _ = Task.Run(() => Update(id.Trim())); };
        t.Start();
    }

    static void Update(string appId)
    {
        try
        {
            var g = GameLibrary.Running;
            var name = g != null && GameLibrary.IsRunning(g) ? g.Title : null;
            if (name == shownGame) return;
            if (!Connect(appId)) return;
            if (name != null && shownGame == null) since = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var act = name == null ? "null" : "{\"details\":" + System.Text.Json.JsonSerializer.Serialize(name) + ",\"state\":\"Playing in Mega Hub +\",\"timestamps\":{\"start\":" + since + "}}";
            Send(1, "{\"cmd\":\"SET_ACTIVITY\",\"args\":{\"pid\":" + Environment.ProcessId + ",\"activity\":" + act + "},\"nonce\":\"" + Guid.NewGuid() + "\"}");
            shownGame = name;
        }
        catch { try { pipe?.Dispose(); } catch { } pipe = null; shownGame = null; }
    }

    static bool Connect(string appId)
    {
        if (pipe is { IsConnected: true }) return true;
        for (int i = 0; i < 10; i++)
        {
            try
            {
                var p = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut);
                p.Connect(300); pipe = p;
                Send(0, "{\"v\":1,\"client_id\":" + System.Text.Json.JsonSerializer.Serialize(appId) + "}");
                var buf = new byte[1024]; p.Read(buf, 0, buf.Length);   // Discord's answer
                return true;
            }
            catch { }
        }
        return false;
    }

    static void Send(int op, string json)
    {
        var body = Encoding.UTF8.GetBytes(json);
        var head = new byte[8];
        BitConverter.GetBytes(op).CopyTo(head, 0); BitConverter.GetBytes(body.Length).CopyTo(head, 4);
        pipe!.Write(head, 0, 8); pipe.Write(body, 0, body.Length); pipe.Flush();
        if (op == 1) { var buf = new byte[1024]; pipe.Read(buf, 0, buf.Length); }
    }
}
