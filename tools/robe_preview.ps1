# Renders RobeArt's looks ("#region pure" of RobeArt.cs) on frames cut from the game's wizard sheet:
#   robe_preview.ps1 -Sheet <NewWizard.bin> -Palette <WizardPalette.bin> [-Out <folder>] [-Scale 4]
# The .bin files are the raw RGBA of the NewWizard (1024x1024) and WizardPalette (56x64) textures from the core bundle.
# Each band of the sheet is cut into frames (figures split by empty columns); a row per look: original (palette row 40),
# Alchemist, Philosopher, Sol, Luna.
param([Parameter(Mandatory = $true)][string]$Sheet, [Parameter(Mandatory = $true)][string]$Palette, [string]$Out = (Join-Path $PSScriptRoot "..\preview"), [int]$Scale = 4)
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "..\RobeArt.cs"))
$parts = [regex]::Matches($src, '(?s)#region pure[^\n]*\n(.*?)#endregion') | ForEach-Object { $_.Groups[1].Value }
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
public static class RobePreview {
$($parts -join "`n")
    public static string Run(byte[] sheet, byte[] pal, string outDir, int s) {
        int[][] bands = { new[] { 848, 896 }, new[] { 0, 48 }, new[] { 100, 140 } };
        RobeLook[] looks = { null, Necromancer, Grandmaster, Adept, Philosopher };
        var made = new List<string>();
        for (int b = 0; b < bands.Length; b++) {
            int y0 = bands[b][0], y1 = bands[b][1], bh = y1 - y0;
            var frames = new List<int[]>();
            int start = -1, gap = 0;
            for (int x = 0; x < 1024; x++) {
                bool any = false;
                for (int y = y0; y < y1 && !any; y++) { int i = ((1023 - y) * 1024 + x) * 4; if (!(sheet[i] == 255 && sheet[i + 1] == 0) && sheet[i + 3] > 0) any = true; }
                if (any) { if (start < 0) start = x; gap = 0; }
                else if (start >= 0) { gap++; if (gap >= 2) { frames.Add(new[] { start, x - gap + 1 }); start = -1; gap = 0; } }
                if (frames.Count >= 7) break;
            }
            if (frames.Count == 0) continue;
            int cellW = 0; foreach (int[] f in frames) cellW = Math.Max(cellW, f[1] - f[0] + 4);
            int cellH = bh + Pad;
            using (var bmp = new Bitmap(frames.Count * cellW * s, looks.Length * cellH * s, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp)) {
                g.Clear(Color.FromArgb(46, 42, 56));
                for (int li = 0; li < looks.Length; li++)
                for (int fi = 0; fi < frames.Count; fi++) {
                    int fx0 = frames[fi][0] - 2, fw = frames[fi][1] - frames[fi][0] + 4;
                    Color32[] px = new Color32[fw * bh];
                    for (int y = 0; y < bh; y++) for (int x = 0; x < fw; x++) {
                        int tx = Math.Max(0, Math.Min(1023, fx0 + x)), ty = 1023 - (y1 - 1 - y); int i = (ty * 1024 + tx) * 4;
                        px[y * fw + x] = new Color32(sheet[i], sheet[i + 1], sheet[i + 2], sheet[i + 3]);
                    }
                    int H = bh; Color32[] o = px;
                    if (looks[li] != null) o = Repaint(px, fw, bh, looks[li], out H);
                    for (int y = 0; y < H; y++) for (int x = 0; x < fw; x++) {
                        Color32 c = o[y * fw + x];
                        if (c.a < 8) continue;
                        int slot = SlotOf(c.r);
                        if (slot == Slots - 1) continue;
                        Color col;
                        if (looks[li] == null) { int pc = Math.Min(55, c.r * 56 / 256); int pi = (40 * 56 + pc) * 4; col = Color.FromArgb(pal[pi], pal[pi + 1], pal[pi + 2]); }
                        else { int rgb = looks[li].Row[slot]; col = Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
                        int dx = fi * cellW + x, dy = li * cellH + (cellH - 1 - y);
                        for (int sy = 0; sy < s; sy++) for (int sx = 0; sx < s; sx++) bmp.SetPixel(dx * s + sx, dy * s + sy, col);
                    }
                }
                string p = System.IO.Path.Combine(outDir, "robes_band" + b + ".png");
                bmp.Save(p, ImageFormat.Png); made.Add(p);
            }
        }
        return string.Join("\n", made.ToArray());
    }
}
"@
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing -ErrorAction Stop
[RobePreview]::Run([IO.File]::ReadAllBytes($Sheet), [IO.File]::ReadAllBytes($Palette), (Resolve-Path $Out).Path, $Scale)
