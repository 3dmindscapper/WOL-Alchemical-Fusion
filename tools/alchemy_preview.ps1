# Renders the mod's pixel-art alchemy (AlchemyArt.cs, its "#region pure" code) to PNG sheets, outside the game:
#   alchemy_preview.ps1 [-Out <folder>] [-Palette Rubedo|Azure] [-Scale 3]
# One sheet per transmutation array (trace frames, lit, pulse, dissolve) on a dark floor colour, plus the arc atlas.
param([string]$Out = (Join-Path $PSScriptRoot "..\preview"), [string]$Palette = "Rubedo", [int]$Scale = 3)
$src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "..\AlchemyArt.cs"))
$parts = [regex]::Matches($src, '(?s)#region pure[^\n]*\n(.*?)#endregion') | ForEach-Object { $_.Groups[1].Value }
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
public struct Vector2 {
    public float x, y;
    public Vector2(float x, float y) { this.x = x; this.y = y; }
    public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); }
    public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); }
    public static Vector2 operator -(Vector2 a) { return new Vector2(-a.x, -a.y); }
    public static Vector2 operator *(Vector2 a, float k) { return new Vector2(a.x * k, a.y * k); }
    public static Vector2 operator *(float k, Vector2 a) { return new Vector2(a.x * k, a.y * k); }
    public static Vector2 operator /(Vector2 a, float k) { return new Vector2(a.x / k, a.y / k); }
}
public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
public static class Mathf {
    public const float PI = (float)Math.PI, Deg2Rad = (float)(Math.PI / 180.0), Rad2Deg = (float)(180.0 / Math.PI);
    public static int RoundToInt(float f) { return (int)Math.Round(f); }
    public static float Repeat(float t, float l) { return t - (float)Math.Floor(t / l) * l; }
    public static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
    public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
    public static int Max(int a, int b) { return Math.Max(a, b); }
    public static float Max(float a, float b) { return Math.Max(a, b); }
    public static float Pow(float a, float b) { return (float)Math.Pow(a, b); }
    public static float Sqrt(float a) { return (float)Math.Sqrt(a); }
    public static int Abs(int a) { return Math.Abs(a); }
    public static float Abs(float a) { return Math.Abs(a); }
    public static float Min(float a, float b) { return Math.Min(a, b); }
    public static int Min(int a, int b) { return Math.Min(a, b); }
    public static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); }
    public static float Cos(float a) { return (float)Math.Cos(a); }
    public static float Sin(float a) { return (float)Math.Sin(a); }
}
public enum ElementType { Fire, Water, Air, Lightning, Earth, Ice, Chaos }
public sealed class AlchemyPalette {
    public readonly string Key; public readonly Color32 Deep, Dark, Mid, Light, Core;
    public AlchemyPalette(string key, Color32 deep, Color32 dark, Color32 mid, Color32 light, Color32 core) { Key = key; Deep = deep; Dark = dark; Mid = mid; Light = light; Core = core; }
    public Color32 Tone(int i) { switch (i) { case 0: return Deep; case 1: return Dark; case 2: return Mid; case 3: return Light; default: return Core; } }
}
public static class AlchemyArtPreview {
    public enum Design { Hexad, Siphon, Squared, Alembic, Vessel, Node, Sunder }
$($parts -join "`n")
    static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
    public static AlchemyPalette Pal(string name) {
        if (name == "Azure") return new AlchemyPalette("Azure", C(10, 26, 58), C(26, 60, 140), C(47, 140, 255), C(156, 230, 255), C(244, 255, 255));
        return new AlchemyPalette("Rubedo", C(58, 10, 20), C(122, 22, 38), C(208, 48, 60), C(255, 140, 122), C(255, 244, 234));
    }
    static readonly Color Floor = Color.FromArgb(46, 42, 56);
    static void Save(Color32[] px, int w, int h, int scale, string path) {
        using (Bitmap bmp = new Bitmap(w * scale, h * scale, PixelFormat.Format32bppArgb)) {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
                Color32 c = px[y * w + x];
                float a = c.a / 255f;
                Color col = Color.FromArgb((int)(Floor.R + (c.r - Floor.R) * a), (int)(Floor.G + (c.g - Floor.G) * a), (int)(Floor.B + (c.b - Floor.B) * a));
                for (int sy = 0; sy < scale; sy++) for (int sx = 0; sx < scale; sx++) bmp.SetPixel(x * scale + sx, (h - 1 - y) * scale + sy, col);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
    public static string Run(string outDir, string palName, int scale) {
        AlchemyPalette pal = Pal(palName);
        var made = new List<string>();
        var jobs = new object[][] {
            new object[] { Design.Hexad, 48, -1, "hexad_r48" }, new object[] { Design.Hexad, 64, -1, "hexad_r64" },
            new object[] { Design.Siphon, 22, -1, "siphon_r22" }, new object[] { Design.Squared, 53, -1, "squared_r53" },
            new object[] { Design.Alembic, 32, -1, "alembic_r32" }, new object[] { Design.Vessel, 24, -1, "vessel_r24" },
            new object[] { Design.Node, 10, GFire, "node_fire_r10" }, new object[] { Design.Node, 8, GBolt, "node_bolt_r8" },
            new object[] { Design.Sunder, 19, -1, "sunder_r19" },
        };
        foreach (object[] j in jobs) {
            int n, S, stride;
            Color32[] strip = BuildStrip((Design)j[0], (int)j[1], pal, (int)j[2], out n, out S, out stride);
            string p = System.IO.Path.Combine(outDir, palName + "_" + (string)j[3] + ".png");
            Save(strip, stride, S, scale, p); made.Add(p);
        }
        int W, H; int[] start = new int[Total * 2]; Vector2[] ends = new Vector2[Total];
        Color32[] atlas = BuildBoltAtlas(pal, start, ends, out W, out H);
        string bp = System.IO.Path.Combine(outDir, palName + "_arcs.png");
        Save(atlas, W, H, scale, bp); made.Add(bp);
        AlchemyPalette stone = new AlchemyPalette("Stone", C(48, 34, 28), C(94, 63, 44), C(138, 99, 70), C(180, 138, 94), C(224, 196, 154));
        AlchemyPalette fire = new AlchemyPalette("Fire", C(117, 52, 52), C(220, 96, 7), C(250, 159, 0), C(250, 218, 0), C(253, 245, 132));
        AlchemyPalette chaos = new AlchemyPalette("Chaos", C(70, 33, 79), C(107, 49, 121), C(146, 67, 165), C(181, 102, 199), C(203, 139, 215));
        { int ts; Color32[] tp = BuildTornadoStrip(34, 52, 8, fire, out ts); string pp = System.IO.Path.Combine(outDir, "tornado.png"); Save(tp, ts, 52, scale, pp); made.Add(pp); }
        { int S, bs; Color32[] bp2 = BuildBubbleStrip(18, chaos, out S, out bs); Color32[] few = new Color32[S * 12 * S]; int[] pick = { 48, 49, 50, 51, 52, 53, 42, 36, 30, 24, 12, 6 };
          for (int k = 0; k < pick.Length; k++) for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) few[y * S * 12 + k * S + x] = bp2[y * bs + pick[k] * S + x];
          string pp = System.IO.Path.Combine(outDir, "bubble.png"); Save(few, S * 12, S, scale, pp); made.Add(pp); }
        { int ww, wh, wf; Color32[] wp = BuildWingStrip(fire, out ww, out wh, out wf); string pp = System.IO.Path.Combine(outDir, "wings.png"); Save(wp, ww * wf, wh, scale * 2, pp); made.Add(pp); }
        { int bw2, bh2, bf2; AlchemyPalette spark = new AlchemyPalette("Spark", C(145, 110, 22), C(216, 168, 37), C(255, 228, 78), C(255, 248, 179), C(255, 255, 255)); Color32[] bp3 = BuildBeamStrip(spark, out bw2, out bh2, out bf2); string pb = System.IO.Path.Combine(outDir, "beam.png"); Save(bp3, bw2 * bf2, bh2, scale * 3, pb); made.Add(pb); }
        { int fw, fh; Color32[] fp = BuildFeather(fire, out fw, out fh); string pp = System.IO.Path.Combine(outDir, "feather.png"); Save(fp, fw, fh, scale * 4, pp); made.Add(pp); }
        foreach (int h in new[] { 12, 17, 22 }) { int sw, sh, sn; Color32[] sp = BuildSpikeStrip(h, stone, 1, out sw, out sh, out sn); string pp = System.IO.Path.Combine(outDir, "spike_h" + h + ".png"); Save(sp, sw * sn, sh, scale * 2, pp); made.Add(pp); }
        return string.Join("\n", made.ToArray());
    }
}
"@
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing -ErrorAction Stop
[AlchemyArtPreview]::Run((Resolve-Path $Out).Path, $Palette, $Scale)
