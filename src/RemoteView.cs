namespace MegaHubPlus;

// The Remote tab: play this PC on a phone or TV, play your Xbox or PlayStation from here, cast to a TV.
public static class RemoteView
{
    public static PickView Create(AppSettings s, Action back, Action<string> web, Action howTo, HintBar hints)
    {
        PickView? v = null;
        void Fill()
        {
            v!.SetItems(new List<PickItem>
            {
                new("Streaming server (Sunshine)", RemotePlay.StatusText() + (RemotePlay.Installed ? ".  A updates it" : ".  A installs it"), null, "sun"),
                new("Pair a device (phone or TV)", RemotePlay.Installed ? "Opens the PIN page on this PC" : "Install the streaming server first", null, "pair"),
                new("Xbox (your console at home)", RemotePlay.GlStatus() + (RemotePlay.GlInstalled ? ".  A opens it" : ".  A installs it (free, MIT)"), null, "xbox"),
                new("Update Xbox streaming (Greenlight)", "Gets the newest version from its official page", null, "xboxup"),
                new("PlayStation (your console at home)", RemotePlay.ChInstalled ? "Installed.  A opens it" : "Not installed.  A installs it (free, open source)", null, "ps"),
                new("Update PlayStation streaming", "Gets the newest version from its official page", null, "psup"),
                new("Cast this PC to a TV (Windows)", "Opens Windows' Cast panel for wireless TVs", null, "cast"),
                new("How to set it all up", "Step by step, with a code to scan for your phone", null, "how"),
            });
        }
        v = new PickView(s, "Remote", "Play this PC or your consoles somewhere else. Everything starts here.", false, back, it =>
        {
            switch (it.Tag as string)
            {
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
                case "cast": RemotePlay.CastPanel(); v!.Say("Cast panel open. Pick your TV."); break;
                case "how": howTo(); break;
            }
        }, hints);
        v.SetCustomHints(("A", "Enter", "Do it"), ("B", "Esc", "Back"));
        Fill();
        return v;
    }
}
