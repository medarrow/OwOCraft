// How OwO Craft is drawn, in two looks: the guild's parody of the RavenCraft launcher, and a plain one. The pictures are our own.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Skin {
    public static bool Craft;            // which look is on
    // ---- sharp screens. All places and sizes in this program are for 96 dots per inch; K is how much larger they are drawn. The pictures are twice their size and made to measure
    public static float K = 1; public static int S(float v) { return (int)Math.Round(v * K); } public static int L(int v) { return (int)Math.Round(v / K); } public static Point L(Point p) { return new Point(L(p.X), L(p.Y)); } static Rectangle S(Rectangle r) { int x = S(r.X), y = S(r.Y); return new Rectangle(x, y, S(r.Right) - x, S(r.Bottom) - y); }
    static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>(); static Font S(Font f) { if (K == 1) return f; string k = f.FontFamily.Name + "|" + f.Size + "|" + f.Style; Font n; if (!fonts.TryGetValue(k, out n)) fonts[k] = n = new Font(f.FontFamily, f.Size * K, f.Style, GraphicsUnit.Pixel); return n; }
    public static void Draw(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags how) { TextRenderer.DrawText(g, s, S(f), S(r), c, how); } public static void Draw(Graphics g, string s, Font f, Point p, Color c) { TextRenderer.DrawText(g, s, S(f), new Point(S(p.X), S(p.Y)), c); } public static void Draw(Graphics g, string s, Font f, Point p, Color c, Color back) { TextRenderer.DrawText(g, s, S(f), new Point(S(p.X), S(p.Y)), c, back); }
    static Size Up(Size z) { return K == 1 ? z : new Size((int)Math.Ceiling(z.Width / K), (int)Math.Ceiling(z.Height / K)); } public static Size Measure(string s, Font f) { return Up(TextRenderer.MeasureText(s, S(f))); } public static Size Measure(Graphics g, string s, Font f) { return Up(TextRenderer.MeasureText(g, s, S(f))); }
    public static Size Measure(string s, Font f, Size z, TextFormatFlags how) { return Up(TextRenderer.MeasureText(s, S(f), new Size(S(z.Width), S(z.Height)), how)); } public static Size Measure(Graphics g, string s, Font f, Size z, TextFormatFlags how) { return Up(TextRenderer.MeasureText(g, s, S(f), new Size(S(z.Width), S(z.Height)), how)); }
    public static readonly Font Body_ = new Font("Segoe UI", 12, GraphicsUnit.Pixel);
    public const int Lift = 26;          // OwO Craft: the frame starts this far down, below the top of the logo
    public static Bitmap Back;           // OwO Craft: what is behind the controls of this page; they copy their own part of it
    // ---- the theme, see Themes.cs: every colour goes through here
    public static Theme Theme_ = Theme.All[0]; static bool plain;
    public static Color C(int rgb) { return Color.FromArgb(255, Color.FromArgb(Craft && !plain ? Theme_.Tint(rgb & 0xFFFFFF) : rgb)); } public static Color C(int r, int g, int b) { return C(r << 16 | g << 8 | b); } public static Color C(int a, int r, int g, int b) { return Color.FromArgb(a, C(r, g, b)); } public static Color C(int a, Color c) { return Color.FromArgb(a, c); }
    public static void Wear(string look) {
        Craft = look != "simple"; var t = Theme.Of(look); if (t == Theme_ && t.Id != "custom") return; Theme_ = t; own_ = t.Id == "custom" ? Own() : null; Bare = t.NoLogo || t.Id == "custom" && own_ == null; foreach (var b in pieces.Values) b.Dispose(); pieces.Clear(); if (floor != null) floor.Dispose(); if (crest != null) crest.Dispose(); floor = null; crest = null; logo = null;
    }
    static Color Two(int a, int b) { return C(Craft ? a : b); }      // the colour in each look
    public static Color Gold { get { return C(222, 176, 88); } } public static Color Words { get { return Two(0xDEB058, 0x2E2638); } } public static Color Head { get { return Two(0xF0E8D6, 0x4A345C); } } public static Color Pale { get { return Two(0xCEC6B8, 0x2A2A2E); } } public static Color Dim { get { return Two(0x978B78, 0x6A6472); } } public static Color Ink { get { return Two(0x161414, 0xFFFFFF); } } public static Color Edge { get { return Two(0x68583C, 0xB4AABE); } } public static Color Alarm { get { return Two(0xE88A62, 0xB03A12); } } public static Color Good { get { return Two(0xA2CE6E, 0x2F7A2C); } }
    static Bitmap hero; static readonly Dictionary<string, Bitmap> pieces = new Dictionary<string, Bitmap>(); static List<Rectangle> logo;
    static Bitmap Picture(string name) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (var i = Image.FromStream(s)) { var b = new Bitmap(i.Width, i.Height); using (var g = Graphics.FromImage(b)) g.DrawImage(i, 0, 0, i.Width, i.Height); return b; } }
    public static Font Serif(float size, FontStyle style) { return new Font("Palatino Linotype", size, style, GraphicsUnit.Pixel); }      // comes with Windows
    // ---- the frame, for any size of window: corners, tabs and logo stay as they are, stone and backgrounds are repeated
    public static bool Bare; static byte[] own_;      // a look without a logo; the logo of the custom look
    static byte[] Own() { try { byte[] b = Setup.OwnLogo; if (b != null) using (var i = Image.FromStream(new System.IO.MemoryStream(b))) if (i.Width != 470 || i.Height != 357) return Fit(b); return b; } catch (Exception) { return null; } }
    public static byte[] Fit(byte[] picture) {      // any picture as a logo: as large as there is room for, in the middle, standing on the lower edge
        try {
            using (var i = Image.FromStream(new System.IO.MemoryStream(picture))) using (var b = new Bitmap(470, 357, System.Drawing.Imaging.PixelFormat.Format32bppArgb)) using (var how = new System.Drawing.Imaging.ImageAttributes()) {
                if (Array.IndexOf(i.PropertyIdList, 0x112) >= 0) { int turn = i.GetPropertyItem(0x112).Value[0]; if (turn == 3) i.RotateFlip(RotateFlipType.Rotate180FlipNone); else if (turn == 6) i.RotateFlip(RotateFlipType.Rotate90FlipNone); else if (turn == 8) i.RotateFlip(RotateFlipType.Rotate270FlipNone); }      // photos can lie on their side
                double k = Math.Min(2, Math.Min(470.0 / i.Width, 357.0 / i.Height)); int w = Math.Max(1, (int)Math.Round(i.Width * k)), h = Math.Max(1, (int)Math.Round(i.Height * k)); how.SetWrapMode(WrapMode.TileFlipXY);
                using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(i, new Rectangle((470 - w) / 2, 357 - h, w, h), 0, 0, i.Width, i.Height, GraphicsUnit.Pixel, how); }
                using (var m = new System.IO.MemoryStream()) { b.Save(m, System.Drawing.Imaging.ImageFormat.Png); return m.ToArray(); }
            }
        } catch (Exception) { throw new Problem("That isn't a picture I can read. PNG, JPG, GIF and BMP work."); }
    }
    static Bitmap Dyed(string name) {
        if (name == "logo" && own_ != null) using (var i = Image.FromStream(new System.IO.MemoryStream(own_))) return new Bitmap(i);
        string own = name + "-" + Theme_.Id + ".png"; bool has = Assembly.GetExecutingAssembly().GetManifestResourceInfo(own) != null; var p = Picture(has ? own : name + ".png"); if (name == "logo" || Theme_ == Theme.All[0]) return p; var all = new Rectangle(0, 0, p.Width, p.Height); var d = p.LockBits(all, System.Drawing.Imaging.ImageLockMode.ReadWrite, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var v = new int[p.Width * p.Height]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, v, 0, v.Length); var known = new Dictionary<int, int>(); for (int i = 0; i < v.Length; ++i) { int c = v[i] & 0xFFFFFF, z; if (!known.TryGetValue(c, out z)) known[c] = z = Theme_.Tint(c); v[i] = v[i] & ~0xFFFFFF | z; } System.Runtime.InteropServices.Marshal.Copy(v, 0, d.Scan0, v.Length); p.UnlockBits(d); return p;
    }
    static Bitmap Piece(string name) {      // at this scale; its edges fit together again
        Bitmap b; if (pieces.TryGetValue(name, out b)) return b; using (var p = Dyed(name)) using (var how = new System.Drawing.Imaging.ImageAttributes()) {
            b = new Bitmap(S(p.Width / 2f), S(p.Height / 2f), System.Drawing.Imaging.PixelFormat.Format32bppPArgb); how.SetWrapMode(name == "dark" ? WrapMode.Tile : WrapMode.TileFlipXY); using (var g = Graphics.FromImage(b)) { g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(p, new Rectangle(0, 0, b.Width, b.Height), 0, 0, p.Width, p.Height, GraphicsUnit.Pixel, how); }
        } return pieces[name] = b;
    }
    static Bitmap floor;      // the dark stone, laid once for the largest window so far: laying it anew is what takes the time
    static void Floor(Graphics g, Rectangle to) {
        var d = Piece("dark"); if (floor == null || floor.Width < to.Width || floor.Height < to.Height) { int w = Math.Max(floor == null ? 0 : floor.Width, (to.Width / d.Width + 1) * d.Width), h = Math.Max(floor == null ? 0 : floor.Height, (to.Height / d.Height + 1) * d.Height); if (floor != null) floor.Dispose(); floor = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var q = Graphics.FromImage(floor)) { q.PixelOffsetMode = PixelOffsetMode.Half; Fill(q, d, new Rectangle(0, 0, d.Width, d.Height), new Rectangle(0, 0, w, h)); } }
        var was = g.CompositingMode; g.CompositingMode = CompositingMode.SourceCopy; Put(g, floor, new Rectangle(0, 0, to.Width, to.Height), to.X, to.Y); g.CompositingMode = was;
    }
    static void Fill(Graphics g, Bitmap b, Rectangle from, Rectangle to) { if (to.Width < 1 || to.Height < 1) return; using (var t = new TextureBrush(b, WrapMode.Tile, from)) { t.TranslateTransform(to.X, to.Y); g.FillRectangle(t, to); } }
    static void Put(Graphics g, Bitmap b, Rectangle from, int x, int y) { g.DrawImage(b, new Rectangle(x, y, from.Width, from.Height), from, GraphicsUnit.Pixel); } static void Put(Graphics g, Bitmap b, int x, int y) { Put(g, b, new Rectangle(0, 0, b.Width, b.Height), x, y); }
    // These, and Frame, are in the dots of the screen
    static Rectangle Body(Size z) { return new Rectangle(S(4), S(84 + Lift), z.Width - S(8), z.Height - S(225)); } static Rectangle Foot(Size z) { return new Rectangle(S(8), z.Height - S(120), z.Width - S(16), Piece("foot").Height); }
    static Rectangle Tab(int i) { return new Rectangle(S(16 + i * 93), S(50 + Lift), Piece("tab").Width, Piece("tab").Height); }
    static void Paw(Graphics g, float x, float y, float r, Color top, Color low) {
        var parts = new[] { new[] { 0, 3, 4.1f }, new[] { -6, -1.8f, 2.2f }, new[] { -2.3f, -5.4f, 2.3f }, new[] { 2.3f, -5.4f, 2.3f }, new[] { 6, -1.8f, 2.2f } }; Action<Brush, float> all = (b, more) => { foreach (var p in parts) { float q = p[2] * r + more; g.FillEllipse(b, x + p[0] * r - q, y + p[1] * r - q * .92f, 2 * q, 1.84f * q); } };
        using (var b = new SolidBrush(Skin.C(10, 9, 9))) all(b, 1.7f * K); using (var b = new LinearGradientBrush(new RectangleF(x - 10 * r, y - 9 * r, 20 * r, 18 * r), top, low, 90f)) all(b, 0);
    }
    static void Frame(Graphics g, Size z) {
        Rectangle b = Body(z), f = Foot(z); Bitmap r = Piece("ring"), t = Piece("foot"), bar = Piece("bar"); int C = S(28), Z = r.Width, P = Z - 2 * C, x2 = b.Right - C, y2 = b.Bottom - C, e = S(16), mid = z.Width / 2; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.Clear(Skin.C(12, 12, 13));
        Floor(g, Rectangle.Inflate(b, -S(14), -S(14))); Fill(g, r, new Rectangle(C, 0, P, C), new Rectangle(b.X + C, b.Y, b.Width - 2 * C, C)); Fill(g, r, new Rectangle(C, Z - C, P, C), new Rectangle(b.X + C, y2, b.Width - 2 * C, C)); Fill(g, r, new Rectangle(0, C, C, P), new Rectangle(b.X, b.Y + C, C, b.Height - 2 * C)); Fill(g, r, new Rectangle(Z - C, C, C, P), new Rectangle(x2, b.Y + C, C, b.Height - 2 * C));
        Put(g, r, new Rectangle(0, 0, C, C), b.X, b.Y); Put(g, r, new Rectangle(Z - C, 0, C, C), x2, b.Y); Put(g, r, new Rectangle(0, Z - C, C, C), b.X, y2); Put(g, r, new Rectangle(Z - C, Z - C, C, C), x2, y2);
        Fill(g, t, new Rectangle(e, 0, t.Width - 2 * e, t.Height), new Rectangle(f.X + e, f.Y, f.Width - 2 * e, f.Height)); Put(g, t, new Rectangle(0, 0, e, t.Height), f.X, f.Y); Put(g, t, new Rectangle(t.Width - e, 0, e, t.Height), f.Right - e, f.Y);
        int w = bar.Width, half = (f.Width / 2 / w + 1) * w, top = f.Y - S(4); g.SetClip(new Rectangle(f.X, top, f.Width, bar.Height)); Fill(g, bar, new Rectangle(0, 0, w, bar.Height), new Rectangle(mid - half - w / 2, top, 2 * half + w, bar.Height)); g.ResetClip();
        Put(g, Piece("cracks"), S(20), S(90 + Lift)); for (int i = 0; i < 4; ++i) Put(g, Piece("tab"), Tab(i).X, Tab(i).Y); if (Logo && !Bare) Put(g, Piece("logo"), mid - Piece("logo").Width / 2, 0);
        g.PixelOffsetMode = PixelOffsetMode.Default; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.SmoothingMode = SmoothingMode.AntiAlias; foreach (var p in new[] { new[] { 0, 1.35f }, new[] { -44, .95f }, new[] { 44, .95f }, new[] { -84, .72f }, new[] { 84, .72f } }) Paw(g, mid + p[0] * K, f.Y + 2 * K, p[1] * K, Skin.C(250, 220, 140), Skin.C(168, 116, 40));
        for (int i = 0; i < 3; ++i) using (var p = new Pen(Skin.C(150, 108, 46), 2 * K)) g.DrawLine(p, f.Right - S(8 + 5 * i), f.Bottom - S(7), f.Right - S(7), f.Bottom - S(8 + 5 * i));      // here it can be made larger
    }
    public static bool Logo = true; static Region crest;
    public static Region Shape(Size z) {      // the window is this and not a rectangle
        var l = Piece("logo"); if (logo == null) { logo = new List<Rectangle>(); for (int y = 0; y < l.Height; ++y) for (int x = 0; x < l.Width; ++x) if (l.GetPixel(x, y).A > 110) { int a = x; while (x < l.Width && l.GetPixel(x, y).A > 110) ++x; logo.Add(new Rectangle(a, y, x - a, 1)); } }
        using (var p = new GraphicsPath(FillMode.Winding)) { foreach (var q in new[] { Body(z), Foot(z) }) using (var o = Round(q, S(6))) p.AddPath(o, false); for (int i = 0; i < 4; ++i) using (var o = Round(Tab(i), S(7))) p.AddPath(o, false); var all = new Region(p); if (!Logo || Bare) return all; if (crest == null) using (var o = new GraphicsPath(FillMode.Winding)) { foreach (var q in logo) o.AddRectangle(q); crest = new Region(o); } using (var c = crest.Clone()) { c.Translate(z.Width / 2 - l.Width / 2, 0); all.Union(c); } return all; }
    }
    public static GraphicsPath Round(Rectangle r, int q) { var p = new GraphicsPath(); q *= 2; p.AddArc(r.X, r.Y, q, q, 180, 90); p.AddArc(r.Right - q, r.Y, q, q, 270, 90); p.AddArc(r.Right - q, r.Bottom - q, q, q, 0, 90); p.AddArc(r.X, r.Bottom - q, q, q, 90, 90); p.CloseFigure(); return p; }
    static Color[] silver { get { return new[] { C(240, 240, 242), C(150, 152, 158) }; } } static Color[] gold { get { return new[] { C(250, 224, 146), C(176, 124, 44) }; } }
    // Letters like cast metal
    public static void Metal(Graphics g, string s, Font f, RectangleF at, StringAlignment side, bool golden, float bright) {
        using (var p = new GraphicsPath()) using (var how = new StringFormat(StringFormat.GenericTypographic) { Alignment = side, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) {
            p.AddString(s, f.FontFamily, (int)f.Style, f.Size, at, how); RectangleF b = p.GetBounds(); if (b.Width < 1) return; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var edge = new Pen(Skin.C(230, 8, 6, 6), 3) { LineJoin = LineJoin.Round }) g.DrawPath(edge, p); var c = golden ? gold : silver; Func<Color, Color> dim = x => Skin.C((int)(x.R * bright), (int)(x.G * bright), (int)(x.B * bright));
            b.Inflate(1, 1); using (var fill = new LinearGradientBrush(b, dim(c[0]), dim(c[1]), 90f)) g.FillPath(fill, p);
        }
    }
    public static void Panel(Graphics g, Rectangle r) {
        using (var p = Round(r, 7)) using (var f = new SolidBrush(Skin.C(120, 6, 5, 6))) using (var a = new Pen(Skin.C(82, 74, 60))) { g.SmoothingMode = SmoothingMode.AntiAlias; g.FillPath(f, p); g.DrawPath(a, p); }
        r.Inflate(-2, -2); using (var p = Round(r, 6)) using (var a = new Pen(Skin.C(40, 34, 28))) g.DrawPath(a, p);
    }
    public static readonly string[] Titles = { "Home", "Addons", "Client mods", "Settings" }, Boxes = { "Game location", "Updates", "Look", "Maintenance" };
    // Where things are; dx and dy: how much larger the window is than its smallest size. y is without Lift
    public static int Side(int dx) { return Math.Min(120, dx / 5); } public static Rectangle Column(int i, int dx, int dy) { int w = (944 + dx - 12) / 2; return new Rectangle(28 + i * (w + 12), 194, w, 371 + dy); }
    public static Rectangle Box(int i, int dx) { return new Rectangle(28, new[] { 190, 280, 342, 404 }[i], 944 + dx, new[] { 84, 56, 56, 117 }[i]); }
    public static void Page(int page, Size z) {
        int dx = L(z.Width) - 1000, dy = L(z.Height) - 700 - (Craft ? Lift : 0); var b = new Bitmap(z.Width, z.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(b)) using (var line = new Pen(Craft ? Skin.C(92, 70, 34) : Skin.C(204, 198, 212))) using (var ink = new SolidBrush(Ink)) {
            Action<string, int, int, int> word = (t, size, x, y) => { if (Craft) using (var f = Serif(size, FontStyle.Bold)) Metal(g, t.ToUpper(), f, new RectangleF(x, y, 380, size + 12), StringAlignment.Near, false, 1); else using (var f = new Font("Segoe UI", size - 3, FontStyle.Bold, GraphicsUnit.Pixel)) Skin.Draw(g, t, f, new Point(x - 4, y + 4), Head, Color.White); };
            Action<Rectangle> panel = r => { if (Craft) Panel(g, r); else g.DrawRectangle(line, r); }; Action<Rectangle> field = r => { g.FillRectangle(ink, r); g.DrawRectangle(line, r); };
            if (Craft) { Frame(g, z); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.ScaleTransform(K, K); g.TranslateTransform(0, Lift); }
            else using (var band = new SolidBrush(Skin.C(74, 52, 92))) using (var foot = new SolidBrush(Skin.C(245, 243, 248))) using (var big = new Font("Segoe UI", 21, FontStyle.Bold, GraphicsUnit.Pixel)) { g.Clear(Color.White); g.ScaleTransform(K, K); g.FillRectangle(band, 0, 0, z.Width, 44); Skin.Draw(g, "OwO Craft", big, new Point(16, 7), Color.White, band.Color); g.FillRectangle(foot, 0, 584 + dy, z.Width, 116); g.DrawLine(line, 0, 584 + dy, z.Width, 584 + dy); g.DrawLine(line, 0, 96, z.Width, 96); }
            if (page == 0) { panel(new Rectangle(28, 154, 264 + Side(dx), 411 + dy)); if (Craft) g.DrawLine(line, 42, 188, 278 + Side(dx), 188); } else word(Titles[page], 25, 34, 150);
            if (page == 1 || page == 2) { for (int i = 0; i < 2; ++i) { var c = Column(i, dx, dy); panel(c); word(i == 0 ? "Available" : "Installed", 16, c.X + 14, 199); g.DrawLine(line, c.X + 12, 226, c.Right - 12, 226); } field(new Rectangle(700 + dx, 156, 270, 28)); }
            if (page == 3) { for (int i = 0; i < 4; ++i) { var r = Box(i, dx); panel(r); word(Boxes[i], 15, r.X + 16, r.Y + 5); } field(new Rectangle(46, 225, 640 + dx, 30)); }
        }
        Back = b;
    }
    // The banner that is always there, with the version written in
    public static Bitmap Banner(string version) {
        if (hero == null) hero = Picture("hero.jpg"); var b = new Bitmap(hero.Width, hero.Height); using (var g = Graphics.FromImage(b)) using (var f = Serif(46, FontStyle.Bold)) { g.DrawImage(hero, 0, 0, hero.Width, hero.Height); g.ScaleTransform(hero.Width / 670f, hero.Width / 670f); plain = true; Metal(g, version == "" ? "TAILS" : "TAILS " + version, f, new RectangleF(36, 78, 330, 52), StringAlignment.Near, true, 1); plain = false; } return b;
    }
    public static void Bar(Graphics g, int x, int height, int top, int thumb) { using (var b = new SolidBrush(Two(0x221E1C, 0xEFECF3))) g.FillRectangle(b, x, 0, 5, height); using (var b = new SolidBrush(Two(0x966C2E, 0x9A7DB4))) g.FillRectangle(b, x, top, 5, thumb); }
    public static Bitmap Card(Size z) {      // what is behind the controls of a small window of our own
        var b = new Bitmap(z.Width, z.Height); using (var g = Graphics.FromImage(b)) {
            var r = new Rectangle(0, 0, z.Width - 1, z.Height - 1); if (!Craft) { g.Clear(Color.White); using (var f = new SolidBrush(Head)) g.FillRectangle(f, 0, 0, z.Width, S(44)); using (var p = new Pen(Head)) g.DrawRectangle(p, r); return b; }
            Floor(g, new Rectangle(0, 0, z.Width, z.Height)); foreach (var c in new[] { C(8, 7, 7), C(111, 101, 88), C(190, 140, 62), C(20, 17, 15) }) using (var p = new Pen(c, S(2))) { g.DrawRectangle(p, Rectangle.Inflate(r, -S(1), -S(1))); r.Inflate(-S(2), -S(2)); }
        } return b;
    }
    public static void Behind(Graphics g, Control c) { g.DrawImage(c.Parent != null && c.Parent.BackgroundImage != null ? c.Parent.BackgroundImage : Back, c.ClientRectangle, c.Left, c.Top, c.Width, c.Height, GraphicsUnit.Pixel); g.ScaleTransform(K, K); }      // from here on in small sizes
}

// A button: Windows' own in the plain look; bronze, a tab, or a small sign in OwO Craft
class Knob : Button {
    new int Width { get { return Skin.L(base.Width); } } new int Height { get { return Skin.L(base.Height); } }
    public enum Kinds { Bronze, Big, Tab, Sub, Sign } public Kinds Kind; public bool Chosen, Arrow; bool over, down;
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; base.OnMouseUp(e); }
    protected override void OnPaint(PaintEventArgs e) {
        if (!Skin.Craft) { base.OnPaint(e); return; }
        Graphics g = e.Graphics; Skin.Behind(g, this); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; var r = new Rectangle(0, 0, Width - 1, Height - 1); bool lit = Enabled && (over || Focused && ShowFocusCues);
        if (Kind == Kinds.Sign) { using (var p = new Pen(lit ? Color.White : Skin.Gold, 2.4f)) if (Text == "x") { g.DrawLine(p, 6, 6, Width - 7, Height - 7); g.DrawLine(p, Width - 7, 6, 6, Height - 7); } else g.DrawLine(p, 5, Height / 2, Width - 6, Height / 2); return; }
        if (Kind == Kinds.Sub) { using (var f = new Font("Segoe UI", 12, FontStyle.Bold, GraphicsUnit.Pixel)) Skin.Draw(g, Text, f, r, Chosen || lit ? Skin.C(240, 232, 214) : Skin.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); if (Chosen) using (var p = new Pen(Skin.Gold, 2)) g.DrawLine(p, 2, Height - 2, Width - 3, Height - 2); return; }
        if (Kind != Kinds.Tab) {
            using (var p = Skin.Round(r, 4)) using (var b = new SolidBrush(Skin.C(8, 7, 7))) g.FillPath(b, p); r.Inflate(-2, -2);
            using (var p = Skin.Round(r, 3)) using (var b = new LinearGradientBrush(r, Skin.C(112, 104, 92), Skin.C(38, 34, 30), 90f)) g.FillPath(b, p); r.Inflate(Kind == Kinds.Big ? -4 : -2, Kind == Kinds.Big ? -4 : -2);
            Color hi = !Enabled ? Skin.C(62, 52, 42) : lit || Chosen ? Skin.C(168, 112, 50) : Skin.C(136, 88, 38), lo = !Enabled ? Skin.C(38, 32, 28) : down ? Skin.C(50, 30, 14) : Skin.C(70, 42, 20);
            if (Chosen) lit = true;
            using (var p = Skin.Round(r, 2)) using (var b = new LinearGradientBrush(r, hi, lo, 90f)) using (var a = new Pen(Chosen ? Skin.C(255, 222, 140) : Skin.C(Enabled ? 190 : 80, 190, 140, 62), Chosen ? 1.6f : 1)) { g.FillPath(b, p); g.DrawPath(a, p); }
        }
        string s = Text.ToUpper(); float size = Kind == Kinds.Big ? 27 : Kind == Kinds.Tab ? 14 : 13; Font t = Skin.Serif(size, FontStyle.Bold);
        while (size > 9 && g.MeasureString(s, t).Width > Width - (Kind == Kinds.Big ? 26 : Arrow ? 32 : 12)) { t.Dispose(); t = Skin.Serif(--size, FontStyle.Bold); }
        Skin.Metal(g, s, t, new RectangleF(0, down ? 2 : 1, Width - (Arrow ? 18 : 0), Height), StringAlignment.Center, Kind == Kinds.Big || Kind == Kinds.Tab, !Enabled ? .5f : lit || Chosen ? 1 : Kind == Kinds.Tab ? .68f : .95f); t.Dispose();
        if (Arrow) using (var b = new SolidBrush(Enabled ? Skin.C(255, 222, 140) : Skin.Dim)) g.FillPolygon(b, new[] { new PointF(Width - 22, Height / 2f - 2.5f), new PointF(Width - 11, Height / 2f - 2.5f), new PointF(Width - 16.5f, Height / 2f + 3.5f) });
    }
}

class Tick : CheckBox {
    new int Width { get { return Skin.L(base.Width); } } new int Height { get { return Skin.L(base.Height); } }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics; Skin.Behind(g, this); Box(g, 1, Height / 2 - 9, Checked, Enabled, Focused && ShowFocusCues);
        Skin.Draw(g, Text, Skin.Body_, new Rectangle(26, 0, Width - 26, Height), Enabled ? Skin.Words : Skin.Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
    public static void Box(Graphics g, int x, int y, bool on, bool can, bool focus) {
        g.SmoothingMode = SmoothingMode.AntiAlias; using (var b = new SolidBrush(Skin.Ink)) g.FillRectangle(b, x, y, 18, 18); using (var p = new Pen(focus ? Skin.Head : Skin.Edge)) g.DrawRectangle(p, x, y, 18, 18);
        if (on) using (var p = new Pen(can ? Skin.Head : Skin.Dim, 3)) g.DrawLines(p, new[] { new Point(x + 4, y + 9), new Point(x + 8, y + 14), new Point(x + 17, y + 1) });
    }
}

class Meter : Control {
    new int Width { get { return Skin.L(base.Width); } } new int Height { get { return Skin.L(base.Height); } }
    int value; public int Value { get { return value; } set { this.value = value; Invalidate(); } }
    public Meter() { DoubleBuffered = true; }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.ScaleTransform(Skin.K, Skin.K); var r = new Rectangle(0, 0, Width - 1, Height - 1); Color back = Skin.Craft ? Skin.C(10, 9, 9) : Skin.C(236, 233, 240), edge = Skin.Craft ? Skin.C(84, 70, 44) : Skin.C(196, 190, 204), a = Skin.Craft ? Skin.C(232, 184, 88) : Skin.C(150, 112, 184), b = Skin.Craft ? Skin.C(130, 84, 28) : Skin.C(104, 74, 132);
        using (var f = new SolidBrush(back)) e.Graphics.FillRectangle(f, r); int w = (Width - 2) * value / 100; if (w > 0) using (var f = new LinearGradientBrush(new Rectangle(1, 1, w, Height - 2), a, b, 90f)) e.Graphics.FillRectangle(f, 1, 1, w, Height - 2); using (var p = new Pen(edge)) e.Graphics.DrawRectangle(p, r);
    }
}

// Text to read, with a thin bronze scroll bar. A line that starts with # is a heading
class Paper : Control {
    new int Width { get { return Skin.L(base.Width); } } new int Height { get { return Skin.L(base.Height); } }
    int at, tall, grab = -1;
    public Paper() { DoubleBuffered = true; SetStyle(ControlStyles.Selectable, true); }
    protected override void OnTextChanged(EventArgs e) { at = 0; Invalidate(); base.OnTextChanged(e); }
    void To(int y) { at = Math.Max(0, Math.Min(Math.Max(0, tall - Height), y)); Invalidate(); }
    protected override void OnMouseWheel(MouseEventArgs e) { To(at - e.Delta / 3); base.OnMouseWheel(e); }
    protected override void OnMouseEnter(EventArgs e) { Focus(); base.OnMouseEnter(e); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e) { int d = e.KeyCode == Keys.Down ? 30 : e.KeyCode == Keys.Up ? -30 : e.KeyCode == Keys.PageDown ? Height - 30 : e.KeyCode == Keys.PageUp ? 30 - Height : 0; if (d != 0) To(at + d); base.OnKeyDown(e); }
    int Thumb { get { return Math.Max(24, Height * Height / Math.Max(1, tall)); } }
    protected override void OnMouseDown(MouseEventArgs e) { if (tall > Height && Skin.L(e.X) > Width - 14) { int top = (Height - Thumb) * at / (tall - Height); grab = Skin.L(e.Y) >= top && Skin.L(e.Y) < top + Thumb ? Skin.L(e.Y) - top : Thumb / 2; OnMouseMove(e); } base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { if (grab >= 0 && tall > Height) To((Skin.L(e.Y) - grab) * (tall - Height) / Math.Max(1, Height - Thumb)); base.OnMouseMove(e); }
    protected override void OnMouseUp(MouseEventArgs e) { grab = -1; base.OnMouseUp(e); }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics; Skin.Behind(g, this); int y = 2 - at, w = Width - 16;
        using (var head = Skin.Serif(17, FontStyle.Bold)) using (var less = Skin.Serif(14, FontStyle.Bold)) using (var small = new Font("Segoe UI", 12, GraphicsUnit.Pixel)) using (var tiny = new Font("Segoe UI", 11, GraphicsUnit.Pixel)) using (var line = new Pen(Skin.C(Skin.Craft ? 110 : 150, Skin.Edge))) foreach (string l in Text.Replace("\r", "").Split('\n')) {
            char c = l == "" ? ' ' : l[0]; bool h = c == '#'; string s = h || c == '!' || c == '*' ? l.Substring(1) : l; var how = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix; var f = h ? head : c == '*' ? less : c == '!' ? tiny : small;
            if (c == '*') { string[] p = (s + "|").Split('|'); g.DrawLine(line, 2, y + 4, w - 4, y + 4); Skin.Draw(g, p[0], less, new Rectangle(4, y + 8, w, 20), Skin.Head, how); Skin.Draw(g, p[1], tiny, new Rectangle(4, y + 11, w - 10, 18), Skin.Dim, TextFormatFlags.Right); g.DrawLine(line, 2, y + 30, w - 4, y + 30); y += 36; continue; }
            int k = s == "" ? 8 : Skin.Measure(g, s, f, new Size(w, 9999), how).Height; if (y + k > 0 && y < Height && s != "") Skin.Draw(g, s, f, new Rectangle(0, y, w, k), h ? Skin.Head : c == '!' ? Skin.Dim : Skin.Words, how); y += k + (h ? c == '#' ? 4 : 6 : 7);
        }
        tall = y + at; if (tall > Height) { int top = (Height - Thumb) * at / (tall - Height); Skin.Bar(g, Width - 7, Height, top, Thumb); }
    }
}

// The pictures on the home page: the newest first, then the others in turn. Arrows, dots and the arrow keys choose one; it waits while the mouse is on it
class Slides : Control {
    new int Width { get { return Skin.L(base.Width); } } new int Height { get { return Skin.L(base.Height); } }
    readonly List<Bitmap> all = new List<Bitmap>(); readonly List<string> texts = new List<string>(); int at, was = -1, fade = 0; DateTime next = DateTime.Now.AddSeconds(9); readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer { Interval = 40 }; public bool Still; const int Fades = 14;
    public Slides() { DoubleBuffered = true; SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true); TabStop = true; clock.Tick += (s, e) => Step(); clock.Start(); }
    protected override void Dispose(bool d) { if (d) clock.Dispose(); base.Dispose(d); }
    public int Count { get { return all.Count; } } public int Now { get { return at; } }
    int over = -3; protected override void OnMouseLeave(EventArgs e) { over = -3; Invalidate(); base.OnMouseLeave(e); }
    readonly Dictionary<int, Bitmap> fit = new Dictionary<int, Bitmap>(); void Unfit() { foreach (var b in fit.Values) b.Dispose(); fit.Clear(); } protected override void OnResize(EventArgs e) { Unfit(); Invalidate(); base.OnResize(e); }
    public static bool Quick;      // while the window is dragged larger or smaller
    public void Sharp() { Unfit(); Invalidate(); }
    Bitmap Fit(int i) {      // the whole picture at this size, and around it a dim blur of itself
        Bitmap b; if (fit.TryGetValue(i, out b)) return b; int Width = Skin.S(View.Width), Height = base.Height; var p = all[i]; b = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); float k = Math.Min((float)Width / p.Width, (float)Height / p.Height); int w = (int)Math.Round(p.Width * k), h = (int)Math.Round(p.Height * k);
        using (var g = Graphics.FromImage(b)) { g.InterpolationMode = Quick ? InterpolationMode.Bilinear : InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half; if (w < Width || h < Height) { using (var s = new Bitmap(12, 8)) { using (var q = Graphics.FromImage(s)) { q.InterpolationMode = InterpolationMode.HighQualityBicubic; q.DrawImage(p, 0, 0, 12, 8); } g.DrawImage(s, new Rectangle(-Width / 8, -Height / 8, Width * 5 / 4, Height * 5 / 4)); } using (var d = new SolidBrush(Skin.C(120, 8, 6, 10))) g.FillRectangle(d, 0, 0, Width, Height); } g.DrawImage(p, new Rectangle((Width - w) / 2, (Height - h) / 2, w, h)); }
        return fit[i] = b;
    }
    public void Set(List<Bitmap> pictures, List<string> words) { Unfit(); all.Clear(); all.AddRange(pictures); texts.Clear(); texts.AddRange(words); at = 0; was = -1; next = DateTime.Now.AddSeconds(9); Name_(); Invalidate(); }
    void Name_() { AccessibleName = at < texts.Count ? texts[at] : ""; }
    public void Go(int n) { if (all.Count < 2) return; n = (n + all.Count) % all.Count; next = DateTime.Now.AddSeconds(9); if (n == at) return; was = Still ? -1 : at; fade = 0; at = n; Name_(); Invalidate(); }
    void Step() {
        if (was >= 0) { if (++fade >= Fades) was = -1; Invalidate(); return; } if (Still || !Visible || all.Count < 2) return;
        if (ClientRectangle.Contains(PointToClient(MousePosition)) || Focused) { next = DateTime.Now.AddSeconds(4); return; } if (DateTime.Now > next) Go(at + 1);
    }
    public const int Pad = 14; Rectangle View { get { return new Rectangle(Pad, 0, Width - 2 * Pad, Height); } }      // the picture; the diamonds stand out at its sides
    Rectangle Arrow(bool right) { return new Rectangle(right ? Width - 40 : 0, Height / 2 - 26, 40, 52); } Rectangle Dot(int i) { return new Rectangle(Width / 2 - all.Count * 11 + i * 22 + 4, Height - 30, 14, 14); }
    int Hit(Point p) { if (all.Count < 2) return -3; if (Arrow(false).Contains(p)) return -1; if (Arrow(true).Contains(p)) return -2; for (int i = 0; i < all.Count; ++i) if (Rectangle.Inflate(Dot(i), 4, 4).Contains(p)) return i; return -3; }
    protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(Skin.L(e.Location)); Cursor = h != -3 ? Cursors.Hand : Cursors.Default; if (h != over) { over = h; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseClick(MouseEventArgs e) { int h = Hit(Skin.L(e.Location)); if (h != -3) Go(h == -1 ? at - 1 : h == -2 ? at + 1 : h); base.OnMouseClick(e); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Left) Go(at - 1); if (e.KeyCode == Keys.Right) Go(at + 1); base.OnKeyDown(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); } protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnPaint(PaintEventArgs e) {
        if (Width < 80 || Height < 20) return; Graphics g = e.Graphics; Skin.Behind(g, this); int hot = over, full = Width; g.TranslateTransform(Pad, 0); int Wide = View.Width; var r = new Rectangle(0, 0, Wide, Height); if (all.Count == 0) { using (var k = new SolidBrush(Skin.C(22, 20, 20))) g.FillRectangle(k, r); return; }         var kept = g.Save(); g.ResetTransform(); var full_ = new Rectangle(Skin.S(Pad), 0, Skin.S(Wide), base.Height); g.DrawImage(Fit(was >= 0 && was < all.Count ? was : at), full_); if (was >= 0) using (var a = new System.Drawing.Imaging.ImageAttributes()) { a.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = (float)fade / Fades }); g.DrawImage(Fit(at), full_, 0, 0, full_.Width, full_.Height, GraphicsUnit.Pixel, a); } g.Restore(kept);
        for (int i = 0; i < 5; ++i) { using (var p = new Pen(Skin.C(70, 70, 76))) { g.DrawLine(p, i, i, Wide - 1 - i, i); g.DrawLine(p, i, i, i, Height - 1 - i); } using (var p = new Pen(Skin.C(24, 24, 28))) { g.DrawLine(p, Wide - 1 - i, i, Wide - 1 - i, Height - 1 - i); g.DrawLine(p, i, Height - 1 - i, Wide - 1 - i, Height - 1 - i); } }
        foreach (var c in new[] { new { d = 5, c = Skin.C(8, 8, 9) }, new { d = 6, c = Focused && ShowFocusCues ? Color.White : Skin.C(196, 150, 62) }, new { d = 7, c = Skin.C(98, 70, 28) } }) using (var p = new Pen(c.c)) g.DrawRectangle(p, c.d, c.d, Wide - 1 - 2 * c.d, Height - 1 - 2 * c.d);
        if (all.Count < 2) return; g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(-Pad, 0); g.SmoothingMode = SmoothingMode.AntiAlias;
        foreach (bool right in new[] { false, true }) {      // a stone diamond with a bronze edge and a green arrow, on each side of the frame
            int x = right ? full - 20 : 20, y = Height / 2, z = right ? 1 : -1; bool lit = hot == (right ? -2 : -1); Func<int, Point[]> gem = q => new[] { new Point(x - q, y), new Point(x, y - q), new Point(x + q, y), new Point(x, y + q) };
            using (var b = new SolidBrush(Skin.C(10, 9, 9))) g.FillPolygon(b, gem(19)); using (var b = new LinearGradientBrush(new Rectangle(x - 20, y - 20, 40, 40), Skin.C(112, 112, 118), Skin.C(38, 38, 43), 90f)) g.FillPolygon(b, gem(17)); using (var b = new SolidBrush(Skin.C(20, 18, 18))) g.FillPolygon(b, gem(12)); using (var p = new Pen(lit ? Skin.C(255, 222, 140) : Skin.Gold, 1.6f)) g.DrawPolygon(p, gem(12));
            using (var b = new SolidBrush(lit ? Skin.C(206, 255, 120) : Skin.C(142, 204, 66))) g.FillPolygon(b, new[] { new Point(x - 3 * z, y - 6), new Point(x + 6 * z, y), new Point(x - 3 * z, y + 6) });
        }
        for (int i = 0; i < all.Count; ++i) { var d = Dot(i); using (var b = new SolidBrush(Skin.C(200, 12, 10, 10))) g.FillEllipse(b, d); if (i == at) using (var b = new SolidBrush(Skin.C(150, 216, 72))) g.FillEllipse(b, Rectangle.Inflate(d, -4, -4)); using (var p = new Pen(Skin.Gold, 1.4f)) g.DrawEllipse(p, d); }
    }
}

// A list of mods: a tick box, name, what it is, how it stands, and small buttons at the right. The arrow keys choose, the space bar ticks
class Shelf : Control {
    new int Width { get { return Skin.L(base.Width); } } new int Height { get { return Skin.L(base.Height); } }
    List<Row> rows = new List<Row>(); int at, tall, grab = -1, chosen = -1; string hot = ""; public string Empty = "", ZipText = ""; public event Action<string, string> Did; readonly ToolTip tip = new ToolTip();      // Did: the mod, and tick, open, folder, again, back or zip
    static readonly Font name = Skin.Serif(16, FontStyle.Bold), plain = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel), small = new Font("Segoe UI", 12, GraphicsUnit.Pixel), bold = new Font("Segoe UI", 12, FontStyle.Bold, GraphicsUnit.Pixel); const TextFormatFlags How = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix, Line = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
    public Shelf() { DoubleBuffered = true; SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true); TabStop = true; }
    protected override void Dispose(bool d) { if (d) tip.Dispose(); base.Dispose(d); }
    public void Set(List<Row> r) { rows = r; if (chosen >= r.Count) chosen = r.Count - 1; tall = r.Sum(x => High(x)); To(at); AccessibleName = r.Count + " mods"; Invalidate(); }
    public void Top_() { at = 0; chosen = -1; Invalidate(); }
    int Wide { get { return Width - 16; } } int Words(Row r) { return Skin.Measure(r.Mod.Text, small, new Size(Wide - 32, 999), How).Height; } int High(Row r) { return 27 + Words(r) + 26; }
    void To(int y) { at = Math.Max(0, Math.Min(Math.Max(0, tall - Height), y)); Invalidate(); }
    protected override void OnMouseWheel(MouseEventArgs e) { To(at - e.Delta / 2); base.OnMouseWheel(e); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e) {
        int d = e.KeyCode == Keys.Down ? 1 : e.KeyCode == Keys.Up ? -1 : 0; if (d != 0 && rows.Count > 0) { chosen = Math.Max(0, Math.Min(rows.Count - 1, chosen + d)); int y = rows.Take(chosen).Sum(x => High(x)), h = High(rows[chosen]); if (y < at) To(y); if (y + h > at + Height) To(y + h - Height); AccessibleName = rows[chosen].Mod.Name + ", " + rows[chosen].Meta; Invalidate(); }
        if (chosen >= 0 && chosen < rows.Count) { if (e.KeyCode == Keys.Space) Tell(rows[chosen].Mod.Id, rows[chosen].Take ? "again" : "tick"); if (e.KeyCode == Keys.Enter) Tell(rows[chosen].Mod.Id, "open"); } base.OnKeyDown(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); } protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    void Tell(string id, string what) { var d = Did; if (d != null) d(id, what); }
    Rectangle ZipAt(int y, int h) { int w = Skin.Measure(ZipText, small).Width; return new Rectangle(Wide - w - 4, y + h - 24, w + 4, 18); }
    public Rectangle TickAt(string id) { int y = -at; foreach (var r in rows) { if (r.Mod.Id == id) return y < -4 || y + 28 > Height ? Rectangle.Empty : new Rectangle(4, y + 4, 28 + Skin.Measure(r.Mod.Name, Skin.Craft ? name : plain).Width, 24); y += High(r); } return Rectangle.Empty; }      // its box and name, if they can be seen
    static List<string> Icons(Row r) { var l = new List<string> { "open" }; if (r.Here.There) l.Add("folder"); if (r.Here.There && r.Can) l.Add("again"); if (r.Here.Back != "" && r.Can) l.Add("back"); return l; }      // from the right
    string Hit(Point p) {      // "id action"
        int y = -at; foreach (var r in rows) {
            int h = High(r); if (p.Y >= y && p.Y < y + h && p.X < Wide) { var l = Icons(r); for (int i = 0; i < l.Count; ++i) if (new Rectangle(Wide - 24 - 25 * i, y + 4, 24, 22).Contains(p)) return r.Mod.Id + " " + l[i]; if (r.Mod.Id == "worgen" && r.Can && ZipAt(y, h).Contains(p)) return "worgen zip"; return p.X < 28 || p.Y < y + 26 ? r.Mod.Id + " tick" : ""; } y += h;
        } return "";
    }
    int Thumb { get { return Math.Max(24, Height * Height / Math.Max(1, tall)); } }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); if (tall > Height && Skin.L(e.X) > Width - 14) { int top = (Height - Thumb) * at / (tall - Height); grab = Skin.L(e.Y) >= top && Skin.L(e.Y) < top + Thumb ? Skin.L(e.Y) - top : Thumb / 2; OnMouseMove(e); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { grab = -1; base.OnMouseUp(e); }
    protected override void OnMouseMove(MouseEventArgs e) {
        if (grab >= 0 && tall > Height) To((Skin.L(e.Y) - grab) * (tall - Height) / Math.Max(1, Height - Thumb)); string h = grab >= 0 ? "" : Hit(Skin.L(e.Location)); if (h != hot) { hot = h; Cursor = h == "" ? Cursors.Default : Cursors.Hand; var r = rows.FirstOrDefault(x => h.StartsWith(x.Mod.Id + " ")); tip.SetToolTip(this, r == null ? "" : h.EndsWith(" open") ? "Its page on GitHub" : h.EndsWith(" folder") ? "Open its folder" : h.EndsWith(" back") ? "Back to " + r.Here.Back : h.EndsWith(" again") ? r.Take ? "Let OwO Craft look after it" : "Install it once more" : h.EndsWith(" tick") && r.Here.Locked != "" ? "This folder is a link, so it is left alone" : ""); Invalidate(); } base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { hot = ""; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseClick(MouseEventArgs e) { string h = Skin.L(e.X) > Width - 14 ? "" : Hit(Skin.L(e.Location)); if (h != "" && e.Button == MouseButtons.Left) { var p = h.Split(' '); var r = rows.First(x => x.Mod.Id == p[0]); Tell(p[0], p[1] == "tick" && r.Take ? "again" : p[1]); } base.OnMouseClick(e); }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics; Skin.Behind(g, this); if (rows.Count == 0) { Skin.Draw(g, Empty, small, new Rectangle(6, 8, Wide - 12, 60), Skin.Dim, How); return; } int y = -at, n = 0;
        foreach (var r in rows) {
            int h = High(r); if (y + h > 0 && y < Height) {
                string id = r.Mod.Id; bool on = r.Want != r.Here.There; if (on || n == chosen && Focused) using (var b = new SolidBrush(Skin.C(on ? 34 : 18, Skin.Craft ? Skin.C(255, 200, 100) : Skin.C(120, 70, 170)))) g.FillRectangle(b, 0, y, Wide, h - 1);
                Tick.Box(g, 4, y + 7, r.Want, r.Can && !r.Take, hot == id + " tick" || n == chosen && Focused); var l = Icons(r); int icons = 4 + 25 * l.Count; var f = Skin.Craft ? name : plain; int w = Math.Min(Wide - 30 - icons, Skin.Measure(g, r.Mod.Name, f, new Size(999, 30), Line).Width);
                Skin.Draw(g, r.Mod.Name, f, new Rectangle(28, y + 5, w, 22), Skin.Head, Line); if (Wide - 34 - icons - w > 40) Skin.Draw(g, "by " + r.Mod.By, small, new Rectangle(30 + w, y + 9, Wide - 34 - icons - w, 18), Skin.Dim, Line);
                Skin.Draw(g, r.Mod.Text, small, new Rectangle(28, y + 27, Wide - 32, h), Skin.Words, How); int x = 28, m = y + h - 23; string s = r.Meta; int k = Skin.Measure(g, s, bold).Width; Skin.Draw(g, s, bold, new Point(x, m), r.Update ? Skin.Craft ? Skin.C(255, 214, 120) : Skin.C(140, 70, 0) : r.Here.There && r.Status.StartsWith("Up to date") ? Skin.Good : Skin.Dim);
                if (r.Lack != "") Skin.Draw(g, r.Lack, bold, new Rectangle(x + k + 6, m, Wide - x - k - 10, 18), Skin.Alarm, Line); if (id == "worgen" && r.Can) using (var u = new Font(small, FontStyle.Underline)) Skin.Draw(g, ZipText, u, ZipAt(y, h), Skin.Words, Line | TextFormatFlags.Right);
                g.SmoothingMode = SmoothingMode.AntiAlias; for (int i = 0; i < l.Count; ++i) using (var p = new Pen(hot == id + " " + l[i] ? Skin.Head : Skin.Dim, 2)) {
                    int q = Wide - 19 - 25 * i, z = y + 8; if (l[i] == "open") { g.DrawLines(p, new[] { new Point(q + 4, z + 1), new Point(q + 12, z + 1), new Point(q + 12, z + 9) }); g.DrawLine(p, q + 12, z + 1, q + 1, z + 12); } else if (l[i] == "folder") g.DrawPolygon(p, new[] { new Point(q, z + 1), new Point(q + 5, z + 1), new Point(q + 7, z + 3), new Point(q + 13, z + 3), new Point(q + 13, z + 12), new Point(q, z + 12) });
                    else if (l[i] == "again") { using (var a = new GraphicsPath()) { a.AddArc(q, z + 1, 11, 11, 20, 295); a.AddLine(q + 9.4f, z + 2.6f, q + 12.5f, z + 5); g.DrawPath(p, a); } g.DrawLines(p, new[] { new PointF(q + 12.5f, z), new PointF(q + 12.5f, z + 5), new PointF(q + 7.5f, z + 5) }); } else { g.DrawLines(p, new[] { new Point(q + 5, z), new Point(q, z + 4), new Point(q + 5, z + 8) }); g.DrawBezier(p, q, z + 4, q + 16, z + 4, q + 16, z + 12, q + 4, z + 12); }
                }
                using (var p = new Pen(Skin.C(Skin.Craft ? 60 : 110, Skin.Edge))) g.DrawLine(p, 4, y + h - 1, Wide - 4, y + h - 1);
            } y += h; ++n;
        }
        if (tall > Height) Skin.Bar(g, Width - 7, Height, (Height - Thumb) * at / (tall - Height), Thumb);
    }
}

// Drop-down lists in the colours of the window
class List_ : ContextMenuStrip {
    class Paint_ : ToolStripProfessionalRenderer {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { using (var b = new SolidBrush(Skin.Craft ? Skin.C(27, 24, 24) : Color.White)) e.Graphics.FillRectangle(b, e.AffectedBounds); }
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { using (var p = new Pen(Skin.Craft ? Skin.C(190, 140, 62) : Skin.Edge)) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1); }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { if (e.Item.Selected) using (var b = new SolidBrush(Skin.Craft ? Skin.C(98, 62, 26) : Color.FromArgb(232, 222, 242))) e.Graphics.FillRectangle(b, 2, 0, e.Item.Width - 4, e.Item.Height); }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Selected ? Skin.Head : Skin.Words; base.OnRenderItemText(e); }
    }
    public List_(bool pictures) { Renderer = new Paint_(); ShowImageMargin = pictures; Font = new Font("Segoe UI", 13 * Skin.K, GraphicsUnit.Pixel); ImageScalingSize = new Size(Skin.S(46), Skin.S(18)); }
    public ToolStripItem Add(string word, int[] dots, bool chosen, Action what) {
        Bitmap b = null; if (dots != null) { b = new Bitmap(Skin.S(46), Skin.S(18)); using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.ScaleTransform(Skin.K, Skin.K); for (int i = 0; i < dots.Length; ++i) { var r = new RectangleF(2 + i * 14, 3, 12, 12); using (var f = new SolidBrush(Color.FromArgb(255, Color.FromArgb(dots[i])))) g.FillEllipse(f, r); using (var p = new Pen(Color.FromArgb(120, 0, 0, 0))) g.DrawEllipse(p, r); } } }
        var t = new ToolStripMenuItem(word, b) { ImageScaling = ToolStripItemImageScaling.None, Padding = new Padding(0, Skin.S(3), 0, Skin.S(3)), AccessibleName = word + (chosen ? ", chosen" : "") }; if (chosen) t.Font = new Font(Font, FontStyle.Bold); t.Click += (s, e) => what(); Items.Add(t); return t;
    }
}
