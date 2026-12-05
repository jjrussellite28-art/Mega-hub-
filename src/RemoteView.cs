using System.Diagnostics;
namespace MegaHubPlus;

// The Remote tab: play this PC on a phone or TV, play your Xbox or PlayStation from here, cast to a TV.
public static class RemoteView
{
    public static PickView Create(AppSettings s, Action back, Action<string> web, Action howTo, HintBar hints)
    {
        PickView? v = null;
        List<string>? cands = null;
        void Fill()
        {
            if (cands != null)
            {
                var l = cands.Select(c => new PickItem(System.IO.Path.GetDirectoryName(c) ?? c, "Use this one", null, "cand|" + c)).ToList();
                l.Add(new PickItem("Type the folder instead", "The folder that has sunshine.exe in it", null, "typeit"));
                l.Add(new PickItem("Back", "", null, "candback"));
                v!.SetItems(l); return;
            }
            v!.SetItems(new List<PickItem>
            {
                new("Streaming server (Sunshine)", RemotePlay.StatusText() + (RemotePlay.Installed ? ".  A updates it" : ".  A installs it"), null, "sun"),
                new("My Sunshine is already installed", RemotePlay.Installed ? "Found: " + (System.IO.Path.GetDirectoryName(RemotePlay.ExePathPublic()) ?? "") : "A looks for it, or lets you pick it", null, "findsun"),
                new("Pair a device (phone or TV)", RemotePlay.Installed ? "Opens the PIN page on this PC" : "Install the streaming server first", null, "pair"),
                new("Xbox (your console at home)", RemotePlay.GlStatus() + (RemotePlay.GlInstalled ? ".  A opens it" : ".  A installs it (free, MIT)"), null, "xbox"),
                new("Update Xbox streaming (Greenlight)", "Gets the newest version from its official page", null, "xboxup"),
                new("PlayStation (your console at home)", RemotePlay.ChInstalled ? "Installed.  A opens it" : "Not installed.  A installs it (free, open source)", null, "ps"),
                new("Update PlayStation streaming", "Gets the newest version from its official page", null, "psup"),
                new("Upscale the stream (Magpie)", RemotePlay.MagpieExe() != null ? (RemotePlay.MagpieRunning() ? "Running.  A opens it" : "Installed.  A starts it, then click your stream window and press its scale shortcut") : "Not installed.  A downloads it from its official GitHub page (free)", null, "magpie"),
                new("Stop upscaling", "Closes Magpie. The Guide button menu has this too", null, "magpiestop"),
                new("Cast this PC to a TV (Windows)", "Opens Windows' Cast panel for wireless TVs", null, "cast"),
                new("How to set it all up", "Step by step, with a code to scan for your phone", null, "how"),
            });
        }
        v = new PickView(s, "Remote", "Play this PC or your consoles somewhere else. Everything starts here.", false, back, it =>
        {
            var tg = it.Tag as string ?? "";
            if (tg.StartsWith("cand|")) { RemotePlay.Choose(s, tg.Substring(5)); cands = null; v!.Say("Using your Sunshine. A updates it from here."); Fill(); return; }
            switch (tg)
            {
                case "findsun":
                    if (RemotePlay.Installed) { v!.Say("Already found and in use: " + RemotePlay.ExePathPublic()); break; }
                    v!.Say("Looking for Sunshine on this PC...");
                    _ = Task.Run(() => { var f = RemotePlay.FindCandidates(); Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (f.Count == 0) { v.Say("Did not find it. Type the folder it is in."); v.AskText("Folder with sunshine.exe, then Done", t => TypeFolder(t)); } else { cands = f; v.Say("Pick yours."); Fill(); } }); });
                    break;
                case "typeit": v!.AskText("Folder with sunshine.exe, then Done", t => TypeFolder(t)); break;
                case "candback": cands = null; Fill(); break;
                case "sun":
                    v!.Say("Getting Sunshine...");
                    _ = Task.Run(async () => { var m = await RemotePlay.InstallOrUpdate(); Avalonia.Threading.Dispatcher.UIThread.Post(() => { v.Say(m); Fill(); }); });
                    break;
                case "pair": if (!RemotePlay.Installed) v!.Say("Install the streaming server first."); else RemotePlay.OpenPairPage(); break;
                case "xbox":
                    if (RemotePlay.GlInstalled) { v!.Say(RemotePlay.OpenGl() ? "Opening Greenlight. Sign in with your own Microsoft account there, then pick your console." : "Could not open it."); break; }
                    goto case "xboxup";
                case "xboxup":
                    v!.Say("Getting Greenlight...");
                    _ = Task.Run(async () => { var m = await RemotePlay.GlInstallOrUpdate(); Avalonia.Threading.Dispatcher.UIThread.Post(() => { v.Say(m); Fill(); }); });
                    break;
                case "ps":
                    if (RemotePlay.ChInstalled) { v!.Say(RemotePlay.OpenCh() ? "Opening it. Add your console there (it shows how to get the PIN from the PlayStation's settings)." : "Could not open it."); break; }
                    goto case "psup";
                case "psup":
                    v!.Say("Getting PlayStation streaming...");
                    _ = Task.Run(async () => { var m = await RemotePlay.ChInstallOrUpdate(); Avalonia.Threading.Dispatcher.UIThread.Post(() => { v.Say(m); Fill(); }); });
                    break;
                case "magpie":
                    {
                        var mx = RemotePlay.MagpieExe();
                        if (mx != null) { try { Process.Start(new ProcessStartInfo(mx) { UseShellExecute = true }); v!.Say("Magpie is open. Click your stream window, then use Magpie's scale shortcut (shown in its window). B or Stop upscaling ends it."); } catch { v!.Say("Could not start Magpie."); } Fill(); break; }
                        v!.Say("Getting Magpie from its official GitHub page...");
                        _ = Task.Run(async () => { var m = await RemotePlay.MagpieGet(); Avalonia.Threading.Dispatcher.UIThread.Post(() => { v.Say(m); Fill(); }); });
                        break;
                    }
                case "magpiestop": RemotePlay.MagpieStop(); v!.Say("Upscaling stopped."); Fill(); break;
                case "cast": RemotePlay.CastPanel(); v!.Say("Cast panel open. Pick your TV."); break;
                case "how": howTo(); break;
            }
        }, hints);
        void TypeFolder(string t)
        {
            var exe = System.IO.Path.Combine((t ?? "").Trim().Trim('"'), "sunshine.exe");
            if (System.IO.File.Exists(exe)) { RemotePlay.Choose(s, exe); cands = null; v!.Say("Using your Sunshine. A updates it from here."); Fill(); }
            else v!.Say("There is no sunshine.exe in that folder.");
        }
        v.SetCustomHints(("A", "Enter", "Do it"), ("B", "Esc", "Back"));
        Fill();
        return v;
    }
}
