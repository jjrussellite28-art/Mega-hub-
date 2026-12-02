using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

public enum RpState { Ready, Playing, Paused, Stopped }

// The animated record player for the Music screen: navy and bronze body, multicolour record label, tonearm, playback light.
// Drawn from the original demo (coordinates below are the demo's own). It follows real playback:
// playing = disc spins, needle lowered, light on; paused = needle lifted, disc eases to a stop; stopped / track end = arm returns to rest.
public sealed class RecordPlayer : Control
{
    // the part of the demo picture that is drawn (the player itself)
    const double OX = 372, OY = 110, VW = 532, VH = 380;

    public RpState State { get; set; } = RpState.Ready;
    public double Progress { get; set; }   // 0..1 through the current song

    double angle, speed, sweep, lift = 1, depth;
    DateTime last = DateTime.UtcNow;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };

    public RecordPlayer()
    {
        Width = 520; Height = 520 * VH / VW;
        timer.Tick += (_, _) => Step();
        AttachedToVisualTree += (_, _) => { last = DateTime.UtcNow; timer.Start(); };
        DetachedFromVisualTree += (_, _) => timer.Stop();
    }

    void Step()
    {
        var now = DateTime.UtcNow;
        double dt = Math.Clamp((now - last).TotalSeconds, 0, 0.1); last = now;
        bool playing = State == RpState.Playing;
        speed += ((playing ? 200 : 0) - speed) * (1 - Math.Exp(-dt * 9));   // eases up and down like a real platter
        angle = (angle + speed * dt) % 360;

        double sweepT, liftT;
        if (State == RpState.Playing) { sweepT = 1; liftT = sweep > 0.92 ? 0 : 1; }     // swing in, then lower the needle
        else if (State == RpState.Paused) { sweepT = 1; liftT = 1; }                       // lift, stay over the record
        else { liftT = 1; sweepT = lift > 0.9 ? 0 : sweep; }                               // lift first, then return to rest
        sweep += (sweepT - sweep) * (1 - Math.Exp(-dt * 4));
        lift += (liftT - lift) * (1 - Math.Exp(-dt * 9));
        if (State == RpState.Playing || State == RpState.Paused) depth += (Progress - depth) * (1 - Math.Exp(-dt * 3));
        else if (State == RpState.Ready) depth += (0 - depth) * (1 - Math.Exp(-dt * 3));
        InvalidateVisual();
    }

    // ---- drawing helpers
    static readonly Dictionary<string, SolidColorBrush> brushes = new();
    static SolidColorBrush B(string hex) { if (!brushes.TryGetValue(hex, out var b)) brushes[hex] = b = new SolidColorBrush(Color.Parse(hex)); return b; }
    static Pen P(string hex, double w) => new(B(hex), w, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
    static void Box(DrawingContext c, double x1, double y1, double x2, double y2, double r, IBrush? fill, Pen? pen = null) => c.DrawRectangle(fill, pen, new RoundedRect(new Rect(x1, y1, x2 - x1, y2 - y1), r));
    static void Oval(DrawingContext c, double x1, double y1, double x2, double y2, IBrush? fill, Pen? pen = null) => c.DrawEllipse(fill, pen, new Point((x1 + x2) / 2, (y1 + y2) / 2), (x2 - x1) / 2, (y2 - y1) / 2);
    static void Ln(DrawingContext c, double x1, double y1, double x2, double y2, string hex, double w) => c.DrawLine(P(hex, w), new Point(x1, y1), new Point(x2, y2));
    static Geometry Poly(params (double x, double y)[] pts)
    {
        var g = new StreamGeometry();
        using (var s = g.Open()) { s.BeginFigure(new Point(pts[0].x, pts[0].y), true); for (int i = 1; i < pts.Length; i++) s.LineTo(new Point(pts[i].x, pts[i].y)); s.EndFigure(true); }
        return g;
    }
    static void Text(DrawingContext c, string t, double x, double y, double size, string hex, bool center = false)
    {
        var ft = new FormattedText(t, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Consolas, Segoe UI", FontStyle.Normal, FontWeight.Bold), size, B(hex));
        c.DrawText(ft, new Point(center ? x - ft.Width / 2 : x, center ? y - ft.Height / 2 : y));
    }

    static Geometry? pie;
    static readonly string[] LabelColors = { "#e98060", "#f4c06d", "#84d8b0", "#7fa7df", "#bd8cbd", "#f1d09a" };

    public override void Render(DrawingContext c)
    {
        double s = Bounds.Width / VW;
        using var _ = c.PushTransform(Matrix.CreateTranslation(-OX, -OY) * Matrix.CreateScale(s, s));
        Body(c);
        Platter(c);
        Disc(c);
        Arm(c);
        Light(c);
    }

    void Body(DrawingContext c)
    {
        Oval(c, 372, 400, 904, 485, B("#0a111e"));
        Box(c, 392, 161, 895, 459, 41, B("#111420"));
        Box(c, 389, 142, 892, 447, 39, B("#65432d"), P("#ad7647", 2));
        // the wooden front panel with its speaker lines
        var wood = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = { new GradientStop(Color.Parse("#b9804c"), 0), new GradientStop(Color.Parse("#532e1f"), 1) } };
        Box(c, 391, 359, 890, 445, 30, wood);
        for (double x = 428; x < 858; x += 5) Ln(c, x, 391, x, 432, "#886044", 0.7);
        Box(c, 389, 119, 892, 389, 38, B("#141f2c"), P("#b88759", 2));
        Box(c, 398, 127, 883, 380, 32, B("#202c39"), P("#52606b", 1));
        Box(c, 405, 134, 876, 373, 27, B("#1a2633"));
        foreach (var (cx, cy) in new[] { (417.0, 147.0), (862.0, 147.0), (417.0, 360.0), (862.0, 360.0) })
        {
            Oval(c, cx - 3, cy - 3, cx + 3, cy + 3, B("#536575"));
            Ln(c, cx - 1.5, cy, cx + 1.5, cy, "#1b2733", 0.8);
        }
        for (int i = 0; i < 4; i++) Oval(c, 607 + i, 394 + i, 677 - i, 451 - i, B("#503625"));
        Oval(c, 610, 389, 674, 446, B("#e2b681"), P("#f6d6a0", 2));
        Oval(c, 616, 394, 668, 441, B("#9c714b"), P("#f4ca92", 1.5));
        Ln(c, 642, 400, 642, 407, "#fff0d7", 2);
        Oval(c, 824, 333, 856, 358, B("#111924"), P("#586678", 1));
        Text(c, "MEGA AUDIO", 470, 396, 10, "#fff0d7");
    }

    void Platter(DrawingContext c)
    {
        Oval(c, 430, 144, 782, 370, B("#101822"));
        Oval(c, 435, 144, 777, 362, B("#32404d"), P("#536475", 1));
        Oval(c, 439, 147, 773, 357, B("#090f18"), P("#687682", 1));
    }

    void Disc(DrawingContext c)
    {
        // the record is drawn in its own round coordinates (radius 332), turned, then squashed to look flat on the platter
        double cx = 440 + 166, cy = 148 + 103.5;
        var m = Matrix.CreateRotation(angle * Math.PI / 180) * Matrix.CreateScale(0.5, 0.5 * 207.0 / 332.0) * Matrix.CreateTranslation(cx, cy);
        using var _ = c.PushTransform(m);
        c.DrawEllipse(B("#131b28"), P("#c6a379", 4), new Point(0, 0), 330, 330);
        for (int r = 325; r > 134; r -= 8) c.DrawEllipse(null, P(r % 3 == 1 ? "#334352" : "#263542", 2), new Point(0, 0), r, r);
        foreach (var (a0, a1) in new[] { (20, 104), (198, 267), (283, 312) })
            foreach (var r in new[] { 304, 290, 278, 252, 228, 220, 198, 174 })
                Arc(c, r, a0, a1, "#536373", 2);
        if (pie == null) { }
        for (int i = 0; i < 6; i++) c.DrawGeometry(B(LabelColors[i]), null, Slice(139, i * 60, (i + 1) * 60));
        c.DrawEllipse(B("#182a38"), P("#fff0d7", 4), new Point(0, 0), 88, 88);
        Text(c, "M", 0, -18, 56, "#fff0d7", true);
        Arc(c, 61, 27, 150, "#70eddf", 3);
        foreach (var (ax, ay) in new[] { (-210.0, 114.0), (202.0, -136.0) })
            c.DrawRectangle(B("#d8bb91"), null, new RoundedRect(new Rect(ax - 23, ay - 7, 46, 14), 7));
        c.DrawEllipse(B("#b1a29c"), null, new Point(0, 0), 12, 12);
    }

    static void Arc(DrawingContext c, double r, double a0, double a1, string hex, double w)
    {
        var pen = P(hex, w);
        Point? prev = null;
        for (double a = a0; a <= a1 + 0.01; a += 3)
        {
            var rad = a * Math.PI / 180; var p = new Point(r * Math.Cos(rad), r * Math.Sin(rad));
            if (prev != null) c.DrawLine(pen, prev.Value, p);
            prev = p;
        }
    }

    static readonly Dictionary<(int, int), Geometry> slices = new();
    static Geometry Slice(double r, int a0, int a1)
    {
        if (slices.TryGetValue((a0, a1), out var g)) return g;
        var sg = new StreamGeometry();
        using (var ctx = sg.Open())
        {
            ctx.BeginFigure(new Point(0, 0), true);
            for (double a = a0; a <= a1 + 0.01; a += 5) { var rad = a * Math.PI / 180; ctx.LineTo(new Point(r * Math.Cos(rad), r * Math.Sin(rad))); }
            ctx.EndFigure(true);
        }
        slices[(a0, a1)] = sg; return sg;
    }

    void Arm(DrawingContext c)
    {
        Oval(c, 596, 246, 616, 258, B("#706051"), P("#efd6aa", 1));
        Oval(c, 599, 244, 613, 253, B("#f5d5a5"), P("#ffebc6", 1));
        double theta = (85 + 37 * Math.Clamp(sweep, 0, 1) + Math.Clamp(depth, 0, 1) * 9) * Math.PI / 180;
        double px = 811, py = 171;
        double hx = px + 143 * Math.Cos(theta), hy = py + 115 * Math.Sin(theta) - lift * 12;
        double ex = hx + (px - hx) * .28 + 7, ey = hy + (py - hy) * .28;
        void Path3(double dx, double dy, string hex, double w)
        {
            var pen = P(hex, w);
            c.DrawLine(pen, new Point(px + dx, py + dy), new Point(ex + dx, ey + dy));
            c.DrawLine(pen, new Point(ex + dx, ey + dy), new Point(hx + dx, hy + dy));
        }
        Path3(4, 8, "#0b1420", 10);     // shadow
        Path3(0, 0, "#5d5c59", 10);     // arm
        Path3(-2, -2, "#d8d4c3", 4);    // highlight
        Oval(c, 792, 155, 830, 184, B("#171e27"), P("#6c7984", 1));
        Oval(c, 797, 154, 825, 177, B("#a28b72"), P("#ead1aa", 2));
        Oval(c, 802, 156, 820, 169, B("#cbb598"));
        c.DrawGeometry(B("#e6bd83"), null, Poly((hx - 9, hy - 10), (hx + 13, hy - 4), (hx + 8, hy + 13), (hx - 16, hy + 7)));
        c.DrawGeometry(B("#684835"), null, Poly((hx - 16, hy + 7), (hx + 8, hy + 13), (hx + 6, hy + 17), (hx - 17, hy + 12)));
        Ln(c, hx - 7, hy - 6, hx + 7, hy - 2, "#ffdfaa", 1.5);
    }

    void Light(DrawingContext c)
    {
        if (State == RpState.Playing)
        {
            var cols = new[] { "#183635", "#245750", "#399381", "#67e6c0", "#b7ffe4" };
            for (int j = 0; j < 5; j++) Oval(c, 827 + j * 2, 335 + j * 1.4, 853 - j * 2, 354 - j * 1.4, B(cols[j]));
        }
        else Oval(c, 833, 340, 847, 350, B("#435d61"));
    }
}
