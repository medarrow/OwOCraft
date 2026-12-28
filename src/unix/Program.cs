// OwOCraft for Mac and Linux. The work is done by the same code as on Windows (Mods.cs, Core.cs, Worgen.cs); the window is a page in the browser, given out by this
// program itself. Only this computer can reach it (127.0.0.1), and only with the secret in the address, which is new every time. It ends when the page is closed.
//   OwOCraft                                   opens the page
//   OwOCraft /quiet ...                              without it, see App.Quiet
//   OwOCraft /page [game folder]               the same, but only says the address
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;

[assembly: AssemblyTitle("OwO Craft")]
[assembly: AssemblyProduct("OwO Craft")]
[assembly: AssemblyVersion(Setup.Four)]

static class Program {
    static readonly object Key = new object(); static Theme theme = Theme.Of(Setup.Look_); static bool basic = Setup.Look_ == "simple"; static string Look { get { return basic ? "simple" : theme.Id; } } static int made; static string Worn { get { return Look == "custom" ? "custom" + made : Look; } } static readonly App app = new App(); static string secret = ""; static int change, pages; static DateTime alone = DateTime.Now;
    static void Changed() { lock (Key) { ++change; Monitor.PulseAll(Key); } }

    // ---- what the page shows. The words are the same as in the Windows program
    static byte[] View() {
        var rows = app.Rows(); string now = app.Now(), go = app.Button(), a = app.Paper(0), b_ = app.Paper(1); var gone = app.Leaving();
        lock (app) using (var m = new MemoryStream()) {
            using (var j = new Utf8JsonWriter(m)) {
                j.WriteStartObject(); foreach (var x in new Dictionary<string, string> { { "theme", Worn }, { "game", app.Game }, { "now", now }, { "say", app.Say }, { "go", go }, { "news", a }, { "installed", b_ }, { "mine", Setup.Mine }, { "feedback", Setup.Feedback }, { "newest", app.Newest == null ? "" : app.Newest.Version }, { "renew", app.Newest == null ? "" : app.Newest.NewSetup }, { "problem", app.Tails.Problem }, { "force", app.CanForce ? app.ForceText : "" }, { "copies", app.CopiesText }, { "renewText", App.RenewText }, { "wrong", app.Wrong }, { "plan", app.Plan }, { "planText", app.AskText }, { "zip", app.ZipFrom == "web" ? "" : Path.GetFileName(app.ZipFrom) } }) j.WriteString(x.Key, x.Value);
                foreach (var x in new Dictionary<string, bool> { { "busy", app.Busy }, { "later", app.Later }, { "asks", app.Asks }, { "first", !Setup.Steps }, { "can", app.Ready() || app.Trouble != "" && app.Newest == null && !app.Busy }, { "betas", Setup.Betas }, { "still", Setup.Still }, { "logo", Setup.Logo }, { "loader", app.Tails.Problem == "" && !app.Tails.Loader }, { "voices", app.Tails.Worgen } }) j.WriteBoolean(x.Key, x.Value); j.WriteNumber("bar", app.Bar);
                j.WriteStartArray("banners"); foreach (var b in app.Banners) { j.WriteStartArray(); j.WriteStringValue(b.Id); j.WriteStringValue(b.Text); j.WriteEndArray(); } j.WriteEndArray(); j.WriteStartArray("leaving"); foreach (var r in gone) j.WriteStringValue(r.Mod.Id); j.WriteEndArray(); j.WriteStartArray("mods");
                foreach (var r in rows) {
                    j.WriteStartObject(); foreach (var x in new Dictionary<string, string> { { "id", r.Mod.Id }, { "name", r.Mod.Name }, { "by", r.Mod.By }, { "text", r.Mod.Text }, { "category", r.Mod.Category }, { "meta", r.Meta }, { "lack", r.Lack }, { "ask", r.Take ? App.TakeText(r) : "" }, { "back", r.Here.Back }, { "url", "https://github.com/" + r.Mod.Repo } }) j.WriteString(x.Key, x.Value);
                    foreach (var x in new Dictionary<string, bool> { { "client", r.Mod.Client }, { "there", r.Here.There }, { "ours", r.Here.Ours }, { "want", r.Want }, { "given", r.Given }, { "can", r.Can }, { "take", r.Take }, { "update", r.Update }, { "good", r.Here.There && r.Status.StartsWith("Up to date") } }) j.WriteBoolean(x.Key, x.Value); j.WriteEndObject();
                }
                j.WriteEndArray(); j.WriteEndObject();
            }
            return m.ToArray();
        }
    }
    static void Do(Dictionary<string, string> q) {      // what its buttons do
        string a = q.ContainsKey("do") ? q["do"] : "", v = q.ContainsKey("value") ? q["value"] : ""; if (a == "steps") { Setup.Steps = true; return; } if (app.Busy) return;
        if (a == "game") { v = v.Trim(); app.Choose(v.Length > 1 ? v.TrimEnd('/') : v); } else if (a == "look") app.Look(); else if (a == "theme") { theme = Theme.Of(v); basic = v == "simple"; Setup.Look_ = Look; Changed(); } else if (a == "custom") { if (Theme.Custom.Set(v)) { theme = Theme.Custom; basic = false; ++made; Setup.Colors = theme.Colors; Setup.Look_ = Look; Changed(); } } else if (a == "logo") { Setup.Logo = v == "1"; Changed(); } else if (a == "still") { Setup.Still = v == "1"; Changed(); } else if (a == "betas") { Setup.Betas = v == "1"; app.Check(); app.Pictures(); }
        else if (a == "tick" && v.Length > 1) app.Tick(v.Substring(1), v[0] == '+'); else if (a == "again") app.Again(v); else if (a == "back") app.Back(v); else if (a == "check") { app.Check(); app.Pictures(); } else if (a == "folder") { string f = app.Where(v); if (Directory.Exists(f)) Open(f); } else if (a == "none") app.None(); else if (a == "force") app.Force(v == "copies"); else if (a == "zip") { app.ZipFrom = v == "" ? "web" : v; if (v != "") app.Tick("worgen", true); Changed(); } else if (a == "renew") app.Renew(); else if (a == "rename") app.Rename(); else if (a == "later") { app.Later = true; Changed(); } else if (a == "go") app.Go(v == "all");
    }
    // The folders in a folder, for Browse, and its zips if asked. The game is what it looks for
    static byte[] List(string dir, bool zips) {
        if (dir == "" || !Directory.Exists(dir)) dir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); dir = Path.GetFullPath(dir); var d = new List<string>(); var f = new List<string>(); string bad = "";
        try { foreach (string x in Directory.GetDirectories(dir)) d.Add(Path.GetFileName(x)); if (zips) foreach (string x in Directory.GetFiles(dir)) if (x.ToLowerInvariant().EndsWith(".zip")) f.Add(Path.GetFileName(x)); } catch (Exception) { bad = "This folder can't be opened."; }
        using (var m = new MemoryStream()) { using (var j = new Utf8JsonWriter(m)) { j.WriteStartObject(); j.WriteString("dir", dir); j.WriteString("up", Path.GetDirectoryName(dir) ?? ""); j.WriteString("bar", Path.DirectorySeparatorChar.ToString()); j.WriteString("bad", bad); j.WriteBoolean("game", bad == "" && File.Exists(Setup.In(dir, "WoW.exe"))); foreach (var l in new[] { d, f }) { j.WriteStartArray(l == d ? "dirs" : "files"); foreach (string x in l.OrderBy(x => x.StartsWith(".")).ThenBy(x => x, StringComparer.OrdinalIgnoreCase)) j.WriteStringValue(x); j.WriteEndArray(); } j.WriteEndObject(); } return m.ToArray(); }
    }

    // ---- the little web server
    static byte[] File_(string name) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); } }
    static byte[] Page() {      // in the colours of the look that is chosen, with the list of all of them
        Func<string, string, int[], string> one = (id, name, dots) => "<button role=\"menuitemradio\" data-theme=\"" + id + "\" aria-checked=\"" + (id == Look ? "true" : "false") + "\">" + string.Concat(dots.Select(d => "<i style=\"background:rgb(" + (d >> 16) + " " + (d >> 8 & 255) + " " + (d & 255) + ")\"></i>")) + name + "</button>";
        string p = theme.Page(Encoding.UTF8.GetString(File_("page.html"))), list = string.Concat(Theme.All.Where(t => t.Id != "custom").Select(t => one(t.Id, t.Name, t.Dots))) + one("simple", "Basic", new[] { 0xFFFFFF, 0xDCDCE0, 0x4A345C }) + one("custom", Theme.Custom.Name, Theme.Custom.Dots);
        bool has = Setup.OwnLogo != null; string[] c = Theme.Custom.Colors.ToLowerInvariant().Split(' '); for (int i = 0; i < 3; ++i) p = p.Replace("value=\"c" + i + "\"", "value=\"#" + c[i] + "\""); if (has) p = p.Replace("<label id=\"outRow\" hidden>", "<label id=\"outRow\">").Replace("Leave this empty for no logo.", "Leave this empty to keep the logo you have.");
        return Encoding.UTF8.GetBytes(p.Replace("<!--themes-->", list).Replace("<!--ask-->", basic ? "Change look" : theme.Ask).Replace("data-now=\"\"", "data-now=\"" + Worn + "\"").Replace("<body>", basic ? "<body class=\"basic\">" : theme.NoLogo || Look == "custom" && !has ? "<body class=\"bare\">" : "<body>"));
    }
    static byte[] Art(string name) {      // the theme's own, or the usual one in its colours
        if (name == "logo.png" && Look == "custom") { byte[] mine = Setup.OwnLogo; if (mine != null) return mine; }
        string own = name.Replace(".png", "-" + theme.Id + ".png"); byte[] b = File_(Assembly.GetExecutingAssembly().GetManifestResourceInfo(own) != null ? own : name); return name == "logo.png" ? b : theme.Png(b);
    }
    static void Send(Stream s, string status, string type, byte[] b) {
        byte[] h = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Type: " + type + "\r\nContent-Length: " + b.Length + "\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\nContent-Security-Policy: default-src 'self' 'unsafe-inline'; frame-ancestors 'none'\r\nConnection: close\r\n\r\n");
        s.Write(h, 0, h.Length); s.Write(b, 0, b.Length); s.Flush();
    }
    static Dictionary<string, string> Fields(string q) { var d = new Dictionary<string, string>(); foreach (string p in q.Split('&')) { int i = p.IndexOf('='); if (i > 0) d[WebUtility.UrlDecode(p.Substring(0, i))] = WebUtility.UrlDecode(p.Substring(i + 1)); } return d; }
    static void Answer(TcpClient c, int port) {
        using (c) try {
            c.ReceiveTimeout = c.SendTimeout = 10000; c.NoDelay = true; var s = c.GetStream(); var head = new StringBuilder(); int b; while (head.Length < 16384 && (b = s.ReadByte()) >= 0) { head.Append((char)b); if (b == '\n' && head.Length > 3 && head.ToString(head.Length - 4, 4) == "\r\n\r\n") break; }
            string[] l = head.ToString().Split(new[] { "\r\n" }, StringSplitOptions.None), r = l[0].Split(' '); if (r.Length < 3) return; Func<string, string> field = n => l.Skip(1).Where(x => x.StartsWith(n + ":", StringComparison.OrdinalIgnoreCase)).Select(x => x.Substring(n.Length + 1).Trim()).FirstOrDefault() ?? "";
            byte[] none = new byte[0]; string own = "127.0.0.1:" + port, origin = field("Origin"), start = "/" + secret + "/";
            if (field("Host") != own || origin != "" && origin != "http://" + own || !r[1].StartsWith(start, StringComparison.Ordinal)) { Send(s, "403 Forbidden", "text/plain", none); return; }      // another site, or somebody guessing
            string path = r[1].Substring(start.Length), query = ""; int i = path.IndexOf('?'); if (i >= 0) { query = path.Substring(i + 1); path = path.Substring(0, i); }
            if (r[0] == "POST" && (path == "do" || path == "getlogo" || path == "mylogo")) {
                int n; if (!int.TryParse(field("Content-Length"), out n) || n < 0 || n > (path == "mylogo" ? 2000000 : 20000)) { Send(s, "400 Bad Request", "text/plain", none); return; } var body = new byte[n]; int at = 0; for (int k; at < n && (k = s.Read(body, at, n - at)) > 0; ) at += k; if (at < n) return;
                if (path == "getlogo") { byte[] f; try { string from = Encoding.UTF8.GetString(body); if (!Regex.IsMatch(from.Trim(), "^https?://", RegexOptions.IgnoreCase)) throw new Problem("An address starts with https://"); f = Setup.GetPicture(from); } catch (Exception e) { Send(s, "400 Bad Request", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(Setup.Say(e).Split('\n')[0])); return; } Send(s, "200 OK", "application/octet-stream", f); return; }      // the page itself can't read pictures of other sites
                if (path == "mylogo") { bool png = n > 8 && body[0] == 0x89 && body[1] == 'P' && body[2] == 'N' && body[3] == 'G'; if (n > 0 && !png) { Send(s, "400 Bad Request", "text/plain", none); return; } try { Setup.OwnLogo = n == 0 ? null : body; } catch (Exception e) { Send(s, "500 Internal Server Error", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(Setup.Say(e).Split('\n')[0])); return; } if (n > 0) Setup.Logo = true; Send(s, "200 OK", "text/plain", none); return; }      // already the right size, see page.html
                Do(Fields(Encoding.UTF8.GetString(body, 0, at))); Send(s, "200 OK", "application/json", View());
            }
            else if (r[0] != "GET") Send(s, "405 Method Not Allowed", "text/plain", none);
            else if (path == "") Send(s, "200 OK", "text/html; charset=utf-8", Page()); else if (Regex.IsMatch(path, "^(dark|ring|foot|bar|cracks|tab|logo)\\.png$")) Send(s, "200 OK", "image/png", Art(path)); else if (path == "hero.jpg") Send(s, "200 OK", "image/jpeg", File_(path));
            else if (path.StartsWith("banner")) { var p = app.Banners.FirstOrDefault(x => x.Id == path.Substring(6)); byte[] f = p == null ? null : p.File; if (f == null) Send(s, "404 Not Found", "text/plain", none); else Send(s, "200 OK", f[0] == 0xFF ? "image/jpeg" : "image/png", f); }
            else if (path == "list") { var q = Fields(query); Send(s, "200 OK", "application/json", List(q.ContainsKey("dir") ? q["dir"] : "", q.ContainsKey("zip"))); }
            else if (path == "events") {      // stays open: every change goes to the page, and when it closes this program knows the page is gone
                byte[] h = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\nCache-Control: no-store\r\nConnection: close\r\n\r\nretry: 700\n\n"); s.Write(h, 0, h.Length); lock (Key) ++pages; int seen = -1;
                try { for (;;) { bool news; lock (Key) { if (change == seen) Monitor.Wait(Key, 2000); news = change != seen; seen = change; } byte[] v = news ? Encoding.UTF8.GetBytes("data: " + Encoding.UTF8.GetString(View()) + "\n\n") : Encoding.ASCII.GetBytes(": here\n\n"); s.Write(v, 0, v.Length); s.Flush(); if (app.Over && !app.Busy) return; Thread.Sleep(60); } } finally { lock (Key) { --pages; alone = DateTime.Now; } }
            }
            else Send(s, "404 Not Found", "text/plain", none);
        } catch (IOException) { } catch (SocketException) { } catch (ObjectDisposedException) { }
    }
    static void Open(string url) {
        try { var p = new ProcessStartInfo(OperatingSystem.IsMacOS() ? "/usr/bin/open" : "xdg-open", url) { UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true }; Process.Start(p); } catch (Exception) { }
    }
    static int Serve(string chosen, int port, string key, bool open) {
        secret = key != "" ? key : Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant(); TcpListener t = null;
        for (int i = 0; ; ++i) try { t = new TcpListener(IPAddress.Loopback, port); t.Start(); break; } catch (SocketException) { if (i > 40) { port = 0; key = ""; } if (i > 45) throw; Thread.Sleep(250); }      // after an update the old one may need a moment to let go
        port = ((IPEndPoint)t.LocalEndpoint).Port; Setup.Again = new[] { port.ToString(), secret }; string url = "http://127.0.0.1:" + port + "/" + secret + "/";
        Console.WriteLine("OwO Craft " + Setup.Mine + "\n\nIt opens in your browser. If it doesn't, open this address yourself:\n  " + url + "\n\nIt ends when you close that page, or with Ctrl+C here."); Console.Out.Flush();
        new Thread(() => { for (;;) { TcpClient c; try { c = t.AcceptTcpClient(); } catch (Exception) { return; } new Thread(() => Answer(c, port)) { IsBackground = true }.Start(); } }) { IsBackground = true }.Start();
        app.Changed += Changed; if (key == "" && open) Open(url);
        new Thread(() => { string g = chosen ?? Setup.Find(); if (app.Game == "") app.Choose(g); if (g == "") app.Look(); if (key != "") app.Say = "This program is now version " + Setup.Mine + "."; app.Check(); app.Pictures(); Setup.Tidy(); }) { IsBackground = true }.Start();
        alone = DateTime.Now.AddMinutes(5); for (;;) { Thread.Sleep(200); lock (Key) if (!app.Busy && (app.Over || pages == 0 && (DateTime.Now - alone).TotalSeconds > 8)) break; }      // reloading the page takes a moment too
        if (app.Over) Thread.Sleep(300); t.Stop(); return 0;
    }

    static int Main(string[] a) {
        if (a.Length >= 3 && a[0] == "/quiet") return App.Quiet(a);
        int port; if (a.Length == 4 && a[0] == "/updated" && int.TryParse(a[2], out port) && Regex.IsMatch(a[3], "^[0-9a-f]{32}$")) return Serve(a[1], port, a[3], false);      // the page that is open finds this one at the same address
        bool page = a.Length > 0 && a[0] == "/page"; return Serve(page && a.Length > 1 ? a[1] : null, 0, "", !page);
    }
}
