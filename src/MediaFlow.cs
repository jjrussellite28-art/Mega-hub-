using Avalonia.Controls;

namespace MegaHubPlus;

// The screens behind the Media tab: browse movies/shows, pick an episode, list streams from your add-ons, play, manage add-ons.
public class MediaFlow
{
    readonly AppSettings s;
    readonly HintBar hints;
    readonly Action<Control> show;
    readonly Action home;           // back to the Media tab
    readonly Action<string> play;   // play a direct link

    public MediaFlow(AppSettings s, HintBar hints, Action<Control> show, Action home, Action<string> play)
    { this.s = s; this.hints = hints; this.show = show; this.home = home; this.play = play; }

    public void Browse(string type)
    {
        PickView? v = null;
        string label = type == "movie" ? "Movies" : "Shows";
        v = new PickView(s, label, "Popular titles. Press Y to search.", true, home, m => Detail((Meta)m.Tag!, () => Browse(type)), hints,
            async q => { v!.Say("Searching..."); v.SetItems(ToItems(await Addons.Catalog(type, q)), "No results."); });
        show(v);
        _ = Task.Run(async () =>
        {
            v.Say("Loading...");
            var list = await Addons.Catalog(type);
            v.SetItems(ToItems(list), "Could not load the catalogue. Check your internet connection.");
        });
    }

    static List<PickItem> ToItems(List<Meta> l) => l.Select(m => new PickItem(m.Name, m.Year ?? "", m.Poster, m)).ToList();

    void Detail(Meta m, Action back)
    {
        if (m.Type == "movie") { Streams(m.Name, m.Type, m.Id, back); return; }
        var v = new PickView(s, m.Name, "Pick an episode.", false, back, it => { var e = (Episode)it.Tag!; Streams($"{m.Name} S{e.Season}E{e.Number}", m.Type, e.Id, () => Detail(m, back)); }, hints);
        show(v);
        _ = Task.Run(async () =>
        {
            v.Say("Loading episodes...");
            var (_, eps) = await Addons.Detail(m.Type, m.Id);
            v.SetItems(eps.Select(e => new PickItem($"Season {e.Season}  ·  Episode {e.Number}", e.Title, null, e)).ToList(), "No episodes found.");
        });
    }

    void Streams(string name, string type, string id, Action back)
    {
        PickView? v = null;
        v = new PickView(s, name, "Streams from your add-ons.", false, back, it =>
        {
            var st = (StreamItem)it.Tag!;
            if (!string.IsNullOrEmpty(st.Url)) play(st.Url!);
            else v!.Say("This one is a torrent. It needs an add-on that is set up with your debrid service, so it hands back a normal link.");
        }, hints);
        show(v);
        if (s.Addons.Count == 0) { v.SetItems(new(), "You have not added any add-ons yet. Add one in Media > Add-ons."); return; }
        _ = Task.Run(async () =>
        {
            v.Say("Asking your add-ons...");
            var list = await Addons.Streams(s.Addons, type, id);
            v.SetItems(list.Select(x => new PickItem(x.Title, x.Source + (string.IsNullOrEmpty(x.Url) ? "  ·  torrent (needs debrid add-on)" : "  ·  link"), null, x)).ToList(), "No streams found for this title.");
        });
    }

    public void AddonList()
    {
        PickView? v = null;
        void Refresh() => v!.SetItems(s.Addons.Select(a => new PickItem(a.Name, a.Base, null, a)).Prepend(new PickItem("Add an add-on", "Paste its web address (stremio:// or https://)", null, null)).ToList());
        v = new PickView(s, "Add-ons", "Add-ons are links you add yourself. Press X to remove the selected one.", false, home, it =>
        {
            if (it.Tag != null) return;
            v!.AskText("Paste the add-on address, then choose Done", async text =>
            {
                var b = Addons.NormalizeBase(text);
                if (b == null) { v.Say("That is not a web address."); return; }
                v.Say("Checking the add-on...");
                var name = await Addons.ManifestName(b);
                if (name == null) { v.Say("Could not read that add-on. Check the address."); return; }
                s.Addons.Add(new AddonLink { Name = name, Base = b }); s.Save(); Refresh(); v.Say("Added " + name + ".");
            });
        }, hints, null, "Remove");
        v.OnX = () =>
        {
            if (v!.Current?.Tag is AddonLink a) { s.Addons.Remove(a); s.Save(); Refresh(); }
        };
        show(v); Refresh();
    }
}
