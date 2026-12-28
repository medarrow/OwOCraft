// The RavenCraft launcher can keep a mod at the version it was added with: as a fixed release, or because it looks for the name of that very zip in all releases, the old ones too. Then a click on "reinstall" or "update" puts the old one back over a newer one.
// This finds such an entry for a mod of ours in the launcher's settings, and takes it out after asking. Only that entry: every other byte of the file stays as it is.
// Those settings can have somebody's GitHub token in them. Nothing of them is shown, sent or written anywhere else; the copy from before stays beside them.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

class Pin { public string Id, Tag; public Mod Mod; }

static class Launcher {
    static string Settings { get {
#if TEST
        return Environment.GetEnvironmentVariable("OWO_SETUP_LAUNCHER") ?? "";      // never the real ones
#else
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RavenLaunch", "settings.json");
#endif
    } }
    static readonly Encoding Utf = new UTF8Encoding(false, true);
    static T Of<T>(Dictionary<string, object> d, string k) where T : class { object o; return d != null && d.TryGetValue(k, out o) ? o as T : null; }
    static string Full(string p) { try { return Path.GetFullPath(p).TrimEnd('\\', '/').ToLowerInvariant(); } catch (Exception) { return ""; } }

    public static List<Pin> Pins(string game, IEnumerable<Mod> mods) {      // a file that isn't as expected has none
        try { return File.Exists(Settings) ? Read(Utf.GetString(File.ReadAllBytes(Settings)), game, mods) : new List<Pin>(); } catch (Exception) { return new List<Pin>(); }
    }
    static List<Pin> Read(string text, string game, IEnumerable<Mod> mods) {
        var all = new List<Pin>(); var top = Json.Read(text) as Dictionary<string, object>; string at = Of<string>(top, "game_path"); if (at == null || game == "" || Full(at) != Full(game)) return all;
        foreach (var m in (Of<List<object>>(top, "user_mods") ?? new List<object>()).OfType<Dictionary<string, object>>()) {
            var from = Of<Dictionary<string, object>>(m, "source"); string id = Of<string>(m, "id"), url = Of<string>(from, "url") ?? ""; object on; if (id == null) continue; string type = Of<string>(from, "type"), repo, tag;
            var wanted = Of<Dictionary<string, object>>(top, "desired_mods"); if (wanted != null && wanted.TryGetValue(id, out on) && false.Equals(on)) continue;      // not ticked there: it doesn't touch it
            Match u = Regex.Match(url, @"^https://github\.com/([^/]+/[^/]+)/releases/download/([^/]+)/"), z = Regex.Match(Of<string>(from, "asset_contains") ?? "", @"\d+\.\d+(\.\d+)?(-beta\d+)?"); string part = Of<string>(from, "asset_contains") ?? ""; var tails = mods.FirstOrDefault(x => x.Id == "tails");
            if (type == "github_release" && u.Success) { repo = u.Groups[1].Value; tag = Regex.Replace(Uri.UnescapeDataString(u.Groups[2].Value), @"^v(?=\d)", ""); } else if (type == "github_release_latest" && z.Success) { repo = Of<string>(from, "repo") ?? ""; tag = z.Value; }
            else if (type == "github_release_latest" && tails != null && tails.Repo.Equals(Of<string>(from, "repo") ?? "", StringComparison.OrdinalIgnoreCase) && Lost(part, tails)) { repo = tails.Repo; tag = "an old version"; } else continue;
            var ours = mods.FirstOrDefault(x => x.Repo.Equals(repo, StringComparison.OrdinalIgnoreCase)); if (ours != null) all.Add(new Pin { Id = id, Mod = ours, Tag = tag });
        }
        return all;
    }
    // A name without a version, such as OwOTails.zip, which only 0.6.0 had. "steady" in mods.json is the zip that every release has under the same name, once there is one
    static bool Lost(string part, Mod tails) { Func<string, bool> has = name => name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0; return part != "" && !has("OwOTails-0.0.0.zip") && !has(tails.Steady); }
    public static bool Open { get {      // it writes its settings when it closes, over anything done here
#if TEST
        string t = Environment.GetEnvironmentVariable("OWO_SETUP_LAUNCHER_OPEN"); if (t != null) return File.Exists(t);
#endif
        return Process.GetProcesses().Any(p => { using (p) try { return Regex.IsMatch(p.ProcessName, "^(icha|raven).{0,3}launch", RegexOptions.IgnoreCase); } catch (InvalidOperationException) { return false; } });
    } }
    public static void Loose(string game, List<Pin> pins, IEnumerable<Mod> mods) {
        if (Open) throw new Problem("The RavenCraft launcher is still open."); string f = Settings, t = f + ".owocraft.new", text = Utf.GetString(File.ReadAllBytes(f)), now = text;
        foreach (var p in pins) {
            now = Json.Without(now, "user_mods", x => Of<string>(x as Dictionary<string, object>, "id") == p.Id, null); now = Json.Without(now, "user_set_mods", x => p.Id.Equals(x), null);
            foreach (string k in new[] { "desired_mods", "installed_mods" }) now = Json.Without(now, k, null, p.Id);
        }
        var a = (Dictionary<string, object>)Json.Read(text); var b = (Dictionary<string, object>)Json.Read(now);      // still whole, and really gone
        if (!a.Keys.SequenceEqual(b.Keys) || Read(now, game, mods).Any(x => pins.Any(p => p.Id == x.Id))) throw new Problem("The launcher's settings aren't as expected, so nothing was changed.");
        try { File.WriteAllBytes(t, Utf.GetBytes(now)); File.Replace(t, f, f + ".before-owocraft"); } finally { File.Delete(t); }
    }
}
