# Renders the hand-placed arcana icons (AlchemyIconArt.cs, its "#region pure" code) to a labelled PNG sheet:
#   icon_preview.ps1 [-Out <folder>] [-Scale 6] [-GameSheet <skills_rgba.bin>]
# Prints any malformed rows. With -GameSheet (the game's 256x256 RGBA Skills sheet), a row of game icons is drawn
# under the sheet at the same scale for comparison.
param([string]$Out = (Join-Path $PSScriptRoot "..\preview"), [int]$Scale = 6, [string]$GameSheet = "")
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "..\AlchemyIconArt.cs"))
$parts = [regex]::Matches($src, '(?s)#region pure[^\n]*\n(.*?)#endregion') | ForEach-Object { $_.Groups[1].Value }
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
public static class IconPreview {
$($parts -join "`n")
    public static string Run(string outDir, int s, byte[] game) {
        var errs = new List<string>();
        int cols = 8, cell = 16 * s + 12, labelH = 16, rows = (Defs.Length + cols - 1) / cols;
        int gameRows = game != null ? 2 : 0;
        using (var bmp = new Bitmap(cols * cell, rows * (cell + labelH) + gameRows * (cell + labelH), PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        using (var font = new Font("Segoe UI", 8f)) {
            g.Clear(Color.FromArgb(30, 28, 38));
            for (int i = 0; i < Defs.Length; i++) {
                string err; int[] px = Pixels(Defs[i], out err); if (err != null) errs.Add(err);
                int ox = (i % cols) * cell + 6, oy = (i / cols) * (cell + labelH) + 6;
                Draw(bmp, px, ox, oy, s);
                string name = Defs[i].Id.Replace("AlchemicalX", "");
                g.DrawString(name, font, Brushes.Gainsboro, ox, oy + 16 * s + 2);
            }
            if (game != null) {
                int[] picks = { 0, 1, 2, 3, 6, 8, 9, 10, 48, 49, 51, 52, 56, 61, 62, 63 };
                int[] prow = { 0, 3, 6, 8, 11, 14 };
                int k = 0;
                for (int r = 0; r < 2; r++) for (int c = 0; c < cols; c++, k++) {
                    int row = prow[(k / 3) % prow.Length], col = (k * 5) % 16;
                    int[] px = new int[256];
                    for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) {
                        int tx = col * 16 + x, ty = 255 - (row * 16 + y); int idx = (ty * 256 + tx) * 4;
                        px[(15 - y) * 16 + x] = game[idx + 3] < 128 ? 0 : (int)(0xFF000000u | (uint)(game[idx] << 16 | game[idx + 1] << 8 | game[idx + 2]));
                    }
                    int ox = c * cell + 6, oy = (rows + r) * (cell + labelH) + 6;
                    Draw(bmp, px, ox, oy, s);
                    g.DrawString("game", font, Brushes.Gray, ox, oy + 16 * s + 2);
                }
            }
            string p = System.IO.Path.Combine(outDir, "icons_sheet.png");
            bmp.Save(p, ImageFormat.Png);
            return p + (errs.Count > 0 ? "\nERRORS:\n" + string.Join("\n", errs.ToArray()) : "\nno errors");
        }
    }
    static void Draw(Bitmap bmp, int[] px, int ox, int oy, int s) {
        Color bg = Color.FromArgb(46, 42, 56);
        for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) {
            uint v = (uint)px[(15 - y) * 16 + x];
            Color c = (v >> 24) == 0 ? bg : Color.FromArgb((int)((v >> 16) & 255), (int)((v >> 8) & 255), (int)(v & 255));
            for (int sy = 0; sy < s; sy++) for (int sx = 0; sx < s; sx++) bmp.SetPixel(ox + x * s + sx, oy + y * s + sy, c);
        }
    }
}
"@
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing -ErrorAction Stop
$game = $null; if ($GameSheet -and (Test-Path $GameSheet)) { $game = [IO.File]::ReadAllBytes($GameSheet) }
[IconPreview]::Run((Resolve-Path $Out).Path, $Scale, $game)
