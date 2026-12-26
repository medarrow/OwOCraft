// The themes of OwO Craft. Everything is drawn in one set of colours: grey stone, gold trim, green lights. A theme says what those three become; how light or dark a colour is stays the same,
// so words are as easy to read as before. Its logo and the pattern in the dark stone are pictures of its own: logo-<id>.png and dark-<id>.png, if there are any.
using System;
using System.Collections.Generic;
using System.IO;

class Theme {
    public string Id, Name, Ask = "Change look"; public bool NoLogo; public int Back;      // behind the page on Mac and Linux
    int stone, trim, light; double much, lift = 1;
    public static readonly Theme[] All = {
        new Theme { Id = "craft", Name = "OwO Craft" },
        new Theme { Id = "mishi", Name = "Mishi", Ask = "Change spots", stone = 0x8E6A80, trim = 0xCC7CC8, light = 0x5ADC78, Back = 0x4A2C4C, much = .85, lift = 1.12 },      // snow leopard: mauve fur, violet hair, green eyes
        new Theme { Id = "luna", Name = "Luna", Ask = "Change coat", NoLogo = true, stone = 0x70768C, trim = 0xE4506A, light = 0xFF5470, Back = 0x3A1822, much = .7, lift = 1 },             // silver, crimson, moonlight; only colors, no logo
        new Theme { Id = "owo", Name = "OwO", Ask = "OwO what's this?", stone = 0x7C68BC, trim = 0xF08CC4, light = 0x6EE6DC, Back = 0x4E3078, much = .85, lift = 1.3 },         // pink, teal and violet
        new Theme { Id = "custom", Name = "Custom...", stone = 0x5E7CA8, trim = 0xE8C070, light = 0x70D0FF, Back = 0x24344C, much = .85, lift = 1.12 } };      // colors and logo of your own; these until some are picked
    public static Theme Custom { get { return Of("custom"); } } static bool read;
    public string Colors { get { return stone.ToString("X6") + " " + trim.ToString("X6") + " " + light.ToString("X6"); } }
    public bool Set(string colors) {      // three colors: stone, trim and lights. A darker or lighter stone also makes the stone darker or lighter
        var m = System.Text.RegularExpressions.Regex.Match(colors ?? "", "^([0-9A-Fa-f]{6}) ([0-9A-Fa-f]{6}) ([0-9A-Fa-f]{6})$"); if (!m.Success) return false; Func<int, int> n = i => Convert.ToInt32(m.Groups[i].Value, 16);
        stone = n(1); trim = n(2); light = n(3); lift = Math.Max(.8, Math.Min(1.35, .75 + Bright(stone >> 16 & 255, stone >> 8 & 255, stone & 255) / 255 * .8)); Back = Mix(0x3A2A44, stone, .85, 1); return true;
    }
    public int[] Dots { get { return much == 0 ? new[] { 0x5C5D63, 0xDEB058, 0x8ECC42 } : new[] { stone, trim, light }; } }      // to show it in the list
    public static Theme Of(string id) { if (!read) { read = true; Custom.Set(Setup.Colors); } foreach (var t in All) if (t.Id == id) return t; return All[0]; }
    static double Bright(double r, double g, double b) { return .299 * r + .587 * g + .114 * b; }
    static int Mix(int c, int to, double much, double lift) {      // c in the shade of "to", as bright as it was
        double r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255, y = Math.Min(255, Bright(r, g, b) * lift), R = to >> 16 & 255, G = to >> 8 & 255, B = to & 255; if (R + G + B < 3) R = G = B = 1; double k = y / Bright(R, G, B); R *= k; G *= k; B *= k; double top = Math.Max(R, Math.Max(G, B));
        if (top > 255) { double q = (255 - y) / (top - y); R = y + (R - y) * q; G = y + (G - y) * q; B = y + (B - y) * q; }      // nothing is lighter than full: towards white instead
        Func<double, double, int> f = (a, z) => (int)Math.Max(0, Math.Min(255, Math.Round(a * lift * (1 - much) + z * much))); return f(r, R) << 16 | f(g, G) << 8 | f(b, B);
    }
    public int Tint(int c) {
        if (much == 0) return c; double r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255, hi = Math.Max(r, Math.Max(g, b)), lo = Math.Min(r, Math.Min(g, b)), s = hi == 0 ? 0 : (hi - lo) / hi, h = hi == lo ? 0 : hi == r ? (g - b) / (hi - lo) * 60 : hi == g ? 120 + (b - r) / (hi - lo) * 60 : 240 + (r - g) / (hi - lo) * 60; if (hi < 3) return c;
        if (h > 76 && h < 100 && s > .5) return Mix(c, light, 1, 1);      // the green of the lights; the words "up to date" are a paler one and stay
        double warm = h >= 22 && h <= 62 ? Math.Max(0, Math.Min(1, (s - .14) / .16)) : 0; if (warm == 0 && s > .3 && hi > 40) return c;      // a colour with a meaning, such as a warning
        int a = Mix(c, stone, much * (1 - .6 * y_(hi)), hi < 120 ? lift : 1), z = Mix(c, trim, 1, 1); Func<int, int> f = m => (int)Math.Round((a >> m & 255) * (1 - warm) + (z >> m & 255) * warm); return f(16) << 16 | f(8) << 8 | f(0);
    }
    static double y_(double hi) { return Math.Max(0, (hi - 150) / 105); }      // near white stays near white
#if UNIX
    public string Page(string html) {      // the same for the colours in the page
        if (much == 0) return html; html = html.Replace("#3a2a44", "#" + Back.ToString("x6"));
        html = System.Text.RegularExpressions.Regex.Replace(html, "#([0-9a-f]{6})\\b", m => m.Groups[1].Value == Back.ToString("x6") ? m.Value : "#" + Tint(Convert.ToInt32(m.Groups[1].Value, 16)).ToString("x6"));
        return System.Text.RegularExpressions.Regex.Replace(html, "rgba\\((\\d+),(\\d+),(\\d+),", m => { int c = Tint(int.Parse(m.Groups[1].Value) << 16 | int.Parse(m.Groups[2].Value) << 8 | int.Parse(m.Groups[3].Value)); return "rgba(" + (c >> 16) + "," + (c >> 8 & 255) + "," + (c & 255) + ","; });
    }
    public byte[] Png(byte[] b) {      // the pictures have a palette: only that changes, and its check sum
        if (much == 0) return b; b = (byte[])b.Clone();
        for (int i = 8; i + 12 <= b.Length; ) {
            int n = b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]; if (n < 0 || i + 12 + n > b.Length) break;
            if (b[i + 4] == 'P' && b[i + 5] == 'L') {
                for (int k = i + 8; k + 2 < i + 8 + n; k += 3) { int c = Tint(b[k] << 16 | b[k + 1] << 8 | b[k + 2]); b[k] = (byte)(c >> 16); b[k + 1] = (byte)(c >> 8); b[k + 2] = (byte)c; }
                uint x = 0xFFFFFFFF; for (int k = i + 4; k < i + 8 + n; ++k) { x ^= b[k]; for (int q = 0; q < 8; ++q) x = (x & 1) != 0 ? x >> 1 ^ 0xEDB88320 : x >> 1; } x = ~x; for (int q = 0; q < 4; ++q) b[i + 8 + n + q] = (byte)(x >> 24 - 8 * q); break;
            }
            i += 12 + n;
        }
        return b;
    }
#endif
}
