using System.Text.Json;

namespace MegaHubPlus;

public enum LookKind { ConsoleRow, Blades, WideHome }
// saved as a number: Dashboard = the original home, GameRow = the one-row layout
public enum HomeLayout { Dashboard, GameRow, Library, Poster }
public enum WallFit { Fill, Crop, Fit, Cover }   // Cover = the game's cover art, softly blurred, full screen   // wallpaper: stretch to the screen, crop to the screen, or show whole picture
// saved as numbers, so keep this order: Wide 16:9, Short = Box cover 3:4, Poster = Steam poster 2:3, then the rest
public enum TileShape { Wide, Short, Poster, Square, Retro, Slim, Original }

public record Game(string Title, string C1, string C2, string? AppId = null, string? CoverPath = null, string? HeroPath = null, string? LogoPath = null, string? Folder = null, long SizeBytes = 0, string? Exe = null, string? Source = null);

public static class Demo
{
    // Placeholder tiles only. Real games and cover art come later.
    public static readonly Game[] Games =
    {
        new("Game One",   "#1B2A6B", "#E0703A"),
        new("Game Two",   "#2A1050", "#E040A0"),
        new("Game Three", "#12402E", "#7DB36B"),
        new("Game Four",  "#5A0F18", "#E0603A"),
        new("Game Five",  "#10394F", "#40C0D0"),
        new("Game Six",   "#3A2A10", "#E0B040"),
        new("Game Seven", "#2E1A4F", "#7A60E0"),
        new("Game Eight", "#1A1A1A", "#808080"),
    };
    public static readonly string[] Categories =
        { "Favorites", "All Games", "Steam", "Epic", "GOG", "Apps", "Theatre" };
}

public class AppSettings
{
    public LookKind? Look { get; set; }
    public TileShape Shape { get; set; } = TileShape.Short;
    public WallFit Wall { get; set; } = WallFit.Fill;
    // false = App mode (normal window). true = Shell mode (full screen, always on top). Switch any time.
    public bool ShellMode { get; set; }
    public bool AskModeAtStart { get; set; }
    public bool PcController { get; set; }                // Shell mode, PC mode: keep the pad as a mouse and keyboard on the Windows desktop (off by default)
    public bool FillScreen { get; set; } = true;          // app mode: full screen, no title bar or taskbar on top (Windows keeps running behind)
    public bool PickerAtStart { get; set; } = true;       // at every start: the Couch / PC picker, shown on the TV screen
    public bool SetupDone { get; set; }
    public bool TutorialSeen { get; set; }   // the first-run controls practice was shown
    // "auto" = the plugged-in pad (keyboard when none), or one preset name, e.g. "PS5", "GameCube", "Keyboard"
    // false = the original round icons, true = the glossy picture icons for the bell and settings
    public bool PictureIcons { get; set; }
    public string PadIcons { get; set; } = "auto";
    // games the player starred (App ID, or the title when there is none)
    // folders the player added by hand (each game in its own sub-folder)
    // which game stores to look in
    public HomeLayout Layout { get; set; } = HomeLayout.GameRow;
    // per game: 0 = show the whole background picture, 1 = fill the screen (crop edges)
    public Dictionary<string, int> GameFit { get; set; } = new();
    public bool UseSteam { get; set; } = true;
    public bool UseEpic { get; set; } = true;
    public bool UseGog { get; set; } = true;
    public bool UseXbox { get; set; } = true;
    public bool UseUbisoft { get; set; } = true;
    public bool UseEa { get; set; } = true;
    public bool UseRockstar { get; set; } = true;
    public List<string> GameFolders { get; set; } = new();
    public List<string> Favorites { get; set; } = new();
    // your own shortcut words: type # then the word. Action: open:Apps, open:Settings, open:Home, say:text, or a program/link
    public List<CodeEntry> CustomCodes { get; set; } = new();
    // your own links in the Media tab (web addresses you add yourself)
    public List<string> PinnedApps { get; set; } = new();   // apps shown on My Home (Tabs > Home)
    public List<ShelfEntry> Shelf { get; set; } = new();    // app tiles on Media Home (up to 6)
    public bool ShelfSeeded { get; set; }
    public List<MediaLink> MediaLinks { get; set; } = new();
    // Stremio-style add-ons you added yourself
    public List<AddonLink> Addons { get; set; } = new();
    // last things you played in the Media tab
    public List<MediaLink> MediaRecent { get; set; } = new();
    // your own Trakt app (free at trakt.tv/oauth/applications) and the sign-in it gave
    public string? TraktClientId { get; set; }
    public string? TraktSecret { get; set; }
    public string? TraktToken { get; set; }
    public int YtQuality { get; set; } = 1080;
    // title pages: false = show the source list, true = search and start the best one
    public bool AutoPlay { get; set; }
    public string? SteamKey { get; set; }
    public string? SteamId64 { get; set; }
    public bool DevMode { get; set; } = false;
    public string? SkippedUpdate { get; set; }            // the version you chose "Keep this version" for: the update screen stays quiet about it
    public string? PpUser { get; set; }
    public string? PpToken { get; set; }
    public string? PpRefresh { get; set; }
    public string? PpDevice { get; set; }
    public bool UseTmdbCatalog { get; set; }
    public List<MediaLink> YtSaved { get; set; } = new();
    public List<MediaLink> YtLater { get; set; } = new();
    public bool YtSafe { get; set; }
    public string? YtApiKey { get; set; }   // optional: your own YouTube Data API key for Guest Browse search
    public bool DeArrow { get; set; }
    public string? DiscordAppId { get; set; }
    public string? XblKey { get; set; }
    public string? ItchKey { get; set; }
    public string? GpuName { get; set; }
    public bool SponsorSkip { get; set; } = true;
    public List<MediaLink> YtHistory { get; set; } = new();
    public string? AdToken { get; set; }
    public string? PmToken { get; set; }
    public string? JfUrl { get; set; }
    public string? JfToken { get; set; }
    public string? JfUser { get; set; }
    public string? DavUrl { get; set; }
    public string? DavUser { get; set; }
    public string? DavPass { get; set; }
    public string? IptvUrl { get; set; }
    public string? TmdbKey { get; set; }
    public List<TrackedShow> Tracked { get; set; } = new();
    public List<string> PinnedSources { get; set; } = new();
    public int AutoQuality { get; set; } = 1080;
    // your own accounts, kept only on this PC
    public List<string> WebLinks { get; set; } = new();   // web links you added to Media > Web links
    public List<string> OffServices { get; set; } = new();   // connected services you switched off (rd, tb, ad, pm)
    public string? RdToken { get; set; }
    public string? TbToken { get; set; }
    public string? EasynewsUser { get; set; }
    public string? EasynewsPass { get; set; }
    public int Theme { get; set; }
    // your own background: a file or a folder of frames inside %AppData%\MegaHubPlus\backgrounds (null = colour theme)
    public string? Background { get; set; }
    public int BgFps { get; set; } = 24;
    public string MainScreen { get; set; } = "";        // Couch mode: this screen becomes the Windows main screen ("" = leave Windows as it is)
    public bool BrowserBlockAds { get; set; } = true;       // private browser safety switches (all on by default)
    public bool BrowserBlockPopups { get; set; } = true;
    public bool BrowserBlockDownloads { get; set; } = true;
    public bool BrowserHttpsOnly { get; set; } = true;
    public string SunshinePath { get; set; } = "";       // sunshine.exe the person picked when it is installed somewhere unusual
    public string ScreenMode { get; set; } = "";         // "couch" or "pc" once the Screens page was used ("" = not set up, old behaviour)
    public string CouchScreen { get; set; } = "";        // Windows name of the screen Mega Hub + uses in Couch mode ("" = automatic)
    public string PcScreen { get; set; } = "";           // same for PC mode
    public bool ScreensLocked { get; set; }              // the lock is on
    public string LockCombo { get; set; } = "";          // salt:hash of the button combo (never the buttons themselves)
    public string LockKeyword { get; set; } = "";        // salt:hash of the person's own keyword (a way back in)
    public int LockLen { get; set; }                     // how many buttons the combo has
    public int LockMinutes { get; set; } = 15;           // stays unlocked this long (0 = until the app closes)
    public int LockScope { get; set; }                   // 0 = screens and modes only, 1 = all of Settings
    public string SavedLayout { get; set; } = "";        // the screen layout before Couch mode changed it, so PC mode can put it back
    public int KbKeyColour { get; set; }    // pad keyboard look (index into the lists in PadKeyboard)
    public int KbGlow { get; set; } = 1;
    public int KbFont { get; set; }
    public int KbLabels { get; set; }
    public int KbSize { get; set; } = 1;
    public bool SoftEdges { get; set; } = false;   // game pictures: false = black borders (default), true = blurred sides
    public int KillKeys { get; set; }
    public bool SoundsOff { get; set; }
    public bool MusicOn { get; set; }
    public string? WeatherCity { get; set; }
    public string? NewsFeed { get; set; }
    public string? SgdbKey { get; set; }
    public Dictionary<string, string> PadMap { get; set; } = new();   // pad button -> action while the pad is a mouse
    public string? RaKey { get; set; }   // RetroAchievements Web API key (your own, for the New and upcoming sets list in News)
    public string? IgdbId { get; set; }
    public string? IgdbSecret { get; set; }
    public bool BannerAlways { get; set; }               // the blue top banner on the Games screen: false = only after LB, hides after 10 s
    public bool KeepFocus { get; set; } = true;         // take focus back when it falls to the desktop, so the pad keeps working without a click
    public bool LockKeys { get; set; } = true;          // shell mode: block the Windows key, Alt+Tab and so on
    public bool OverlayMinimize { get; set; } = true;   // exclusive full-screen games: minimize the game while the bar is open
    public bool OverlayFreeze { get; set; } = true;   // the overlay pauses the game while it is open
    public bool IgdbOwn { get; set; }   // only true after the person presses the button to use their own key; then the free service is never asked

    static string FilePath => Profiles.SettingsPath;

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new();
            try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new(); }
            catch (Exception ex)
            {
                // broken settings file: keep a copy, start fresh instead of crashing
                AppLog.Write("settings file was broken, reset: " + ex.Message);
                try { File.Move(FilePath, FilePath + ".bad-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true); } catch { }
                return new();
            }
        }
        catch { return new(); }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
        catch { }
    }
}

public class TrackedShow { public string Id { get; set; } = ""; public string Type { get; set; } = "series"; public string Name { get; set; } = ""; public string? Poster { get; set; } public List<string> Watched { get; set; } = new(); }
public class MediaLink { public string Name { get; set; } = ""; public string Url { get; set; } = ""; public string? Group { get; set; } }

public class CodeEntry { public string Code { get; set; } = ""; public string Action { get; set; } = ""; public string Note { get; set; } = ""; }
