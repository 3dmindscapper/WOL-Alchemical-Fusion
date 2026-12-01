# Renders the necromancy pixel art ("#region pure" of NecroArt.cs) to a PNG sheet:
#   necro_preview.ps1 [-Out <folder>] [-Scale 4]
# Rows: the bone hands (back, front, both), then the Doom skull, the burst skull, the scythe, a dart, the bell, the wisp.
param([string]$Out = (Join-Path $PSScriptRoot "..\preview"), [int]$Scale = 4)
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "..\NecroArt.cs"))
$parts = [regex]::Matches($src, '(?s)#region pure[^\n]*\n(.*?)#endregion') | ForEach-Object { $_.Groups[1].Value }
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
public static class NecroPreview {
$($parts -join "`n")
    static void Blit(Bitmap bmp, Color32[] px, int w, int h, int ox, int oy, int s) {
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
            Color32 c = px[y * w + x]; if (c.a < 8) continue;
            Color col = Color.FromArgb(c.a, c.r, c.g, c.b);
            int dx = ox + x, dy = oy + (h - 1 - y);
            for (int sy = 0; sy < s; sy++) for (int sx = 0; sx < s; sx++) { int X = dx * s + sx, Y = dy * s + sy; if (X < bmp.Width && Y < bmp.Height) { Color o = bmp.GetPixel(X, Y); float a = c.a / 255f; bmp.SetPixel(X, Y, Color.FromArgb(255, (int)(o.R + (col.R - o.R) * a), (int)(o.G + (col.G - o.G) * a), (int)(o.B + (col.B - o.B) * a))); } }
        }
    }
    static Color32[] Cut(Color32[] strip, int w, int h, int n, int k) {
        Color32[] o = new Color32[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[y * w + x] = strip[y * w * n + k * w + x];
        return o;
    }
    public static string Run(string outDir, int s) {
        int W = Math.Max(Math.Max(HandFrames * (HandW + 4) + 8, 4 + TendrilFrames * (TendrilW + 3) + RingFrames * (RingW + 2) + 4), 4 + WyrmFrames * (WyrmS + 2)), H = 3 * (HandH + 6) + 100 + SunS + TendrilH + PoolH + WyrmS + 28;
        using (var bmp = new Bitmap(W * s, H * s, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp)) {
            g.Clear(Color.FromArgb(40, 38, 50));
            Color32[] back = HandStrip(false), front = HandStrip(true);
            for (int k = 0; k < HandFrames; k++) {
                int ox = 4 + k * (HandW + 4);
                Blit(bmp, Cut(back, HandW, HandH, HandFrames, k), HandW, HandH, ox, 4, s);
                Blit(bmp, Cut(front, HandW, HandH, HandFrames, k), HandW, HandH, ox, 4 + HandH + 6, s);
                Blit(bmp, Cut(back, HandW, HandH, HandFrames, k), HandW, HandH, ox, 4 + 2 * (HandH + 6), s);
                Blit(bmp, Cut(front, HandW, HandH, HandFrames, k), HandW, HandH, ox, 4 + 2 * (HandH + 6), s);
            }
            int y0 = 4 + 3 * (HandH + 6), x = 4;
            Blit(bmp, SkullMark(0), SkullS, SkullS, x, y0 + 8, s); Blit(bmp, SkullMark(1), SkullS, SkullS, x + 15, y0 + 8, s); x += 34;
            for (int k = 0; k < PuffFrames; k++) { Blit(bmp, SkullPuff(k), PuffS, PuffS, x, y0 + 4, s); x += PuffS + 2; }
            Blit(bmp, Scythe(), ScytheS, ScytheS, x, y0, s); x += ScytheS + 4;
            Blit(bmp, BoneDart(), 12, 6, x, y0 + 14, s); x += 16;
            Blit(bmp, Bell(), BellW, BellH, x, y0, s); x += BellW + 4;
            for (int k = 0; k < WispFrames; k++) { Blit(bmp, Wisp(k), WispW, WispH, x, y0 + 10, s); x += WispW + 2; }
            int y1 = y0 + 52; x = 4;
            for (int k = 0; k < PortalFrames; k++) { Blit(bmp, GravePortal(k), PortalW, PortalH, x, y1, s); x += PortalW + 2; }
            Blit(bmp, Helm(), HelmW, HelmH, x + 4, y1 + 8, s);
            int y2 = y1 + PortalH + 4; x = 4;
            for (int k = 0; k < SunFrames; k++) { Blit(bmp, BlackSun(k), SunS, SunS, x, y2, s); x += SunS + 2; }
            int y3 = y2 + SunS + 4; x = 4;
            for (int k = 0; k < TendrilFrames; k++) { Blit(bmp, Tendril(k), TendrilW, TendrilH, x, y3, s); x += TendrilW + 3; }
            for (int k = 0; k < RingFrames; k++) { Blit(bmp, DarkRing(k), RingW, RingH, x, y3 + 6, s); x += RingW + 2; }
            int y4 = y3 + TendrilH + 4; x = 4;
            for (int k = 0; k < PoolFrames; k++) { Blit(bmp, BlightPool(k), PoolW, PoolH, x, y4, s); x += PoolW + 3; }
            int y5 = y4 + PoolH + 4; x = 4;
            for (int k = 0; k < WyrmFrames; k++) { Blit(bmp, Wyrm(k), WyrmS, WyrmS, x, y5, s); x += WyrmS + 2; }
            string p = System.IO.Path.Combine(outDir, "necro.png");
            bmp.Save(p, ImageFormat.Png);
            return p;
        }
    }
}
"@
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing -ErrorAction Stop
[NecroPreview]::Run((Resolve-Path $Out).Path, $Scale)
