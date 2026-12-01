# Renders Tomix's look ("#region pure" of TomixArt.cs) on Tomi's frames from the game's SpellBook sheet:
#   tomix_preview.ps1 -Sheet <SpellBook.bin> [-Out <folder>] [-Scale 4]
# SpellBook.bin is the raw RGBA (512x512, bottom row first) of the "SpellBook" texture from the core bundle.
# The sheet is laid out in 64x64 cells; a row per look: Tomi's original, then each of Tomix's six element pairs.
param([Parameter(Mandatory = $true)][string]$Sheet, [string]$Out = (Join-Path $PSScriptRoot "..\preview"), [int]$Scale = 4)
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "..\TomixArt.cs"))
$parts = [regex]::Matches($src, '(?s)#region pure[^\n]*\n(.*?)#endregion') | ForEach-Object { $_.Groups[1].Value }
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
public static class TomixPreview {
$($parts -join "`n")
    public static string Run(byte[] sheet, string outDir, int s) {
        var cells = new List<int[]>();
        for (int row = 0; row < 8; row++) for (int col = 0; col < 8; col++) {
            int tx0 = col * 64, ty0 = 512 - 64 * (row + 1); bool any = false;
            for (int y = ty0; y < ty0 + 64 && !any; y++) for (int x = tx0; x < tx0 + 64; x++) if (sheet[(y * 512 + x) * 4 + 3] > 8) { any = true; break; }
            if (any) cells.Add(new[] { tx0, ty0 });
        }
        int looks = 1 + Pairs.Length;
        using (var bmp = new Bitmap(cells.Count * 64 * s, looks * 64 * s, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp)) {
            g.Clear(Color.FromArgb(46, 42, 56));
            for (int li = 0; li < looks; li++)
            for (int ci = 0; ci < cells.Count; ci++) {
                Color32[] px = new Color32[64 * 64];
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { int i = ((cells[ci][1] + y) * 512 + cells[ci][0] + x) * 4; px[y * 64 + x] = new Color32(sheet[i], sheet[i + 1], sheet[i + 2], sheet[i + 3]); }
                Color32[] o = li == 0 ? px : Paint(px, 64, 64, li - 1);
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) {
                    Color32 c = o[y * 64 + x]; if (c.a < 8) continue;
                    Color col = Color.FromArgb(c.r, c.g, c.b);
                    int dx = ci * 64 + x, dy = li * 64 + (63 - y);
                    for (int sy = 0; sy < s; sy++) for (int sx = 0; sx < s; sx++) bmp.SetPixel(dx * s + sx, dy * s + sy, col);
                }
            }
            string p = System.IO.Path.Combine(outDir, "tomix.png");
            bmp.Save(p, ImageFormat.Png);
            return p + " (" + cells.Count + " frames)";
        }
    }
}
"@
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing -ErrorAction Stop
[TomixPreview]::Run([IO.File]::ReadAllBytes($Sheet), (Resolve-Path $Out).Path, $Scale)
