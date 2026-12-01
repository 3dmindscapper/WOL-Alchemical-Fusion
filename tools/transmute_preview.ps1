# Renders the transmutation arcana's pixel art ("#region pure" of TransmuteArt.cs) to a PNG sheet:
#   transmute_preview.ps1 [-Out <folder>] [-Scale 4]
# Rows: the Stone Fist rising (7 frames), the Red Lion (4 running + leaping), a Fire/Water Conjunction braid (6 frames),
# a three-strand braid, and the Tria Prima orbs (salt, sulphur, mercury).
param([string]$Out = (Join-Path $PSScriptRoot "..\preview"), [int]$Scale = 4)
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "..\TransmuteArt.cs"))
$parts = [regex]::Matches($src, '(?s)#region pure[^\n]*\n(.*?)#endregion') | ForEach-Object { $_.Groups[1].Value }
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
public static class TransmutePreview {
$($parts -join "`n")
    static void Blit(Bitmap bmp, Color32[] px, int w, int h, int ox, int oy, int s) {
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
            Color32 c = px[y * w + x]; if (c.a < 8) continue;
            Color col = Color.FromArgb(c.a, c.r, c.g, c.b);
            int dx = ox + x, dy = oy + (h - 1 - y);
            for (int sy = 0; sy < s; sy++) for (int sx = 0; sx < s; sx++) bmp.SetPixel(dx * s + sx, dy * s + sy, col);
        }
    }
    static Color32[] Cut(Color32[] strip, int w, int h, int n, int k) {
        Color32[] o = new Color32[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[y * w + x] = strip[y * w * n + k * w + x];
        return o;
    }
    public static string Run(string outDir, int s) {
        int W = 640, H = 236;
        using (var bmp = new Bitmap(W * s, H * s, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp)) {
            g.Clear(Color.FromArgb(46, 42, 56));
            Color32[] fist = FistRise(FistRiseFrames);
            for (int k = 0; k < FistRiseFrames; k++) Blit(bmp, Cut(fist, FistW, FistH, FistRiseFrames, k), FistW, FistH, 4 + k * (FistW + 4), 4, s); Color32[] gl = FistGlint(FistGlintFrames); for (int k = 0; k < FistGlintFrames; k++) Blit(bmp, Cut(gl, FistW, FistH, FistGlintFrames, k), FistW, FistH, 4 + k * (FistW + 4), 180, s);
            Color32[] lion = LionStrip();
            for (int k = 0; k < LionFrames; k++) Blit(bmp, Cut(lion, LionW, LionH, LionFrames, k), LionW, LionH, 4 + k * (LionW + 8), 50, s);
            int L = 96;
            Color32[] braid = BraidStrip(L, new[] { FlameRamp, SaltRamp });
            for (int k = 0; k < BraidFrames; k++) Blit(bmp, Cut(braid, L, BraidH, BraidFrames, k), L, BraidH, 4 + (k % 3) * (L + 8), 78 + (k / 3) * (BraidH + 4), s);
            Color32[] braid3 = BraidStrip(L, new[] { FlameRamp, SaltRamp, SulphurRamp });
            for (int k = 0; k < 3; k++) Blit(bmp, Cut(braid3, L, BraidH, BraidFrames, k), L, BraidH, 4 + k * (L + 8), 120, s);
            Blit(bmp, Orb(SaltRamp), 7, 7, 4, 145, s); Blit(bmp, Orb(SulphurRamp), 7, 7, 16, 145, s); Blit(bmp, Orb(MercuryRamp), 7, 7, 28, 145, s);
            
            Blit(bmp, DragonHead(AlbedoRamp, 0x46A8FF), HeadW, HeadH, 60, 145, s); Blit(bmp, DragonHead(CrimsonRamp, 0xFFD24A), HeadW, HeadH, 80, 145, s); for (int k = 0; k < 5; k++) { Blit(bmp, DragonSegment(AlbedoRamp, 0xBFE4FF), SegW, SegH, 100 + k * 11, 146, s); Blit(bmp, DragonSegment(CrimsonRamp, 0xFFD24A), SegW, SegH, 160 + k * 11, 160, s); }
            Blit(bmp, Blade(), BladeS, BladeS, 200, 145, s); Blit(bmp, Leaf(), 7, 5, 218, 148, s); Blit(bmp, Ingot(), 11, 7, 230, 147, s); Color32[] bar = BarRise(); for (int k = 0; k < BarFrames; k++) Blit(bmp, Cut(bar, BarW, BarH, BarFrames, k), BarW, BarH, 250 + k * 7, 140, s); Color32[] pool = Pool(); for (int k = 0; k < PoolFrames; k++) Blit(bmp, Cut(pool, PoolW, PoolH, PoolFrames, k), PoolW, PoolH, 300 + k * 48, 140, s);
            string p = System.IO.Path.Combine(outDir, "transmute.png");
            bmp.Save(p, ImageFormat.Png);
            RunGilded(outDir, s);
            return p;
        }
    }
    // v2.4.57: the grabbing hands (back layer, front layer, both), the cleaver, the coin, the gold dragon.
    static void RunGilded(string outDir, int s) {
        int W = Math.Max(HandFrames * (FistW + 4) + 8, 410), H = 3 * (FistH + 6) + 64;
        using (var bmp = new Bitmap(W * s, H * s, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp)) {
            g.Clear(Color.FromArgb(46, 42, 56));
            Color32[] back = HandStrip(false), front = HandStrip(true);
            for (int k = 0; k < HandFrames; k++) {
                int ox = 4 + k * (FistW + 4);
                Blit(bmp, Cut(back, FistW, FistH, HandFrames, k), FistW, FistH, ox, 4, s);
                Blit(bmp, Cut(front, FistW, FistH, HandFrames, k), FistW, FistH, ox, 4 + FistH + 6, s);
                Blit(bmp, Cut(back, FistW, FistH, HandFrames, k), FistW, FistH, ox, 4 + 2 * (FistH + 6), s);
                Blit(bmp, Cut(front, FistW, FistH, HandFrames, k), FistW, FistH, ox, 4 + 2 * (FistH + 6), s);
            }
            int y0 = 4 + 3 * (FistH + 6);
            Blit(bmp, Blade(), BladeS, BladeS, 4, y0, s); Blit(bmp, Coin(), CoinS, CoinS, 34, y0, s);
            Blit(bmp, DragonHead(GoldRamp, 0xFF5A3A), HeadW, HeadH, 60, y0, s);
            for (int k = 0; k < 5; k++) Blit(bmp, DragonSegment(GoldRamp, 0xFFF6C0), SegW, SegH, 84 + k * 11, y0 + 2, s);
            Color32[] lf = LeafTumble(); for (int k = 0; k < LeafFrames; k++) Blit(bmp, Cut(lf, LeafW, LeafH, LeafFrames, k), LeafW, LeafH, 150 + k * 16, y0 + 4, s);
            for (int t = 0; t < 2; t++) { Color32[] tw = TwinStrip(t == 1); for (int k = 0; k < TwinFrames; k++) Blit(bmp, Cut(tw, TwinW, TwinH, TwinFrames, k), TwinW, TwinH, 220 + (t * 3 + k) * 26, y0 - 8, s); Blit(bmp, TwinShot(t == 1), 9, 9, 380 + t * 12, y0 + 6, s); }
            int y1 = y0 + 40;
            Color32[] ml = MercuryLanceStrip(); for (int k = 0; k < LanceFrames; k++) Blit(bmp, Cut(ml, LanceW, LanceH, LanceFrames, k), LanceW, LanceH, 4 + k * 36, y1, s);
            Color32[] ms = MercurySplashStrip(); for (int k = 0; k < SplashFrames; k++) Blit(bmp, Cut(ms, SplashW, SplashH, SplashFrames, k), SplashW, SplashH, 160 + k * 32, y1 - 2, s);
            bmp.Save(System.IO.Path.Combine(outDir, "gilded2.png"), ImageFormat.Png);
        }
    }
}
"@
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing -ErrorAction Stop
[TransmutePreview]::Run((Resolve-Path $Out).Path, $Scale)
