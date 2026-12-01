# Renders an enemy design drawn by us ("#region pure" of its *Art.cs: Slots, Clear, Background, Colours(), Edit()) over
# every frame of its dumped sheet (Alt+D):
#   drawn_preview.ps1 -Art BoneMageArt.cs -Sheet Mage_Mage -Dump <hb_dump\Fire> [-Out <folder>] [-Scale 4]
# Writes <Sheet>_drawn.png: each frame as the game's (top) and as ours (below).
#   -Part n picks the n-th design in a file that holds several (OssuaryCastArt.cs: 0 Shade, 1 Gravecaller, 2 Plague Ghoul).
param([Parameter(Mandatory)][string]$Art, [Parameter(Mandatory)][string]$Sheet, [Parameter(Mandatory)][string]$Dump, [string]$Out = (Join-Path $PSScriptRoot "..\preview"), [int]$Scale = 4, [int]$Part = -1)
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot ("..\" + $Art)))
$parts = @([regex]::Matches($src, '(?s)#region pure[^\n]*\n(.*?)#endregion') | ForEach-Object { $_.Groups[1].Value })
$helpers = @($parts | Where-Object { $_ -notmatch "const int Slots" })  # shared helper regions (ChaosCastArt.cs: ChaosCast)
if ($Part -ge 0) { $parts = @($helpers) + @($parts[$Part]) }
$parts = @($parts | ForEach-Object { $_ -replace "ChaosCast\.", "" -replace "ThemedCast\.", "" })
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
public static class DrawnPreview {
$($parts -join "`n")
    public static string Run(string dump, string sheet, string outDir, int sc) {
        Bitmap idx = new Bitmap(System.IO.Path.Combine(dump, sheet + "_index.png"));
        Bitmap pal = new Bitmap(System.IO.Path.Combine(dump, sheet + "_palette.png"));
        int pw = pal.Width, ph = pal.Height, row = ph - 1 - 1; // the dump decodes with palette row 1 from the bottom
        int[] mine = Colours();
        int[] alp = null;
        try { var m = typeof(DrawnPreview).GetMethod("Alphas", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public); if (m != null) alp = (int[])m.Invoke(null, null); } catch (Exception) { }
        Func<int, bool, Color> colour = (slot, ours) => {
            if (slot == Clear || slot == Background) return Color.FromArgb(0, 0, 0, 0);
            Color pc = pal.GetPixel(Math.Min(pw - 1, slot * pw / Slots), row);
            int A = pc.A;
            if (ours && alp != null && alp[slot] >= 0) A = alp[slot];
            Color baseC = ours && mine[slot] >= 0 ? Color.FromArgb(255, (mine[slot] >> 16) & 255, (mine[slot] >> 8) & 255, mine[slot] & 255) : pc;
            // blended over the preview's background
            float k = A / 255f;
            return Color.FromArgb(255, (int)(54 + (baseC.R - 54) * k), (int)(50 + (baseC.G - 50) * k), (int)(62 + (baseC.B - 62) * k));
        };
        List<string[]> fr = new List<string[]>();
        foreach (string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(dump, sheet + ".txt"))) {
            string t = line.Trim(); int c = t.IndexOf(": "); if (c < 0 || !char.IsLetter(t[0]) || t.StartsWith("frames") || t.StartsWith("palette") || t.Contains(" part ")) continue;
            string[] r = t.Substring(c + 2).Split(' ')[0].Split(','); fr.Add(new[] { t.Substring(0, c), r[0], r[1], r[2], r[3] });
        }
        fr.Sort((a, b) => string.Compare(a[0], b[0]));
        int cols = 10, cw = 48, chh = 80;
        int rows = (fr.Count + cols - 1) / cols;
        Bitmap o = new Bitmap(cols * cw * sc, rows * chh * 2 * sc);
        using (Graphics g = Graphics.FromImage(o)) g.Clear(Color.FromArgb(54, 50, 62));
        for (int k = 0; k < fr.Count; k++) {
            int fx = int.Parse(fr[k][1]), fyb = int.Parse(fr[k][2]), w = int.Parse(fr[k][3]), h = int.Parse(fr[k][4]);
            int fy = idx.Height - fyb - h;
            int[] s = new int[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { Color c = idx.GetPixel(fx + x, fy + y); int sl = Math.Min(Slots - 1, c.R * Slots / 256); s[y * w + x] = c.A == 0 || sl == Background ? Clear : sl; }
            int[] e = Edit(s, w, h, fr[k][0].GetHashCode());
            int ox = (k % cols) * cw, oy = (k / cols) * chh * 2;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                for (int pass = 0; pass < 2; pass++) {
                    int sv = pass == 0 ? s[y * w + x] : e[y * w + x]; if (sv == Clear || sv == Background) continue; Color c = colour(sv, pass == 1);
                    int bx = (ox + x) * sc, by = (oy + pass * chh + (chh - h) + y) * sc;
                    for (int dy = 0; dy < sc; dy++) for (int dx = 0; dx < sc; dx++) o.SetPixel(bx + dx, by + dy, c);
                }
        }
        string p = System.IO.Path.Combine(outDir, sheet + "_drawn.png"); o.Save(p, ImageFormat.Png); return p;
    }
}
"@
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing -ErrorAction Stop
[DrawnPreview]::Run((Resolve-Path $Dump).Path, $Sheet, (Resolve-Path $Out).Path, $Scale)
