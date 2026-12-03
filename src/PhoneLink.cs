using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MegaHubPlus;

// Pairing with the Mega Mobile app on your phone or tablet (same home Wi-Fi only).
// A tiny local web server answers /hello (so the app can find this PC) and /pair (needs the 6-digit code shown in Settings).
// Only devices on your own network are answered; wrong codes lock pairing for a minute after five tries.
public static class PhoneLink
{
    public const int Port = 47890;
    public static string Code { get; private set; } = NewCode();
    static TcpListener? listener;
    static int fails; static DateTime lockedUntil = DateTime.MinValue;

    static string NewCode() => RandomNumberGenerator.GetInt32(0, 1000000).ToString("000000");
    public static void Regenerate() => Code = NewCode();
    public static bool Running => listener != null;
    public static void ForgetAll() { try { if (File.Exists(File_)) File.Delete(File_); } catch { } Regenerate(); }
    public static string PrettyCode => Code.Substring(0, 3) + " " + Code.Substring(3);

    static string File_ => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "phones.json");
    public static int PairedCount() { try { return File.Exists(File_) ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(File_))?.Count ?? 0 : 0; } catch { return 0; } }

    public static string Address()
    {
        try
        {
            foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up || ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork && IsPrivate(ua.Address)) return ua.Address.ToString();
            }
        }
        catch { }
        return "?";
    }

    static bool IsPrivate(IPAddress a)
    {
        var b = a.GetAddressBytes();
        return b[0] == 10 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 169 && b[1] == 254);
    }

    public static string Summary() => "Code " + PrettyCode + "  ·  this PC: " + Address() + "  ·  paired phones: " + PairedCount();

    public static void Start()
    {
        if (listener != null || !OperatingSystem.IsWindows()) return;
        try
        {
            listener = new TcpListener(IPAddress.Any, Port);
            listener.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    try { var c = await listener.AcceptTcpClientAsync(); _ = Task.Run(() => Handle(c)); }
                    catch { await Task.Delay(500); }
                }
            });
        }
        catch (Exception e) { AppLog.Write("phone link: " + e.Message); listener = null; }
    }

    static async Task Handle(TcpClient c)
    {
        using (c)
        {
            try
            {
                var ep = c.Client.RemoteEndPoint as IPEndPoint;
                if (ep == null || !(IPAddress.IsLoopback(ep.Address) || IsPrivate(ep.Address.IsIPv4MappedToIPv6 ? ep.Address.MapToIPv4() : ep.Address))) return;   // your own network only
                c.ReceiveTimeout = c.SendTimeout = 4000;
                var s = c.GetStream();
                var buf = new byte[16384]; int n = 0;
                var cts = new CancellationTokenSource(4000);
                while (n < buf.Length)
                {
                    int r = await s.ReadAsync(buf.AsMemory(n), cts.Token);
                    if (r <= 0) break; n += r;
                    var txt = Encoding.UTF8.GetString(buf, 0, n);
                    int he = txt.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                    if (he < 0) continue;
                    int cl = 0; foreach (var line in txt.Substring(0, he).Split("\r\n")) if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) int.TryParse(line.Substring(15).Trim(), out cl);
                    if (n - (he + 4) >= cl) break;
                }
                var req = Encoding.UTF8.GetString(buf, 0, n);
                var first = req.Split("\r\n")[0].Split(' ');
                string method = first.Length > 0 ? first[0] : "", path = first.Length > 1 ? first[1] : "";
                int hb = req.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                string body = hb >= 0 ? req.Substring(hb + 4) : "";
                int status = 404; string json = "{\"error\":\"not found\"}";
                if (method == "GET" && path == "/hello") { status = 200; json = JsonSerializer.Serialize(new { app = "MegaHubPlus", pc = Environment.MachineName, version = BuildInfo.Version }); }
                else if (method == "POST" && path == "/pair") (status, json) = Pair(body);
                else if (path.StartsWith("/screens")) (status, json) = await ScreensCall(method, path, body, Header(req, "X-Token"));
                var payload = Encoding.UTF8.GetBytes(json);
                var head = "HTTP/1.1 " + status + (status == 200 ? " OK" : " Error") + "\r\nContent-Type: application/json\r\nContent-Length: " + payload.Length + "\r\nConnection: close\r\n\r\n";
                await s.WriteAsync(Encoding.ASCII.GetBytes(head));
                await s.WriteAsync(payload);
            }
            catch { }
        }
    }

    static (int, string) Pair(string body)
    {
        if (DateTime.UtcNow < lockedUntil) return (429, "{\"error\":\"Too many tries. Wait a minute.\"}");
        string code = "", device = "Phone";
        try { using var d = JsonDocument.Parse(body); code = d.RootElement.GetProperty("code").GetString() ?? ""; if (d.RootElement.TryGetProperty("device", out var dv)) device = dv.GetString() ?? "Phone"; } catch { return (400, "{\"error\":\"bad request\"}"); }
        code = code.Replace(" ", "");
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(code), Encoding.UTF8.GetBytes(Code)))
        {
            if (++fails >= 5) { lockedUntil = DateTime.UtcNow.AddMinutes(1); fails = 0; }
            return (403, "{\"error\":\"Wrong code\"}");
        }
        fails = 0;
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        try
        {
            var list = File.Exists(File_) ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(File_)) ?? new() : new List<string>();
            list.Add(token); Directory.CreateDirectory(Path.GetDirectoryName(File_)!); File.WriteAllText(File_, JsonSerializer.Serialize(list));
        }
        catch { }
        Regenerate();   // a code works once
        Avalonia.Threading.Dispatcher.UIThread.Post(() => Notices.Add("Phone paired", device + " is now connected to this PC."));
        return (200, JsonSerializer.Serialize(new { token, pc = Environment.MachineName }));
    }

    static string Header(string req, string name)
    {
        foreach (var line in req.Split("\r\n")) if (line.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)) return line.Substring(name.Length + 1).Trim();
        return "";
    }

    static bool Authed(string token)
    {
        if (token.Length < 10) return false;
        try { var list = File.Exists(File_) ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(File_)) : null; return list != null && list.Contains(token); } catch { return false; }
    }

    // Screens tab on the phone: needs the token from pairing
    static async Task<(int, string)> ScreensCall(string method, string path, string body, string token)
    {
        if (!Authed(token)) return (401, "{\"error\":\"Not paired\"}");
        var st = ScreenPlan.St; if (st == null) return (503, "{\"error\":\"Mega Hub + is starting\"}");
        return await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
        {
            try
            {
                if (method == "GET" && path == "/screens")
                {
                    var l = ScreenPlan.Screens(); int here = ScreenPlan.HereIndex();
                    return (200, JsonSerializer.Serialize(new
                    {
                        mode = ScreenPlan.Mode(st), locked = ScreenLock.Blocked(st), pending = ScreenPlan.Pending,
                        screens = l.Select(i => new { n = i.N, name = i.Name, w = i.W, h = i.H, primary = i.Primary, role = ScreenPlan.Role(st, i), here = i.N == here }),
                    }));
                }
                if (method != "POST") return (404, "{\"error\":\"not found\"}");
                (bool ok, string msg) r;
                using var d = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
                if (path == "/screens/mode") r = ScreenPlan.Switch(st, d.RootElement.GetProperty("mode").GetString() ?? "");
                else if (path == "/screens/identify") { ScreenPlan.Identify(); r = (true, "ok"); }
                else if (path == "/screens/bring") r = ScreenPlan.Bring(st, d.RootElement.GetProperty("n").GetInt32());
                else if (path == "/screens/resetlock") { ScreenLock.Reset(st); r = (true, "The lock is off."); }
                else if (path == "/screens/keep") { ScreenPlan.Keep(); r = (true, "ok"); }
                else if (path == "/screens/undo") { ScreenPlan.Undo(); r = (true, "ok"); }
                else return (404, "{\"error\":\"not found\"}");
                return (r.ok ? 200 : 409, JsonSerializer.Serialize(r.ok ? new { ok = true, msg = r.msg } : (object)new { error = r.msg }));
            }
            catch (Exception e) { AppLog.Write("phone screens: " + e.Message); return (500, "{\"error\":\"Something went wrong on the PC\"}"); }
        });
    }
}
