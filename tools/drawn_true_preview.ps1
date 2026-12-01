# Renders a full-colour design drawn by us ("#region pure" of its *Art.cs: Repaint(Color32[], w, h, seed)) over every
# frame of a dumped full-colour sheet (the Council's, from Alt+D's hb_dump\Bosses):
#   drawn_true_preview.ps1 -Art WyrmLichArt.cs -Sheet IceBoss_IceBoss -Dump <hb_dump\Bosses> [-Out <folder>] [-Scale 4] [-Only <name filter>]
# Writes <Sheet>_drawn.png: each frame as the game's (top) and as ours (below).
param([string]$Member = "", [string]$Theme = "", [Parameter(Mandatory)][string]$Art, [Parameter(Mandatory)][string]$Sheet, [Parameter(Mandatory)][string]$Dump, [string]$Out = (Join-Path $PSScriptRoot "..\preview"), [int]$Scale = 4, [string]$Only = "")
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot ("..\" + $Art)))
$parts = @([regex]::Matches($src, '(?s)#region pure[^\n]*\n(.*?)#endregion') | ForEach-Object { $_.Groups[1].Value })
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
public static class TruePreview {
$($parts -join "`n")
    public static string Run(string dump, string sheet, string only, string outDir, int sc) {
        Bitmap img = new Bitmap(System.IO.Path.Combine(dump, sheet + "_index.png"));
        List<string[]> fr = new List<string[]>();
        foreach (string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(dump, sheet + ".txt"))) {
            string t = line.Trim(); int c = t.IndexOf(": "); if (c < 0 || t.StartsWith("frames") || t.Contains(" part ")) continue;
            string[] r = t.Substring(c + 2).Split(' ')[0].Split(','); if (r.Length < 4) continue;
            string name = t.Substring(0, c); if (only.Length > 0 && !name.Contains(only)) continue;
            if (int.Parse(r[3]) < 30) continue; // whole figures only
            fr.Add(new[] { name, r[0], r[1], r[2], r[3] });
        }
        fr.Sort((a, b) => string.Compare(a[0], b[0]));
        int cols = 10, cw = 50, chh = 66;
        foreach (string[] f0 in fr) { cw = Math.Max(cw, int.Parse(f0[3]) + 2); chh = Math.Max(chh, int.Parse(f0[4]) + 2); } // frames bigger than the Council's (the giant golem)
        int rows = Math.Max(1, (fr.Count + cols - 1) / cols);
        Bitmap o = new Bitmap(cols * cw * sc, rows * chh * 2 * sc);
        using (Graphics g = Graphics.FromImage(o)) g.Clear(Color.FromArgb(54, 50, 62));
        for (int k = 0; k < fr.Count; k++) {
            int fx = int.Parse(fr[k][1]), fyb = int.Parse(fr[k][2]), w = int.Parse(fr[k][3]), h = int.Parse(fr[k][4]);
            int fy = img.Height - fyb - h;
            Color32[] s = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { Color c = img.GetPixel(fx + x, fy + y); s[y * w + x] = new Color32(c.R, c.G, c.B, c.A); }
            Color32[] e = Repaint(s, w, h, fr[k][0].GetHashCode());
            int ox = (k % cols) * cw, oy = (k / cols) * chh * 2;
            for (int pass = 0; pass < 2; pass++) for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
                Color32 c = pass == 0 ? s[y * w + x] : e[y * w + x]; if (c.a < 8) continue;
                float a = c.a / 255f;
                Color col = Color.FromArgb(255, (int)(54 + (c.r - 54) * a), (int)(50 + (c.g - 50) * a), (int)(62 + (c.b - 62) * a));
                int bx = (ox + x) * sc, by = (oy + pass * chh + (chh - h) + y) * sc;
                for (int dy = 0; dy < sc; dy++) for (int dx = 0; dx < sc; dx++) o.SetPixel(bx + dx, by + dy, col);
            }
        }
        string p = System.IO.Path.Combine(outDir, sheet + "_drawn.png"); try { var th = typeof(TruePreview).GetField("Theme"); if (th != null) p = System.IO.Path.Combine(outDir, sheet + "_" + th.GetValue(null) + "_drawn.png"); } catch (Exception) { } o.Save(p, ImageFormat.Png); return p;
    }
}
"@
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing -ErrorAction Stop
if ($Member) { [TruePreview]::Member = $Member }; if ($Theme) { [TruePreview]::Theme = $Theme }
[TruePreview]::Run((Resolve-Path $Dump).Path, $Sheet, $Only, (Resolve-Path $Out).Path, $Scale)
