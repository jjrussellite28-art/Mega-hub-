using System.Security.Cryptography;
using System.Text;

namespace MegaHubPlus;

// The screen lock: a combo of pad buttons (or the same keys), saved only as a salted hash. Once unlocked it stays open for the chosen time
// (or until the app closes). Ways back in if the combo is forgotten: the Windows PIN prompt, the person's own keyword, or the paired phone.
public static class ScreenLock
{
    public static readonly string[] Tokens = { "A", "X", "Y", "LB", "RB", "UP", "DOWN", "LEFT", "RIGHT" };
    public static readonly int[] Times = { 5, 15, 30, 0 };   // minutes, 0 = until Mega Hub + is closed
    public static string TimeName(int m) => m <= 0 ? "until Mega Hub + is closed" : m + " minutes";

    static DateTime openUntil = DateTime.MinValue;
    static bool forever;
    static int fails; static DateTime waitUntil = DateTime.MinValue;

    public static bool Enabled(AppSettings s) => s.ScreensLocked && !string.IsNullOrEmpty(s.LockCombo);
    public static bool IsOpen => forever || DateTime.UtcNow < openUntil;
    public static bool Blocked(AppSettings s) => Enabled(s) && !IsOpen;
    public static bool SettingsBlocked(AppSettings s) => Blocked(s) && s.LockScope == 1;

    public static void Open(AppSettings s)
    {
        if (s.LockMinutes <= 0) forever = true; else { forever = false; openUntil = DateTime.UtcNow.AddMinutes(s.LockMinutes); }
    }
    public static void Close() { forever = false; openUntil = DateTime.MinValue; }

    static string Hash(string secret, string salt) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(salt + "|" + secret)));
    public static string Make(string secret) { var salt = Guid.NewGuid().ToString("N"); return salt + ":" + Hash(secret, salt); }
    static bool Same(string stored, string secret)
    {
        var p = stored.Split(':'); if (p.Length != 2) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Hash(secret, p[0])), Encoding.UTF8.GetBytes(p[1]));
    }

    public static int WaitSeconds() => Math.Max(0, (int)Math.Ceiling((waitUntil - DateTime.UtcNow).TotalSeconds));

    // 5 wrong tries = wait one minute
    static bool Try(Func<bool> test)
    {
        if (WaitSeconds() > 0) return false;
        if (test()) { fails = 0; return true; }
        if (++fails >= 5) { fails = 0; waitUntil = DateTime.UtcNow.AddMinutes(1); }
        return false;
    }

    public static bool CheckCombo(AppSettings s, IEnumerable<string> combo) => Try(() => !string.IsNullOrEmpty(s.LockCombo) && Same(s.LockCombo, string.Join(",", combo)));
    public static bool CheckKeyword(AppSettings s, string word) => Try(() => !string.IsNullOrEmpty(s.LockKeyword) && Same(s.LockKeyword, word.Trim().ToLowerInvariant()));

    public static void Save(AppSettings s, IEnumerable<string> combo, string keyword)
    {
        var c = combo.ToList();
        s.LockCombo = Make(string.Join(",", c)); s.LockLen = c.Count;
        s.LockKeyword = string.IsNullOrWhiteSpace(keyword) ? "" : Make(keyword.Trim().ToLowerInvariant());
        s.ScreensLocked = true; s.Save(); Open(s);
    }

    // the paired phone (or the Windows PIN / keyword route) clears the lock completely
    public static void Reset(AppSettings s) { s.ScreensLocked = false; s.LockCombo = ""; s.LockKeyword = ""; s.LockLen = 0; s.Save(); Close(); }

    // Windows' own "Verify it's you" prompt (Windows PIN, fingerprint or face). The app only learns yes or no.
    // 0 = verified, 1 = cancelled or failed, 2 = not available on this PC
    public static async Task<int> WindowsPin()
    {
        try
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)) return 2;
            var avail = await Windows.Security.Credentials.UI.UserConsentVerifier.CheckAvailabilityAsync();
            if (avail != Windows.Security.Credentials.UI.UserConsentVerifierAvailability.Available) return 2;
            var r = await Windows.Security.Credentials.UI.UserConsentVerifier.RequestVerificationAsync("Reset the Mega Hub + screen lock");
            return r == Windows.Security.Credentials.UI.UserConsentVerificationResult.Verified ? 0 : 1;
        }
        catch (Exception e) { AppLog.Write("windows pin: " + e.Message); return 2; }
    }
}
