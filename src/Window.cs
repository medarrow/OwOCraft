// OwOCraft.exe: installs, updates and removes the mods of the guild OwO, to use alongside the official RavenCraft launcher.
// Everything comes from public pages on GitHub with ordinary links: no account, no token, and no limit on how often. What it does is in Mods.cs and Core.cs; this is the window.
//   OwOCraft.exe                                  a window
//   OwOCraft.exe /quiet ...                       without one, see App.Quiet
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("OwO Craft")]
[assembly: AssemblyProduct("OwO Craft")]
[assembly: AssemblyVersion(Setup.Four)]

static partial class Setup {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static int Main(string[] a) {
        if (a.Length >= 3 && a[0] == "/quiet") return App.Quiet(a); try { SetProcessDPIAware(); } catch (Exception) { }      // or Windows would stretch the window on a sharp screen
#if TEST
        if (a.Length > 0 && a[0] == "/updated") { Tidy(); File.WriteAllText(Me + ".ran", Mine + "|" + string.Join("|", a.Skip(1))); return 0; }
#endif
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
#if TEST
        if (a.Length >= 3 && a[0] == "/picture") { Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException); AppDomain.CurrentDomain.UnhandledException += (s, e) => { Console.Error.WriteLine(e.ExceptionObject); Environment.Exit(3); }; Window.Picture(a[1], a[2], a.Length > 3 ? a[3] : "", a.Length > 4 ? a[4] : "", a.Length > 5 ? int.Parse(a[5]) : 0); return 0; }
#endif
        Application.Run(new Window(a.Length > 1 && a[0] == "/updated" ? a[1] : null)); return 0;
    }
}

class Window : Form {
    const string Home = "https://github.com/medarrow/OwOCraft";
    readonly App app = new App(); readonly TextBox game = new TextBox(), seek = new TextBox(); readonly Label now = new Label { AutoEllipsis = true, UseMnemonic = false }, say = new Label { UseMnemonic = false }, note = new Label(), where = new Label(), mind = new Label(), about = new Label(); readonly Tick betas = new Tick(), still = new Tick(); readonly Slides slides = new Slides(); readonly Paper paper = new Paper(); readonly Meter bar = new Meter(); readonly Shelf[] shelves = { new Shelf(), new Shelf() };
    readonly Tick crest = new Tick { Text = "Logo" }; readonly Knob look = new Knob { Arrow = true }; readonly ToolTip tip = new ToolTip();      // which look: see Themes.cs
    readonly LinkLabel more = new LinkLabel(); readonly Knob go = new Knob { Kind = Knob.Kinds.Big }, browse = new Knob { Text = "Browse..." }, none = new Knob { Text = "Remove all..." }, force = new Knob { Text = "Force update all..." }, renew = new Knob { Text = "Update" }, site = new Knob { Text = "GitHub" }, bug = new Knob { Text = "Bug report" }, tell = new Knob { Text = "Feedback" }, how = new Knob { Text = "?", AccessibleName = "How to install" }, kind = new Knob(), check = new Knob { Text = "Check updates" }, suggest = new Knob { Text = "Suggest a mod" };
    readonly Knob less = new Knob { Kind = Knob.Kinds.Sign, Text = "-" }, shut = new Knob { Kind = Knob.Kinds.Sign, Text = "x" }; readonly Knob[] tabs = new Knob[4], subs = new Knob[2]; int page, sub, told; string shown = "?", slid = "?", category = ""; bool wearing;

    static void Open(string url) { if (url.StartsWith("https://")) try { Process.Start(url); } catch (Exception) { MessageBox.Show(url, "OwO Craft"); } }
    [DllImport("user32.dll")] static extern bool ReleaseCapture(); [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr w, int m, IntPtr a, IntPtr b); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr w, int m, IntPtr a, string b);
    void Drag(object s, MouseEventArgs e) { if (Skin.Craft && e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } }      // as if by its title bar
    protected override CreateParams CreateParams { get { var p = base.CreateParams; if (Skin.Craft) p.Style |= 0xA0000; return p; } }      // the taskbar can still minimize it
    public Window(string chosen) {      // chosen: the game folder from before this program updated itself
        Skin.Wear(Setup.Look_); Text = "OwO Craft " + Setup.Mine; Scale_(); Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12 * Skin.K, GraphicsUnit.Pixel); DoubleBuffered = true; ResizeRedraw = true; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        for (int i = 0; i < 4; ++i) { int n = i; tabs[i] = new Knob { Kind = Knob.Kinds.Tab, Text = new[] { "Home", "Addons", "Client", "Settings" }[i] }; tabs[i].Click += (s, e) => Turn(n); }
        for (int i = 0; i < 2; ++i) { int n = i; subs[i] = new Knob { Kind = Knob.Kinds.Sub, Text = new[] { "What's New", "Installed" }[i] }; subs[i].Click += (s, e) => { sub = n; Show_(); }; }
        where.Text = "The folder with WoW.exe"; more.Text = "The game needs VanillaFixes to load client mods. Get it here"; mind.Text = "Takes out what OwO Craft installed. Your settings in the game and all other mods stay as they are.";
        about.Text = "OwO Craft " + Setup.Mine + " by medarrow (Paliri/Mishi) and the guild OwO. It needs no GitHub account or token, and does nothing while it is closed.\nWhat it installed is written down in OwOCraft.txt in your game folder; the versions from before an update are kept in OwOCraft.backup."; note.Text = "A parody by the guild OwO, to use alongside the official RavenCraft launcher. It doesn't start or update the game.";
        betas.Text = "Also offer beta versions of OwO Tails: new things sooner, but they can have bugs"; crest.Checked = Skin.Logo = Setup.Logo; crest.CheckedChanged += (s, e) => { Setup.Logo = Skin.Logo = crest.Checked; shown = "?"; Show_(); Invalidate(true); }; tip.SetToolTip(crest, "Show the logo"); betas.Checked = Setup.Betas; betas.CheckedChanged += (s, e) => { Setup.Betas = betas.Checked; app.Check(); app.Pictures(); }; still.Text = "Keep the home pictures still: no animation, no turning by themselves"; still.Checked = slides.Still = Setup.Still; still.CheckedChanged += (s, e) => { Setup.Still = slides.Still = still.Checked; };
        Controls.AddRange(new Control[] { seek, kind, check, suggest, shelves[0], shelves[1], go, betas, still, slides, game, browse, renew, site, bug, tell, how, none, force, more, paper, bar, now, say, note, where, mind, about, less, shut }); Controls.Add(crest); Controls.Add(look); Controls.AddRange(tabs); Controls.AddRange(subs);
        browse.Click += (s, e) => { using (var d = new FolderBrowserDialog { Description = "The folder with WoW.exe", SelectedPath = game.Text }) if (d.ShowDialog(this) == DialogResult.OK) game.Text = d.SelectedPath; };
        more.LinkClicked += (s, e) => Open(Setup.LoaderPage); site.Click += (s, e) => Open(Home); bug.Click += (s, e) => Open(Home + "/issues"); tell.Click += (s, e) => Open(Setup.Feedback); tip.SetToolTip(tell, "Tell us what you like and what could be better. Opens GitHub; you need an account there."); how.Click += (s, e) => Guide(ghost == null); beat.Tick += (s, e) => Lead(); tip.SetToolTip(how, "Show me how to install OwO Tails, step by step"); tip.SetToolTip(renew, "Update this program"); renew.Click += (s, e) => app.Renew(); check.Click += (s, e) => { app.Check(); app.Pictures(); }; suggest.Click += (s, e) => Open(Home + "/issues/new?title=Mod+suggestion"); less.Click += (s, e) => WindowState = FormWindowState.Minimized; shut.Click += (s, e) => Close();
        look.Click += (s, e) => { var m = Looks(); m.Show(look, look.Width - m.Width, look.Height); }; tip.SetToolTip(look, "Change how OwO Craft looks"); look.AccessibleDescription = "Change how OwO Craft looks"; foreach (var c in new Control[] { this, now, say, note, where, mind, about }) c.MouseDown += Drag; seek.HandleCreated += (s, e) => SendMessage(seek.Handle, 0x1501, (IntPtr)1, "Search"); seek.TextChanged += (s, e) => { foreach (var x in shelves) x.Top_(); Show_(); };
        kind.Click += (s, e) => { var m = new List_(false); foreach (string c in new[] { "" }.Concat(app.Rows().Where(r => !r.Mod.Client).Select(r => r.Mod.Category).Distinct().OrderBy(x => x))) { string v = c; m.Add(c == "" ? "All categories" : c, null, c == category, () => { category = v; foreach (var x in shelves) x.Top_(); Show_(); }); } m.Show(kind, 0, kind.Height); };
        foreach (var x in shelves) x.Did += Did; game.TextChanged += (s, e) => app.Choose(game.Text.Trim()); go.Click += (s, e) => Go(); tip.SetToolTip(force, "Install the newest version of every mod you have once more, also of those from elsewhere"); force.Click += (s, e) => { bool copies; if (Ask("Force update", app.ForceText, "Update", app.CopiesText == "" ? null : app.CopiesText, false, out copies)) app.Force(copies); }; none.Click += (s, e) => { app.None(); if (app.Leaving().Count > 0) Go(); }; Activated += (s, e) => { if (!app.Busy) app.Look(); Greet(); };
        FormClosing += (s, e) => { if (app.Busy) { e.Cancel = true; say.Text = "One moment, still busy..."; } }; StartPosition = FormStartPosition.CenterScreen; app.Game = chosen ?? Setup.Find(); game.Text = app.Game; game.Select(0, 0); Wear(Setup.Look_); ActiveControl = go; app.Look(); if (app.Tails.Problem != "") page = 3; Show_();
        app.Changed += () => { if (Interlocked.Exchange(ref told, 1) == 0) try { BeginInvoke((Action)(() => { told = 0; Show_(); Greet(); Unstick(); Names(); })); } catch (InvalidOperationException) { told = 0; } };      // many changes at once are drawn once
        Shown += (s, e) => { if (!Setup.Steps) Guide(true); app.Check(); app.Pictures(); new Thread(Setup.Tidy) { IsBackground = true }.Start(); if (chosen != null) app.Say = "This program is now version " + Setup.Mine + "."; };
    }
    static void Scale_() {      // as Windows is set, unless the window wouldn't fit on the screen then
        float k; using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96;
#if TEST
        string t = Environment.GetEnvironmentVariable("OWO_SETUP_SCALE"); if (!string.IsNullOrEmpty(t)) { Skin.K = float.Parse(t, System.Globalization.CultureInfo.InvariantCulture); return; }
#endif
        var a = Screen.PrimaryScreen.WorkingArea; Skin.K = Math.Max(.75f, Math.Min(k, Math.Min(a.Width / 1000f, a.Height / 726f)));
    }
    void Turn(int n) { if (n == page) return; page = n; seek.Text = ""; category = ""; foreach (var x in shelves) x.Top_(); Show_(); }
    void Did(string id, string what) {
        var r = app.Rows().FirstOrDefault(x => x.Mod.Id == id); if (r == null) return; if (what == "open") Open(r.Mod.Page); else if (what == "tick") app.Tick(id, !r.Want); else if (what == "back") app.Back(id); else if (what == "folder") { string f = app.Where(id); if (Directory.Exists(f)) try { Process.Start("explorer.exe", "\"" + f + "\""); } catch (Exception) { } }
        else if (what == "again") { bool no; if (!r.Can) return; if (!r.Take || Ask("Look after " + r.Mod.Name + "?", App.TakeText(r), "Replace it", null, false, out no)) app.Again(id); }
        else if (what == "zip") { if (app.ZipFrom != "web") app.ZipFrom = "web"; else using (var d = new OpenFileDialog { Title = "The zip of the project mod-worgoblin", Filter = "Zip files|*.zip|All files|*.*" }) if (d.ShowDialog(this) == DialogResult.OK) { app.ZipFrom = d.FileName; app.Tick("worgen", true); } Show_(); }
    }
    void Go() {
        alone = true;      // pressed without the worgen: then the guide doesn't ask for it again
        var l = app.Leaving(); bool keep = true; if (l.Count > 0) {
            string t = "This takes out: " + string.Join(", ", l.Select(r => r.Mod.Name)) + "." + (l.Any(r => r.Mod.Id == "tails" || r.Mod.Id == "worgen") && app.Tails.Worgen ? " With the Cataclysm worgen go any voice lines you added yourself." : "") + "\n\nTheir settings in the game and all other mods stay as they are."; if (!Ask("Remove", t, "Remove", l.Any(r => r.Mod.Id == "tails") ? "Keep my saved tails and settings" : null, true, out keep)) { foreach (var r in l) app.Tick(r.Mod.Id, true); return; }
        } else if (app.Asks && !Card(go.Text, app.AskText, false, null, "Cancel", "Update")) return; app.Go(!keep);
    }
    // Once after starting, in the middle of the window: a newer version of this program
    bool greeted;
    void Greet() {
        if (greeted || !Visible || !CanFocus || WindowState == FormWindowState.Minimized || app.Busy || app.Newest == null || app.Newest.NewSetup == "") return; greeted = true; string v = app.Newest.NewSetup;
        if (Card("OwO Craft " + v + " is out", "You have " + Setup.Mine + ". " + App.RenewText, true, Home + "/releases/tag/v" + v, "Later", "Update now")) app.Renew(); else { app.Later = true; Show_(); }
    }
    // Once after starting too: the launcher keeps one of our mods at an old version (Launcher.cs)
    bool looked;
    void Unstick() {
        if (looked || !Visible || !CanFocus || WindowState == FormWindowState.Minimized || app.Busy || !app.Settled || app.Newest != null && app.Newest.NewSetup != "" && !greeted) return; looked = true;
        var rows = app.Rows(); var mods = rows.Select(r => r.Mod).ToList(); var pins = Launcher.Pins(app.Game, rows.Where(r => r.Here.There).Select(r => r.Mod)); if (pins.Count == 0) return;
        string what = string.Join(" and ", pins.Select(p => p.Mod.Name)), one = pins.Count == 1 ? "it" : "them", text = "The RavenCraft launcher keeps " + string.Join(" and ", pins.Select(p => p.Mod.Name + " at " + p.Tag)) + ". Updating or reinstalling " + one + " there puts that old version back, even over a newer one.\n\nOwO Craft can take " + one + " off the launcher's list. The mod itself stays, and you update " + one + " here from then on.";
        for (string yes = "Fix it"; Card("The launcher holds on", (Launcher.Open ? "Please close the launcher first.\n\n" : "") + text, false, null, "Not now", yes); yes = "Try again") {
            if (Launcher.Open) continue; try { Launcher.Loose(app.Game, pins, mods); app.Say = "The launcher leaves " + what + " alone now. Update " + one + " here from now on."; } catch (Exception e) { app.Say = Setup.Say(e); } Show_(); return;
        }
    }
    bool named;      // and folders of our addons that the game doesn't load, because of their name
    void Names() {
        if (named || !looked || !Visible || !CanFocus || WindowState == FormWindowState.Minimized || app.Busy || !app.Settled) return; named = true; string s = app.Wrong; if (s != "" && Card("Folder names", s, false, null, "Not now", "Rename")) app.Rename();
    }
    // How to install, step by step: see Steps.cs. What comes next is read from how things stand, so it follows whatever somebody does
    Ghost ghost; readonly System.Windows.Forms.Timer beat = new System.Windows.Forms.Timer { Interval = 100 }; bool alone, been; DateTime done; int beats; [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr w);
    void Guide(bool on) { if (on == (ghost != null)) return; if (on) { ghost = new Ghost { Owner = this }; alone = been = false; done = DateTime.MinValue; beat.Start(); Lead(); } else { beat.Stop(); ghost.Dispose(); ghost = null; Setup.Steps = true; } how.Chosen = on; how.Invalidate(); }
    Step Next() {
        Func<Control, Rectangle> at = c => new Rectangle(Skin.L(c.Left), Skin.L(c.Top), Skin.L(c.Width), Skin.L(c.Height)); Func<string, Rectangle> box = id => { var r = shelves[0].TickAt(id); if (r.IsEmpty) return at(seek); r.Offset(at(shelves[0]).Location); return r; };
        if (app.Tails.Problem != "") return page != 3 ? new Step { Id = "settings", Number = 1, At = at(tabs[3]), Shout = "paws here!!", Text = "Open Settings, so we can find your game." } : new Step { Id = "game", Number = 1, At = at(browse), Shout = "sniff sniff?", Text = "Show me where your game lives: the folder with WoW.exe in it." };
        var rows = app.Rows(); Row t = rows.FirstOrDefault(r => r.Mod.Id == "tails"), w = rows.FirstOrDefault(r => r.Mod.Id == "worgen"); if (t == null || w == null) return null;      // the list isn't there yet
        been |= page == 2; bool ask = !alone && !w.Given && !w.Want && !w.Here.There && (w.Can || app.Busy);
        if (app.Busy) return new Step { Id = "busy", Number = 3, At = new Rectangle(at(bar).X, at(bar).Y, 260, 9), Ring = false, Side = "above", Shout = "nom nom nom", Text = "Fetching your floof. " + (w.Want && !w.Here.There ? "The worgen is a big one, so give it a minute." : "This won't take long.") };
        if (page != 2 && (ask || !t.Want && !t.Here.There || w.Given && !been && !alone)) return new Step { Id = "client", Number = 1, At = at(tabs[2]), Shout = "boop it", Text = "Open Client. That's where the tails live." };
        if (!t.Want && !t.Here.There) return new Step { Id = "tails", Number = 2, At = box("tails"), Side = "right", Shout = "tick it :3", Text = "Tick OwO Tails, for a tail of your own." };
        if (ask) return new Step { Id = "worgen", Number = 2, At = box("worgen"), Side = "right", Shout = "awoo?", Text = (t.Here.There ? "You have OwO Tails already." : "OwO Tails is ticked already.") + " Want to be a worgen too? Tick Cataclysm worgen." + (t.Here.There ? "" : "\n\nNo worgen for you? Then just press Install.") };
        if (t.Want && !t.Here.There || w.Want && !w.Here.There) return app.Newest == null && app.Trouble != "" ? new Step { Id = "again", Number = 3, At = at(go), Side = "above", Shout = "sad floof", Text = "GitHub didn't answer. Check your internet, then press this to try again." } : new Step { Id = "install", Number = w.Given ? 2 : 3, At = at(go), Side = "above", Shout = "*bap bap*", Text = (w.Given ? "Ticked: " + string.Join(", ", rows.Where(r => r.Want && !r.Here.There).Select(r => r.Mod.Name)) + ". Don't want one? Untick it.\n\n" : "") + "Close the game if it's open. Then press " + go.Text + "." };
        return new Step { Id = "done", Number = 4, Shout = "tail acquired OwO", Text = "Start the game and type /tails." + (w.Here.There ? " To turn into a worgen, type /worgen." : "") + "\n\nIf the game asks about a new DLL, say yes." };
    }
    void Lead() {
        if (ghost == null) return; if (!Visible || WindowState == FormWindowState.Minimized || !IsWindowEnabled(Handle)) { ghost.Hide(); return; }      // not over a question
        var s = Next(); if (s == null) { ghost.Hide(); return; } if (s.Id != "done") done = DateTime.MinValue; else if (done == DateTime.MinValue) { done = DateTime.Now; Setup.Steps = true; } else { double n = (DateTime.Now - done).TotalSeconds; if (n > 40 || n > 1.5 && MouseButtons != MouseButtons.None && Bounds.Contains(MousePosition)) { Guide(false); return; } }      // the last one goes with the next click
        bool moves = !Setup.Still && ActiveForm == this;
#if TEST
        moves |= Environment.GetEnvironmentVariable("OWO_SETUP_SWAY") != null;
#endif
        if (moves) ++beats; ghost.Point_(s, new Size(Skin.L(ClientSize.Width), Skin.L(ClientSize.Height)), PointToScreen(Point.Empty), moves ? (float)(.5 - .5 * Math.Cos(beats * .57)) : 0, Skin.Craft ? "" : "basic"); if (!ghost.Visible) ghost.Show();
    }
    protected override void OnMove(EventArgs e) { base.OnMove(e); Lead(); }
    // A small window of our own, in the look of this one
    bool Card(string title, string text, bool centered, string news, string no_, string yes_) {
        bool craft = Skin.Craft; int lift = craft ? Skin.S(Skin.Lift) : 0, high = Math.Max(Skin.S(40), TextRenderer.MeasureText(text, Font, new Size(Skin.S(384), 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + Skin.S(6)), low = Skin.S(66) + high + Skin.S(24);
        using (var d = new Form { Text = title, ClientSize = new Size(Skin.S(440), low + Skin.S(54)), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, Font = Font, BackColor = Skin.Ink }) using (var b = Skin.Card(d.ClientSize)) using (var f = craft ? Skin.Serif(24, FontStyle.Bold) : new Font("Segoe UI", 18, FontStyle.Bold, GraphicsUnit.Pixel)) {
            d.BackgroundImageLayout = ImageLayout.None; d.BackgroundImage = b; d.Location = new Point(Left + (Width - d.Width) / 2, Top + lift + (Height - lift - d.Height) / 2);
            d.Paint += (s, e) => { if (craft) { e.Graphics.ScaleTransform(Skin.K, Skin.K); Skin.Metal(e.Graphics, title.ToUpper(), f, new RectangleF(0, 20, 440, 34), StringAlignment.Center, true, 1); } else Skin.Draw(e.Graphics, title, f, new Rectangle(16, 0, 408, 44), Color.White, TextFormatFlags.VerticalCenter); };
            d.Controls.Add(new Label { Name = "text", Text = text, UseMnemonic = false, TextAlign = craft && centered ? ContentAlignment.TopCenter : ContentAlignment.TopLeft, BackColor = Color.Transparent, ForeColor = Skin.Pale, Bounds = new Rectangle(Skin.S(24), Skin.S(66), Skin.S(392), high) });
            if (news != null) { var link = new LinkLabel { Text = "What's new", BackColor = Color.Transparent, LinkColor = more.LinkColor, ActiveLinkColor = more.ActiveLinkColor, Bounds = new Rectangle(Skin.S(26), low + Skin.S(8), Skin.S(110), Skin.S(20)) }; link.LinkClicked += (s, e) => Open(news); d.Controls.Add(link); }
            var no = new Knob { Name = "no", Text = no_, DialogResult = DialogResult.Cancel, UseVisualStyleBackColor = true, Bounds = new Rectangle(Skin.S(184), low, Skin.S(96), Skin.S(32)) }; var yes = new Knob { Name = "yes", Text = yes_, DialogResult = DialogResult.OK, UseVisualStyleBackColor = true, Bounds = new Rectangle(Skin.S(288), low, Skin.S(126), Skin.S(32)) }; d.Controls.Add(no); d.Controls.Add(yes); d.AcceptButton = yes; d.CancelButton = no; d.ActiveControl = yes;
            if (Probe != null) d.Shown += (s, e) => Probe(d); bool ok = d.ShowDialog(this) == DialogResult.OK; d.BackgroundImage = null; return ok;
        }
    }
    bool Ask(string title, string text, string yes, string also, bool on, out bool ticked) {      // also: a box to tick, if any
        int high = Math.Max(Skin.S(106), TextRenderer.MeasureText(text, Font, new Size(Skin.S(390), 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + Skin.S(8)), more_ = high - Skin.S(106);
        using (var d = new Form { Text = title, ClientSize = new Size(Skin.S(430), Skin.S(200) + more_), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, Font = Font, BackColor = Color.White }) {
            var k = new CheckBox { Text = also ?? "", Checked = on, Bounds = new Rectangle(Skin.S(16), Skin.S(122) + more_, Skin.S(390), Skin.S(24)), Visible = also != null }; d.Controls.Add(new Label { Text = text, UseMnemonic = false, Bounds = new Rectangle(Skin.S(16), Skin.S(14), Skin.S(398), high) }); d.Controls.Add(k);
            var y = new Button { Text = yes, DialogResult = DialogResult.OK, Bounds = new Rectangle(Skin.S(216), Skin.S(156) + more_, Skin.S(96), Skin.S(28)) }; var n = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(Skin.S(320), Skin.S(156) + more_, Skin.S(96), Skin.S(28)) }; d.Controls.Add(y); d.Controls.Add(n); d.AcceptButton = n; d.CancelButton = n; if (Probe != null) d.Shown += (s, e) => Probe(d); bool ok = d.ShowDialog(this) == DialogResult.OK; ticked = also == null ? on : k.Checked; return ok;
        }
    }
    // ---- its size: the sides, the bottom and its corners can be dragged. The plain look has the border of Windows
    // Windows itself only does this for windows with its own border, so here it is done by hand
    int held; Point grip; Rectangle from_;
    static Point Spot(IntPtr l) { return new Point((short)((long)l & 0xFFFF), (short)((long)l >> 16 & 0xFFFF)); }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0xA1 && Skin.Craft && (int)m.WParam >= 10 && (int)m.WParam <= 17) { held = (int)m.WParam; grip = Spot(m.LParam); from_ = Bounds; Slides.Quick = true; Activate(); Capture = true; return; }
        base.WndProc(ref m); if (m.Msg != 0x84 || !Skin.Craft || (int)m.Result != 1) return; var p = PointToClient(Spot(m.LParam));
        p = Skin.L(p); int W = Skin.L(ClientSize.Width), H = Skin.L(ClientSize.Height); bool low = p.Y >= H - 24, down = p.Y >= H - 13, l = p.X < (low ? 28 : 13), r = p.X >= W - (low ? 28 : 13); if (p.Y < 84 + Skin.Lift) return; if (low && l) m.Result = (IntPtr)16; else if (low && r) m.Result = (IntPtr)17; else if (l) m.Result = (IntPtr)10; else if (r) m.Result = (IntPtr)11; else if (down) m.Result = (IntPtr)15;
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e); if (held == 0) return; var p = PointToScreen(e.Location); bool left = held == 10 || held == 16, right = held == 11 || held == 17, down = held >= 15; int x = p.X - grip.X, y = p.Y - grip.Y;
        int w = Math.Max(MinimumSize.Width, from_.Width + (left ? -x : right ? x : 0)), h = Math.Max(MinimumSize.Height, from_.Height + (down ? y : 0)); var b = new Rectangle(left ? from_.Right - w : from_.X, from_.Y, w, h); if (b != Bounds) { Bounds = b; Update(); }
    }
    void Let() { if (held == 0) return; held = 0; Capture = false; Slides.Quick = false; slides.Sharp(); OnResizeEnd(EventArgs.Empty); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); Let(); } protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) Let(); }
    protected override void OnClientSizeChanged(EventArgs e) { base.OnClientSizeChanged(e); if (!wearing && tabs[0] != null && WindowState != FormWindowState.Minimized) Show_(); }
    protected override void OnResizeEnd(EventArgs e) { base.OnResizeEnd(e); if (WindowState == FormWindowState.Normal) Setup.Size_ = Skin.L(ClientSize.Width) + "x" + (Skin.L(ClientSize.Height) - (Skin.Craft ? Skin.Lift : 0)); }
    // ---- the look
    void Pick(string id) { Setup.Look_ = id; Wear(id); }
    List_ Looks() { var m = new List_(true); string now_ = Skin.Craft ? Skin.Theme_.Id : "simple"; foreach (var t in Theme.All) if (t.Id != "custom") { string id = t.Id; m.Add(t.Name, t.Dots, id == now_, () => Pick(id)); } m.Add("Basic", new[] { 0xFFFFFF, 0xDCDCE0, 0x4A345C }, now_ == "simple", () => Pick("simple")); m.Add("Custom...", Theme.Custom.Dots, now_ == "custom", Customize); return m; }
    static Action<Form> Probe;      // for tests
    void Customize() {      // the window behind shows the colors while they are picked
        string was = Skin.Craft ? Skin.Theme_.Id : "simple", old = Theme.Custom.Colors; var c = Theme.Custom.Dots; bool took = false; Wear("custom");
        using (var d = new Form { Text = "Custom look", ClientSize = new Size(Skin.S(470), Skin.S(262)), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, Font = Font, BackColor = Color.White, Tag = c }) {
            Func<Control, int, int, int, int, Control> put = (x, a, b, w, h) => { x.Bounds = new Rectangle(Skin.S(a), Skin.S(b), Skin.S(w), Skin.S(h)); d.Controls.Add(x); return x; }; var bold = new Font(Font, FontStyle.Bold);
            put(new Label { Text = "Colors", Font = bold }, 16, 14, 200, 18); string[] names = { "Stone", "Trim", "Lights" }; Action show = () => { Theme.Custom.Set(string.Join(" ", c.Select(x => x.ToString("X6")))); Wear("custom"); };
            for (int i = 0; i < 3; ++i) {
                int n = i; var b = new Button { Text = names[i], AccessibleName = names[i] + " color", TextImageRelation = TextImageRelation.ImageBeforeText }; Action dot = () => { var p = new Bitmap(Skin.S(18), Skin.S(18)); using (var g = Graphics.FromImage(p)) { g.Clear(Color.FromArgb(255, Color.FromArgb(c[n]))); g.DrawRectangle(Pens.DimGray, 0, 0, p.Width - 1, p.Height - 1); } var o = b.Image; b.Image = p; if (o != null) o.Dispose(); }; dot();
                b.Click += (s, e) => { using (var q = new ColorDialog { FullOpen = true, Color = Color.FromArgb(255, Color.FromArgb(c[n])) }) if (q.ShowDialog(d) == DialogResult.OK) { c[n] = q.Color.ToArgb() & 0xFFFFFF; dot(); show(); } }; put(b, 16 + 148 * i, 36, 140, 32);
            }
            bool has = Setup.OwnLogo != null; put(new Label { Text = "Logo", Font = bold }, 16, 86, 200, 18); var from = (TextBox)put(new TextBox { Name = "from", AccessibleName = "Logo picture" }, 16, 109, 330, 24); var find = (Button)put(new Button { Text = "Browse..." }, 354, 107, 100, 27);
            put(new Label { ForeColor = Color.FromArgb(106, 100, 114), Text = (has ? "Leave this empty to keep the logo you have. " : "Leave this empty for no logo. ") + "Or give a picture on this computer, or the web address of one: OwO Craft keeps a copy. PNGs can be see-through." }, 16, 138, 438, 34);
            var none_ = (CheckBox)put(new CheckBox { Name = "none", Text = "Take my logo out", Visible = has }, 16, 174, 200, 22); var bad = (Label)put(new Label { Name = "bad", ForeColor = Color.FromArgb(176, 58, 18), UseMnemonic = false }, 16, 199, 438, 18);
            var yes = (Button)put(new Button { Name = "yes", Text = "Save" }, 250, 224, 98, 28); var no = (Button)put(new Button { Text = "Cancel", DialogResult = DialogResult.Cancel }, 356, 224, 98, 28); d.AcceptButton = yes; d.CancelButton = no;
            find.Click += (s, e) => { using (var q = new OpenFileDialog { Title = "Your logo", Filter = "Pictures|*.png;*.jpg;*.jpeg;*.gif;*.bmp|All files|*.*" }) if (q.ShowDialog(d) == DialogResult.OK) from.Text = q.FileName; }; from.TextChanged += (s, e) => none_.Checked = false;
            yes.Click += (s, e) => {
                string at = from.Text.Trim(); if (at == "") { if (none_.Checked) Setup.OwnLogo = null; took = true; d.Close(); return; } yes.Enabled = false; bad.Text = "Getting the picture...";
                new Thread(() => { string wrong = ""; try { Setup.OwnLogo = Skin.Fit(Setup.GetPicture(at)); } catch (Exception x) { wrong = Setup.Say(x).Split('\n')[0]; } try { d.BeginInvoke((Action)(() => { if (wrong == "") { took = true; d.Close(); } else { yes.Enabled = true; bad.Text = wrong; } })); } catch (InvalidOperationException) { } }) { IsBackground = true }.Start();
            };
            if (Probe != null) d.Shown += (s, e) => Probe(d); d.ShowDialog(this); bold.Dispose();
        }
        if (took) { Theme.Custom.Set(string.Join(" ", c.Select(x => x.ToString("X6")))); Setup.Colors = Theme.Custom.Colors; if (Setup.OwnLogo != null && !crest.Checked) crest.Checked = true; Pick("custom"); } else { Theme.Custom.Set(old); Wear(was); }
    }
    void Wear(string id) {
        SuspendLayout(); Skin.Wear(id); bool craft = Skin.Craft; look.Text = craft ? Skin.Theme_.Ask : "Change look \u25BE"; var mid = new Point(Left + Width / 2, Top + Height / 2); Region = null; BackgroundImage = null; wearing = true; Match m = Regex.Match(Setup.Size_, @"^(\d{4})x(\d{3,4})$"); int up = craft ? Skin.Lift : 0; var most = Screen.FromPoint(mid).WorkingArea; Size z = m.Success ? new Size(Math.Max(1000, Math.Min(int.Parse(m.Groups[1].Value), Skin.L(most.Width))), Math.Max(700, Math.Min(int.Parse(m.Groups[2].Value), Skin.L(most.Height) - up - 40))) : new Size(1000, 700);
        MinimumSize = Size.Empty; WindowState = FormWindowState.Normal; FormBorderStyle = craft ? FormBorderStyle.None : FormBorderStyle.Sizable; MaximizeBox = !craft; MinimumSize = SizeFromClientSize(new Size(Skin.S(1000), Skin.S(700 + up))); ClientSize = new Size(Skin.S(z.Width), Skin.S(z.Height + up)); wearing = false; BackColor = Skin.Ink; ForeColor = Skin.Pale; shown = "?"; now.Font = go.Font = new Font(Font, FontStyle.Bold);
        foreach (var l in new[] { now, say, note, where, mind, about }) { l.BackColor = Color.Transparent; l.ForeColor = Skin.Pale; } now.ForeColor = Skin.Words; note.ForeColor = where.ForeColor = about.ForeColor = Skin.Dim; more.BackColor = Color.Transparent; more.LinkColor = craft ? Skin.C(240, 206, 130) : Color.FromArgb(0, 0, 238); more.ActiveLinkColor = craft ? Color.White : Color.Red;
        foreach (var t in new[] { game, seek }) { t.BorderStyle = BorderStyle.None; t.BackColor = Skin.Ink; t.ForeColor = Skin.Words; } foreach (var k in new[] { go, browse, none, force, renew, site, bug, tell, how, kind, check, suggest }.Concat(new[] { look }).Concat(tabs).Concat(subs)) { k.UseVisualStyleBackColor = true; k.ForeColor = SystemColors.ControlText; }
        Show_(); ResumeLayout(); if (IsHandleCreated && Visible) { var a = Screen.FromPoint(mid).WorkingArea; Location = new Point(Math.Max(a.Left, Math.Min(a.Right - Width, mid.X - Width / 2)), Math.Max(a.Top, Math.Min(a.Bottom - Height, mid.Y - Height / 2))); } Invalidate(true);
    }
    void Put(Control c, bool there, int x, int y, int w, int h) { if (there) { y += Skin.Craft ? Skin.Lift : 0; c.SetBounds(Skin.S(x), Skin.S(y), Skin.S(x + w) - Skin.S(x), Skin.S(y + h) - Skin.S(y)); } if (c.Visible != there || !IsHandleCreated) c.Visible = there; }
    void Show_() {
        bool craft = Skin.Craft, home = page == 0, list = page == 1 || page == 2, set = page == 3, busy = app.Busy; var s = app.Tails; if (app.Over) { Close(); return; }
        if (WindowState == FormWindowState.Minimized || ClientSize.Width < 1 || ClientSize.Height < 1) return;      // minimized: there is no room to draw in. Coming back draws it (OnClientSizeChanged)
        int dx = Skin.L(ClientSize.Width) - 1000, dy = Skin.L(ClientSize.Height) - 700 - (craft ? Skin.Lift : 0), side = Skin.Side(dx); string now_ = page + " " + ClientSize; SuspendLayout();
        if (shown != now_) { shown = now_; var old = Skin.Back; Skin.Page(page, ClientSize); BackgroundImageLayout = ImageLayout.None; BackgroundImage = Skin.Back; if (old != null) old.Dispose(); if (craft) { var was = Region; Region = Skin.Shape(ClientSize); if (was != null) was.Dispose(); } foreach (Control k in Controls) k.Invalidate(); }
        for (int i = 0; i < 4; ++i) { bool on = i == page; if (tabs[i].Chosen != on) { tabs[i].Chosen = on; tabs[i].Invalidate(); } if (!craft) tabs[i].BackColor = on ? Color.FromArgb(222, 208, 236) : SystemColors.Control; Put(tabs[i], true, 20 + i * 93, 54, 84, 30); } for (int i = 0; i < 2; ++i) { bool on = i == sub; if (subs[i].Chosen != on) { subs[i].Chosen = on; subs[i].Invalidate(); } if (!craft) subs[i].BackColor = on ? Color.FromArgb(222, 208, 236) : SystemColors.Control; Put(subs[i], home, 42 + i * (118 + side / 2), 158, 116 + side / 2, 28); }
        Put(less, craft, 928 + dx, 108, 22, 22); Put(shut, craft, 956 + dx, 108, 22, 22); Put(crest, craft && !Skin.Bare, 682 + dx, 109, 66, 26); Put(look, true, 752 + dx, 108, 164, 28); Put(site, true, 30, 108, 70, 28); Put(bug, true, 104, 108, 94, 28); Put(tell, true, 202, 108, 84, 28); Put(how, true, 290, 108, 26, 28); Put(renew, app.Newest != null && app.Newest.NewSetup != "", 320, 108, 72, 28); renew.Enabled = !busy;
        Put(paper, home, 42, 198, 244 + side, 358 + dy); Put(slides, home, 306 + side - Slides.Pad, 154, 670 + dx - side + 2 * Slides.Pad, 412 + dy); if (home) { Fill(); string p = app.Paper(sub); if (paper.Text != p) paper.Text = p; }
        Put(check, list, 240, 156, 138, 29); Put(suggest, list, 384, 156, 138, 29); check.Enabled = !busy; Put(kind, page == 1, 528 + dx, 156, 160, 29); Put(seek, list, 708 + dx, 162, 254, 18); kind.Text = category == "" ? "All categories" : category;
        for (int i = 0; i < 2; ++i) { var c = Skin.Column(i, dx, dy); Put(shelves[i], list, c.X + 10, 230, c.Width - 16, c.Height - 41); if (!list) continue; bool there = i == 1; string q = seek.Text.Trim().ToLowerInvariant(); shelves[i].ZipText = app.ZipFrom == "web" ? "I have it as a zip" : "From " + Path.GetFileName(app.ZipFrom) + ". Download it instead"; shelves[i].Empty = s.Problem != "" ? s.Problem : q != "" ? "Nothing here matches \"" + seek.Text.Trim() + "\"." : there ? "None of ours yet. Tick something on the left, then press the big button." : "You have them all.";
            shelves[i].Set(s.Problem != "" ? new List<Row>() : app.Rows().Where(r => r.Mod.Client == (page == 2) && r.Here.There == there && (category == "" || r.Mod.Category == category) && (q == "" || (r.Mod.Name + " " + r.Mod.Text + " " + r.Mod.By + " " + r.Mod.Category).ToLowerInvariant().Contains(q))).ToList()); }
        Put(game, set, 54, 232, 624 + dx, 18); Put(browse, set, 698 + dx, 225, 110, 31); Put(where, set, 200, 197, 500, 20); Put(betas, set, 44, 306, 700, 26); Put(still, set, 44, 368, 700, 26);  Put(none, set, 44, 431, 130, 31); Put(mind, set, 190, 438, 540, 20); Put(force, set, 752 + dx, 431, 204, 31); force.Enabled = !busy && app.CanForce; Put(about, set, 44, 473, 900, 44); game.Enabled = browse.Enabled = betas.Enabled = !busy; none.Enabled = !busy && app.Rows().Any(r => r.Can && r.Here.There && r.Here.Ours);
        bool loader = s.Problem == "" && !s.Loader; Put(now, true, 22, 601 + dy, 720 + dx, 32); Put(say, true, 22, 632 + dy, 720 + dx, 30); Put(bar, true, 22, 663 + dy, 700 + dx, 9); Put(more, loader, 22, 675 + dy, 700, 18); Put(note, !loader, 22, 675 + dy, 730, 16); Put(go, true, 756 + dx, 608 + dy, 218, 62);
        string t = app.Now(); if (now.Text != t) now.Text = t; if (say.Text != app.Say) say.Text = app.Say; if (bar.Value != app.Bar) bar.Value = app.Bar; string b = app.Button(); if (go.Text != b) go.Text = b; b = app.Plan; if (tip.GetToolTip(go) != b) tip.SetToolTip(go, b); go.Enabled = app.Ready() || app.Trouble != "" && app.Newest == null && !busy; ResumeLayout(false); Lead();
    }
#if TEST
    [DllImport("user32.dll")] static extern IntPtr GetSystemMenu(IntPtr w, bool b); [DllImport("user32.dll")] static extern uint GetMenuState(IntPtr m, uint id, uint how);
    protected override bool ShowWithoutActivation { get { return true; } }
    public static void Picture(string folder, string file, string press, string look, int page) {      // drawn off the screen, after ticking (+id, -id) or pressing (go, renew, look, again:id, none) what is asked
        bool first = press.StartsWith("first"); if (!first) Setup.Steps = true; var w = new Window(null) { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, -5000), ShowInTaskbar = false }; w.game.Text = folder; w.Wear(look); bool takes = press.StartsWith("popup:now"); string part_ = ".popup"; Probe = f => { Application.DoEvents(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(file + part_ + ".png"); } File.WriteAllText(file + part_ + ".txt", (f.Left + f.Width / 2 - w.Left - w.Width / 2) + "|" + w.go.Text + "|" + w.now.Text + "|" + f.Controls["text"].Text + "|" + w.tip.GetToolTip(w.go)); ((Button)f.Controls[takes ? "yes" : "no"]).PerformClick(); }; var asked = Probe;      // the popup, if it comes
        int tours = 0; Func<Bitmap> look_ = () => { var b = new Bitmap(w.Width, w.Height); using (var b0 = new Bitmap(w.Width, w.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) { w.DrawToBitmap(b0, new Rectangle(0, 0, w.Width, w.Height)); using (var g = Graphics.FromImage(b)) { g.DrawImage(b0, 0, 0, w.Width, w.Height); if (w.ghost != null && w.ghost.Last != null) { var o = w.PointToScreen(Point.Empty); g.DrawImage(w.ghost.Last, new Rectangle(o.X - w.Left + Skin.S(w.ghost.Corner.X), o.Y - w.Top + Skin.S(w.ghost.Corner.Y), w.ghost.Last.Width, w.ghost.Last.Height)); } } } return b; };
        w.page = page % 10; w.sub = page / 10; w.Show_(); w.Show(); w.Location = new Point(-5000, -5000); var t = DateTime.Now.AddSeconds(12);
        Action<double> wait = x => { var u = DateTime.Now.AddSeconds(x); do { Application.DoEvents(); Thread.Sleep(15); } while (DateTime.Now < u); }; while (DateTime.Now < t && !w.app.Settled) wait(.05); wait(1.2); do wait(.1); while (w.app.Busy); Probe = null; if (w.IsDisposed) return;
        foreach (string p in press.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) {
            if (p.StartsWith("popup") || p == "first") continue; if (p == "how") { w.how.PerformClick(); wait(.2); continue; } if (p.StartsWith("page:")) { w.tabs[int.Parse(p.Substring(5))].PerformClick(); wait(.1); continue; } if (p == "tour") { w.Lead(); var s = w.ghost == null ? null : w.Next() ?? new Step { Id = "nothing" }; File.AppendAllText(file + ".tour.txt", (s == null ? "off" : s.Id + "|" + s.Number + "|" + s.At.X + "," + s.At.Y + "," + s.At.Width + "," + s.At.Height + "|" + w.ghost.Visible + "|" + s.Text.Replace("\n", " ")) + "\n"); using (var b = look_()) b.Save(file + ".tour" + tours++ + ".png"); continue; } if (p == "press" || p == "press:no") { takes = p == "press"; part_ = ".ask"; Probe = asked; w.go.PerformClick(); Probe = null; do wait(.1); while (w.app.Busy); wait(.2); if (w.IsDisposed) return; continue; } if (p == "button") { File.WriteAllText(file + ".txt", w.go.Text + "|" + w.now.Text + "|" + w.tip.GetToolTip(w.go)); continue; } if (p[0] == '+' || p[0] == '-') w.app.Tick(p.Substring(1), p[0] == '+'); else if (p.StartsWith("find:")) w.seek.Text = p.Substring(5); else if (p == "go") w.app.Go(false); else if (p == "none") w.app.None(); else if (p == "force" || p == "force+copies" || p == "askforce") {      // through its window, as somebody would; "askforce" only draws that window
                Probe = f => { if (p == "askforce") { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(file + ".menu.png"); } f.Close(); return; } foreach (Control c in f.Controls) if (c is CheckBox && p != "force") ((CheckBox)c).Checked = true; foreach (Control c in f.Controls) if (c is Button && ((Button)c).DialogResult == DialogResult.OK) { ((Button)c).PerformClick(); break; } }; w.force.PerformClick(); Probe = null;
            } else if (p.StartsWith("drag:")) {      // drag:<x>,<y>,<by x>,<by y>: what Windows sends when a mouse does that; x and y from the lower right corner
                var d = p.Substring(5).Split(',').Select(int.Parse).ToArray(); var a = new Point(w.Right + d[0], w.Bottom + d[1]); Func<int, int, IntPtr> at = (x, y) => (IntPtr)((y & 0xFFFF) << 16 | x & 0xFFFF); int hit = (int)SendMessage(w.Handle, 0x84, IntPtr.Zero, at(a.X, a.Y)); uint menu = GetMenuState(GetSystemMenu(w.Handle, false), 0xF000, 0); var watch = Stopwatch.StartNew();
                if (hit >= 10 && hit <= 17) { SendMessage(w.Handle, 0xA1, (IntPtr)hit, at(a.X, a.Y)); for (int i = 1; i <= 20; ++i) { var c = w.PointToClient(new Point(a.X + d[2] * i / 20, a.Y + d[3] * i / 20)); SendMessage(w.Handle, 0x200, (IntPtr)1, at(c.X, c.Y)); } SendMessage(w.Handle, 0x202, IntPtr.Zero, IntPtr.Zero); }
                File.WriteAllText(file + ".txt", hit + "|" + w.Width + "x" + w.Height + "|" + w.Left + "|" + watch.ElapsedMilliseconds / 20 + " ms|menu " + menu.ToString("X") + "|" + Setup.Size_);
            } else if (p.StartsWith("size:")) { var z = p.Substring(5).Split('x'); w.ClientSize = new Size(Skin.S(int.Parse(z[0])), Skin.S(int.Parse(z[1]))); } else if (p.StartsWith("back:")) w.app.Back(p.Substring(5)); else if (p.StartsWith("again:")) w.app.Again(p.Substring(6)); else if (p == "min") { w.WindowState = FormWindowState.Minimized; wait(.2); try { w.Show_(); } catch (ArgumentException e) { File.WriteAllText(file + ".min.txt", e.ToString()); return; } w.app.Check(); w.app.Pictures(); wait(1); while (!w.app.Settled) wait(.05); wait(.3); File.WriteAllText(file + ".min.txt", "ok " + w.ClientSize.Width); w.WindowState = FormWindowState.Normal; wait(.5); } else if (p == "renew") w.renew.PerformClick(); else if (p == "look") w.Pick(Skin.Craft ? "simple" : "craft"); else if (p.StartsWith("look:")) w.Pick(p.Substring(5)); else if (p == "betas") { w.betas.Checked = !w.betas.Checked; while (!w.app.Settled) wait(.05); wait(1); } else if (p == "logo") w.crest.Checked = !w.crest.Checked; else if (p.StartsWith("custom:")) {      // custom:<stone>,<trim>,<lights>,<picture, or "out", or nothing>: through its window, as somebody would. "customize" only draws that window
                var v = p.Substring(7).Split(new[] { ',' }, 4); Probe = f => { var k = (int[])f.Tag; for (int i = 0; i < 3; ++i) k[i] = Convert.ToInt32(v[i], 16); if (v[3] == "out") ((CheckBox)f.Controls["none"]).Checked = true; else f.Controls["from"].Text = v[3]; ((Button)f.Controls["yes"]).PerformClick();
                    var o = new System.Windows.Forms.Timer { Interval = 60 }; o.Tick += (s, e) => { if (f.IsDisposed || !f.Visible) o.Stop(); else if (f.Controls["yes"].Enabled && f.Controls["bad"].Text != "") { o.Stop(); File.WriteAllText(file + ".txt", f.Controls["bad"].Text); f.Close(); } }; o.Start(); }; w.Customize(); Probe = null;
            } else if (p == "customize") { Probe = f => { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(file + ".menu.png"); } f.Close(); }; w.Customize(); Probe = null; } else if (p == "menu") { var m = w.Looks(); m.Items[1].Select(); m.Show(new Point(-4000, -4000)); using (var b = new Bitmap(m.Width, m.Height)) { m.DrawToBitmap(b, new Rectangle(0, 0, m.Width, m.Height)); b.Save(file + ".menu.png"); } m.Close(); }
            do wait(.1); while (w.app.Busy); wait(.2); if (w.IsDisposed) return;
        }
        using (var b0 = new Bitmap(w.Width, w.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) using (var b = new Bitmap(w.Width, w.Height)) { w.DrawToBitmap(b0, new Rectangle(0, 0, w.Width, w.Height)); using (var g = Graphics.FromImage(b)) g.DrawImage(b0, 0, 0, w.Width, w.Height); if (Skin.Craft) using (var g = Graphics.FromImage(b)) using (var q = Skin.Shape(w.ClientSize)) { g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy; g.ExcludeClip(q); g.Clear(Color.FromArgb(0, 0, 0, 0)); } b.Save(file); }
    }
#endif
    // The pictures from GitHub, newest first, or the built-in one if there are none
    void Fill() {
        string v = app.Newest == null ? "" : app.Newest.Version, k; var l = app.Banners; k = v + "|" + string.Join("|", l.Select(x => x.Id + x.Version)); if (k == slid) return; slid = k; var b = new List<Bitmap>(); var t = new List<string>();
        foreach (var x in l) try { using (var i = Image.FromStream(new MemoryStream(x.File))) if (i.Width <= 4000 && i.Height <= 4000) { b.Add(new Bitmap(i)); t.Add(x.Text); } } catch (Exception) { } if (b.Count == 0) { b.Add(Skin.Banner(v)); t.Add("OwO Tails " + v + ", now available"); } slides.Set(b, t);
    }
}
