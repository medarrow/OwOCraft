// Vega's Install Steps: a guide drawn over the window, that points at the real buttons and goes on as somebody does what it says. It starts at the first start and with
// the button with the question mark. It is a window of its own that can't be clicked: all clicks go to what is under it. The page for Mac and Linux has the same in page.html.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// One step: what to point at (empty: nothing), with a circle or only an arrow, and what to say. Side: where the words go, seen from there
class Step { public string Id = "", Shout = "", Text = "", Side = ""; public int Number; public Rectangle At; public bool Ring = true; }

class Ghost : Form {
    [StructLayout(LayoutKind.Sequential)] struct Blend { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr w, IntPtr screen, ref Point at, ref Size z, IntPtr from, ref Point zero, int key, ref Blend b, int how);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr w); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr w, IntPtr d); [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d); [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d); [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    public Bitmap Last { get; private set; } public Point Corner { get; private set; } string drawn = "";      // what is shown, and where in the window
    public Ghost() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Text = "OwO Craft"; }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x8000000 | 0x80; return p; } }      // see-through, not there for the mouse, never the active window, not in Alt+Tab
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void Dispose(bool d) { if (d && Last != null) Last.Dispose(); base.Dispose(d); }

    public void Point_(Step s, Size room, Point window, float sway, string key) {      // room: the window's inside, in small sizes; sway: 0 to 1, how far the arrow is in its wiggle
        key += "|" + s.Id + s.At + s.Text + room + sway.ToString("0.00") + Skin.K; if (key != drawn) { drawn = key; Draw(s, room, sway); } Put(new Point(window.X + Skin.S(Corner.X), window.Y + Skin.S(Corner.Y)));
    }
    void Draw(Step s, Size room, float sway) {
        const int wide = 268; int tall; using (var g = Graphics.FromHwnd(IntPtr.Zero)) using (var f = new Font("Segoe UI", 14, GraphicsUnit.Pixel)) tall = (int)Math.Ceiling(g.MeasureString(s.Text, f, wide - 28).Height) + 58;
        var t = s.At; if (s.Ring) t.Inflate(16 + t.Width / 14, 9 + t.Height / 8); var mid = new Point(t.X + t.Width / 2, t.Y + t.Height / 2); const int gap = 74; Rectangle b;
        if (s.At.IsEmpty) b = new Rectangle((room.Width - wide) / 2, (room.Height - tall) / 2, wide, tall); else if (s.Side == "right") b = new Rectangle(Math.Max(t.Right + gap, room.Width / 2 + 24), mid.Y + 6, wide, tall); else if (s.Side == "above") b = new Rectangle(mid.X - wide + 30, t.Y - gap - tall, wide, tall); else b = new Rectangle(mid.X + 24, t.Bottom + gap, wide, tall);
        b.X = Math.Max(14, Math.Min(room.Width - wide - 14, b.X)); b.Y = Math.Max(24, Math.Min(room.Height - tall - 14, b.Y));
        var all = Rectangle.Inflate(b, 22, 34); if (!s.At.IsEmpty) all = Rectangle.Union(all, Rectangle.Inflate(t, 14, 14)); Corner = all.Location;
        var p = new Bitmap(Math.Max(1, Skin.S(all.Width)), Math.Max(1, Skin.S(all.Height)), PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(p)) {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.ScaleTransform(Skin.K, Skin.K); g.TranslateTransform(-all.X, -all.Y);
            using (var q = Skin.Round(b, 10)) using (var f = new SolidBrush(Color.FromArgb(248, 20, 17, 24))) using (var e = new Pen(Color.FromArgb(255, 61, 77), 2)) { g.FillPath(f, q); g.DrawPath(e, q); }
            using (var f = new Font("Segoe UI", 14, GraphicsUnit.Pixel)) using (var c = new SolidBrush(Color.FromArgb(240, 236, 244))) g.DrawString(s.Text, f, c, new RectangleF(b.X + 14, b.Y + 22, wide - 28, tall - 46));
            using (var f = new Font("Segoe UI", 11, GraphicsUnit.Pixel)) using (var c = new SolidBrush(Color.FromArgb(168, 160, 178))) using (var end = new StringFormat { Alignment = StringAlignment.Far }) { g.DrawString("Vega's Install Steps" + (s.Number > 0 ? ", " + s.Number + " of 4" : ""), f, c, b.X + 13, b.Bottom - 23); g.DrawString("? hides me", f, c, b.Right - 11, b.Bottom - 23, end); }
            if (!s.At.IsEmpty) { if (s.Ring) Pen_.Ring(g, t); Pen_.Arrow(g, b, t, 5 * sway); } Pen_.Say(g, s.Shout, b.X + 10, b.Y + 9, -4);
        }
        if (Last != null) Last.Dispose(); Last = p;
    }
    void Put(Point at) {
        if (Last == null) return; IntPtr screen = GetDC(IntPtr.Zero), dc = CreateCompatibleDC(screen), h = Last.GetHbitmap(Color.FromArgb(0)), was = SelectObject(dc, h); var z = Last.Size; var zero = Point.Empty; var b = new Blend { Alpha = 255, Format = 1 };
        try { UpdateLayeredWindow(Handle, screen, ref at, ref z, dc, ref zero, 0, ref b, 2); } finally { SelectObject(dc, was); DeleteObject(h); DeleteDC(dc); ReleaseDC(IntPtr.Zero, screen); }
    }
}

// The red pen
static class Pen_ {
    static Pen Red(float w) { return new Pen(Color.FromArgb(255, 61, 77), w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }; }
    static void Stroke(Graphics g, GraphicsPath p) { using (var e = new Pen(Color.FromArgb(150, 20, 8, 12), 7) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawPath(e, p); using (var e = Red(4)) g.DrawPath(e, p); }      // with a dark edge, to be seen on any look
    public static void Ring(Graphics g, Rectangle r) {      // by hand: not quite round, and a bit too long
        Func<float, float, PointF> at = (x, y) => new PointF(r.X + r.Width * x / 100, r.Y + r.Height * y / 40);
        using (var p = new GraphicsPath()) { p.AddBeziers(new[] { at(58, 2), at(30, -1), at(3, 5), at(1, 20), at(0, 35), at(30, 41), at(55, 40), at(82, 39), at(100, 32), at(99, 18), at(98, 5), at(70, 0), at(40, 4) }); Stroke(g, p); }
    }
    public static void Arrow(Graphics g, Rectangle from, Rectangle to, float sway) {      // from the words to the circle, a little bent
        float cx = from.X + from.Width / 2f, cy = from.Y + from.Height / 2f, tx = to.X + to.Width / 2f, ty = to.Y + to.Height / 2f; bool side = from.X > to.Right; PointF a = side ? new PointF(from.X - 6, cy) : new PointF(Math.Max(from.X + 40, Math.Min(from.Right - 40, tx)), from.Y > to.Y ? from.Y - 26 : from.Bottom + 8);
        double dx = a.X - tx, dy = a.Y - ty, rx = to.Width / 2f + 12, ry = to.Height / 2f + 12, k = 1 / Math.Max(.001, Math.Sqrt(dx * dx / (rx * rx) + dy * dy / (ry * ry))); var z = new PointF((float)(tx + dx * k), (float)(ty + dy * k)); double l = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), ux = dx / l, uy = dy / l;
        a.X += (float)(ux * sway); a.Y += (float)(uy * sway); z.X += (float)(ux * sway); z.Y += (float)(uy * sway); double q = Math.Sqrt((a.X - z.X) * (a.X - z.X) + (a.Y - z.Y) * (a.Y - z.Y)) * .2; var m = new PointF((float)((a.X + z.X) / 2 - uy * q), (float)((a.Y + z.Y) / 2 + ux * q)); double w = Math.Atan2(m.Y - z.Y, m.X - z.X);
        using (var p = new GraphicsPath()) { p.AddBezier(a, new PointF((a.X + 2 * m.X) / 3, (a.Y + 2 * m.Y) / 3), new PointF((z.X + 2 * m.X) / 3, (z.Y + 2 * m.Y) / 3), z); p.StartFigure(); p.AddLines(new[] { new PointF((float)(z.X + 17 * Math.Cos(w + .55)), (float)(z.Y + 17 * Math.Sin(w + .55))), z, new PointF((float)(z.X + 17 * Math.Cos(w - .55)), (float)(z.Y + 17 * Math.Sin(w - .55))) }); Stroke(g, p); }
    }
    public static void Say(Graphics g, string s, float x, float y, float turn) {      // white with a red edge; x, y: where the line it stands on begins
        using (var f = new Font("Comic Sans MS", 21, FontStyle.Bold, GraphicsUnit.Pixel)) using (var p = new GraphicsPath()) using (var pen = new Pen(Color.FromArgb(192, 24, 40), 5) { LineJoin = LineJoin.Round }) {
            var k = f.FontFamily; p.AddString(s, k, (int)FontStyle.Bold, 21, new PointF(0, -21f * k.GetCellAscent(FontStyle.Bold) / k.GetEmHeight(FontStyle.Bold)), StringFormat.GenericTypographic); var was = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(turn); g.DrawPath(pen, p); g.FillPath(Brushes.White, p); g.Restore(was);
        }
    }
}
