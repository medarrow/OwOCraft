// The mods OwO Craft looks after: the list on GitHub (docs/mods.json), what is in the game folder, and installing, updating and removing them.
// Mods are never part of this program: they come from their own pages on GitHub with ordinary links, without an account or token.
//   An addon follows its newest release, or its branch if it has no releases. A DLL is only taken with the version and fingerprint in the list.
//   What was installed here is written down in OwOCraft.txt in the game folder. A folder that somebody else put there is left alone until you say so, a link always.
//   A working copy (a folder with .git in it) can be taken over too, but is never deleted: it moves to OwOCraft.backup and stays there.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// ---- just enough JSON: objects are dictionaries, lists are lists, numbers double
static class Json {
    public static object Read(string s) { int i = 0; object o = Value(s, ref i, 0); Skip(s, ref i); if (i != s.Length) throw new FormatException(); return o; }
    // The same text without the items of a list, or the entry of an object, in one of its members. The rest stays as it was written
    public static string Without(string s, string member, Func<object, bool> item, string entry) {
        for (;;) {
            int i = 0, from = -1; Skip(s, ref i); if (s[i] != '{') throw new FormatException(); ++i;
            for (;;) { Skip(s, ref i); if (s[i] == '}') break; if (s[i] == ',') { ++i; continue; } string k = Text(s, ref i); Skip(s, ref i); if (s[i++] != ':') throw new FormatException(); Skip(s, ref i); if (k == member) { from = i; break; } Value(s, ref i, 1); }
            if (from < 0 || s[from] != (item != null ? '[' : '{')) return s; i = from + 1; char end = item != null ? ']' : '}'; var at = new List<int[]>(); int hit = -1;
            for (;;) { Skip(s, ref i); if (s[i] == end) break; if (s[i] == ',') { ++i; continue; } int a = i; string k = null; if (item == null) { k = Text(s, ref i); Skip(s, ref i); ++i; } object v = Value(s, ref i, 2); if (hit < 0 && (item != null ? item(v) : k == entry)) hit = at.Count; at.Add(new[] { a, i }); }
            if (hit < 0) return s; s = hit + 1 < at.Count ? s.Remove(at[hit][0], at[hit + 1][0] - at[hit][0]) : hit > 0 ? s.Remove(at[hit - 1][1], at[hit][1] - at[hit - 1][1]) : s.Remove(at[0][0], at[0][1] - at[0][0]);
        }
    }
    static void Skip(string s, ref int i) { while (i < s.Length && " \t\r\n\uFEFF".IndexOf(s[i]) >= 0) ++i; }
    static object Value(string s, ref int i, int deep) {
        Skip(s, ref i); if (i >= s.Length || deep > 20) throw new FormatException(); char c = s[i];
        if (c == '{') { var d = new Dictionary<string, object>(); ++i; Skip(s, ref i); if (s[i] == '}') { ++i; return d; } for (;;) { Skip(s, ref i); string k = Text(s, ref i); Skip(s, ref i); if (s[i++] != ':') throw new FormatException(); d[k] = Value(s, ref i, deep + 1); Skip(s, ref i); c = s[i++]; if (c == '}') return d; if (c != ',') throw new FormatException(); } }
        if (c == '[') { var l = new List<object>(); ++i; Skip(s, ref i); if (s[i] == ']') { ++i; return l; } for (;;) { l.Add(Value(s, ref i, deep + 1)); Skip(s, ref i); c = s[i++]; if (c == ']') return l; if (c != ',') throw new FormatException(); } }
        if (c == '"') return Text(s, ref i); foreach (var w in new[] { new { t = "true", v = (object)true }, new { t = "false", v = (object)false }, new { t = "null", v = (object)null } }) if (string.CompareOrdinal(s, i, w.t, 0, w.t.Length) == 0) { i += w.t.Length; return w.v; }
        int a = i; while (i < s.Length && "+-.0123456789eE".IndexOf(s[i]) >= 0) ++i; return double.Parse(s.Substring(a, i - a), CultureInfo.InvariantCulture);
    }
    static string Text(string s, ref int i) {
        if (s[i] != '"') throw new FormatException(); var b = new StringBuilder(); for (++i; s[i] != '"'; ++i) { if (s[i] != '\\') { b.Append(s[i]); continue; } char c = s[++i]; if (c == 'u') { b.Append((char)int.Parse(s.Substring(i + 1, 4), NumberStyles.HexNumber)); i += 4; } else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c == 'b' ? '\b' : c == 'f' ? '\f' : c); } ++i; return b.ToString();
    }
}

class Need { public string Name, File, Url; }
class Part { public string Name, Asset, Print; }      // a file that goes next to WoW.exe: from the zip, or a file of its own on the release page
class Mod {
    public string Id, Name, Kind, Category, Text, By, Repo, Branch = "", Asset = "", Tag = "", Steady = ""; public bool Ticked; public List<string> Folders = new List<string>(), Needs = new List<string>(); public List<Part> Files = new List<Part>();
    public bool Client { get { return Kind == "client"; } } public bool Own { get { return Id == "tails" || Id == "worgen"; } }      // OwO Tails and its worgen have code of their own (Core.cs, Worgen.cs)
    public string Page { get { return Web.Hub + Repo; } }
}
class Here { public bool There, Ours, Copy; public string Token = "", Shown = "", Locked = "", Back = ""; public List<string> Missing = new List<string>(); }      // what is in the game folder. Copy: a working copy, with .git in it. Locked: why it is left alone. Back: the version from before the last update, if it is still there

static class Catalog {
    static string S(Dictionary<string, object> d, string k) { object o; return d.TryGetValue(k, out o) && o is string ? (string)o : ""; }
    static IEnumerable<object> L(Dictionary<string, object> d, string k) { object o; return d.TryGetValue(k, out o) && o is List<object> ? (List<object>)o : new List<object>(); }
    static readonly Regex Name = new Regex(@"^[A-Za-z0-9_!][A-Za-z0-9_ .!+-]{0,60}$"), Repo = new Regex(@"^[A-Za-z0-9-]{1,40}/[A-Za-z0-9_.-]{1,100}$"), Dll = new Regex(@"^[A-Za-z0-9_-]{1,40}\.dll$");
    // Every name in it ends up in a path or an address, so anything unusual is passed over
    public static List<Mod> Read(string text, out Dictionary<string, Need> needs) {
        var all = new List<Mod>(); needs = new Dictionary<string, Need>(); Dictionary<string, object> top; try { top = (Dictionary<string, object>)Json.Read(text); } catch (Exception) { return all; }
        object o; if (top.TryGetValue("needs", out o) && o is Dictionary<string, object>) foreach (var n in (Dictionary<string, object>)o) { var d = n.Value as Dictionary<string, object>; if (d != null && Dll.IsMatch(S(d, "file")) && S(d, "url").StartsWith("https://github.com/")) needs[n.Key] = new Need { Name = n.Key, File = S(d, "file"), Url = S(d, "url") }; }
        foreach (var x in L(top, "mods").OfType<Dictionary<string, object>>()) {
            var m = new Mod { Id = S(x, "id"), Name = S(x, "name"), Kind = S(x, "kind"), Category = S(x, "category"), Text = S(x, "text"), By = S(x, "by"), Repo = S(x, "repo"), Branch = S(x, "branch"), Asset = S(x, "asset"), Tag = S(x, "tag"), Steady = S(x, "steady"), Ticked = x.ContainsKey("ticked") && true.Equals(x["ticked"]) };
            m.Folders = L(x, "folders").OfType<string>().ToList(); m.Needs = L(x, "needs").OfType<string>().ToList(); foreach (var f in L(x, "files").OfType<Dictionary<string, object>>()) m.Files.Add(new Part { Name = S(f, "name"), Asset = S(f, "asset"), Print = S(f, "sha256").ToLowerInvariant() });
            bool good = Regex.IsMatch(m.Id, "^[a-z0-9-]{1,40}$") && m.Name != "" && (m.Kind == "addon" || m.Kind == "client") && Repo.IsMatch(m.Repo) && all.All(y => y.Id != m.Id) && m.Folders.All(f => Name.IsMatch(f) && !f.EndsWith(".") && !f.StartsWith("Blizzard_", StringComparison.OrdinalIgnoreCase)) && m.Files.All(f => Dll.IsMatch(f.Name) && Regex.IsMatch(f.Print, "^[0-9a-f]{64}$") && Regex.IsMatch(f.Asset, @"^[\w.-]{0,80}$"))
                && Regex.IsMatch(m.Branch, @"^[\w.-]{0,60}$") && Regex.IsMatch(m.Asset, @"^[\w.{}-]{0,80}$") && Regex.IsMatch(m.Tag, @"^[\w.-]{0,60}$");
            if (good && !m.Own) good = m.Folders.Count + m.Files.Count > 0 && (m.Branch != "" || m.Asset != "" || m.Folders.Count == 0) && (m.Kind == "client" ? m.Tag != "" : m.Files.Count == 0);      // DLLs only with a fixed version
            if (good) all.Add(m);
        }
        return all;
    }

    // ---- the newest version of a mod: the tag of its newest release, or the last change of its branch as git itself asks for it
    public static string Newest(Mod m) {
        if (m.Tag != "") return m.Tag; if (m.Branch == "") return Web.LatestTag(m.Page);
        string t = Encoding.ASCII.GetString(Web.Get(m.Page + ".git/info/refs?service=git-upload-pack", null)); Match f = Regex.Match(t, "([0-9a-f]{40}) refs/heads/" + Regex.Escape(m.Branch) + "\n"); return f.Success ? f.Groups[1].Value : "";
    }
    static string Zip(Mod m, string token) { string v = Regex.Replace(token, "^v(?=\\d)", ""); return m.Branch != "" ? m.Page + "/archive/" + token + ".zip" : m.Page + "/releases/download/" + token + "/" + m.Asset.Replace("{tag}", token).Replace("{v}", v); }

    // ---- what is in the game folder
    static string Notes(string game) { return Setup.In(game, "OwOCraft.txt"); }
    public static Dictionary<string, string[]> Record(string game) { var d = new Dictionary<string, string[]>(); string f = Notes(game); if (File.Exists(f)) foreach (string l in File.ReadAllLines(f)) { var p = l.Split('|'); if (p.Length == 3 && p[0] != "" && l[0] != '#') d[p[0]] = p; } return d; }
    static void Write(string game, string id, string token, string shown) {
        var d = Record(game); if (token == null) d.Remove(id); else d[id] = new[] { id, token, shown }; string f = Notes(game); if (d.Count == 0) { File.Delete(f); return; }
        File.WriteAllText(f + ".new", "# What OwO Craft installed here: mod|version|as shown. Delete this file and it won't update or remove them any more.\r\n" + string.Concat(d.Values.OrderBy(x => x[0]).Select(x => string.Join("|", x) + "\r\n"))); if (File.Exists(f)) File.Replace(f + ".new", f, null); else File.Move(f + ".new", f);
    }
    static string Kept(string game) { return Path.Combine(game, "OwOCraft.backup"); } static bool Has(string path) { return File.Exists(path) || Directory.Exists(path); }
    static string Addon(string game, string name) { return Setup.In(game, "Interface\\AddOns\\" + name); }
    static string TocVersion(string folder, string name) {
        try { string t = Setup.In(folder, name + ".toc"); if (!File.Exists(t)) t = Directory.GetFiles(folder, "*.toc").FirstOrDefault(); if (t == null) return ""; Match m = Regex.Match(File.ReadAllText(t), @"(?im)^##\s*Version\s*:\s*([^\r\n]{1,40}?)\s*$"); return m.Success && m.Groups[1].Value.IndexOf('@') < 0 ? m.Groups[1].Value.Replace("|", "") : ""; } catch (Exception) { return ""; }
    }
    static string Print(byte[] b) { using (var h = SHA256.Create()) return string.Concat(h.ComputeHash(b).Select(x => x.ToString("x2"))); }
    static bool Git(string folder) { return Directory.Exists(Path.Combine(folder, ".git")) || File.Exists(Path.Combine(folder, ".git")); }
    static bool Link(string folder) { return (File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0; }
    public static Here Look(string game, Mod m, State tails, Dictionary<string, string[]> record, Dictionary<string, Need> needs) {
        var h = new Here(); foreach (string n in m.Needs) if (!n.Split('|').Any(x => { Need k; return x == "tails" ? tails.Version != "" : !needs.TryGetValue(x, out k) || File.Exists(Setup.In(game, k.File)) && Setup.Listed(game, k.File); })) h.Missing.Add(n.Replace("|", " or ").Replace("tails", "OwO Tails"));
        if (m.Id == "tails") { h.There = tails.Version != ""; h.Ours = true; h.Token = h.Shown = tails.Version; return h; } if (m.Id == "worgen") { h.There = tails.Worgen; h.Ours = true; return h; }
        var folders = m.Folders.Select(f => Addon(game, f)).Where(Directory.Exists).ToList(); var files = m.Files.Where(f => File.Exists(Setup.In(game, f.Name))).ToList(); h.There = folders.Count + files.Count > 0; if (!h.There) return h;
        string[] r; if (record.TryGetValue(m.Id + "~", out r) && m.Folders.Concat(m.Files.Select(f => f.Name)).All(n => Has(Path.Combine(Kept(game), n)))) h.Back = r[2] == "" ? "the one before" : r[2]; h.Copy = folders.Any(Git); h.Ours = record.TryGetValue(m.Id, out r) && !h.Copy; if (h.Ours) { h.Token = r[1]; h.Shown = r[2]; } else h.Shown = folders.Count > 0 ? TocVersion(folders[0], m.Folders[0]) : "";
        if (h.Ours && (folders.Count < m.Folders.Count || files.Any(f => !Setup.Listed(game, f.Name)) || files.Count < m.Files.Count)) h.Token = "?";      // something of it is gone: put it back
        if (folders.Any(Link)) h.Locked = "a link, left alone";
        else if (!h.Ours && !h.Copy && files.Count == m.Files.Count && m.Files.Count > 0 && files.All(f => Print(File.ReadAllBytes(Setup.In(game, f.Name))) == f.Print)) { h.Shown = m.Tag.TrimStart('v'); if (m.Folders.Count == 0 && files.All(f => Setup.Listed(game, f.Name))) { h.Ours = true; h.Token = m.Tag; } }      // the very same file: no need to ask
        return h;
    }

    // ---- folders with another name than their .toc, such as RollFor-main: the game doesn't load those. Only addons of ours, and only if it is clear what it should be. Pairs: how it is called, how it should be
    public static List<string[]> Misnamed(string game, IEnumerable<Mod> mods) {
        var all = new List<string[]>(); string root = Setup.In(game, "Interface\\AddOns"); if (game == "" || !Directory.Exists(root)) return all; var ours = mods.SelectMany(m => m.Id == "tails" ? new List<string> { "OwOTails" } : m.Folders).Distinct().ToList();
        foreach (string f in Directory.GetDirectories(root)) try {
            if (Link(f)) continue; string name = Path.GetFileName(f); var tocs = Directory.GetFiles(f).Where(x => x.EndsWith(".toc", StringComparison.OrdinalIgnoreCase)).Select(x => Regex.Replace(Path.GetFileNameWithoutExtension(x), "_(Turtle|ClassicAPI)$", "", RegexOptions.IgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            string to = tocs.Count == 1 ? ours.FirstOrDefault(x => x.Equals(tocs[0], StringComparison.OrdinalIgnoreCase)) : null; if (to != null && !to.Equals(name, StringComparison.OrdinalIgnoreCase) && !Has(Addon(game, to))) all.Add(new[] { name, to });
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return all.Where(x => all.Count(y => y[1] == x[1]) == 1).OrderBy(x => x[1]).ToList();      // two that want the same name: nobody knows which one
    }
    public static void Rename(string game, string[] pair) { if (Has(Addon(game, pair[1]))) throw new Problem("There is a folder " + pair[1] + " already."); Shift(Path.Combine(Setup.In(game, "Interface\\AddOns"), pair[0]), Path.Combine(Setup.In(game, "Interface\\AddOns"), pair[1])); }

    // ---- installing. Everything is fetched, checked and unpacked beside the game first; then it changes places with what was there. If anything fails, that comes back
    static bool Junk(string p) { return p.Split('/').Any(x => x.StartsWith(".git") || x == ".vscode" || x == "__MACOSX" || x == ".DS_Store"); }
    static bool Safe(string p) { return p.Split('/').All(x => x != "" && x != "." && x != ".." && x.IndexOfAny(new[] { ':', '\\', '*', '?', '"', '<', '>', '|' }) < 0 && !x.EndsWith(".") && !x.EndsWith(" ") && x.All(c => c >= ' ')); }
    public static string Install(string game, Mod m, string token, Dictionary<string, Need> needs, Action<int, string> step, bool take = false) {      // take: also in place of a working copy
        Setup.Good(game); if (m.Client) Setup.Closed(game); var now = Look(game, m, Setup.Look(game), Record(game), needs); if (now.Locked != "") throw new Problem(m.Name + " is " + now.Locked + "."); if (now.Copy && !take) throw new Problem(m.Name + " is a working copy, left alone."); if (token == "") throw new Problem("Can't find out the newest version of " + m.Name + ".");
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase); if (m.Folders.Count > 0 || m.Files.Any(f => f.Asset == "")) files = Web.Unzip(Web.Get(Zip(m, token), (got, all) => step(all > 0 ? (int)(got * 85 / all) : 10, string.Format("Downloading {0}: {1:0.0} MB", m.Name, got / 1e6))));
        step(88, "Unpacking " + m.Name + "..."); string tmp = Path.Combine(game, "OwOCraft.tmp"), kept = Kept(game); Drop(tmp); Directory.CreateDirectory(tmp); var done = new List<Action>();
        try {
            foreach (string name in m.Folders) {      // the folder in the zip with <name>.toc in it, however deep; the shallowest one
                string toc = files.Keys.Where(k => k.EndsWith("/" + name + ".toc", StringComparison.OrdinalIgnoreCase) || k.Equals(name + ".toc", StringComparison.OrdinalIgnoreCase)).OrderBy(k => k.Count(c => c == '/')).FirstOrDefault(); if (toc == null) throw new Problem("The download of " + m.Name + " isn't as expected, so nothing was changed.");
                string root = toc.Substring(0, toc.Length - name.Length - 4); foreach (var f in files.Where(k => k.Key.StartsWith(root, StringComparison.OrdinalIgnoreCase) && !k.Key.EndsWith("/"))) {
                    string p = f.Key.Substring(root.Length); if (Junk(p)) continue; if (!Safe(p)) throw new Problem("The download of " + m.Name + " has a file name that isn't allowed, so nothing was changed."); string to = Path.Combine(tmp, "new", name, p.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(to)); File.WriteAllBytes(to, f.Value);
                }
            }
            foreach (var f in m.Files) {
                byte[] b = f.Asset != "" ? Web.Get(m.Page + "/releases/download/" + token + "/" + f.Asset, null) : files.Where(k => k.Key.Equals(f.Name, StringComparison.OrdinalIgnoreCase) || k.Key.EndsWith("/" + f.Name, StringComparison.OrdinalIgnoreCase)).Select(k => k.Value).FirstOrDefault();
                if (b == null || Print(b) != f.Print) throw new Problem(f.Name + " isn't the file that belongs to " + m.Name + " " + token + ", so nothing was changed."); File.WriteAllBytes(Path.Combine(tmp, f.Name), b);
            }
            step(94, "Putting " + m.Name + " in place..."); if (m.Client) Setup.Closed(game); Directory.CreateDirectory(kept); Directory.CreateDirectory(Setup.In(game, "Interface\\AddOns")); Directory.CreateDirectory(Path.Combine(tmp, "old"));
            foreach (string name in m.Folders) {
                string to = Addon(game, name), old = Path.Combine(tmp, "old", name), fresh = Path.Combine(tmp, "new", name);
                if (Directory.Exists(to)) { if (Git(to)) { old = Path.Combine(kept, name); Clear(old); }      // straight to where it stays: the other place is emptied at the end
                    Shift(to, old); done.Add(() => Shift(old, to)); } Shift(fresh, to); done.Add(() => Directory.Delete(to, true));
            }
            foreach (var f in m.Files) {
                string to = Setup.In(game, f.Name), old = Path.Combine(tmp, "old", f.Name), fresh = Path.Combine(tmp, f.Name); if (File.Exists(to)) { Shift(to, old); done.Add(() => Shift(old, to)); } Shift(fresh, to); done.Add(() => File.Delete(to));
                bool on = Setup.Listed(game, f.Name); Setup.List(game, f.Name); if (!on) { string n = f.Name; done.Add(() => Setup.Unlist(game, n)); }
            }
            string shown = m.Folders.Count > 0 ? TocVersion(Addon(game, m.Folders[0]), m.Folders[0]) : ""; if (shown == "") shown = Regex.Replace(token, "^v(?=\\d)", ""); if (m.Branch != "" && shown == token) shown = token.Substring(0, 7); Write(game, m.Id, token, shown.Replace("|", "")); done.Clear(); if (now.There) Write(game, m.Id + "~", now.Ours ? now.Token : "", now.Shown); else Write(game, m.Id + "~", null, null);
            // what was there before is kept, one copy of each
            try { foreach (string o in Directory.GetFileSystemEntries(Path.Combine(tmp, "old"))) { string k = Path.Combine(kept, Path.GetFileName(o)); if (Directory.Exists(o)) { Clear(k); Shift(o, k); } else { File.Delete(k); Shift(o, k); } } if (!Directory.EnumerateFileSystemEntries(kept).Any()) Directory.Delete(kept); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            step(100, ""); return m.Name + " " + shown;
        } catch (Exception) { for (int i = done.Count - 1; i >= 0; --i) try { done[i](); } catch (Exception) { } throw; }
        finally { try { Drop(tmp); } catch (Exception) { } }
    }
    static void Drop(string folder) { if (Directory.Exists(folder)) Directory.Delete(folder, !Link(folder)); }
    static void Clear(string folder) {      // makes room among what is kept. A working copy may have somebody's own work in it, so it gets another name instead
        if (!Directory.Exists(folder) || Link(folder) || !Git(folder)) { Drop(folder); return; } string to = folder + " (working copy)"; for (int i = 2; Has(to); ++i) to = folder + " (working copy " + i + ")"; Shift(folder, to);
    }
    public static string Remove(string game, Mod m, Dictionary<string, Need> needs) {
        Setup.Good(game); if (m.Client) Setup.Closed(game); var now = Look(game, m, Setup.Look(game), Record(game), needs); if (now.Locked != "") throw new Problem(m.Name + " is " + now.Locked + "."); if (now.Copy) throw new Problem(m.Name + " is a working copy, left alone."); if (!now.Ours) throw new Problem("OwO Craft didn't install " + m.Name + ", so it leaves it alone.");
        foreach (var f in m.Files) { Setup.Unlist(game, f.Name); File.Delete(Setup.In(game, f.Name)); } foreach (string n in m.Folders) Drop(Addon(game, n)); Write(game, m.Id, null, null); Write(game, m.Id + "~", null, null); return m.Name;
    }
    // The version from before the last update changes places with the one that is there; again brings it back. One that wasn't ours isn't ours then either
    public static string Back(string game, Mod m, Dictionary<string, Need> needs) {
        Setup.Good(game); if (m.Client) Setup.Closed(game); var now = Look(game, m, Setup.Look(game), Record(game), needs); if (now.Locked != "") throw new Problem(m.Name + " is " + now.Locked + "."); if (now.Back == "") throw new Problem("There is no earlier version of " + m.Name + " here."); var was = Record(game)[m.Id + "~"]; var done = new List<Action>();
        try {
            foreach (string n in m.Folders.Concat(m.Files.Select(f => f.Name))) {
                string here = m.Folders.Contains(n) ? Addon(game, n) : Setup.In(game, n), old = Path.Combine(Kept(game), n), aside = old + ".tmp"; bool there = Has(here);
                Shift(old, aside); done.Add(() => Shift(aside, old)); if (there) { Shift(here, old); done.Add(() => Shift(old, here)); } Shift(aside, here); done.Add(() => Shift(here, aside));
            }
        } catch (Exception) { for (int i = done.Count - 1; i >= 0; --i) try { done[i](); } catch (Exception) { } throw; }
        Write(game, m.Id, was[1] == "" ? null : was[1], was[2]); Write(game, m.Id + "~", now.Ours ? now.Token : "", now.Shown); return m.Name + (was[2] == "" ? "" : " " + was[2]) + " is back.";
    }
    static void Shift(string from, string to) {      // a virus scanner or the like may hold on to something new for a moment, so this tries for about 2 seconds
        for (int i = 0; ; ++i) {
            try { if (Directory.Exists(from)) Directory.Move(from, to); else File.Move(from, to); return; }
            catch (IOException) { if (i == 20 || !Has(from) || Has(to)) throw; } catch (UnauthorizedAccessException) { if (i == 20 || !Has(from) || Has(to)) throw; }
            Thread.Sleep(100);
        }
    }
    public static string Where(string game, Mod m) { return m.Folders.Count > 0 && Directory.Exists(Addon(game, m.Folders[0])) ? Addon(game, m.Folders[0]) : m.Id == "worgen" ? Addon(game, "OwOTails") : game; }
}

// ---- the program itself, without a window: both the Windows one and the page for Mac and Linux show this and pass on what is clicked
class Row { public Mod Mod; public Here Here; public string Status = "", Newest = "", Meta = "", Lack = ""; public bool Want, Can, Update, Take, Warn, Given; }      // Take: there, but not from us. Given: ticked for somebody new, unless they take it out
class App {
    public string Game = "", Trouble = "", Say = "", ZipFrom = "web"; public State Tails = new State(); public Release Newest; public List<Mod> Mods = new List<Mod>(); List<Banner> usual = new List<Banner>(), early = new List<Banner>(); Release last; public bool Busy, Over; public int Bar; public event Action Changed;
    Dictionary<string, Need> needs = new Dictionary<string, Need>(); readonly Dictionary<string, Here> here = new Dictionary<string, Here>(); readonly Dictionary<string, string> newest = new Dictionary<string, string>(); readonly Dictionary<string, bool> want = new Dictionary<string, bool>(); int asked; bool list, went; List<string[]> wrong = new List<string[]>();
    void Tell() { var c = Changed; if (c != null) c(); }
    public void Choose(string g) { lock (this) { if (Busy || g == Game) return; Game = g; want.Clear(); went = false; Say = ""; Bar = 0; } Look(); }
    public void Look() {
        string g = Game; State s; var h = new Dictionary<string, Here>(); var w = new List<string[]>(); List<Mod> all; Dictionary<string, Need> n; lock (this) { all = Mods; n = needs; }
        try { s = Setup.Look(g); if (s.Problem == "") { var r = Catalog.Record(g); foreach (var m in all) h[m.Id] = Catalog.Look(g, m, s, r, n); w = Catalog.Misnamed(g, all); } } catch (Exception e) { s = new State { Problem = Setup.Say(e) }; }
        lock (this) { if (g != Game) return; Tails = s; wrong = w; here.Clear(); foreach (var x in h) here[x.Key] = x.Value; } Tell();
    }
    public string Wrong { get { lock (this) return wrong.Count == 0 ? "" : string.Join("\n", wrong.Select(x => x[0] + " \u2192 " + x[1])) + "\n\nThe game only loads an addon if its folder has the same name as the .toc file in it. OwO Craft can rename " + (wrong.Count == 1 ? "it." : "them."); } }
    public void Rename() {
        List<string[]> l; string g = Game; lock (this) l = wrong; if (l.Count == 0) return;
        Work(step => { var good = new List<string>(); var bad = new List<string>(); foreach (var x in l) try { Catalog.Rename(g, x); good.Add(x[1]); } catch (Exception e) { bad.Add(x[0] + ": " + Setup.Say(e).Split('\n')[0]); } string s = good.Count == 0 ? "" : string.Join(", ", good) + (good.Count == 1 ? " has its right name now." : " have their right names now.") + " If the game is open, restart it."; if (bad.Count > 0) throw new Problem((s + "\n" + string.Join("\n", bad)).Trim()); return s; }, false);
    }
    static void Start(Action a, bool back) { new Thread(() => a()) { IsBackground = back }.Start(); }
    public void Check() {      // everything on GitHub: OwO Tails, the list, and the newest version of each mod, a few at a time
        int me; lock (this) { Trouble = ""; Newest = null; newest.Clear(); list = false; me = ++asked; } Tell();
        Start(() => { Release r = null; string t = ""; try { r = Web.Newest(); } catch (Exception e) { t = Setup.Say(e); } lock (this) { if (me != asked) return; Newest = r; Trouble = t; if (r != null) last = r; } Tell(); }, true);
        Start(() => {
            string t = ""; try { t = Encoding.UTF8.GetString(Web.Get(Web.Craft + "mods.json", null)); } catch (Problem) { } Dictionary<string, Need> n; var l = Catalog.Read(t, out n); if (l.Count == 0) l = Catalog.Read(Setup.Builtin("mods.json"), out n);
            lock (this) { if (me != asked) return; Mods = l; needs = n; } Look(); var left = new Queue<Mod>(l.Where(m => !m.Own)); int going = 5;
            for (int i = 0; i < 5; ++i) Start(() => {
                for (;;) { Mod m; lock (left) { if (left.Count == 0) break; m = left.Dequeue(); } string v = ""; try { v = Catalog.Newest(m); } catch (Exception) { } lock (this) { if (me != asked) return; newest[m.Id] = v; } Tell(); }
                lock (left) if (--going == 0) { lock (this) if (me == asked) list = true; Tell(); }
            }, true);
        }, true);
    }
    public void Pictures() { Start(() => { var b = Web.Banners(false); lock (this) usual = b; Tell(); }, true); if (Setup.Betas) Start(() => { var b = Web.Banners(true); lock (this) early = b; Tell(); }, true); }
    public List<Banner> Banners { get { lock (this) {      // a beta's picture only with betas ticked, once that beta is out and until its release is
        if (!Setup.Betas || last == null) return usual; return early.Where(b => { string v = b.Version.Replace("-beta", " beta "); return v.Contains(" beta ") && Setup.Compare(v, last.Stable) > 0 && Setup.Compare(v, last.Version) <= 0; }).Concat(usual).ToList();
    } } }

    // ---- what the window shows
    public List<Row> Rows() { lock (this) return Mods.Select(One).ToList(); }
    // What is ticked before anybody clicks: what is there, OwO Tails, and for somebody new, with nothing of ours yet, also the ones marked "ticked" in mods.json
    bool Usual(Mod m, Here h) { return h.There || Tails.Problem == "" && here.ContainsKey(m.Id) && (m.Id == "tails" || m.Ticked && !went && !here.Values.Any(x => x.There && x.Ours)); }
    Row One(Mod m) {
        var r = new Row { Mod = m }; Here h; if (!here.TryGetValue(m.Id, out h)) h = new Here(); r.Here = h; string v; newest.TryGetValue(m.Id, out v); if (m.Id == "tails") v = Newest == null ? Trouble == "" ? null : "" : Newest.Version; r.Newest = v ?? ""; bool w;
        r.Given = !h.There && Usual(m, h); r.Want = want.TryGetValue(m.Id, out w) ? w : Usual(m, h); r.Can = !Busy && Tails.Problem == "" && h.Locked == ""; r.Take = h.There && !h.Ours && h.Locked == "";
        string s = Regex.Replace(h.Shown, "^v(?=\\d)", ""), n = r.Newest.Length == 40 ? "" : Regex.Replace(r.Newest, "^v(?=\\d)", "");
        if (h.Locked != "") r.Status = "Yours: " + h.Locked; else if (h.Copy) r.Status = "Yours: a working copy" + (s == "" ? "" : " \u00B7 " + s); else if (!h.There) r.Status = "Not installed"; else if (m.Id == "worgen") { r.Update = Tails.OldWorgen || Tails.SmallFurs; r.Status = Tails.OldWorgen ? "Update with Running Wild" : r.Update ? "Update with larger furs" : "Installed"; }
        else if (m.Id == "tails") { bool old = Newest != null && (Tails.Version == "?" || Setup.Compare(Tails.Version, Newest.Version) < 0); r.Update = old || Newest != null && !Tails.Listed; r.Status = !Tails.Listed ? "Switched off in dlls.txt" : old ? "Update to " + Newest.Version : (Tails.Version == "?" ? "Old version" : (Newest != null && !Tails.Beta && Tails.Version == Newest.Version ? "Up to date \u00B7 " : "") + Tails.Version); }
        else if (r.Take) r.Status = "Installed elsewhere" + (s == "" ? "" : " \u00B7 " + s); else if (v == null) r.Status = "Checking... \u00B7 " + s; else if (v == "") r.Status = "Can't check \u00B7 " + s;
        else if (h.Token != v) { r.Update = true; r.Status = h.Token == "?" ? "Something is missing" : "Update" + (n == "" ? "" : " to " + n); } else r.Status = "Up to date \u00B7 " + s;
        var lack = h.Missing; if (lack.Contains("OwO Tails") && Mods.Any(x => x.Id == "tails" && One(x).Want)) lack = lack.Where(x => x != "OwO Tails").ToList(); r.Warn = lack.Count > 0; r.Lack = r.Warn ? "Needs " + string.Join(" and ", lack) : "";      // not if it comes along
        r.Meta = h.There ? r.Status : m.Category + (n == "" ? "" : " \u00B7 " + n); return r;
    }
    public bool Settled { get { lock (this) return (Newest != null || Trouble != "") && list; } }
    public string Paper(int sub) {      // the text on the home page; # starts a heading, ! a small line, * a smaller heading with a number after |
        lock (this) {
            var t = new StringBuilder(); if (sub == 0) { if (Newest != null) foreach (var n in Newest.News.Where((x, i) => i == 0 || Tails.Version != "" && Tails.Version != "?" && Setup.Number(x.Key) > Setup.Number(Tails.Version))) t.Append("#OwO Tails ").Append(n.Key).Append('\n').Append(string.Join("\n", n.Value)).Append("\n\n"); return t.ToString().Trim(); }
            if (Tails.Problem != "") return Tails.Problem; foreach (bool client in new[] { true, false }) {      // by category, like the official launcher
                var l = Mods.Select(One).Where(r => r.Here.There && r.Mod.Client == client).ToList(); t.Append(client ? "#Client mods" : "#Addons").Append("\n!").Append(l.Count == 0 ? "None of ours yet" : l.Count + " installed").Append("\n");
                foreach (var c in l.GroupBy(r => r.Mod.Category).OrderBy(c => c.Key)) t.Append("*").Append(c.Key).Append("|").Append(c.Count() == 1 ? "1 mod" : c.Count() + " mods").Append("\n").Append(string.Join("\n", c.Select(r => r.Mod.Name + (r.Update ? " (" + char.ToLower(r.Status[0]) + r.Status.Substring(1) + ")" : "")))).Append("\n"); t.Append("\n");
            }
            return t + "#Loaded by\n" + (Tails.Loader ? "VanillaFixes" : "VanillaFixes is missing") + "\n\n#This program\nOwO Craft " + Setup.Mine;
        }
    }
    public void None() { lock (this) foreach (var r in Mods.Select(One)) if (r.Can && r.Here.There && r.Here.Ours) want[r.Mod.Id] = false; else if (r.Given) want[r.Mod.Id] = false; else want.Remove(r.Mod.Id); Tell(); }      // everything of ours out, once the big button is pressed
    // Without a window: /quiet status|install|worgen|noworgen|remove|removeall|betas|list <game folder> [result file], and /quiet get|take|drop|back <game folder> <result file> <mod>
    public static int Quiet(string[] a) {
        string end; int code = 0; Action<int, string> no = (n, s) => { };
        try {
            string g = a[2]; if (a[1] == "status") { var s = Setup.Look(g); end = string.Format("problem={0}|version={1}|listed={2}|loader={3}|worgen={4}|newest={5}", s.Problem, s.Version, s.Listed, s.Loader, s.Worgen, Web.Newest().Version); }
            else if (a[1] == "install") end = Setup.Install(g, Web.Newest().Version, no); else if (a[1] == "worgen") end = Setup.Worgen(g, "web", no); else if (a[1] == "noworgen") end = Setup.NoWorgen(g);
            else if (a[1] == "betas") { Setup.Betas = g == "on"; end = "ok"; } else if (a[1] == "remove" || a[1] == "removeall") end = Setup.Remove(g, a[1] == "removeall");
            else {
                Dictionary<string, Need> n; string t0; try { t0 = Encoding.UTF8.GetString(Web.Get(Web.Craft + "mods.json", null)); } catch (Problem) { t0 = Setup.Builtin("mods.json"); } var l = Catalog.Read(t0, out n);
                if (a[1] == "list") { var t = Setup.Look(g); var r = Catalog.Record(g); end = string.Join("\n", l.Select(m => { var h = Catalog.Look(g, m, t, r, n); return m.Id + "|" + (h.There ? h.Ours ? "ours" : "theirs" : "no") + "|" + h.Token + "|" + h.Shown + "|" + h.Locked + "|" + string.Join(",", h.Missing); })); }
                else { var m = l.FirstOrDefault(x => a.Length > 4 && x.Id == a[4]); if (m == null || m.Own || a[1] != "get" && a[1] != "take" && a[1] != "drop" && a[1] != "back") throw new Problem("Not known: " + string.Join(" ", a.Skip(1))); end = a[1] == "get" || a[1] == "take" ? Catalog.Install(g, m, Catalog.Newest(m), n, no, a[1] == "take") : a[1] == "back" ? Catalog.Back(g, m, n) : Catalog.Remove(g, m, n); }
            }
        } catch (Exception e) { end = Setup.Say(e); code = 1; }
        if (a.Length > 3) File.WriteAllText(a[3], end); else Console.WriteLine(end); return code;
    }
    public Need NeedOf(string name) { lock (this) { Need n; return needs.TryGetValue(name, out n) ? n : null; } }
    List<Row> Changes() { return Mods.Select(One).Where(r => r.Can && r.Want != r.Here.There).ToList(); } List<Row> Updates() { return Mods.Select(One).Where(r => r.Can && r.Update && r.Want && !r.Take).ToList(); }
    public string Now() { lock (this) { if (Tails.Problem != "") return Tails.Problem; var c = Changes(); int u = Updates().Count; if (Newest == null && Trouble != "") return Trouble.Split('\n')[0]; if (Self) return "OwO Craft " + Newest.NewSetup + " is out. You have " + Setup.Mine + "." + (u == 0 ? "" : u == 1 ? " One of your mods has an update too." : " " + u + " of your mods have updates too."); if (c.Count == 1 && c[0].Mod.Id == "tails" && c[0].Want && Newest != null) return "OwO Tails isn't installed yet. The newest " + (Newest.Version.Contains("beta") ? "beta " : "") + "is " + Newest.Version + "."; return c.Count > 0 ? c.Count + (c.Count == 1 ? " change" : " changes") + " to apply: " + string.Join(", ", c.Select(r => (r.Want ? "+ " : "\u2212 ") + r.Mod.Name)) : Newest == null || !list ? "Looking for the newest versions..." : u > 0 ? (u == 1 ? "There is an update: " : "There are " + u + " updates: ") + string.Join(", ", Updates().Select(r => r.Mod.Name)) : "What you ticked is what is installed, and it's up to date." + (Setup.Betas && Newest != null && !Newest.Version.Contains("beta") ? " There is no newer beta right now." : ""); } }
    // A newer version of this program is on the big button too: before the updates of the mods, or after them once somebody said "Later". What is ticked always goes first
    public bool Later; bool Self { get { return Newest != null && Newest.NewSetup != "" && Changes().Count == 0 && (!Later || Updates().Count == 0); } }
    public const string RenewText = "OwO Craft updates itself and starts again. Your mods and settings stay as they are.";
    // What the big button is going to do, a line for each: for its tip, and to ask before updating
    static string Bare(string v) { return v.Length == 40 ? "" : Regex.Replace(v, "^v(?=\\d)", ""); }
    static string Line(Row r) {
        string a = r.Here.Token == "?" && r.Mod.Id != "tails" || r.Here.Shown == "?" ? "" : Bare(r.Here.Shown), b = Bare(r.Newest); if (!r.Want) return "\u2212 " + r.Mod.Name; if (r.Mod.Id == "worgen" && r.Here.There) return r.Mod.Name + (r.Status.EndsWith("Running Wild") ? ": adds Running Wild (56 MB)" : ": adds larger furs (56 MB)"); if (!r.Here.There) return "+ " + r.Mod.Name + (b == "" ? "" : " " + b);
        if (r.Mod.Id == "tails" && a == b) return r.Mod.Name + ": switched on again in dlls.txt"; if (r.Here.Token == "?" && r.Mod.Id != "tails") return r.Mod.Name + ": something is missing, put back"; return r.Mod.Name + ": " + (b == "" ? "the newest changes" : a == "" || a == b ? b : a + " \u2192 " + b);
    }
    public bool Asks { get { lock (this) return Newest != null && !Self && Changes().Count == 0 && Updates().Count > 0; } }
    public string Plan { get { lock (this) { if (Newest == null) return ""; if (Self) return "OwO Craft: " + Setup.Mine + " \u2192 " + Newest.NewSetup; var l = Changes(); if (l.Count == 0) l = Updates(); return string.Join("\n", l.Take(14).Select(Line)) + (l.Count > 14 ? "\nand " + (l.Count - 14) + " more" : ""); } } }
    public string AskText { get { lock (this) {      // OwO Tails keeps its old DLL beside it, and the worgen can be made again
        var l = Updates(); int own = l.Count(r => r.Mod.Own); return Plan + (own == l.Count ? "" : "\n\nThe versions you have now are kept in OwOCraft.backup" + (own > 0 ? ", apart from OwO Tails and its worgen." : "."));
    } } }
    public string Button() { lock (this) { var c = Changes(); if (Newest == null && Trouble != "") return "Try again"; if (Self) return "Update OwO Craft"; if (c.Count > 0) return c.All(r => r.Want) ? "Install" : c.All(r => !r.Want) ? "Remove" : "Apply changes"; return Updates().Count > 0 ? "Update all" : "Up to date"; } }
    public bool Ready() { lock (this) return !Busy && (Tails.Problem == "" || Self) && (Newest != null || Trouble != "") && Button() != "Up to date"; }
    public List<Row> Leaving() { lock (this) return Changes().Where(r => !r.Want).ToList(); }

    // ---- what clicking does. A mod that somebody else installed is only ticked again after asking: Take()
    public void Tick(string id, bool on) { lock (this) { var m = Mods.FirstOrDefault(x => x.Id == id); if (m == null || Busy) return; var r = One(m); if (!r.Can || r.Take) return; if (on == Usual(m, r.Here) && !(id == "tails" && !on)) want.Remove(id); else want[id] = on; if (id == "tails" && on) want.Remove("worgen"); if (id == "worgen" && on) want["tails"] = true; if (want.ContainsKey("tails") && want["tails"] && here.ContainsKey("tails") && here["tails"].There) want.Remove("tails"); if (id == "tails" && !on) want["worgen"] = false; } Tell(); }
    public void Work(Func<Action<int, string>, string> what, bool end) {
        lock (this) { if (Busy) return; Busy = true; Say = ""; Bar = 0; } Tell();
        Start(() => { bool ok = false; string s; try { s = what((n, x) => { lock (this) { Bar = Math.Max(0, Math.Min(100, n)); if (x != "") Say = x; } Tell(); }); ok = true; } catch (Exception e) { s = Setup.Say(e); } Look(); lock (this) { Busy = false; Bar = ok ? 100 : 0; Say = s; if (ok && end) Over = true; } Tell(); }, false);      // looks first: or the button says Install for a moment more
    }
    public void Go(bool forgetTails) {      // the big button
        List<Row> jobs; lock (this) { if (Newest == null) { if (Trouble != "") Check(); return; } if (!Ready()) return; jobs = Self ? null : Changes(); if (jobs != null) { foreach (var r in jobs) want[r.Mod.Id] = r.Want; went = true; if (jobs.Count == 0) jobs = Updates(); } } if (jobs == null) Renew(); else Do(jobs, forgetTails);
    }
    public void Back(string id) { Row r; Dictionary<string, Need> n; string g = Game; lock (this) { var m = Mods.FirstOrDefault(x => x.Id == id); if (m == null) return; r = One(m); n = needs; if (!r.Can || r.Here.Back == "") return; } Work(step => Catalog.Back(g, r.Mod, n) + (r.Mod.Client ? "" : " If the game is open, type /reload."), false); }
    public string Where(string id) { lock (this) { var m = Mods.FirstOrDefault(x => x.Id == id); return m == null ? "" : Catalog.Where(Game, m); } }
    public void Again(string id) { Row r; lock (this) { var m = Mods.FirstOrDefault(x => x.Id == id); if (m == null || Newest == null && id == "tails") return; r = One(m); if (!r.Can) return; r.Want = true; } Do(new List<Row> { r }, false); }      // the round arrow: install once more, or take it over
    // Force update: all of the list that is there, once more and whoever installed it. Working copies only if asked, links never; the worgen only if there is something new in it
    List<Row> Forced(bool copies) { return Mods.Select(One).Where(r => r.Can && r.Here.There && (r.Mod.Id != "worgen" || r.Update) && (copies || !r.Here.Copy) && (r.Mod.Id != "tails" || Newest != null)).ToList(); }
    public int Copies { get { lock (this) return Forced(true).Count(r => r.Here.Copy); } } public bool CanForce { get { lock (this) return Forced(true).Count > 0; } }
    public string ForceText { get { lock (this) {
        var l = Forced(false); int c = Copies; string s = l.Count == 0 ? "All the mods of the list that you have are working copies: folders with .git in them." : "This installs the newest version of " + (l.Count == 1 ? "" : l.Count + " mods: ") + string.Join(", ", l.Take(8).Select(r => r.Mod.Name)) + (l.Count > 8 ? " and " + (l.Count - 8) + " more" : "") + ".";
        return s + " OwO Craft keeps what it installs up to date from then on." + "\n\nWhat you have now is kept in the folder OwOCraft.backup." + (c > 0 ? " Changes you made in a working copy are not in the new version, but OwO Craft never deletes that folder." : "");
    } } }
    public string CopiesText { get { int c = Copies; return c == 0 ? "" : c == 1 ? "Also replace my working copy" : "Also replace my " + c + " working copies"; } }
    public static string TakeText(Row r) {
        if (r.Here.Copy) return r.Mod.Name + " is a working copy: a folder with .git in it. OwO Craft can replace it with the version from its GitHub page and keep it up to date from then on. Changes you made in it are not in the new version.\n\nThe whole folder is kept in OwOCraft.backup, and OwO Craft never deletes it.";
        return r.Mod.Name + " is there already, but OwO Craft didn't install it. It can replace it with the version from its GitHub page and keep it up to date from then on.\n\nThe one you have now is kept in the folder OwOCraft.backup.";
    }
    public void Force(bool copies) { List<Row> l; lock (this) { l = Forced(copies); foreach (var r in l) r.Want = true; if (l.Count == 0 && !Busy) Say = "Nothing was changed."; } if (l.Count > 0) Do(l, false); else Tell(); }
    void Do(List<Row> jobs, bool forgetTails) {
        string g = Game; Release news = Newest; string from = ZipFrom; Dictionary<string, Need> n; lock (this) n = needs; jobs = jobs.OrderBy(r => r.Want ? r.Mod.Id == "tails" ? 1 : r.Mod.Id == "worgen" ? 3 : 2 : 0).ToList();
        if (jobs.Any(r => !r.Want && r.Mod.Id == "tails")) jobs.RemoveAll(r => !r.Want && r.Mod.Id == "worgen");      // goes with it
        Work(step => {
            var good = new List<string>(); var bad = new List<string>(); int i = 0; bool client = false, added = false; string note = "";
            foreach (var r in jobs) {
                int k = i++; Action<int, string> part = (p, x) => step((k * 100 + p) / jobs.Count, x); string id = r.Mod.Id;
                try {
                    if (!r.Want) good.Add((id == "tails" ? Setup.Remove(g, forgetTails) : id == "worgen" ? Setup.NoWorgen(g) : Catalog.Remove(g, r.Mod, n) + " is removed.").TrimEnd());
                    else { good.Add(id == "tails" ? Setup.Install(g, news.Version, part) : id == "worgen" ? Setup.Worgen(g, from, part) : Catalog.Install(g, r.Mod, r.Newest != "" ? r.Newest : Catalog.Newest(r.Mod), n, part, r.Here.Copy) + " is installed."); client |= r.Mod.Client; added |= !r.Here.There; if (r.Here.Missing.Any(x => x != "OwO Tails")) note += "\n" + r.Mod.Name + " needs " + string.Join(" and ", r.Here.Missing) + ": the RavenCraft launcher has it under Client."; }
                    lock (this) want.Remove(id);
                } catch (Exception e) { bad.Add(r.Mod.Name + ": " + Setup.Say(e).Split('\n')[0]); }
            }
            if (forgetTails) Setup.Remember(null); else if (good.Count > 0) Setup.Remember(g); if (client && !Tails.Loader) note += "\nClient mods won't load without VanillaFixes, see below."; string s = good.Count > 3 ? good.Count + " done." : string.Join(" ", good); if (bad.Count > 0) throw new Problem((s + "\n" + string.Join("\n", bad)).Trim());
            return s + (note != "" ? note : client ? "\nStart the game. It may ask once whether to load a new DLL." : added ? "\nIf the game is open, restart it to see new addons." : jobs.Any(r => r.Want) ? "\nIf the game is open, type /reload." : "");
        }, false);
    }
    public void Renew() { Release r; string g = Game; lock (this) { r = Newest; if (r == null || r.NewSetup == "") return; } Work(step => { Setup.Renew(r, g, step); return "The new version is starting..."; }, true); }
}
