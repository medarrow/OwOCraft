// OwO Tails and this program itself: what is on GitHub, what is in the game folder, and installing, removing and updating. The other mods are in Mods.cs.
// Used by the Windows program (Window.cs) and, with UNIX, by the one for Mac and Linux (unix/Program.cs).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
#if !UNIX
using System.Windows.Forms;
using Microsoft.Win32;
#endif

// ---- what is on GitHub
class Release { public string Version = "", Stable = ""; public List<KeyValuePair<string, string[]>> News = new List<KeyValuePair<string, string[]>>(); public string NewSetup = "", Print = ""; }      // NewSetup: a newer version of this program, and the fingerprint its file must have

// A picture for the home page: the version it is about, what it says, and the file
class Banner { public string Id, Version, Text; public byte[] File; }

static class Web {
#if TEST
    static readonly string Test = Environment.GetEnvironmentVariable("OWO_SETUP_TEST");      // the tests have a pretend GitHub on this computer
    public static readonly string Hub = Test + "/gh/", Craft = Test + "/craft/"; static readonly string Site = Test + "/site", Raw = Test + "/raw", Own = Test + "/own";
#else
    public const string Hub = "https://github.com/", Craft = "https://raw.githubusercontent.com/medarrow/OwOCraft/main/docs/"; const string Site = Hub + "medarrow/OwOTails", Raw = "https://raw.githubusercontent.com/medarrow/OwOTails", Own = Hub + "medarrow/OwOCraft";      // Craft: the list of mods, the pictures and the version of this program
#endif
    static HttpWebRequest Ask(string url) {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var r = (HttpWebRequest)WebRequest.Create(url); r.UserAgent = "OwOCraft"; r.Timeout = r.ReadWriteTimeout = 20000; return r;
    }
    public static byte[] Get(string url, Action<long, long> step) {
        for (int n = 1; ; ++n) try {
            using (var a = Ask(url).GetResponse()) using (var s = a.GetResponseStream()) using (var m = new MemoryStream()) {
                var b = new byte[65536]; for (int k; (k = s.Read(b, 0, b.Length)) > 0; ) { m.Write(b, 0, k); if (step != null) step(m.Length, a.ContentLength); }
                if (a.ContentLength >= 0 && m.Length != a.ContentLength) throw new IOException("it was cut off"); return m.ToArray();
            }
        } catch (Exception e) {
            if (!(e is WebException || e is IOException)) throw;
            var w = e as WebException; bool gone = w != null && w.Response is HttpWebResponse && (int)((HttpWebResponse)w.Response).StatusCode == 404;
            if (gone || n == 3) throw new Problem("The download didn't work: " + e.Message + "\nNothing was changed. Check your connection and try again.");
            Thread.Sleep(n * 1000);
        }
    }
    // Betas are called "0.7.0 beta 1", with the tag v0.7.0-beta1, and are pre-releases on GitHub, which the link to the newest release passes over
    static string Tag(string version) { return version.Replace(" beta ", "-beta"); }
    public static string LatestTag(string page) {      // the link to the newest release points to its page, betas aside
        try { var q = Ask(page + "/releases/latest"); q.AllowAutoRedirect = false; using (var a = q.GetResponse()) { Match m = Regex.Match(a.Headers["Location"] ?? "", @"/releases/tag/([\w.-]{1,60})$"); return m.Success ? m.Groups[1].Value : ""; } } catch (WebException e) { throw new Problem("Can't reach GitHub: " + e.Message); }
    }
    public static Release Newest() {
        var r = new Release(); Match l = Regex.Match(LatestTag(Site), @"^v(\d+\.\d+\.\d+)$"); if (l.Success) r.Version = l.Groups[1].Value;
        if (r.Version == "") throw new Problem("GitHub didn't say which version is the newest. Please try again later.");
        r.Stable = r.Version; if (Setup.Betas) try {      // the feed of the release page lists them too
            foreach (Match m in Regex.Matches(Encoding.UTF8.GetString(Get(Site + "/releases.atom", null)), @"/releases/tag/v(\d+\.\d+\.\d+)-beta(\d{1,4})(?=[""'<\s])")) { string v = m.Groups[1].Value + " beta " + m.Groups[2].Value; if (Setup.Compare(v, r.Version) > 0) r.Version = v; }
        } catch (Problem) { }
        try {      // nice to have: what's new, and whether this program itself is old
            string s = Encoding.UTF8.GetString(Get(Raw + "/v" + Tag(r.Version) + "/src/ui/news.lua", null)); int at = s.IndexOf("T.news = {"), end = at < 0 ? -1 : s.IndexOf("\n}", at);
            if (end > 0) foreach (Match e in Regex.Matches(s.Substring(at, end - at), "\\{\"(\\d+\\.\\d+\\.\\d+)\", \\{(.*?\"),?\\s*\\}\\}", RegexOptions.Singleline))
                r.News.Add(new KeyValuePair<string, string[]>(e.Groups[1].Value, Regex.Matches(e.Groups[2].Value, "\"((?:[^\"\\\\]|\\\\.)*)\"").Cast<Match>().Select(x => Regex.Replace(x.Groups[1].Value, @"\\(.)", "$1")).ToArray()));
        } catch (Problem) { }
        // version.txt is for every version of this program and only ever has one of two numbers, such as 1.4: 1.3 and older can't read others. newest.txt has the
        // small ones too, such as 1.4.1. So an old one goes to 1.4 first, and that one finds 1.4.1
        foreach (string file in new[] { "version.txt", "newest.txt" }) try {
            string t = Encoding.ASCII.GetString(Get(Craft + file, null)); Match v = Regex.Match(t, @"^(\d{1,4}\.\d{1,4}(?:\.\d{1,4})?)\r?\n"), f = Regex.Match(t, @"(?m)^([0-9a-f]{64}) " + Regex.Escape(Setup.File_) + @"\s*$");
            if (v.Success && f.Success && new Version(v.Groups[1].Value) > new Version(r.NewSetup != "" ? r.NewSetup : Setup.Mine)) { r.NewSetup = v.Groups[1].Value; r.Print = f.Groups[1].Value; }
        } catch (Problem) { }
        return r;
    }
    // The newer version of this program. Its fingerprint comes from the source on GitHub, the file from the release page
    public static byte[] Program(Release r, Action<int, string> step) {
        byte[] b = Get(Own + "/releases/download/v" + r.NewSetup + "/" + Setup.File_, (got, all) => step(all > 0 ? (int)(got * 90 / all) : 0, "Downloading the new version of this program..."));
        using (var h = SHA256.Create()) if (string.Concat(h.ComputeHash(b).Select(x => x.ToString("x2"))) != r.Print) throw new Problem("The new version of this program isn't the expected file, so nothing was changed. Please try again later."); return b;
    }
    // The pictures for the home page, newest first. They are on GitHub, not in this program, so new ones need no new program. docs/banners/banners.txt: name|file|description.
    // banners-beta.txt has those of the betas, such as 0.7.0-beta2: only for who wants betas
    public static List<Banner> Banners(bool betas) {
        var all = new List<Banner>(); string l; try { l = Encoding.UTF8.GetString(Get(Craft + (betas ? "banners/banners-beta.txt" : "banners/banners.txt"), null)); } catch (Problem) { return all; }
        foreach (Match m in Regex.Matches(l, @"(?m)^([\w. -]{1,40})\|([\w.-]{1,60}\.(?:jpg|png))\|([^\r\n|]{0,400})\r?$").Cast<Match>().Take(8)) try {
            byte[] b = Get(Craft + "banners/" + m.Groups[2].Value, null); bool jpg = b.Length > 100 && b[0] == 0xFF && b[1] == 0xD8, png = b.Length > 100 && b[0] == 0x89 && b[1] == 'P'; if ((jpg || png) && b.Length < 3 << 20) all.Add(new Banner { Id = (betas ? "b" : "") + all.Count, Version = m.Groups[1].Value, Text = m.Groups[3].Value, File = b });
        } catch (Problem) { }
        return all;
    }
    static readonly uint[] table = Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int i = 0; i < 8; ++i) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; return c; }).ToArray();
    static uint Crc(byte[] b) { uint c = ~0u; foreach (byte x in b) c = table[(c ^ x) & 255] ^ c >> 8; return ~c; }
    // The files of a zip, each one checked: .NET's own zip reader doesn't look at the checksums
    public static Dictionary<string, byte[]> Unzip(byte[] z) {
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase); long size = 0;
        try {
            using (var a = new ZipArchive(new MemoryStream(z))) foreach (var e in a.Entries) { size += e.Length; if (e.Length > 200 << 20 || size > 800 << 20) throw new InvalidDataException(); using (var s = e.Open()) using (var m = new MemoryStream()) { s.CopyTo(m); files[e.FullName] = m.ToArray(); } }
            var sums = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase); int end = z.Length - 22; while (end >= 0 && BitConverter.ToUInt32(z, end) != 0x06054B50) --end;      // the list at the end of the zip
            for (int n = BitConverter.ToUInt16(z, end + 10), p = BitConverter.ToInt32(z, end + 16); n > 0; --n) { int k = BitConverter.ToUInt16(z, p + 28); sums[Encoding.UTF8.GetString(z, p + 46, k)] = BitConverter.ToUInt32(z, p + 16); p += 46 + k + BitConverter.ToUInt16(z, p + 30) + BitConverter.ToUInt16(z, p + 32); }
            foreach (var f in files) { uint c; if (sums.TryGetValue(f.Key, out c) ? c != Crc(f.Value) : f.Key.All(x => x < 128)) throw new InvalidDataException(); }      // (names in an old code page can't be compared)
            return files.ToDictionary(f => f.Key.Replace('\\', '/'), f => f.Value, StringComparer.OrdinalIgnoreCase);
        } catch (Exception e) { if (e is OutOfMemoryException) throw; throw new Problem("The download is damaged, so nothing was changed. Please try again."); }
    }
    public static Dictionary<string, byte[]> Files(string version, Action<int, string> step) {      // OwO Tails
        byte[] z = Get(Site + "/releases/download/v" + Tag(version) + "/OwOTails-" + Tag(version) + ".zip", (got, all) => step(all > 0 ? (int)(got * 90 / all) : 0, string.Format("Downloading OwO Tails {0}: {1:0.0} MB", version, got / 1e6)));
        step(92, "Checking the download..."); var files = Unzip(z); byte[] d; if (!files.TryGetValue(Setup.Dll, out d) || Setup.VersionOf(d) != version) throw new Problem("The download is damaged, so nothing was changed. Please try again."); return files;
    }
}

// ---- what is in the game folder
class State {
    public string Problem = "", Version = "";      // "" not installed, "?" too old or unknown
    public bool Listed, Loader, Worgen, OldWorgen, SmallFurs; // in dlls.txt; something there that reads dlls.txt; the Cataclysm worgen; one from before Running Wild, with an OwO Tails that knows it; one without the large furs, the same
    public bool Beta { get { return Version.Contains("beta"); } }
}

static partial class Setup {
    public static string Builtin(string name) { using (var r = new StreamReader(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(name))) return r.ReadToEnd(); }
#if NEWER
    public const string Mine = "9.9";      // for the tests: a newer version of this program
#else
    public const string Mine = "1.4.3";      // or "1.4.1", see newest.txt in Newest()
#endif
    public const string Four = Mine + ".0";      // Windows wants four numbers: with a Mine of three only ".0"
    public static string Feedback { get {      // a new post on GitHub, begun already; nothing is sent until they press the button there
#if UNIX
        string on = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.OSX) ? "Mac" : "Linux";
#else
        string on = "Windows";
#endif
        return "https://github.com/medarrow/OwOCraft/issues/new?title=Feedback&body=" + Uri.EscapeDataString("What do you like? What could be better?\n\n\n\nOwO Craft " + Mine + " on " + on);
    } }
#if UNIX
    public static readonly string File_ = OperatingSystem.IsMacOS() ? "OwOCraft-mac" : "OwOCraft-linux";
#else
    public const string File_ = "OwOCraft.exe";
#endif
    public const string Dll = "OwOTails.dll", LoaderPage = "https://github.com/hannesmann/vanillafixes/releases";
#if TEST
    static readonly string Key = @"Software\OwOCraft test" + Environment.GetEnvironmentVariable("OWO_SETUP_PART");
#else
    const string Key = @"Software\OwOCraft";
#endif
    static readonly Encoding Bytes = Encoding.GetEncoding(28591);      // every byte is one character and stays what it is

    public static Version Number(string v) { Version n; return Version.TryParse(v.Split(' ')[0], out n) ? n : new Version(0, 0); }
    public static int Compare(string a, string b) {      // a release comes after its own betas
        int c = Number(a).CompareTo(Number(b)); if (c != 0) return c; Func<string, int> beta = v => { Match m = Regex.Match(v, @" beta (\d+)$"); return m.Success ? int.Parse(m.Groups[1].Value) : int.MaxValue; }; return beta(a).CompareTo(beta(b));
    }
    public static string VersionOf(byte[] dll) {      // it is in the DLL as a text of its own, and " beta 1" as another
        if (dll.Length < 1000 || dll[0] != 'M' || dll[1] != 'Z') return "?";
        string s = Bytes.GetString(dll); Match v = Regex.Match(s, "\0(\\d+\\.\\d+\\.\\d+)\0"), b = Regex.Match(s, "\0( beta \\d+)\0"); return v.Success ? v.Groups[1].Value + b.Groups[1].Value : "?";
    }
    // A path in the game folder, given with \. On Mac and Linux capitals matter, but not to the game: what is there already is taken as it is written there
    public static string In(string game, string name) {
        string at = game; foreach (string part in name.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries)) {
            string next = Path.Combine(at, part);
#if UNIX
            if (!File.Exists(next) && !Directory.Exists(next) && Directory.Exists(at)) next = Directory.EnumerateFileSystemEntries(at).FirstOrDefault(x => string.Equals(Path.GetFileName(x), part, StringComparison.OrdinalIgnoreCase)) ?? next;
#endif
            at = next;
        }
        return at;
    }
    static string Folder(string game) { return In(game, "Interface\\AddOns\\OwOTails"); }

    // ---- dlls.txt
    static bool On(string line, string dll) { return Regex.IsMatch(Bare(line), @"^\s*(?:[^#\r\n]*[\\/])?" + Regex.Escape(dll) + @"\s*$", RegexOptions.IgnoreCase); }
    static bool Off(string line, string dll) { return Regex.IsMatch(Bare(line), @"^\s*#+\s*" + Regex.Escape(dll) + @"\s*$", RegexOptions.IgnoreCase); }
    public static bool Listed(string game, string dll) { Encoding how; return Lines(game, out how).Any(x => On(x, dll)); }
    static List<string> Lines(string game, out Encoding how) {      // with their line ends
        how = Bytes; string f = In(game, "dlls.txt"); if (!File.Exists(f)) return new List<string>();
        byte[] b = File.ReadAllBytes(f); if (b.Length > 1 && b[0] == 0xFF && b[1] == 0xFE) how = Encoding.Unicode; return Regex.Matches(how.GetString(b), "[^\n]*\n|[^\n]+$").Cast<Match>().Select(m => m.Value).ToList();
    }
    static string Bare(string l) { return l.TrimStart('\uFEFF').Replace("\u00EF\u00BB\u00BF", ""); }      // without the mark some editors put at the start
    static void Write(string game, List<string> lines, Encoding how) {
        string f = In(game, "dlls.txt"), t = f + ".new"; try { File.WriteAllBytes(t, how.GetBytes(string.Concat(lines))); if (File.Exists(f)) File.Replace(t, f, null); else File.Move(t, f); } finally { File.Delete(t); }
    }
    public static void List(string game, string dll) {
        Encoding how; var l = Lines(game, out how); if (l.Any(x => On(x, dll))) return;
        int off = l.FindIndex(x => Off(x, dll));      // switched off with a #: on again, at the same place
        if (off >= 0) l[off] = new Regex("#+\\s*").Replace(l[off], "", 1);
        else { string end = l.Any(x => x.EndsWith("\r\n")) || !l.Any(x => x.EndsWith("\n")) ? "\r\n" : "\n"; if (l.Count > 0 && !l[l.Count - 1].EndsWith("\n")) l[l.Count - 1] += end; l.Add(dll + end); }
        Write(game, l, how);
    }
    public static void Unlist(string game, string dll) {
        Encoding how; var l = Lines(game, out how); int n = l.Count; bool first = n > 0 && Bare(l[0]) != l[0]; if (first && (On(l[0], dll) || Off(l[0], dll))) l[0] = l[0].Substring(0, l[0].Length - Bare(l[0]).Length);
        else first = false; if (l.RemoveAll(x => On(x, dll) || Off(x, dll)) > 0 || first) Write(game, l, how);
    }

    // ---- looking
    static bool Lacks(string model, int animation) {      // the animations are in a list of 68 bytes each, the number first. A file that can't be read lacks nothing
        try {
            using (var r = new BinaryReader(new FileStream(model, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))) {
                if (r.ReadInt32() != 0x3032444D) return false; r.BaseStream.Position = 28; int n = r.ReadInt32(), at = r.ReadInt32(); if (n < 1 || n > 2000) return false; r.BaseStream.Position = at; byte[] b = r.ReadBytes(n * 68); if (b.Length < n * 68) return false;
                for (int i = 0; i < n; ++i) if (BitConverter.ToUInt16(b, i * 68) == animation) return false; return true;
            }
        } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
    }
    public static State Look(string game) {
        var s = new State(); string exe = In(game, "WoW.exe");
        if (game == "" || !File.Exists(exe)) { s.Problem = game == "" ? "Choose your game folder first: the one with WoW.exe." : "There is no WoW.exe in that folder."; return s; }
#if UNIX
        int[] v = Number(File.ReadAllBytes(exe)); if (v != null && (v[0] != 1 || v[1] != 12)) { s.Problem = "That is a different World of Warcraft (" + v[0] + "." + v[1] + "). These mods are for the 1.12 client of RavenCraft and Turtle WoW."; return s; }
#else
        try { var v = FileVersionInfo.GetVersionInfo(exe); if (v.FileMajorPart != 0 && (v.FileMajorPart != 1 || v.FileMinorPart != 12)) { s.Problem = "That is a different World of Warcraft (" + v.FileMajorPart + "." + v.FileMinorPart + "). These mods are for the 1.12 client of RavenCraft and Turtle WoW."; return s; } } catch (FileNotFoundException) { }
#endif
        string f = In(game, Dll); if (File.Exists(f)) s.Version = VersionOf(File.ReadAllBytes(f));
        s.Listed = Listed(game, Dll); s.Loader = File.Exists(In(game, "VanillaFixes.exe")) || File.Exists(In(game, "VfPatcher.dll"));
        s.Worgen = File.Exists(In(Folder(game), "models\\Worgen_M.m2")) && File.Exists(In(Folder(game), "models\\Worgen_F.m2"));
        s.OldWorgen = s.Worgen && s.Version != "?" && Compare(s.Version, "0.7.0 beta 2") > 0 && new[] { "M", "F" }.Any(x => Lacks(In(Folder(game), "models\\Worgen_" + x + ".m2"), 618));
        s.SmallFurs = s.Worgen && s.Version != "?" && Compare(s.Version, "0.9.0 beta 1") >= 0 && new[] { "male", "female" }.Any(x => !File.Exists(In(Folder(game), "worgen\\" + x + "\\large\\skin00.blp"))); return s;
    }
#if UNIX
    static int[] Number(byte[] b) { for (int i = 0; i + 16 < b.Length; i += 4) if (b[i] == 0xBD && b[i + 1] == 0x04 && b[i + 2] == 0xEF && b[i + 3] == 0xFE && b[i + 4] == 0 && b[i + 6] == 1) return new[] { BitConverter.ToUInt16(b, i + 10), (int)BitConverter.ToUInt16(b, i + 8) }; return null; }      // the version Windows shows for a program
    static IEnumerable<string> Running() {      // the command lines of everything that runs
        if (Directory.Exists("/proc/self")) { foreach (string d in Directory.GetDirectories("/proc")) if (char.IsDigit(Path.GetFileName(d)[0])) { string c = ""; try { c = File.ReadAllText(d + "/cmdline").Replace('\0', ' '); } catch (Exception) { } yield return c; } yield break; }
        if (!File.Exists("/bin/ps")) yield break; string all; using (var p = Process.Start(new ProcessStartInfo("/bin/ps", "-axww -o command=") { RedirectStandardOutput = true, UseShellExecute = false })) { all = p.StandardOutput.ReadToEnd(); p.WaitForExit(); } foreach (string l in all.Split('\n')) yield return l;
    }
    public static void Closed(string game) { if (Running().Any(c => Regex.IsMatch(c, @"(^|[\\/])wow\.exe(\s|""|$)", RegexOptions.IgnoreCase))) throw new Problem("The game is still running. Close it, then try again."); }      // Wine doesn't lock its files
#else
    public static void Closed(string game) {      // Windows doesn't let anybody write to a program or DLL that is running
        foreach (string n in new[] { Dll, "WoW.exe" }) { string f = In(game, n); if (File.Exists(f)) try { using (new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete)) { } } catch (IOException) { throw new Problem("The game is still running. Close it, then try again."); } catch (UnauthorizedAccessException) { if (n == Dll) throw; } }
    }
#endif
    public static void Good(string game) { string p = Look(game).Problem; if (p != "") throw new Problem(p); }

    // ---- doing
    public static string Install(string game, string version, Action<int, string> step) {
        Good(game); Closed(game); var files = Web.Files(version, step); Closed(game); step(96, "Putting it in place...");
        string f = In(game, Dll), t = f + ".new", old = f + ".old"; bool had = File.Exists(f);
        try {
            File.WriteAllBytes(t, files[Dll]); if (VersionOf(File.ReadAllBytes(t)) != version) throw new IOException("The file didn't arrive on the disk in one piece.");
            if (had) { File.Delete(old); File.Replace(t, f, old); } else File.Move(t, f);
            try { List(game, Dll); } catch (Exception) { File.Delete(f); if (had) File.Move(old, f); throw; }      // all of it or nothing
        } finally { File.Delete(t); File.Delete(In(game, "dlls.txt.new")); }
        try { Directory.CreateDirectory(Folder(game)); foreach (string n in new[] { "CREDITS.md", "MinHook-LICENSE.txt" }) { string k = files.Keys.Where(x => ("/" + x).EndsWith("/" + n, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.Length).FirstOrDefault(); if (k != null) File.WriteAllBytes(Path.Combine(Folder(game), n), files[k]); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
        step(100, ""); return "OwO Tails " + version + " is installed.";
    }
    public static string Worgen(string game, string from, Action<int, string> step) { Good(game); Closed(game); return "The Cataclysm worgen is in: " + Installer.Run(from, game, step); }
    public static string NoWorgen(string game) {
        Good(game); Closed(game); string f = Folder(game); foreach (string n in new[] { "models\\Worgen_M.m2", "models\\Worgen_F.m2" }) File.Delete(In(f, n)); Drop(In(f, "worgen")); string m = In(f, "models"); if (Directory.Exists(m) && !Directory.EnumerateFileSystemEntries(m).Any()) Directory.Delete(m); return "The Cataclysm worgen is removed.";
    }
    static void Drop(string folder) { if (Directory.Exists(folder)) Directory.Delete(folder, (File.GetAttributes(folder) & FileAttributes.ReparsePoint) == 0); }      // of a link only the link
    public static string Remove(string game, bool tails) {
        Good(game); Closed(game); Unlist(game, Dll);
        foreach (string n in new[] { Dll, Dll + ".old", "OwOTails.log" }) File.Delete(In(game, n)); if (tails) File.Delete(In(game, "OwOTails.ini"));
        Drop(Folder(game)); return "OwO Tails is removed." + (tails ? "" : " Your saved tails are still there for next time.");
    }

    // ---- this program itself. Windows doesn't let anybody overwrite a program that is running, but it may be renamed: the old one steps aside and is deleted by the new one
#if UNIX
    static readonly string Me = Environment.ProcessPath;
    public static string[] Again = new string[0];      // what the new one is started with
#else
    static readonly string Me = Application.ExecutablePath;
#endif
#if UNIX
    // The parts of .NET are in the file of this program too, and are read from there when they are first used. Once another file has taken its place that goes wrong, so all of them are read before
    static void Ready() {
        var known = new HashSet<string>(); var left = new Queue<System.Reflection.Assembly>(); left.Enqueue(System.Reflection.Assembly.GetExecutingAssembly());
        while (left.Count > 0) foreach (var n in left.Dequeue().GetReferencedAssemblies()) if (known.Add(n.Name)) try { left.Enqueue(System.Reflection.Assembly.Load(n)); } catch (Exception) { }      // some are named but not in it
        using (var p = Process.GetCurrentProcess()) known.Add(p.Id.ToString());
    }
#endif
    public static void Renew(Release r, string game, Action<int, string> step) {
#if UNIX
        // A Mac runs an app straight from the downloads as a copy that can't be changed, until it is moved
        if (OperatingSystem.IsMacOS() && Me.Contains("/AppTranslocation/")) throw new Problem("Move OwO Craft to your Applications folder first (drag it there in Finder), open it from there and update again.");
#endif
        byte[] b = Web.Program(r, step); step(95, "Starting the new version..."); string t = Me + ".new", old = Me + ".old"; bool aside = false;
#if UNIX
        Ready();
#endif
        try {
            File.WriteAllBytes(t, b); File.Delete(old); File.Move(Me, old); aside = true; File.Move(t, Me);
#if UNIX
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Me, (UnixFileMode)0x1ED);      // rwxr-xr-x
            Process.Start(new ProcessStartInfo(Me, new[] { "/updated", game }.Concat(Again)) { UseShellExecute = false }).Dispose();
#else
            Process.Start(new ProcessStartInfo(Me, "/updated \"" + game.TrimEnd('\\').Replace("\"", "") + "\"") { UseShellExecute = false }).Dispose();
#endif
        } catch (Exception e) {
            if (aside) { try { File.Delete(Me); } catch (Exception) { } if (!File.Exists(Me)) File.Move(old, Me); }      // the old one is back
            try { File.Delete(t); } catch (Exception) { } throw new Problem("This program couldn't replace itself (" + e.Message.TrimEnd('.', ' ') + "). It still works as it is; you can also download the new one yourself from the release page.");
        }
    }
    public static void Tidy() { for (int i = 0; i < 20; ++i) try { File.Delete(Me + ".old"); return; } catch (Exception) { Thread.Sleep(500); } }      // the old one may need a moment to end

#if UNIX
    // ---- the game folder: where this program is, the last one used, the one in the RavenCraft launcher, or somewhere in the usual places for games and Wine
#if TEST
    static string Notes { get { return Path.Combine(Environment.GetEnvironmentVariable("OWO_SETUP_NOTES") ?? Path.GetTempPath(), "setup-folder.txt"); } }
#else
    static string Notes { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "OwOCraft", "setup-folder.txt"); } }
#endif
    static void Seek(string d, int deep, List<string> found, DateTime until) {
        if (DateTime.Now > until || found.Count > 0) return;
        try { if (File.Exists(In(d, "WoW.exe"))) { if (Look(d).Problem == "") found.Add(d); return; } if (deep > 0) foreach (string x in Directory.GetDirectories(d)) if ((File.GetAttributes(x) & FileAttributes.ReparsePoint) == 0 && Path.GetFileName(x).ToLowerInvariant() != "windows") Seek(x, deep - 1, found, until); } catch (Exception) { }
    }
    public static string Find() {
        var all = new List<string>(); for (var d = new DirectoryInfo(Path.GetDirectoryName(Me)); d != null; d = d.Parent) all.Add(d.FullName);
        try { all.Add(File.ReadAllText(Notes).Trim()); } catch (Exception) { }
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (string s in new[] { ".local/share/RavenLaunch", ".config/RavenLaunch", "Library/Application Support/RavenLaunch" }) try { Match m = Regex.Match(File.ReadAllText(Path.Combine(home, s, "settings.json")), "\"game_path\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\""); if (m.Success) all.Add(Regex.Replace(m.Groups[1].Value, @"\\(.)", "$1")); } catch (Exception) { }
        foreach (string g in all) try { if (g != "" && Look(g).Problem == "") return g; } catch (Exception) { }
        var found = new List<string>(); var until = DateTime.Now.AddSeconds(4);      // not in Documents, Desktop or Downloads: a Mac would ask for permission
        foreach (string s in new[] { "RavenCraft", "Games", "games", "TurtleWoW", ".wine/drive_c", "Library/Application Support/CrossOver/Bottles", "Library/Containers/com.isaacmarovitz.Whisky/Bottles", ".local/share/lutris", ".local/share/bottles/bottles", ".var/app/com.usebottles.bottles/data/bottles/bottles", ".steam/steam/steamapps/compatdata" }) Seek(Path.Combine(home, s), 6, found, until);
        return found.FirstOrDefault() ?? "";
    }
    static string StillNote { get { return Path.Combine(Path.GetDirectoryName(Notes), "setup-still.txt"); } }
    public static bool Still { get { return File.Exists(StillNote); } set { try { if (value) { Directory.CreateDirectory(Path.GetDirectoryName(Notes)); File.WriteAllText(StillNote, "on"); } else File.Delete(StillNote); } catch (Exception) { } } }
    static string LookNote { get { return Path.Combine(Path.GetDirectoryName(Notes), "setup-look.txt"); } }
    public static string Look_ { get { try { return File.ReadAllText(LookNote).Trim(); } catch (Exception) { return ""; } } set { try { Directory.CreateDirectory(Path.GetDirectoryName(Notes)); File.WriteAllText(LookNote, value); } catch (Exception) { } } }      // the theme, see Themes.cs
    static string ColorNote { get { return Path.Combine(Path.GetDirectoryName(Notes), "setup-colors.txt"); } }
    public static string Colors { get { try { return File.ReadAllText(ColorNote).Trim(); } catch (Exception) { return ""; } } set { try { Directory.CreateDirectory(Path.GetDirectoryName(Notes)); File.WriteAllText(ColorNote, value); } catch (Exception) { } } }      // of the custom look
    static string OwnFile { get { return Path.Combine(Path.GetDirectoryName(Notes), "setup-logo.png"); } }
    static string LogoNote { get { return Path.Combine(Path.GetDirectoryName(Notes), "setup-nologo.txt"); } }
    public static bool Logo { get { return !File.Exists(LogoNote); } set { try { if (!value) { Directory.CreateDirectory(Path.GetDirectoryName(Notes)); File.WriteAllText(LogoNote, "on"); } else File.Delete(LogoNote); } catch (Exception) { } } }
    static string StepsNote { get { return Path.Combine(Path.GetDirectoryName(Notes), "setup-steps.txt"); } }
    public static bool Steps { get { return File.Exists(StepsNote) || File.Exists(Notes); } set { try { Directory.CreateDirectory(Path.GetDirectoryName(Notes)); File.WriteAllText(StepsNote, "on"); } catch (Exception) { } } }      // the install steps were shown, or somebody has installed something already
    static string BetaNote { get { return Path.Combine(Path.GetDirectoryName(Notes), "setup-betas.txt"); } }
    public static bool Betas { get { return File.Exists(BetaNote); } set { try { if (value) { Directory.CreateDirectory(Path.GetDirectoryName(Notes)); File.WriteAllText(BetaNote, "on"); } else File.Delete(BetaNote); } catch (Exception) { } } }
    public static void Remember(string game) { try { if (game == null) { File.Delete(Notes); File.Delete(BetaNote); File.Delete(StillNote); File.Delete(LookNote); File.Delete(LogoNote); File.Delete(ColorNote); File.Delete(StepsNote); OwnLogo = null; } else { Directory.CreateDirectory(Path.GetDirectoryName(Notes)); File.WriteAllText(Notes, game); } } catch (Exception) { } }

#else
    // ---- the game folder: where this program is, the last one used, the one in the RavenCraft launcher, or a usual place
    public static string Find() {
        var all = new List<string>(); for (var d = new DirectoryInfo(Application.StartupPath); d != null; d = d.Parent) all.Add(d.FullName);
        try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) if (k != null) all.Add(k.GetValue("Game") as string); } catch (Exception) { }
        try { Match m = Regex.Match(File.ReadAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RavenLaunch\\settings.json")), "\"game_path\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\""); if (m.Success) all.Add(Regex.Replace(m.Groups[1].Value, @"\\(.)", "$1").Replace('/', '\\')); } catch (Exception) { }
        try { foreach (var d in DriveInfo.GetDrives()) if (d.DriveType == DriveType.Fixed) foreach (string n in new[] { "", "Games\\" }) foreach (string g in new[] { "RavenCraft", "TurtleWoW", "Turtle WoW" }) all.Add(d.Name + n + g); } catch (Exception) { }
        foreach (string g in all) try { if (!string.IsNullOrEmpty(g) && Look(g).Problem == "") return g; } catch (Exception) { } return "";
    }
    static bool Is(string name) { try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k != null && k.GetValue(name) as string == "on"; } catch (Exception) { return false; } }
    static void Is(string name, bool on) { try { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(name, on ? "on" : "off"); } catch (Exception) { } }
    public static bool Betas { get { return Is("Betas"); } set { Is("Betas", value); } }      // offer betas too
    public static bool Logo { get { return !Is("NoLogo"); } set { Is("NoLogo", !value); } }
    public static bool Still { get { return Is("Still"); } set { Is("Still", value); } }      // no moving pictures
    public static bool Steps { get { if (Is("Steps")) return true; try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k != null && k.GetValue("Game") != null; } catch (Exception) { return false; } } set { Is("Steps", value); } }      // the install steps were shown, or somebody has installed something already
    public static string Size_ {      // of the window, when it was last changed
        get { try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k == null ? "" : k.GetValue("Size") as string ?? ""; } catch (Exception) { return ""; } }
        set { try { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Size", value); } catch (Exception) { } }
    }
    public static string Look_ {      // which look: "simple", or OwO Craft
        get { try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k == null ? "" : k.GetValue("Look") as string ?? ""; } catch (Exception) { return ""; } }
        set { try { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Look", value); } catch (Exception) { } }
    }
    public static string Colors {      // of the custom look
        get { try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k == null ? "" : k.GetValue("Colors") as string ?? ""; } catch (Exception) { return ""; } }
        set { try { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Colors", value); } catch (Exception) { } }
    }
    static string OwnFile { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Path.GetFileName(Key), "logo.png"); } }
    public static void Remember(string game) { try { if (game == null) { OwnLogo = null; Registry.CurrentUser.DeleteSubKeyTree(Key, false); } else using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Game", game); } catch (Exception) { } }

#endif
    public static byte[] OwnLogo {      // the logo of the custom look: a copy, already the right size, so it stays when the picture it came from is gone. null: none
        get { try { return File.Exists(OwnFile) ? File.ReadAllBytes(OwnFile) : null; } catch (Exception) { return null; } }
        set { if (value != null) { Directory.CreateDirectory(Path.GetDirectoryName(OwnFile)); File.WriteAllBytes(OwnFile, value); return; } try { File.Delete(OwnFile); var d = Path.GetDirectoryName(OwnFile); if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch (Exception) { } }
    }
    public static byte[] GetPicture(string from) {      // from this computer or from the web
        from = from.Trim().Trim('"'); const string big = "That picture is too big. It can be up to 20 MB."; const int most = 20 << 20;
        if (!Regex.IsMatch(from, "^https?://", RegexOptions.IgnoreCase)) { if (!File.Exists(from)) throw new Problem("I can't find that picture. Give its place on this computer, or an address that starts with https://"); if (new FileInfo(from).Length > most) throw new Problem(big); return File.ReadAllBytes(from); }
        Uri u; if (!Uri.TryCreate(from, UriKind.Absolute, out u)) throw new Problem("That address isn't right."); try { return Web.Get(u.AbsoluteUri, (n, all) => { if (n > most || all > most) throw new Problem(big); }); } catch (Problem e) { if (e.Message == big) throw; throw new Problem("I can't get that picture. Check the address and your connection."); }
    }
    public static string Say(Exception e) {
        if (e is Problem) return e.Message;
        #if UNIX
        if (e is UnauthorizedAccessException) return "I'm not allowed to write in that folder. Check that it belongs to you, and that dlls.txt and the mods aren't read-only.";
#endif
        if (e is UnauthorizedAccessException) return "Windows doesn't let me write there. Right-click this program and choose \"Run as administrator\", and check that dlls.txt and the mods aren't read-only.";
        if (e is IOException) return e.Message + "\nIs the game still running? Close it and try again."; return "That didn't work: " + e.Message;
    }
}
