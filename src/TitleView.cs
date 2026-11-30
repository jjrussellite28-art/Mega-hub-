using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using System.Text.RegularExpressions;

namespace MegaHubPlus;

// A movie or show page: pictures, cast, where to watch, seasons and episodes, and the sources list.
// "Choose source" shows the list. "Automatic" searches, prepares and starts the best one it finds.
public class TitleView : Grid, IKeyHandler
{
    record Src(string Provider, string Label, string Detail, string Kind, int Score, int Quality, StreamItem? St, EnItem? En);
    class Foc { public Border B = null!; public Action Act = () => { }; }

    const string WatchHubBase = "https://watchhub.strem.io";

    readonly AppSettings s;
    readonly MediaFlow flow;
    readonly Meta meta;
    readonly Action back;
    readonly HintBar hints;
    readonly Action<string, string> play;
    readonly Action<string> web;

    readonly ScrollViewer scroll;
    readonly StackPanel page = new() { Spacing = 16, Margin = new Thickness(0, 0, 0, 80) };
    readonly Image bg = new() { Stretch = Stretch.UniformToFill, Opacity = 0.55 };
    readonly Image logo = new() { Height = 110, HorizontalAlignment = HorizontalAlignment.Left, Stretch = Stretch.Uniform, IsVisible = false };
    readonly TextBlock titleText;
    readonly TextBlock metaLine = Ui.Text("", 16, false, "#CCFFFFFF");
    readonly TextBlock desc = Ui.Text("", 16, false, "#DDFFFFFF");
    readonly TextBlock genres = Ui.Text("", 14, false, "#99FFFFFF");
    readonly WrapPanel castPanel = new() { Orientation = Orientation.Horizontal };
    readonly TextBlock castHead = Ui.Text("Cast", 20, true);
    readonly TextBlock whereHead = Ui.Text("Where to watch", 20, true);
    readonly WrapPanel wherePanel = new() { Orientation = Orientation.Horizontal };
    readonly TextBlock seasonHead = Ui.Text("Seasons", 20, true);
    readonly WrapPanel seasonPanel = new() { Orientation = Orientation.Horizontal };
    readonly StackPanel epPanel = new() { Spacing = 8 };
    readonly TextBlock studioHead = Ui.Text("Studios and networks", 20, true);
    readonly WrapPanel studioPanel = new() { Orientation = Orientation.Horizontal };
    readonly TextBlock moreHead = Ui.Text("More like this", 20, true);
    readonly WrapPanel morePanel = new() { Orientation = Orientation.Horizontal };
    readonly List<Foc> more = new();
    readonly TextBlock srcHead = Ui.Text("Sources", 20, true);
    readonly TextBlock srcStatus = Ui.Text("", 15, false, "#FFD0A0");
    readonly WrapPanel filterPanel = new() { Orientation = Orientation.Horizontal };
    readonly StackPanel srcPanel = new() { Spacing = 8 };
    readonly StackPanel btnPanel = new() { Orientation = Orientation.Horizontal, Spacing = 12 };

    // the overlay shown while Automatic works
    readonly Border overlay = new() { IsVisible = false, Background = Ui.B("#F207111E") };
    readonly TextBlock[] stepText = { Ui.Text("SEARCH", 15, true), Ui.Text("PREPARE", 15, true), Ui.Text("START", 15, true) };
    readonly Border[] stepBar = { new(), new(), new() };
    readonly TextBlock overlayNote = Ui.Text("", 22, true);
    readonly TextBlock overlayName = Ui.Text("", 28, true);

    TitleMeta? tm;
    readonly List<Foc> btns = new(), where = new(), seasons = new(), eps = new(), filters = new(), srcRows = new();
    readonly List<Src> sources = new();
    Foc? playBtn, trackBtn;
    TrackedShow? Tr => s.Tracked.FirstOrDefault(x => x.Id == meta.Id);
    bool IsTracked => Tr != null;
    void ToggleTrack()
    {
        var t = Tr;
        if (t != null) s.Tracked.Remove(t);
        else s.Tracked.Add(new TrackedShow { Id = meta.Id, Type = meta.Type, Name = meta.Name, Poster = meta.Poster });
        s.Save();
        ((TextBlock)trackBtn!.B.Child!).Text = IsTracked ? "✓ Tracked" : "+ Track";
    }
    void MarkWatched()
    {
        var t = Tr; if (t == null) return;
        if (!t.Watched.Contains(curId)) t.Watched.Add(curId);
        s.Save();
    }
    int r, c, season = 1;
    string curId, curLabel = "";
    string filter = "All";
    bool sourcesLoaded, loading, cancel;
    int loadToken;

    public TitleView(AppSettings s, MediaFlow flow, Meta meta, Action back, HintBar hints, Action<string, string> play, Action<string> web)
    {
        this.s = s; this.flow = flow; this.meta = meta; this.back = back; this.hints = hints; this.play = play; this.web = web;
        curId = meta.Id;
        Background = Ui.B("#07111E");
        titleText = Ui.Text(meta.Name, 40, true);

        // backdrop with the title over it
        var hero = new Grid { Height = 360 };
        hero.Children.Add(bg);
        hero.Children.Add(new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = { new GradientStop(Color.Parse("#2207111E"), 0), new GradientStop(Color.Parse("#FF07111E"), 1) } } });
        var heroText = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(64, 0, 64, 12), Spacing = 8 };
        heroText.Children.Add(logo); heroText.Children.Add(titleText);
        hero.Children.Add(heroText);
        page.Children.Add(hero);

        var body = new StackPanel { Spacing = 16, Margin = new Thickness(64, 0, 64, 0) };
        metaLine.Text = meta.Year;
        body.Children.Add(metaLine);
        body.Children.Add(btnPanel);
        desc.TextWrapping = TextWrapping.Wrap; desc.MaxWidth = 1000; desc.Text = "Loading...";
        body.Children.Add(desc); body.Children.Add(genres);
        body.Children.Add(castHead); castHead.IsVisible = false;
        body.Children.Add(new ScrollViewer { Content = castPanel, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        body.Children.Add(whereHead); body.Children.Add(wherePanel);
        body.Children.Add(seasonHead); body.Children.Add(seasonPanel); body.Children.Add(epPanel);
        body.Children.Add(srcHead); body.Children.Add(srcStatus); body.Children.Add(filterPanel); body.Children.Add(srcPanel);
        body.Children.Add(studioHead); body.Children.Add(studioPanel); studioHead.IsVisible = false;
        body.Children.Add(moreHead); body.Children.Add(morePanel); moreHead.IsVisible = false;
        seasonHead.IsVisible = false; whereHead.IsVisible = false; srcHead.IsVisible = false;
        page.Children.Add(body);

        scroll = new ScrollViewer { Content = page, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden };
        Children.Add(scroll);
        BuildOverlay();
        Children.Add(overlay);

        BuildButtons();
        SetHints();
        if (meta.Poster != null) _ = PickView.LoadImage(meta.Poster, bg, 1280);
        _ = Load();
    }

    // ---------------------------------------------------------------- loading the title
    async Task Load()
    {
        tm = await StremioAddons.FullMeta(meta.Type, meta.Id);
        if (tm == null) { desc.Text = "Could not load the details. Check your internet connection."; Reindex(); return; }
        if (!string.IsNullOrEmpty(tm.Background)) _ = PickView.LoadImage(tm.Background!, bg, 1280);
        if (!string.IsNullOrEmpty(tm.Logo)) { logo.IsVisible = true; titleText.IsVisible = false; _ = PickView.LoadImage(tm.Logo!, logo, 600); }
        metaLine.Text = string.Join("   ·   ", new[] { tm.Runtime, tm.Year, tm.Rating.Length > 0 ? "IMDb " + tm.Rating : "" }.Where(x => x.Length > 0));
        desc.Text = tm.Description; genres.Text = tm.Genres;
        _ = LoadMore(); _ = LoadStudios();
        castHead.IsVisible = tm.Cast.Count > 0;
        foreach (var m in tm.Cast.Take(20))
        {
            var img = new Image { Width = 84, Height = 84, Stretch = Stretch.UniformToFill };
            var circle = new Border { Width = 84, Height = 84, CornerRadius = new CornerRadius(42), ClipToBounds = true, Background = Ui.B("#22FFFFFF"), Child = img, HorizontalAlignment = HorizontalAlignment.Center };
            if (m.Photo != null) _ = PickView.LoadImage(m.Photo, img, 160);
            var n = Ui.Text(m.Name, 13, true); n.TextTrimming = TextTrimming.CharacterEllipsis; n.MaxWidth = 100; n.TextAlignment = TextAlignment.Center;
            var role = Ui.Text(m.Role, 12, false, "#99FFFFFF"); role.TextTrimming = TextTrimming.CharacterEllipsis; role.MaxWidth = 100; role.TextAlignment = TextAlignment.Center;
            var sp = new StackPanel { Width = 110, Margin = new Thickness(0, 0, 8, 0), Spacing = 3 }; sp.Children.Add(circle); sp.Children.Add(n); sp.Children.Add(role);
            castPanel.Children.Add(sp);
        }
        if (meta.Type == "series" && tm.Episodes.Count > 0)
        {
            seasonHead.IsVisible = true;
            season = tm.Episodes.Select(e => e.Season).Distinct().OrderBy(x => x).First();
            BuildSeasons(); BuildEpisodes();
            Reindex();
        }
        else
        {
            Reindex();
            _ = LoadSources();
        }
    }

    async Task LoadStudios()
    {
        if (string.IsNullOrEmpty(s.TmdbKey)) return;
        var list = await Tmdb.Companies(s.TmdbKey!, meta.Type, meta.Id.Split(':')[0]);
        if (list.Count == 0) return;
        studioHead.IsVisible = true;
        foreach (var (name, logo) in list.Take(10))
        {
            var content = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            if (logo != null) { var img = new Image { Height = 40, MaxWidth = 130, Stretch = Stretch.Uniform }; _ = PickView.LoadImage(logo, img, 260); content.Children.Add(img); }
            var n = Ui.Text(name, 12, true, "#FF1B2A40"); n.TextAlignment = TextAlignment.Center; n.TextTrimming = TextTrimming.CharacterEllipsis; n.MaxWidth = 130; content.Children.Add(n);
            studioPanel.Children.Add(new Border { Width = 150, Height = 84, Margin = new Thickness(0, 0, 10, 10), CornerRadius = new CornerRadius(12), Background = Ui.B("#FFEAF1FA"), Child = content });
        }
    }

    async Task LoadMore()
    {
        var g = (tm?.Genres ?? "").Split('·', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (g == null) return;
        var list = await StremioAddons.Similar(meta.Type, g, meta.Id);
        if (list.Count == 0) return;
        moreHead.IsVisible = true;
        foreach (var m in list)
        {
            var mm = m;
            var img = new Image { Width = 130, Height = 195, Stretch = Stretch.UniformToFill };
            if (mm.Poster != null) _ = PickView.LoadImage(mm.Poster, img, 260);
            var b = new Border { Margin = new Thickness(0, 0, 10, 10), CornerRadius = new CornerRadius(10), ClipToBounds = true, BorderThickness = new Thickness(3), Child = img, Cursor = new Cursor(StandardCursorType.Hand) };
            var foc = new Foc { B = b, Act = () => flow.OpenTitle(mm, back) };
            b.PointerPressed += (_, e) => { SelectFoc(foc); foc.Act(); e.Handled = true; };
            morePanel.Children.Add(b); more.Add(foc);
        }
        Reindex();
    }

    void BuildButtons()
    {
        btnPanel.Children.Clear(); btns.Clear();
        playBtn = Chip(s.AutoPlay ? "▶  Play (automatic)" : "▶  Play (choose source)", btnPanel, btns, PlayPressed, true);
        Chip("Choose source", btnPanel, btns, ChooseSource, true);
        trackBtn = Chip(IsTracked ? "✓ Tracked" : "+ Track", btnPanel, btns, ToggleTrack, true);
        Reindex();
    }

    void SetHints() => hints.Set(("A", "Enter", "Select"), ("X", "X", s.AutoPlay ? "Mode: automatic" : "Mode: choose"), ("Y", "Y", "Auto quality " + s.AutoQuality + "p"), ("LB", "PageUp", "Pin source"), ("B", "Esc", "Back"));

    void BuildSeasons()
    {
        seasonPanel.Children.Clear(); seasons.Clear();
        foreach (var sn in tm!.Episodes.Select(e => e.Season).Distinct().OrderBy(x => x))
        {
            int n = sn;
            var f = Chip("Season " + n, seasonPanel, seasons, () => { season = n; BuildSeasons(); BuildEpisodes(); Reindex(); r = RowOf(seasons); c = 0; Paint(); }, false);
            if (n == season) f.B.Background = Ui.B("#FF2E7BD6");
        }
    }

    void BuildEpisodes()
    {
        epPanel.Children.Clear(); eps.Clear();
        foreach (var e in tm!.Episodes.Where(x => x.Season == season))
        {
            var ep = e;
            var img = new Image { Width = 160, Height = 90, Stretch = Stretch.UniformToFill };
            var thumb = new Border { Width = 160, Height = 90, CornerRadius = new CornerRadius(8), ClipToBounds = true, Background = Ui.B("#22FFFFFF"), Child = img };
            if (ep.Thumb != null) _ = PickView.LoadImage(ep.Thumb, img, 320);
            var t = Ui.Text((Tr?.Watched.Contains(ep.Id) == true ? "✓  " : "") + $"{ep.Number}.  {ep.Title}", 17, true); t.TextTrimming = TextTrimming.CharacterEllipsis;
            var o = Ui.Text(ep.Overview ?? "", 13, false, "#99FFFFFF"); o.TextWrapping = TextWrapping.Wrap; o.MaxHeight = 54; o.TextTrimming = TextTrimming.CharacterEllipsis;
            var col = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Width = 780 }; col.Children.Add(t); col.Children.Add(o);
            var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(thumb); row.Children.Add(col);
            var b = new Border { Padding = new Thickness(10), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = row, Cursor = new Cursor(StandardCursorType.Hand), HorizontalAlignment = HorizontalAlignment.Left };
            var foc = new Foc { B = b, Act = () => PickEpisode(ep) };
            b.PointerPressed += (_, args) => { SelectFoc(foc); foc.Act(); args.Handled = true; };
            epPanel.Children.Add(b); eps.Add(foc);
        }
    }

    void PickEpisode(Episode ep)
    {
        curId = ep.Id; curLabel = $"S{ep.Season:00}E{ep.Number:00} – {ep.Title}";
        srcHead.Text = "Sources  ·  " + curLabel; srcHead.IsVisible = true;
        sources.Clear(); sourcesLoaded = false; filter = "All";
        srcPanel.Children.Clear(); srcRows.Clear(); filterPanel.Children.Clear(); filters.Clear(); wherePanel.Children.Clear(); where.Clear();
        Reindex();
        _ = LoadSources();
    }

    // ---------------------------------------------------------------- sources
    static int Quality(string text)
    {
        var m = Regex.Match(text ?? "", @"(?i)(2160p|\b4k\b|\buhd\b|1440p|1080p|720p|480p|(\d{3,4})x(\d{3,4}))");
        if (!m.Success) return 0;
        var v = m.Value.ToLowerInvariant();
        if (v.Contains("2160") || v.Contains("4k") || v.Contains("uhd")) return 2160;
        if (v.Contains("1440")) return 1440;
        if (v.Contains("1080")) return 1080;
        if (v.Contains("720")) return 720;
        if (v.Contains("480")) return 480;
        if (m.Groups[3].Success && int.TryParse(m.Groups[3].Value, out var h)) return h >= 2000 ? 2160 : h >= 1300 ? 1440 : h >= 1000 ? 1080 : h >= 700 ? 720 : 480;
        return 0;
    }

    async Task LoadSources()
    {
        if (loading) return;
        loading = true; int token = ++loadToken;
        srcHead.IsVisible = true; srcStatus.Text = "Looking for sources...";
        var list = s.Addons.ToList();
        if (!list.Any(a => a.Base == WatchHubBase)) list.Add(new AddonLink { Name = "WatchHub", Base = WatchHubBase, Known = true, Streams = true });
        var streamsTask = StremioAddons.Streams(list, meta.Type, curId);
        Task<(List<EnItem> items, string note)>? en = null;
        if (Easynews.Ready(s))
        {
            string q = meta.Type == "movie" ? $"{meta.Name} {tm?.Year}".Trim() : EpisodeQuery();
            en = Easynews.Search(s, q);
        }
        var streams = await streamsTask;
        var found = new List<Src>();
        foreach (var st in streams)
        {
            string kind = !string.IsNullOrEmpty(st.Url) ? "LINK" : !string.IsNullOrEmpty(st.ExternalUrl) ? "WEBSITE" : "TORRENT";
            if (kind == "TORRENT" && string.IsNullOrEmpty(s.RdToken) && string.IsNullOrEmpty(s.TbToken)) kind = "TORRENT (needs debrid)";
            int q = Quality(st.Title);
            string label = kind == "WEBSITE" ? (st.Name ?? st.Title) : st.Source + (q > 0 ? " " + q + "p" : "");
            found.Add(new Src(st.Source, label, kind == "WEBSITE" ? st.Title : st.Title, kind, Score(kind, q, st.Title), q, st, null));
        }
        string? enNote = null;
        if (en != null)
        {
            var (items, note) = await en; enNote = note;
            foreach (var it in items.GroupBy(i => (i.Title + i.Size).ToLowerInvariant()).Select(g => g.First()))
            {
                int q = Quality(it.Detail + " " + it.Title);
                found.Add(new Src("Easynews+", "Easynews+" + (q > 0 ? " " + q + "p" : ""), it.Title + "  ·  " + it.Size + (it.Detail.Length > 0 ? "  ·  " + it.Detail : ""), "EASYNEWS", Score("EASYNEWS", q, it.Title), q, null, it));
            }
        }
        if (token != loadToken) { loading = false; return; }
        sources.Clear(); sources.AddRange(found);
        sourcesLoaded = true; loading = false;
        srcStatus.Text = found.Count == 0 ? (enNote is { Length: > 0 } ? enNote : "No sources found. Add add-ons in Media > Add-ons, or connect Easynews.") : "";
        BuildWhere(); BuildFilters(); BuildSources();
        Reindex();
    }

    string EpisodeQuery()
    {
        var m = Regex.Match(curId, @":(\d+):(\d+)$");
        return m.Success ? $"{meta.Name} S{int.Parse(m.Groups[1].Value):00}E{int.Parse(m.Groups[2].Value):00}" : meta.Name;
    }

    // higher is better. Links that work at once beat things that need preparing; quality is capped by your Automatic quality setting.
    int Score(string kind, int q, string text)
    {
        int sc = 0;
        int cap = s.AutoQuality;
        sc += q == 0 ? 8 : q <= cap ? q / 100 : -50 + 4;     // unknown, within the cap, or over it
        if (kind == "LINK") sc += 30; else if (kind == "EASYNEWS") sc += 24; else if (kind == "TORRENT") sc += 14; else sc -= 200;
        if (Regex.IsMatch(text ?? "", @"(?i)\b(cam|hdcam|ts|hdts|telesync|telecine)\b")) sc -= 150;
        if (Regex.IsMatch(text ?? "", @"(?i)\b(hdr|dv|dolby)\b")) sc += 1;
        return sc;
    }

    void BuildWhere()
    {
        wherePanel.Children.Clear(); where.Clear();
        var w = sources.Where(x => x.Kind == "WEBSITE").ToList();
        whereHead.IsVisible = w.Count > 0;
        foreach (var x in w)
        {
            var src = x;
            var t = Ui.Text(src.Label, 16, true); t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxWidth = 200;
            var n = Ui.Text(src.Detail, 12, false, "#99FFFFFF"); n.TextTrimming = TextTrimming.CharacterEllipsis; n.MaxWidth = 200;
            var sp = new StackPanel(); sp.Children.Add(t); sp.Children.Add(n);
            var b = new Border { Width = 230, Height = 80, Margin = new Thickness(0, 0, 10, 10), Padding = new Thickness(14, 0), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = new Grid { Children = { new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { t, n } } } }, Cursor = new Cursor(StandardCursorType.Hand) };
            var foc = new Foc { B = b, Act = () => web(src.St!.ExternalUrl!) };
            b.PointerPressed += (_, args) => { SelectFoc(foc); foc.Act(); args.Handled = true; };
            wherePanel.Children.Add(b); where.Add(foc);
        }
    }

    void BuildFilters()
    {
        filterPanel.Children.Clear(); filters.Clear();
        var names = new List<string> { "All" };
        names.AddRange(sources.Select(x => x.Provider).Distinct());
        foreach (var n in names)
        {
            var name = n;
            var f = Chip(name, filterPanel, filters, () => { filter = name; BuildFilters(); BuildSources(); Reindex(); r = RowOf(filters); c = 0; Paint(); }, false);
            if (name == filter) f.B.Background = Ui.B("#FF2E7BD6");
        }
    }

    void BuildSources()
    {
        srcPanel.Children.Clear(); srcRows.Clear();
        foreach (var x in sources.Where(y => y.Kind != "WEBSITE" && (filter == "All" || y.Provider == filter)).OrderByDescending(y => s.PinnedSources.Contains(y.Provider)).ThenByDescending(y => y.Score))
        {
            var src = x;
            var t = Ui.Text((s.PinnedSources.Contains(src.Provider) ? "★ " : "") + src.Label, 18, true); t.TextTrimming = TextTrimming.CharacterEllipsis;
            var d = Ui.Text(src.Detail, 13, false, "#99FFFFFF"); d.TextTrimming = TextTrimming.CharacterEllipsis;
            var badge = Ui.Text(src.Kind, 12, true, src.Kind.StartsWith("TORRENT") ? "#FFD0A0" : "#9FE3B0");
            var left = new StackPanel { Width = 820 }; left.Children.Add(t); left.Children.Add(d);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 }; row.Children.Add(Ui.Text("▶", 20, true, "#3DDC84")); row.Children.Add(left); row.Children.Add(badge);
            var b = new Border { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Child = row, Cursor = new Cursor(StandardCursorType.Hand), HorizontalAlignment = HorizontalAlignment.Left };
            var foc = new Foc { B = b, Act = () => _ = PlaySource(src) };
            b.PointerPressed += (_, args) => { SelectFoc(foc); foc.Act(); args.Handled = true; };
            srcPanel.Children.Add(b); srcRows.Add(foc);
        }
    }

    // ---------------------------------------------------------------- playing
    async Task<bool> StartSource(Src src, Action<string>? step = null)
    {
        if (src.En != null)
        {
            PlayerView.PendingArgs = new List<string> { "--http-header-fields=Authorization: " + Easynews.AuthHeader(s) };
            PlayerView.PendingSubs = await StremioAddons.Subtitles(s.Addons, meta.Type, curId);
            PlayerView.PendingScrobble = (s, meta.Type, curId); MarkWatched();
            step?.Invoke("start");
            play(src.En.Url, meta.Name);
            return true;
        }
        var st = src.St!;
        if (!string.IsNullOrEmpty(st.ExternalUrl) && string.IsNullOrEmpty(st.Url)) { web(st.ExternalUrl!); return true; }
        step?.Invoke("prepare");
        var (url, note) = await flow.Resolve(st);
        if (url == null) { srcStatus.Text = note; return false; }
        PlayerView.PendingSubs = await StremioAddons.Subtitles(s.Addons, meta.Type, curId);
        PlayerView.PendingScrobble = (s, meta.Type, curId); MarkWatched();
        step?.Invoke("start");
        play(url, meta.Name + (curLabel.Length > 0 ? "  ·  " + curLabel : ""));
        return true;
    }

    async Task PlaySource(Src src)
    {
        srcStatus.Text = "Preparing...";
        if (await StartSource(src)) srcStatus.Text = "";
    }

    void PlayPressed()
    {
        if (meta.Type == "series" && curId == meta.Id)
        {
            var first = tm?.Episodes.FirstOrDefault(e => e.Season == season) ?? tm?.Episodes.FirstOrDefault();
            if (first == null) return;
            PickEpisode(first);
        }
        if (s.AutoPlay) _ = Auto(); else ChooseSource();
    }

    void ChooseSource()
    {
        if (meta.Type == "series" && curId == meta.Id)
        {
            var first = tm?.Episodes.FirstOrDefault(e => e.Season == season) ?? tm?.Episodes.FirstOrDefault();
            if (first == null) return;
            PickEpisode(first);
        }
        srcHead.IsVisible = true;
        if (!sourcesLoaded) _ = LoadSources();
        Reindex();
        if (srcRows.Count > 0) { r = RowOf(srcRows); c = 0; Paint(); }
    }

    async Task Auto()
    {
        cancel = false;
        overlayName.Text = meta.Name + (curLabel.Length > 0 ? "  ·  " + curLabel : "");
        SetStep(0, "Searching sources");
        overlay.IsVisible = true;
        if (!sourcesLoaded) { _ = LoadSources(); while (!sourcesLoaded && !cancel) await Task.Delay(300); }
        if (cancel) { overlay.IsVisible = false; return; }
        var cands = sources.Where(x => x.Kind == "LINK" || x.Kind == "EASYNEWS" || x.Kind == "TORRENT").OrderByDescending(x => x.Score).Take(4).ToList();
        if (cands.Count == 0) { SetStep(0, "Nothing playable found. Open Choose source, or connect a debrid service."); await Task.Delay(3500); overlay.IsVisible = false; return; }
        foreach (var cd in cands)
        {
            if (cancel) break;
            SetStep(1, "Preparing " + cd.Label);
            if (await StartSource(cd, step => { if (step == "start") SetStep(2, "Starting"); })) { overlay.IsVisible = false; return; }
        }
        if (!cancel) { SetStep(1, "Those sources did not work. " + srcStatus.Text); await Task.Delay(4000); }
        overlay.IsVisible = false;
    }

    void BuildOverlay()
    {
        var steps = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), Width = 900, HorizontalAlignment = HorizontalAlignment.Left };
        for (int i = 0; i < 3; i++)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 16, 0), Spacing = 6 };
            stepBar[i].Height = 5; stepBar[i].CornerRadius = new CornerRadius(3); stepBar[i].Background = Ui.B("#33FFFFFF");
            sp.Children.Add(stepText[i]); sp.Children.Add(stepBar[i]);
            Grid.SetColumn(sp, i); steps.Children.Add(sp);
        }
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(80, 0, 80, 110), Spacing = 18 };
        col.Children.Add(overlayName); col.Children.Add(steps); col.Children.Add(overlayNote);
        col.Children.Add(Ui.Text("Press B to cancel", 15, false, "#99FFFFFF"));
        overlay.Child = col;
    }

    void SetStep(int i, string note)
    {
        for (int k = 0; k < 3; k++)
        {
            stepBar[k].Background = Ui.B(k <= i ? "#FFE63B4F" : "#33FFFFFF");
            stepText[k].Foreground = Ui.B(k == i ? "#FFFFFFFF" : "#88FFFFFF");
        }
        overlayNote.Text = note;
    }

    // ---------------------------------------------------------------- focus and keys
    Foc Chip(string text, Panel into, List<Foc> list, Action act, bool primary)
    {
        var b = new Border { Padding = new Thickness(primary ? 26 : 18, primary ? 14 : 10), Margin = new Thickness(0, 0, 10, 10), CornerRadius = new CornerRadius(24), BorderThickness = new Thickness(2), Child = Ui.Text(text, primary ? 18 : 16, true), Cursor = new Cursor(StandardCursorType.Hand) };
        var f = new Foc { B = b, Act = act };
        b.PointerPressed += (_, e) => { SelectFoc(f); f.Act(); e.Handled = true; };
        into.Children.Add(b); list.Add(f);
        return f;
    }

    List<List<Foc>> rows = new();

    void Reindex()
    {
        rows = new List<List<Foc>>();
        if (btns.Count > 0) rows.Add(btns);
        if (where.Count > 0) rows.Add(where);
        if (more.Count > 0) rows.Add(more);
        if (seasons.Count > 0) rows.Add(seasons);
        foreach (var e in eps) rows.Add(new List<Foc> { e });
        if (filters.Count > 0) rows.Add(filters);
        foreach (var x in srcRows) rows.Add(new List<Foc> { x });
        r = Math.Clamp(r, 0, Math.Max(0, rows.Count - 1));
        c = rows.Count > 0 ? Math.Clamp(c, 0, rows[r].Count - 1) : 0;
        Paint();
    }

    int RowOf(List<Foc> group) { for (int i = 0; i < rows.Count; i++) if (rows[i].Count > 0 && group.Contains(rows[i][0])) return i; return r; }

    void SelectFoc(Foc f) { for (int i = 0; i < rows.Count; i++) { var j = rows[i].IndexOf(f); if (j >= 0) { r = i; c = j; Paint(); return; } } }

    void Paint()
    {
        foreach (var row in rows)
            foreach (var f in row)
            {
                bool on = rows.Count > 0 && ReferenceEquals(f, rows[r][c]);
                bool chosen = ReferenceEquals(f.B.Tag, "chosen");
                f.B.BorderBrush = Ui.B(on ? "#69B8FF" : "#33FFFFFF");
                if (on) f.B.Background = Ui.B("#F01B3350");
                else if (!(f.B.Background is SolidColorBrush sb && sb.Color == Color.Parse("#FF2E7BD6"))) f.B.Background = Ui.B("#CC101C30");
            }
        if (rows.Count > 0) rows[r][c].B.BringIntoView();
    }

    public void OnKey(Key key)
    {
        if (overlay.IsVisible) { if (key == Key.Escape || key == Key.Back) cancel = true; return; }
        switch (key)
        {
            case Key.Escape: case Key.Back: back(); return;
            case Key.Up: if (r > 0) { r--; c = Math.Min(c, rows[r].Count - 1); Paint(); } return;
            case Key.Down: if (r < rows.Count - 1) { r++; c = Math.Min(c, rows[r].Count - 1); Paint(); } return;
            case Key.Left: if (c > 0) { c--; Paint(); } return;
            case Key.Right: if (rows.Count > 0 && c < rows[r].Count - 1) { c++; Paint(); } return;
            case Key.Enter: case Key.Space: if (rows.Count > 0) rows[r][c].Act(); return;
            case Key.PageUp:
                if (rows.Count > 0)
                {
                    var f = rows[r][c]; var i = srcRows.IndexOf(f);
                    if (i >= 0)
                    {
                        var prov = sources.Where(y => y.Kind != "WEBSITE" && (filter == "All" || y.Provider == filter)).OrderByDescending(y => s.PinnedSources.Contains(y.Provider)).ThenByDescending(y => y.Score).ElementAt(i).Provider;
                        if (!s.PinnedSources.Remove(prov)) s.PinnedSources.Add(prov);
                        s.Save(); BuildSources(); Reindex(); r = Math.Min(r, rows.Count - 1); Paint();
                    }
                }
                return;
            case Key.X:
                s.AutoPlay = !s.AutoPlay; s.Save(); ((TextBlock)playBtn!.B.Child!).Text = s.AutoPlay ? "▶  Play (automatic)" : "▶  Play (choose source)"; SetHints(); return;
            case Key.Y:
                s.AutoQuality = s.AutoQuality switch { 720 => 1080, 1080 => 1440, 1440 => 2160, _ => 720 }; s.Save(); SetHints();
                foreach (var x in sources.ToList()) { }
                return;
        }
    }
}
