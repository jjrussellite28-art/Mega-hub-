using System.Diagnostics;
using System.Text.Json;
using Microsoft.Win32;

namespace MegaHubPlus;

// Profiles: each one has its own settings file (its own sign-ins, media accounts, tracker, look) and its own Steam account.
// "Main" keeps using the original settings.json so nothing existing is lost. Switching restarts the app.
public static class Profiles
{
    class Data { public string Active { get; set; } = "Main"; public List<string> Names { get; set; } = new() { "Main" }; public Dictionary<string, string> Steam { get; set; } = new(); }

    static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus");
    static string IndexFile => Path.Combine(Root, "profiles.json");
    static Data d = LoadData();

    static Data LoadData()
    {
        try { if (File.Exists(IndexFile)) { var x = JsonSerializer.Deserialize<Data>(File.ReadAllText(IndexFile)); if (x != null && x.Names.Count > 0) { if (!x.Names.Contains(x.Active)) x.Active = x.Names[0]; return x; } } }
        catch (Exception ex) { AppLog.Write("profiles: " + ex.Message); }
        return new Data();
    }

    static void SaveData() { try { Directory.CreateDirectory(Root); File.WriteAllText(IndexFile, JsonSerializer.Serialize(d)); } catch { } }

    public static string Active => d.Active;
    public static List<string> Names => d.Names;
    public static bool Chosen => Environment.GetCommandLineArgs().Contains("--profile-chosen");
    public static string SettingsPath => d.Active == "Main" ? Path.Combine(Root, "settings.json") : Path.Combine(Root, "profiles", Safe(d.Active), "settings.json");
    static string Safe(string n) => string.Concat(n.Select(c => char.IsLetterOrDigit(c) ? c : '_'));

    public static string? SteamOf(string name) => d.Steam.TryGetValue(name, out var v) ? v : null;
    public static void SetSteam(string name, string? account) { if (string.IsNullOrEmpty(account)) d.Steam.Remove(name); else d.Steam[name] = account; SaveData(); }

    public static string Add()
    {
        int n = 2; while (d.Names.Contains("Profile " + n)) n++;
        var name = "Profile " + n; d.Names.Add(name); SaveData(); return name;
    }

    public static void Remove(string name)
    {
        if (name == "Main" || !d.Names.Contains(name)) return;
        d.Names.Remove(name); d.Steam.Remove(name);
        if (d.Active == name) d.Active = "Main";
        SaveData();
        try { var dir = Path.Combine(Root, "profiles", Safe(name)); if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
    }

    // ---- Steam: closes Steam, points it at the profile's account (or its login screen), and starts it again.
    // Passwords and Steam Guard are only ever typed into Steam itself.
    public static string? CurrentSteamAccount()
    {
        try { using var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"); return k?.GetValue("AutoLoginUser") as string; }
        catch { return null; }
    }

    static void SteamTo(string? account)
    {
        try
        {
            var dir = GameLibrary.SteamPath(); if (dir == null) return;
            var exe = Path.Combine(dir, "steam.exe"); if (!File.Exists(exe)) return;
            if (Process.GetProcessesByName("steam").Length > 0)
            {
                Process.Start(new ProcessStartInfo(exe, "-shutdown") { UseShellExecute = true });
                for (int i = 0; i < 40 && Process.GetProcessesByName("steam").Length > 0; i++) Thread.Sleep(500);
            }
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Valve\Steam"))
            {
                k.SetValue("AutoLoginUser", account ?? "", RegistryValueKind.String);
                k.SetValue("RememberPassword", account == null ? 0 : 1, RegistryValueKind.DWord);
            }
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
        }
        catch (Exception ex) { AppLog.Write("profiles steam: " + ex.Message); }
    }

    // pick a profile and start over as it
    public static void SwitchTo(string name)
    {
        if (!d.Names.Contains(name)) return;
        var steamWas = d.Steam.TryGetValue(d.Active, out var a0) ? a0 : null;
        d.Active = name; SaveData();
        var acct = d.Steam.TryGetValue(name, out var a) ? a : null;
        if (acct != steamWas || acct != null) { if (acct != null) SteamTo(acct); }
        Restart();
    }

    // a new person: clear Steam's saved sign-in so its login screen shows
    public static void SteamSignIn() => SteamTo(null);

    public static void Restart()
    {
        try { Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--profile-chosen") { UseShellExecute = true }); } catch (Exception ex) { AppLog.Write("profiles restart: " + ex.Message); return; }
        Environment.Exit(0);
    }
}
