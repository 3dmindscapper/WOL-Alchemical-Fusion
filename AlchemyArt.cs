using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.41: alchemy drawn as pixel art, in code, at the game's own pixel size (the player sprite's pixels per unit):
    //   - transmutation arrays on the floor: rings, polygons, a band of alchemical glyphs, traced on stroke by stroke with
    //     a white-hot tip, then glowing (a dithered halo, a pulse), then dissolving through an ordered dither;
    //   - alchemic reaction arcs: crackling one-pixel bolts with a halo, on the pixel grid in 16 directions, lasting two
    //     or three frames each, chained end to end between two points;
    //   - motes: one- and two-pixel sparks that rise (or stream to someone) and step down the palette as they die;
    //   - a ripple: a one-pixel ring that widens and cools.
    // Every look is one five-tone palette (deep, dark, mid, light, core): Rubedo (crimson and white, the philosopher's
    // stone) or Azure (blue and white), set in the config, or an element's own colour. Nothing is copied from game art.
    // Everything is generated once per palette and size, then cached; a single list driven from Plugin.Update runs it.
    internal sealed class AlchemyPalette
    {
        internal readonly string Key;
        internal readonly Color32 Deep, Dark, Mid, Light, Core;
        internal AlchemyPalette(string key, Color32 deep, Color32 dark, Color32 mid, Color32 light, Color32 core)
        { Key = key; Deep = deep; Dark = dark; Mid = mid; Light = light; Core = core; }
        internal Color32 Tone(int i) { switch (i) { case 0: return Deep; case 1: return Dark; case 2: return Mid; case 3: return Light; default: return Core; } }
    }

    // A running array: End() starts its fade early.
    internal sealed class AlchemyArray
    {
        internal SpriteRenderer Sr;
        internal AlchemyArt.ArrayFrames F;
        internal Vector2 At;
        internal Transform Follow;
        internal Func<bool> Bright;
        internal AlchemyPalette Pal;
        internal float Age, Secs, ArcRate, NextArc, NextTip, PulseUntil, NextPulse, EndAge;
        internal bool Ending;
        internal void End() { if (!Ending) { Ending = true; EndAge = 0f; } }
    }

    internal static class AlchemyArt
    {
        internal enum Design { Hexad, Siphon, Squared, Alembic, Vessel, Node, Sunder }

        static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
        static readonly AlchemyPalette Rubedo = new AlchemyPalette("Rubedo", C(58, 10, 20), C(122, 22, 38), C(208, 48, 60), C(255, 140, 122), C(255, 244, 234));
        static readonly AlchemyPalette Azure = new AlchemyPalette("Azure", C(10, 26, 58), C(26, 60, 140), C(47, 140, 255), C(156, 230, 255), C(244, 255, 255));
        internal static readonly AlchemyPalette Flame = new AlchemyPalette("Flame", C(117, 52, 52), C(220, 96, 7), C(250, 159, 0), C(250, 218, 0), C(253, 245, 132)); // v2.4.43: the game's fire icon ramp
        internal static readonly AlchemyPalette Spark = new AlchemyPalette("Spark", C(145, 110, 22), C(216, 168, 37), C(255, 228, 78), C(255, 248, 179), C(255, 255, 255)); // v2.4.45: the game's lightning icon ramp
        internal static readonly AlchemyPalette Stone = new AlchemyPalette("Stone", C(48, 34, 28), C(94, 63, 44), C(138, 99, 70), C(180, 138, 94), C(224, 196, 154));
        internal static readonly AlchemyPalette Gold = new AlchemyPalette("Gold", C(106, 68, 16), C(176, 120, 24), C(240, 184, 48), C(255, 224, 112), C(255, 246, 192)); // v2.4.51: transmuted to gold (the icons' gold ramp)
        static readonly Dictionary<ElementType, AlchemyPalette> elementPals = new Dictionary<ElementType, AlchemyPalette>();

        internal static AlchemyPalette Main
        {
            get
            {
                string s = Plugin.AlchemyColour != null ? Plugin.AlchemyColour.Value : null;
                return s != null && s.Trim().Equals("Azure", StringComparison.OrdinalIgnoreCase) ? Azure : Rubedo;
            }
        }

        // An element's colour as a palette: tints toward white above it, shades below.
        internal static AlchemyPalette Of(ElementType el)
        {
            AlchemyPalette p;
            if (elementPals.TryGetValue(el, out p)) return p;
            Color c = Color.white;
            try { c = Infusion.ColorOf(el); } catch (Exception) { }
            c.a = 1f;
            Func<Color, Color32> k = x => { x.a = 1f; return (Color32)x; };
            p = new AlchemyPalette("El" + (int)el, k(c * 0.28f), k(c * 0.55f), k(c), k(Color.Lerp(c, Color.white, 0.45f)), k(Color.Lerp(c, Color.white, 0.85f)));
            elementPals[el] = p;
            return p;
        }

        // ---------- pixel size, layers, the root ----------
        static float ppu;
        internal static float PPU
        {
            get
            {
                if (ppu <= 0f)
                {
                    try { Player p = Elites.Player0; if (p != null && p.spriteRenderer != null && p.spriteRenderer.sprite != null) ppu = p.spriteRenderer.sprite.pixelsPerUnit; }
                    catch (Exception) { }
                }
                return ppu > 0f ? ppu : 16f;
            }
        }

        internal static Vector3 SnapTo(Vector2 v) { return Snap(v); }
        static Vector3 Snap(Vector2 v) { float k = PPU; return new Vector3(Mathf.Round(v.x * k) / k, Mathf.Round(v.y * k) / k, 0f); }

        static int floorLayer = int.MinValue;
        static int FloorLayer
        {
            get
            {
                if (floorLayer == int.MinValue)
                {
                    floorLayer = -1;
                    try { foreach (SortingLayer l in SortingLayer.layers) if (l.name == "Shadow") floorLayer = l.id; } catch (Exception) { }
                }
                return floorLayer;
            }
        }

        // On the floor ("Shadow", the layer the game's own floor trails use), or just above the characters.
        static void Place(SpriteRenderer sr, bool ground, int extra)
        {
            if (ground && FloorLayer != -1) { sr.sortingLayerID = FloorLayer; sr.sortingOrder = 40 + extra; return; }
            Player p = Elites.Player0;
            if (p != null && p.spriteRenderer != null) { sr.sortingLayerID = p.spriteRenderer.sortingLayerID; sr.sortingOrder = p.spriteRenderer.sortingOrder + (ground ? -3 : 30) + extra; }
        }

        static Transform root;
        static Transform Root { get { if (root == null) root = new GameObject("HB_AlchemyArt").transform; return root; } }

        static readonly List<SpriteRenderer> freeBolts = new List<SpriteRenderer>(), freeMotes = new List<SpriteRenderer>(), freeFlips = new List<SpriteRenderer>();
        static SpriteRenderer Take(List<SpriteRenderer> pool, string name)
        {
            while (pool.Count > 0)
            {
                SpriteRenderer sr = pool[pool.Count - 1];
                pool.RemoveAt(pool.Count - 1);
                if (sr != null) { sr.gameObject.SetActive(true); sr.color = Color.white; return sr; }
            }
            GameObject go = new GameObject(name);
            go.transform.SetParent(Root, false);
            return go.AddComponent<SpriteRenderer>();
        }
        static void Give(List<SpriteRenderer> pool, SpriteRenderer sr) { if (sr == null) return; sr.gameObject.SetActive(false); pool.Add(sr); }

        #region pure (pixels only, no Unity objects: tools/alchemy_preview.ps1 renders these to PNG)
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static int Bayer(int x, int y) { return Bayer4[(y & 3) * 4 + (x & 3)]; }
        #endregion

        static Texture2D NewTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.name = "HB_AlchemyArt";
            return t;
        }

        static bool warned, logged;
        static void Warn(string what, Exception ex) { if (warned) return; warned = true; Plugin.Log.LogWarning("ARCANA alchemy art (" + what + "): " + ex.Message); }

        #region pure (pixels only, no Unity objects: tools/alchemy_preview.ps1 renders these to PNG)
        // ---------- glyphs (7x7, top row first): alchemical symbols drawn as pixel art ----------
        internal const int GSun = 0, GMoon = 1, GMercury = 2, GSalt = 3, GSulfur = 4, GCopper = 5, GIron = 6, GFire = 7, GWater = 8, GAir = 9, GEarth = 10, GBolt = 11, GIce = 12;
        static readonly string[][] Glyphs =
        {
            new[] { "..###..", ".#...#.", "#.....#", "#..#..#", "#.....#", ".#...#.", "..###.." }, // sun
            new[] { "..###..", ".##....", "##.....", "##.....", "##.....", ".##....", "..###.." }, // moon
            new[] { ".#...#.", "..###..", ".#...#.", ".#...#.", "..###..", "...#...", "..###.." }, // mercury
            new[] { "..###..", ".#...#.", "#.....#", "#######", "#.....#", ".#...#.", "..###.." }, // salt
            new[] { "...#...", "..#.#..", ".#####.", "...#...", ".#####.", "...#...", "...#..." }, // sulfur
            new[] { "..###..", ".#...#.", ".#...#.", "..###..", "...#...", ".#####.", "...#..." }, // copper
            new[] { "....###", ".....##", "..###.#", ".#...#.", ".#...#.", ".#...#.", "..###.." }, // iron
            new[] { "...#...", "...#...", "..#.#..", "..#.#..", ".#...#.", ".#...#.", "#######" }, // fire
            new[] { "#######", ".#...#.", ".#...#.", "..#.#..", "..#.#..", "...#...", "...#..." }, // water
            new[] { "...#...", "...#...", "..#.#..", "..#.#..", ".#####.", ".#...#.", "#######" }, // air
            new[] { "#######", ".#...#.", ".#####.", "..#.#..", "..#.#..", "...#...", "...#..." }, // earth
            new[] { "....##.", "...##..", "..##...", ".######", "...##..", "..##...", ".##...." }, // lightning
            new[] { "...#...", ".#.#.#.", "..###..", "#######", "..###..", ".#.#.#.", "...#..." }, // ice
        };
        static readonly int[] Band = { GSun, GMercury, GSalt, GSulfur, GMoon, GCopper, GIron, GFire, GAir, GWater, GEarth, GMercury };

        internal static int GlyphOf(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: return GFire;
                case ElementType.Water: return GWater;
                case ElementType.Ice: return GIce;
                case ElementType.Earth: return GEarth;
                case ElementType.Air: return GAir;
                case ElementType.Lightning: return GBolt;
                case ElementType.Chaos: return GMercury;
                default: return GSun;
            }
        }

        // ---------- the canvas: each pixel keeps when the trace reaches it (0..1), -1 if empty ----------
        sealed class Canvas
        {
            internal readonly int S, C;
            internal readonly float[] Order;
            internal Canvas(int r, int margin) { C = r + margin; S = 2 * C + 1; Order = new float[S * S]; for (int i = 0; i < Order.Length; i++) Order[i] = -1f; }

            internal void Plot(int x, int y, float t)
            {
                x += C; y += C;
                if (x < 0 || y < 0 || x >= S || y >= S) return;
                int i = y * S + x;
                if (Order[i] < 0f || t < Order[i]) Order[i] = t;
            }

            // A pixel circle (midpoint), traced clockwise from the top (or counter-clockwise).
            internal void Ring(float r, float t0, float t1, bool ccw, float cx = 0f, float cy = 0f)
            {
                int ri = Mathf.Max(1, Mathf.RoundToInt(r)), ox = Mathf.RoundToInt(cx), oy = Mathf.RoundToInt(cy);
                int x = ri, y = 0, d = 1 - ri;
                while (y <= x)
                {
                    Arc(ox, oy, x, y, t0, t1, ccw); Arc(ox, oy, y, x, t0, t1, ccw); Arc(ox, oy, -y, x, t0, t1, ccw); Arc(ox, oy, -x, y, t0, t1, ccw);
                    Arc(ox, oy, -x, -y, t0, t1, ccw); Arc(ox, oy, -y, -x, t0, t1, ccw); Arc(ox, oy, y, -x, t0, t1, ccw); Arc(ox, oy, x, -y, t0, t1, ccw);
                    y++;
                    if (d < 0) d += 2 * y + 1; else { x--; d += 2 * (y - x) + 1; }
                }
            }

            void Arc(int ox, int oy, int px, int py, float t0, float t1, bool ccw)
            {
                float a = Mathf.Atan2(py, px) * Mathf.Rad2Deg;
                float u = Mathf.Repeat(90f - a, 360f) / 360f;
                if (ccw) u = 1f - u;
                Plot(ox + px, oy + py, t0 + u * (t1 - t0));
            }

            internal void Line(float fx0, float fy0, float fx1, float fy1, float t0, float t1)
            {
                int x0 = Mathf.RoundToInt(fx0), y0 = Mathf.RoundToInt(fy0), x1 = Mathf.RoundToInt(fx1), y1 = Mathf.RoundToInt(fy1);
                int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
                int steps = Mathf.Max(dx, -dy), k = 0;
                if (steps < 0 || steps > 4096) return; // v2.4.64: a NaN or runaway coordinate would loop for billions of steps
                while (true)
                {
                    Plot(x0, y0, t0 + (steps == 0 ? 0f : (t1 - t0) * k / steps));
                    if (x0 == x1 && y0 == y1) break;
                    int e2 = 2 * err;
                    if (e2 >= dy) { err += dy; x0 += sx; }
                    if (e2 <= dx) { err += dx; y0 += sy; }
                    k++;
                }
            }

            // n corners on a circle; step 1 a polygon, step 2 a star (6 and 2: two triangles). Edges drawn in turn.
            internal void Poly(int n, float r, float rotDeg, int step, float t0, float t1, float cx = 0f, float cy = 0f)
            {
                float w = (t1 - t0) / n;
                for (int j = 0; j < n; j++)
                {
                    Vector2 a = Corner(n, r, rotDeg, j, cx, cy), b = Corner(n, r, rotDeg, (j + step) % n, cx, cy);
                    Line(a.x, a.y, b.x, b.y, t0 + j * w, t0 + (j + 1) * w);
                }
            }

            internal static Vector2 Corner(int n, float r, float rotDeg, int i, float cx, float cy)
            {
                float a = (rotDeg + i * 360f / n) * Mathf.Deg2Rad;
                return new Vector2(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a));
            }

            internal void Glyph(int cx, int cy, int g, float t)
            {
                string[] rows = Glyphs[Mathf.Clamp(g, 0, Glyphs.Length - 1)];
                for (int r = 0; r < 7; r++) for (int c = 0; c < 7; c++) if (rows[r][c] == '#') Plot(cx + c - 3, cy + 3 - r, t);
            }

            internal void Dot(float t) { Plot(0, 0, t); Plot(1, 0, t); Plot(0, 1, t); Plot(1, 1, t); }
        }

        static Canvas Draw(Design d, int R, int glyph)
        {
            Canvas c = new Canvas(R, 4);
            switch (d)
            {
                case Design.Hexad:
                {
                    // a double ring, a band of glyphs, an inner ring holding a hexagram with a small circle on each point
                    c.Ring(R, 0f, 0.4f, false);
                    if (R >= 26) c.Ring(R - 2, 0.05f, 0.45f, true);
                    float inner = R - 3;
                    if (R >= 30)
                    {
                        float gr = R - 7.5f;
                        int n = Mathf.Clamp(Mathf.RoundToInt(2f * Mathf.PI * gr / 13f), 6, 12);
                        for (int i = 0; i < n; i++)
                        {
                            float a = (90f - i * 360f / n) * Mathf.Deg2Rad;
                            c.Glyph(Mathf.RoundToInt(gr * Mathf.Cos(a)), Mathf.RoundToInt(gr * Mathf.Sin(a)), Band[i % Band.Length], 0.3f + 0.35f * i / n);
                        }
                        inner = R - 12;
                        c.Ring(inner, 0.25f, 0.6f, false);
                    }
                    c.Poly(6, inner, 90f, 2, 0.5f, 0.85f);
                    if (inner >= 16) for (int i = 0; i < 6; i++) { Vector2 v = Canvas.Corner(6, inner, 90f, i, 0f, 0f); c.Ring(3f, 0.8f, 0.95f, i % 2 == 1, v.x, v.y); }
                    c.Ring(inner * 0.5f, 0.8f, 0.95f, true);
                    if (inner * 0.5f >= 6f) c.Glyph(0, 0, GSun, 0.95f); else c.Dot(0.95f);
                    break;
                }
                case Design.Siphon:
                {
                    // a ring, a downward triangle, arrows pointing in: drawing an element out
                    c.Ring(R, 0f, 0.45f, false);
                    if (R >= 26) c.Ring(R - 2, 0.05f, 0.5f, true);
                    float tri = R - 3;
                    c.Poly(3, tri, -90f, 1, 0.4f, 0.75f);
                    foreach (float deg in new[] { 90f, 210f, 330f })
                    {
                        Vector2 dir = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)), side = new Vector2(-dir.y, dir.x);
                        Vector2 a = dir * (R - 3), b = dir * Mathf.Max(3f, R * 0.55f);
                        c.Line(a.x, a.y, b.x, b.y, 0.55f, 0.75f);
                        Vector2 h1 = b + dir * 2f + side * 2f, h2 = b + dir * 2f - side * 2f;
                        c.Line(b.x, b.y, h1.x, h1.y, 0.75f, 0.8f); c.Line(b.x, b.y, h2.x, h2.y, 0.75f, 0.8f);
                    }
                    c.Ring(tri * 0.45f, 0.7f, 0.9f, false);
                    c.Dot(0.9f);
                    break;
                }
                case Design.Squared:
                {
                    // the squared circle (the old sign of the philosopher's stone): circle, square, circle, triangle,
                    // circle; the four elements between the square and the rim
                    c.Ring(R, 0f, 0.35f, false);
                    c.Ring(R - 2, 0.02f, 0.37f, true);
                    float sq = R - 3, inc = sq * 0.7071f;
                    c.Poly(4, sq, 45f, 1, 0.3f, 0.6f);
                    c.Ring(inc, 0.5f, 0.7f, true);
                    c.Poly(3, inc, 90f, 1, 0.6f, 0.82f);
                    c.Ring(inc * 0.5f, 0.78f, 0.93f, false);
                    if (inc * 0.5f >= 6f) c.Glyph(0, 0, GSun, 0.93f); else c.Dot(0.93f);
                    if (R - 2 - inc >= 8f)
                    {
                        float gr = (inc + R - 2) * 0.5f;
                        c.Glyph(0, Mathf.RoundToInt(gr), GFire, 0.55f); c.Glyph(Mathf.RoundToInt(gr), 0, GAir, 0.6f);
                        c.Glyph(0, -Mathf.RoundToInt(gr), GWater, 0.65f); c.Glyph(-Mathf.RoundToInt(gr), 0, GEarth, 0.7f);
                    }
                    break;
                }
                case Design.Alembic:
                {
                    // a ring and the sign of air (a barred triangle) over the still's mercury
                    c.Ring(R, 0f, 0.4f, false);
                    if (R >= 26) c.Ring(R - 2, 0.05f, 0.45f, true);
                    float tri = R - 3;
                    c.Poly(3, tri, 90f, 1, 0.35f, 0.7f);
                    float y = tri * 0.25f, hw = tri * 0.866f * 0.5f;
                    c.Line(-hw, y, hw, y, 0.65f, 0.8f);
                    if (tri * 0.5f >= 7f) c.Glyph(0, -Mathf.RoundToInt(tri * 0.2f), GMercury, 0.85f); else c.Dot(0.85f);
                    break;
                }
                case Design.Vessel:
                {
                    // the Homunculus' vessel: a ring, a pentagon, a ring, the moon
                    c.Ring(R, 0f, 0.45f, false);
                    if (R >= 26) c.Ring(R - 2, 0.05f, 0.5f, true);
                    float pent = R - 3;
                    c.Poly(5, pent, 90f, 1, 0.35f, 0.75f);
                    c.Ring(pent * 0.809f * 0.9f, 0.65f, 0.88f, false);
                    if (pent * 0.65f >= 6f) c.Glyph(0, 0, GMoon, 0.9f); else c.Dot(0.9f);
                    break;
                }
                case Design.Sunder:
                {
                    // breaking apart: a ring, a square split into four by a cross, a small ring in each quarter
                    c.Ring(R, 0f, 0.45f, false);
                    if (R >= 26) c.Ring(R - 2, 0.05f, 0.5f, true);
                    float sq = (R - 3) * 0.7071f;
                    c.Poly(4, R - 3, 45f, 1, 0.35f, 0.7f);
                    c.Line(-sq, 0f, sq, 0f, 0.6f, 0.8f); c.Line(0f, -sq, 0f, sq, 0.65f, 0.85f);
                    if (sq >= 8f) for (int q = 0; q < 4; q++) c.Ring(Mathf.Max(2f, sq * 0.22f), 0.85f, 0.97f, q % 2 == 1, (q < 2 ? -1f : 1f) * sq * 0.5f, (q % 2 == 0 ? -1f : 1f) * sq * 0.5f);
                    break;
                }
                default:
                {
                    // a small node: a ring (double when there's room) around a glyph
                    c.Ring(R, 0f, 0.6f, false);
                    if (R - 2 >= 5) c.Glyph(0, 0, glyph < 0 ? GSun : glyph, 0.7f); else c.Dot(0.7f);
                    break;
                }
            }
            return c;
        }

        #endregion

        // ---------- array frames ----------
        internal sealed class ArrayFrames { internal Sprite[] Trace, Fade; internal Sprite IdleA, IdleB; internal int R; }
        static readonly Dictionary<string, ArrayFrames> arrayCache = new Dictionary<string, ArrayFrames>();

        static ArrayFrames Frames(Design d, int R, AlchemyPalette pal, int glyph)
        {
            string key = d + "/" + R + "/" + pal.Key + "/" + glyph + "/" + PPU;
            ArrayFrames f;
            if (arrayCache.TryGetValue(key, out f)) return f;
            int n, S, stride;
            Color32[] strip = BuildStrip(d, R, pal, glyph, out n, out S, out stride);
            Texture2D tex = NewTex(stride, S);
            tex.SetPixels32(strip);
            tex.Apply(false, true);
            Func<int, Sprite> sp = i => Sprite.Create(tex, new Rect(i * S, 0, S, S), new Vector2(0.5f, 0.5f), PPU, 0, SpriteMeshType.FullRect);
            f = new ArrayFrames { R = R, Trace = new Sprite[n], Fade = new Sprite[4] };
            for (int k = 0; k < n; k++) f.Trace[k] = sp(k);
            f.IdleA = sp(n); f.IdleB = sp(n + 1);
            for (int k = 0; k < 4; k++) f.Fade[k] = sp(n + 2 + k);
            arrayCache[key] = f;
            return f;
        }

        #region pure (pixels only, no Unity objects: tools/alchemy_preview.ps1 renders these to PNG)
        // The frames of an array side by side: the trace (n), lit, pulse, then four of the dissolve.
        static Color32[] BuildStrip(Design d, int R, AlchemyPalette pal, int glyph, out int n, out int S, out int stride)
        {
            Canvas c = Draw(d, R, glyph);
            n = R >= 28 ? 7 : 4;
            int count = n + 2 + 4;
            S = c.S; stride = S * count;
            Color32[] strip = new Color32[stride * S];
            bool[] on = new bool[S * S];
            for (int k = 0; k < n; k++) Render(c, pal, 0, (k + 1f) / n, k / (float)n, strip, stride, k * S, R, on);
            Render(c, pal, 1, 0f, 0f, strip, stride, n * S, R, on);
            Render(c, pal, 2, 0f, 0f, strip, stride, (n + 1) * S, R, on);
            for (int k = 0; k < 4; k++) Render(c, pal, 3, (k + 1f) / 5f, 0f, strip, stride, (n + 2 + k) * S, R, on);
            return strip;
        }

        // mode 0: traced up to a (the newest part, past b, white-hot); 1: lit; 2: pulse; 3: dissolving by a.
        static void Render(Canvas c, AlchemyPalette pal, int mode, float a, float b, Color32[] dst, int stride, int xoff, int R, bool[] on)
        {
            int S = c.S;
            Array.Clear(on, 0, on.Length);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = y * S + x;
                    float o = c.Order[i];
                    if (o < 0f) continue;
                    bool show; Color32 col;
                    switch (mode)
                    {
                        case 0: show = o <= a; col = o > b ? pal.Core : pal.Light; break;
                        case 1: show = true; col = pal.Light; break;
                        case 2: show = true; col = pal.Core; break;
                        default: show = Bayer(x, y) >= a * 16f; col = a < 0.45f ? pal.Mid : pal.Dark; break;
                    }
                    if (!show) continue;
                    on[i] = true;
                    dst[y * stride + xoff + x] = col;
                }
            if (mode == 3) return;
            float fill = (R - 3f) * (R - 3f);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = y * S + x;
                    if (on[i]) continue;
                    if (Near(on, S, x, y, 1) && !Squeezed(on, S, x, y))
                    {
                        if (mode == 2) dst[y * stride + xoff + x] = pal.Mid;
                        else if (((x + y) & 1) == 0) dst[y * stride + xoff + x] = pal.Dark;
                        continue;
                    }
                    if (mode != 2) continue;
                    if (Near(on, S, x, y, 2)) { if (((x + y) & 1) == 0) dst[y * stride + xoff + x] = pal.Dark; continue; }
                    float dx = x - c.C, dy = y - c.C;
                    if (dx * dx + dy * dy < fill && Bayer(x, y) < 2) { Color32 deep = pal.Deep; deep.a = 170; dst[y * stride + xoff + x] = deep; }
                }
        }

        static bool Squeezed(bool[] on, int S, int x, int y) { return (At(on, S, x - 1, y) && At(on, S, x + 1, y)) || (At(on, S, x, y - 1) && At(on, S, x, y + 1)); }

        static bool Near(bool[] on, int S, int x, int y, int d)
        {
            if (d == 1) return At(on, S, x + 1, y) || At(on, S, x - 1, y) || At(on, S, x, y + 1) || At(on, S, x, y - 1);
            return At(on, S, x + 2, y) || At(on, S, x - 2, y) || At(on, S, x, y + 2) || At(on, S, x, y - 2)
                || At(on, S, x + 1, y + 1) || At(on, S, x - 1, y + 1) || At(on, S, x + 1, y - 1) || At(on, S, x - 1, y - 1);
        }
        static bool At(bool[] on, int S, int x, int y) { return x >= 0 && y >= 0 && x < S && y < S && on[y * S + x]; }
        #endregion

        // ---------- bolts: 16 directions x 3 lengths x 2 variants per palette, on one atlas ----------
        sealed class BoltSet { internal Sprite[] Sprites; internal Vector2[] Ends; }
        static readonly Dictionary<string, BoltSet> boltCache = new Dictionary<string, BoltSet>();
        #region pure (pixels only, no Unity objects: tools/alchemy_preview.ps1 renders these to PNG)
        static readonly int[] Lens = { 9, 16, 26 };
        const int Cell = 40, Dirs = 16, Vars = 2, Total = Dirs * 3 * Vars, Cols = 10;
        #endregion

        static BoltSet Bolts(AlchemyPalette pal)
        {
            string key = pal.Key + "/" + PPU;
            BoltSet set;
            if (boltCache.TryGetValue(key, out set)) return set;
            int W, H, total = Total, cols = Cols;
            int[] start = new int[total * 2];
            Vector2[] ends = new Vector2[total];
            Color32[] px = BuildBoltAtlas(pal, start, ends, out W, out H);
            Texture2D tex = NewTex(W, H);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            set = new BoltSet { Sprites = new Sprite[total], Ends = ends };
            for (int idx = 0; idx < total; idx++)
            {
                int cx = (idx % cols) * Cell, cy = (idx / cols) * Cell;
                set.Sprites[idx] = Sprite.Create(tex, new Rect(cx, cy, Cell, Cell), new Vector2((start[idx * 2] + 0.5f) / Cell, (start[idx * 2 + 1] + 0.5f) / Cell), PPU, 0, SpriteMeshType.FullRect);
            }
            boltCache[key] = set;
            return set;
        }

        #region pure (pixels only, no Unity objects: tools/alchemy_preview.ps1 renders these to PNG)
        // A stone spike breaking out of the floor, h pixels tall: 3 frames rising, 1 standing, 3 crumbling (dithered away).
        // Lit from the left: the left face light, a bright ridge, the right face dark; cracks from a seeded hash; rubble
        // at the base. Row 1 is the ground line (the sprite's pivot).
        static Color32[] BuildSpikeStrip(int h, AlchemyPalette pal, int seed, out int W, out int H, out int n)
        {
            int w = Mathf.Max(5, (int)(h * 0.55f)) | 1, cx = w / 2 + 1;
            W = w + 2; H = h + 3; n = 7;
            Color32[] strip = new Color32[W * n * H];
            float[] rise = { 0.35f, 0.7f, 0.92f, 1f, 1f, 1f, 1f };
            for (int f = 0; f < n; f++)
            {
                int shift = Mathf.RoundToInt((1f - rise[f]) * h);
                float crumble = f >= 4 ? (f - 3) / 4f : 0f;
                for (int yy = 0; yy < h; yy++)
                {
                    int y = yy - shift + 1;
                    if (y < 1 || y >= H) continue;
                    float hw = (w / 2f) * (1f - yy / (float)h) + 0.35f;
                    for (int x = 0; x < W; x++)
                    {
                        float dx = x - cx;
                        if (Mathf.Abs(dx) > hw) continue;
                        if (crumble > 0f && Bayer(x, y) < crumble * 16f) continue;
                        int tone;
                        if (dx <= -hw + 1f) tone = 2;              // the left edge
                        else if (dx < -0.5f) tone = 3;             // the lit face
                        else if (dx < 0.5f) tone = yy > h * 0.55f ? 4 : 3; // the ridge, bright toward the tip
                        else if (dx >= hw - 1f) tone = 0;          // the right edge
                        else tone = 1;                             // the shaded face
                        int hash = (x * 73856093) ^ (yy * 19349663) ^ (seed * 83492791);
                        if (yy < h - 3 && ((hash >> 3) & 15) == 0) tone = Mathf.Max(0, tone - 2); // a crack
                        if (f >= 4) tone = Mathf.Max(0, tone - 1);
                        strip[y * W * n + f * W + x] = pal.Tone(tone);
                    }
                }
                if (f >= 1 && f <= 5)
                {
                    int bw = w / 2 + 2;
                    for (int k = -bw; k <= bw; k++)
                    {
                        int x = cx + k;
                        if (x < 0 || x >= W || Mathf.Abs(k) < w / 2 - 1) continue;
                        if (((x * 31 + f * 7 + seed) & 3) == 0) continue;
                        strip[1 * W * n + f * W + x] = pal.Tone(((x + seed) & 1) == 0 ? 1 : 2);
                        if (((x + f) & 1) == 0) strip[0 * W * n + f * W + x] = pal.Tone(0);
                    }
                }
            }
            return strip;
        }

        // v2.4.43: a fire tornado, F looping frames W x H: a funnel widening upward that sways, its spiral bands scrolling
        // up and around (lit on the left), embers circling outside it. Pivot at the bottom centre.
        static Color32[] BuildTornadoStrip(int W, int H, int F, AlchemyPalette pal, out int stride)
        {
            stride = W * F;
            Color32[] px = new Color32[stride * H];
            float cx = W / 2f;
            for (int f = 0; f < F; f++)
            {
                float ph = f * 2f * Mathf.PI / F;
                for (int y = 0; y < H; y++)
                {
                    float v = y / (float)(H - 1);
                    float hw = 2.5f + (W * 0.42f - 2.5f) * Mathf.Pow(v, 1.25f);
                    float sway = Mathf.Sin(v * 5f + ph) * (1f + v * 2.5f);
                    for (int x = 0; x < W; x++)
                    {
                        float u = (x - cx - sway) / hw;
                        if (Mathf.Abs(u) > 1f) continue;
                        if (v > 0.92f && Bayer(x, y) < (v - 0.92f) * 160f) continue; // a ragged top
                        float band = Mathf.Sin(y * 0.55f - ph * 2f + u * 2.2f);
                        int tone;
                        if (Mathf.Abs(u) > 0.82f) tone = 1;
                        else if (band > 0.55f) tone = u < 0.1f ? 4 : 3;
                        else if (band > -0.1f) tone = u < 0f ? 3 : 2;
                        else tone = u < -0.3f ? 2 : 1;
                        if (y < 3 && tone > 2) tone = 2;
                        px[y * stride + f * W + x] = pal.Tone(tone);
                    }
                }
                for (int k = 0; k < 7; k++) // embers
                {
                    float a = ph + k * 0.9f, h = (k * 0.137f + f * 0.03f) % 1f;
                    int y = Mathf.Clamp((int)(h * (H - 2)) + 1, 0, H - 1);
                    float hw = 2.5f + (W * 0.42f - 2.5f) * Mathf.Pow(y / (float)(H - 1), 1.25f) + 2f;
                    int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * hw);
                    if (x >= 0 && x < W && Mathf.Sin(a) < 0.3f) px[y * stride + f * W + x] = pal.Tone(k % 2 == 0 ? 4 : 3);
                }
            }
            return px;
        }

        // v2.4.43: Sura's Aegis around you: a ring with six runes circling it and a faint fill. 9 levels (how much shield is
        // left: the ring's lit arc, the rest dotted) x 6 turns. Frame = level * 6 + turn.
        static Color32[] BuildBubbleStrip(int R, AlchemyPalette pal, out int S, out int stride)
        {
            S = 2 * R + 5;
            int frames = 54, C0 = S / 2;
            stride = S * frames;
            Color32[] px = new Color32[stride * S];
            for (int level = 0; level < 9; level++)
                for (int turn = 0; turn < 6; turn++)
                {
                    int ox = (level * 6 + turn) * S;
                    float lit = level / 8f;
                    for (int y = 0; y < S; y++)
                        for (int x = 0; x < S; x++)
                        {
                            float dx = x - C0, dy = y - C0, d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d < R - 1.2f && Bayer(x, y) == 0) { Color32 deep = pal.Deep; deep.a = 150; px[y * stride + ox + x] = deep; }
                        }
                    BubbleRing(px, stride, ox, C0, R - 1, lit, pal.Mid, pal.Mid, default(Color32), false);
                    int xx = R, yy = 0, dd = 1 - R;
                    while (yy <= xx)
                    {
                        int[] p = { xx, yy, yy, xx, -yy, xx, -xx, yy, -xx, -yy, -yy, -xx, yy, -xx, xx, -yy };
                        for (int q = 0; q < 16; q += 2)
                        {
                            float a = Mathf.Repeat(90f - Mathf.Atan2(p[q + 1], p[q]) * Mathf.Rad2Deg, 360f) / 360f;
                            int X0 = C0 + p[q], Y0 = C0 + p[q + 1];
                            if (a <= lit) px[Y0 * stride + ox + X0] = ((X0 + Y0) & 3) == 0 ? pal.Core : pal.Light;
                            else if (((X0 + Y0) % 3) == 0) px[Y0 * stride + ox + X0] = pal.Dark;
                        }
                        yy++;
                        if (dd < 0) dd += 2 * yy + 1; else { xx--; dd += 2 * (yy - xx) + 1; }
                    }
                    for (int k = 0; k < 6; k++)
                    {
                        float a = (turn * 10f + k * 60f) * Mathf.Deg2Rad;
                        int rx = C0 + Mathf.RoundToInt(Mathf.Cos(a) * R), ry = C0 + Mathf.RoundToInt(Mathf.Sin(a) * R);
                        for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                        {
                            int X0 = rx + sx - (Mathf.Cos(a) > 0 ? 1 : 0), Y0 = ry + sy - (Mathf.Sin(a) > 0 ? 1 : 0);
                            if (X0 >= 0 && Y0 >= 0 && X0 < S && Y0 < S) px[Y0 * stride + ox + X0] = level > 0 ? pal.Core : pal.Mid;
                        }
                    }
                }
            return px;
        }

        static void BubbleRing(Color32[] px, int stride, int ox, int C0, int R, float lit, Color32 a, Color32 b, Color32 empty, bool dots)
        {
            int x = R, y = 0, d = 1 - R;
            while (y <= x)
            {
                int[] p = { x, y, y, x, -y, x, -x, y, -x, -y, -y, -x, y, -x, x, -y };
                for (int q = 0; q < 16; q += 2)
                {
                    float u = Mathf.Repeat(90f - Mathf.Atan2(p[q + 1], p[q]) * Mathf.Rad2Deg, 360f) / 360f;
                    int X0 = C0 + p[q], Y0 = C0 + p[q + 1];
                    if (u <= lit) px[Y0 * stride + ox + X0] = ((X0 + Y0) & 1) == 0 ? a : b;
                    else if (dots && ((X0 + Y0) % 3) == 0) px[Y0 * stride + ox + X0] = empty;
                }
                y++;
                if (d < 0) d += 2 * y + 1; else { x--; d += 2 * (y - x) + 1; }
            }
        }
        // v2.4.43: Ember Wings: a pair of fire wings in four frames (raised, spread, lowered, spread), drawn by rule: a
        // convex leading edge from the root (by your shoulder) to the tip, feathers hanging under it, longest mid-wing,
        // with scalloped tips; bright along the edge, feather stripes below. The left wing is mirrored, a gap between for
        // your body; and a flame feather (pointing right).
        static readonly string[] FeatherRows = { ".12233..", "12344444", ".12233.." };
        // v2.4.45: dragon wings (they were feathered): an arm bone from the shoulder to a clawed wrist, three finger spars
        // fanning out from it, and membrane stretched between them with scalloped bites along the trailing edge. Four
        // poses (raised, spread, lowered, spread). Bones bright, membrane dark and shaded toward its edge.
        // Per pose: wrist, three finger tips and the membrane's end by the body, in the left wing's own pixels
        // (x 0 = the far tip, the shoulder at x = 19, y = 8; y up).
        static readonly int[][] WingPose =
        {
            new[] { 8, 20,   0, 18,   1, 12,   6, 7,   16, 4 },
            new[] { 7, 15,   0, 11,   2, 5,    8, 3,   16, 4 },
            new[] { 8, 9,    1, 3,    5, 0,    11, 1,  16, 3 },
            new[] { 7, 15,   0, 11,   2, 5,    8, 3,   16, 4 },
        };

        static Color32[] BuildWingStrip(AlchemyPalette pal, out int W, out int H, out int F)
        {
            const int half = 20, gap = 4, rx = 19, ry = 8;
            W = half * 2 + gap; H = 22; F = WingPose.Length;
            Color32[] px = new Color32[W * F * H];
            int[] wing = new int[half * H];
            for (int f = 0; f < F; f++)
            {
                for (int i = 0; i < wing.Length; i++) wing[i] = -1;
                int[] q = WingPose[f];
                int jx = q[0], jy = q[1];
                int[] tx = { q[2], q[4], q[6] }, ty = { q[3], q[5], q[7] };
                int bx = q[8], by = q[9];
                // membrane: the polygon shoulder, wrist, tips, body end; then a scalloped bite between each pair of tips
                int[] polyX = { rx, jx, tx[0], tx[1], tx[2], bx }, polyY = { ry, jy, ty[0], ty[1], ty[2], by };
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < half; x++)
                        if (Inside(polyX, polyY, x + 0.5f, y + 0.5f)) wing[y * half + x] = 1;
                int[] ex = { tx[0], tx[1], tx[2], bx }, ey = { ty[0], ty[1], ty[2], by };
                for (int k = 0; k < 3; k++)
                {
                    float mx = (ex[k] + ex[k + 1]) * 0.5f, my = (ey[k] + ey[k + 1]) * 0.5f;
                    float dx = mx - jx, dy = my - jy, dl = Mathf.Sqrt(dx * dx + dy * dy);
                    float seg = Mathf.Sqrt((ex[k + 1] - ex[k]) * (ex[k + 1] - ex[k]) + (ey[k + 1] - ey[k]) * (ey[k + 1] - ey[k]));
                    float r = seg * 0.42f;
                    if (dl < 0.01f || r < 1.2f) continue;
                    float cx = mx + dx / dl * r * 0.7f, cy = my + dy / dl * r * 0.7f;
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < half; x++)
                        {
                            float ddx = x + 0.5f - cx, ddy = y + 0.5f - cy;
                            if (ddx * ddx + ddy * ddy < r * r) wing[y * half + x] = -1;
                        }
                }
                // shade: dark maroon membrane with a little dithered glow, its rim glowing
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < half; x++)
                    {
                        if (wing[y * half + x] < 0) continue;
                        bool edge = x == 0 || y == 0 || x == half - 1 || y == H - 1 || wing[y * half + x - 1] < 0 || wing[y * half + x + 1] < 0 || wing[(y - 1) * half + x] < 0 || wing[(y + 1) * half + x] < 0;
                        wing[y * half + x] = edge ? 2 : (((x + y) & 3) == 0 ? 1 : 0); // dark membrane, a glowing rim
                    }
                // bones: the arm (two pixels thick), the fingers, a claw at the wrist
                WingLine(wing, half, H, rx, ry, jx, jy, 3);
                WingLine(wing, half, H, rx, ry + 1, jx, jy + 1, 2);
                for (int k = 0; k < 3; k++) { WingLine(wing, half, H, jx, jy, tx[k], ty[k], 2); WingSet(wing, half, H, tx[k], ty[k], 3); }
                WingSet(wing, half, H, jx, jy, 4); WingSet(wing, half, H, jx - 1, jy + 1, 4); WingSet(wing, half, H, jx - 2, jy + 1, 3);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < half; x++)
                    {
                        int tone = wing[y * half + x];
                        if (tone < 0) continue;
                        Color32 col = pal.Tone(tone);
                        px[y * W * F + f * W + x] = col;
                        px[y * W * F + f * W + (W - 1 - x)] = col;
                    }
            }
            return px;
        }

        static bool Inside(int[] xs, int[] ys, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = xs.Length - 1; i < xs.Length; j = i++)
                if (((ys[i] > y) != (ys[j] > y)) && (x < (xs[j] - xs[i]) * (y - ys[i]) / (float)(ys[j] - ys[i]) + xs[i])) c = !c;
            return c;
        }

        static void WingSet(int[] w, int W, int H, int x, int y, int tone) { if (x >= 0 && y >= 0 && x < W && y < H) w[y * W + x] = tone; }

        static void WingLine(int[] w, int W, int H, int x0, int y0, int x1, int y1, int tone)
        {
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
            while (true)
            {
                WingSet(w, W, H, x0, y0, tone);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }
        // v2.4.45: a crackling beam segment (16 x 11, 4 frames, laid end to end): a wobbling white core, light and mid
        // layers, a dithered outer glow, sparks flicking off it. Pivot at its left middle.
        static Color32[] BuildBeamStrip(AlchemyPalette pal, out int W, out int H, out int F)
        {
            W = 16; H = 11; F = 4;
            int cy = 5;
            Color32[] px = new Color32[W * F * H];
            for (int f = 0; f < F; f++)
                for (int x = 0; x < W; x++)
                {
                    int wob = Mathf.RoundToInt(Mathf.Sin(x * 0.8f + f * 3.1f) * 0.7f);
                    for (int dy = -4; dy <= 4; dy++)
                    {
                        int y = cy + wob + dy, ad = Mathf.Abs(dy), tone = -1;
                        if (ad == 0) tone = 4;
                        else if (ad == 1) tone = 3;
                        else if (ad == 2) tone = (x + f) % 3 == 0 ? 3 : 2;
                        else if (ad == 3) tone = ((x + f) & 1) == 0 ? 1 : -1;
                        else if (((x * 7 + f * 5 + (dy > 0 ? 3 : 0)) % 11) == 0) tone = 3;
                        if (tone >= 0 && y >= 0 && y < H) px[y * W * F + f * W + x] = pal.Tone(tone);
                    }
                }
            return px;
        }

        static Color32[] BuildFeather(AlchemyPalette pal, out int W, out int H)
        {
            W = FeatherRows[0].Length; H = FeatherRows.Length;
            Color32[] px = new Color32[W * H];
            for (int r = 0; r < H; r++) for (int c = 0; c < W; c++) { char ch = FeatherRows[r][c]; if (ch >= '0' && ch <= '4') px[(H - 1 - r) * W + c] = pal.Tone(ch - '0'); }
            return px;
        }
        // Every arc drawn into one atlas: a cell per direction, length and variant; start and end pixels per cell.
        static Color32[] BuildBoltAtlas(AlchemyPalette pal, int[] start, Vector2[] ends, out int W, out int H)
        {
            int total = Total, rows = (total + Cols - 1) / Cols; W = Cols * Cell; H = rows * Cell;
            Color32[] px = new Color32[W * H];
            byte[] mark = new byte[Cell * Cell];
            System.Random rng = new System.Random(7919);
            for (int idx = 0; idx < total; idx++)
            {
                int d = idx / (Lens.Length * Vars), l = (idx / Vars) % Lens.Length;
                Array.Clear(mark, 0, mark.Length);
                float ang = d * 22.5f * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), perp = new Vector2(-dir.y, dir.x);
                int L = Lens[l];
                Vector2 s = new Vector2(Cell / 2f, Cell / 2f) - dir * (L / 2f), e = s + dir * L;
                int sx = Mathf.RoundToInt(s.x), sy = Mathf.RoundToInt(s.y), ex = Mathf.RoundToInt(e.x), ey = Mathf.RoundToInt(e.y);
                int segs = Mathf.Max(2, L / 4), maxJ = L >= 14 ? 3 : 2, sign = rng.Next(2) == 0 ? 1 : -1;
                int x0 = sx, y0 = sy, mx = sx, my = sy;
                for (int k = 1; k <= segs; k++)
                {
                    int nx, ny;
                    if (k == segs) { nx = ex; ny = ey; }
                    else
                    {
                        Vector2 b = s + dir * (L * k / (float)segs);
                        int j = rng.Next(6) == 0 ? 0 : rng.Next(1, maxJ + 1) * sign;
                        sign = -sign;
                        nx = Mathf.RoundToInt(b.x + perp.x * j); ny = Mathf.RoundToInt(b.y + perp.y * j);
                    }
                    Mark(mark, x0, y0, nx, ny, 3);
                    if (k == segs / 2) { mx = nx; my = ny; }
                    x0 = nx; y0 = ny;
                }
                if (L >= 16 && rng.Next(10) < 6)
                {
                    float bang = ang + (rng.Next(2) == 0 ? 1f : -1f) * (0.5f + (float)rng.NextDouble() * 0.35f);
                    Vector2 bd = new Vector2(Mathf.Cos(bang), Mathf.Sin(bang)), bp = new Vector2(-bd.y, bd.x);
                    float bl = L * 0.35f;
                    int j = rng.Next(2) == 0 ? 1 : -1;
                    Vector2 m1 = new Vector2(mx, my) + bd * (bl * 0.5f) + bp * j, m2 = new Vector2(mx, my) + bd * bl;
                    Mark(mark, mx, my, Mathf.RoundToInt(m1.x), Mathf.RoundToInt(m1.y), 2);
                    Mark(mark, Mathf.RoundToInt(m1.x), Mathf.RoundToInt(m1.y), Mathf.RoundToInt(m2.x), Mathf.RoundToInt(m2.y), 2);
                }
                int cx = (idx % Cols) * Cell, cy = (idx / Cols) * Cell;
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                    {
                        byte m = mark[y * Cell + x];
                        Color32 col;
                        if (m == 3) col = pal.Core;
                        else if (m == 2) col = pal.Light;
                        else
                        {
                            byte n = Max4(mark, x, y);
                            if (n == 3) col = pal.Mid; else if (n == 2) col = pal.Dark; else continue;
                        }
                        px[(cy + y) * W + cx + x] = col;
                    }
                start[idx * 2] = sx; start[idx * 2 + 1] = sy;
                ends[idx] = new Vector2(ex - sx, ey - sy);
            }
            return px;
        }

        static void Mark(byte[] mark, int x0, int y0, int x1, int y1, byte v)
        {
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
            while (true)
            {
                if (x0 >= 0 && y0 >= 0 && x0 < Cell && y0 < Cell && mark[y0 * Cell + x0] < v) mark[y0 * Cell + x0] = v;
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        static byte Max4(byte[] mark, int x, int y)
        {
            byte m = 0;
            if (x > 0) m = (byte)Mathf.Max(m, mark[y * Cell + x - 1]);
            if (x < Cell - 1) m = (byte)Mathf.Max(m, mark[y * Cell + x + 1]);
            if (y > 0) m = (byte)Mathf.Max(m, mark[(y - 1) * Cell + x]);
            if (y < Cell - 1) m = (byte)Mathf.Max(m, mark[(y + 1) * Cell + x]);
            return m;
        }

        #endregion

        // ---------- motes and ripples ----------
        static Sprite dot1, dot2;
        static void Dots()
        {
            if (dot1 != null && dot2 != null) return;
            Texture2D t = NewTex(3, 2);
            Color32[] w = new Color32[6];
            for (int i = 0; i < 6; i++) w[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(w);
            t.Apply(false, true);
            dot1 = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), PPU, 0, SpriteMeshType.FullRect);
            dot2 = Sprite.Create(t, new Rect(1, 0, 2, 2), new Vector2(0.5f, 0.5f), PPU, 0, SpriteMeshType.FullRect);
        }

        static readonly Dictionary<string, Sprite[]> rippleCache = new Dictionary<string, Sprite[]>();
        static readonly int[] RippleRadii = { 2, 4, 6, 8, 11 };
        static Sprite[] Ripples(AlchemyPalette pal)
        {
            string key = pal.Key + "/" + PPU;
            Sprite[] r;
            if (rippleCache.TryGetValue(key, out r)) return r;
            int C0 = 12, S = 2 * C0 + 1, n = RippleRadii.Length;
            Color32[] px = new Color32[S * n * S];
            Color32[] tones = { pal.Core, pal.Light, pal.Light, pal.Mid, pal.Dark };
            for (int k = 0; k < n; k++)
            {
                int ri = RippleRadii[k], x = ri, y = 0, d = 1 - ri;
                while (y <= x)
                {
                    int[] pts = { x, y, y, x, -y, x, -x, y, -x, -y, -y, -x, y, -x, x, -y };
                    for (int q = 0; q < 16; q += 2)
                    {
                        int X = C0 + pts[q], Y = C0 + pts[q + 1];
                        if (k == n - 1 && ((X + Y) & 1) == 1) continue;
                        px[Y * S * n + k * S + X] = tones[k];
                    }
                    y++;
                    if (d < 0) d += 2 * y + 1; else { x--; d += 2 * (y - x) + 1; }
                }
            }
            Texture2D tex = NewTex(S * n, S);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            r = new Sprite[n];
            for (int k = 0; k < n; k++) r[k] = Sprite.Create(tex, new Rect(k * S, 0, S, S), new Vector2(0.5f, 0.5f), PPU, 0, SpriteMeshType.FullRect);
            rippleCache[key] = r;
            return r;
        }

        static readonly Dictionary<string, Sprite[]> spikeCache = new Dictionary<string, Sprite[]>();
        static Sprite[] Spikes(int h, AlchemyPalette pal, int seed)
        {
            string key = h + "/" + seed + "/" + pal.Key + "/" + PPU;
            Sprite[] r;
            if (spikeCache.TryGetValue(key, out r)) return r;
            int W, H, n;
            Color32[] px = BuildSpikeStrip(h, pal, seed, out W, out H, out n);
            Texture2D tex = NewTex(W * n, H);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            r = new Sprite[n];
            int cx = (Mathf.Max(5, (int)(h * 0.55f)) | 1) / 2 + 1;
            for (int k = 0; k < n; k++) r[k] = Sprite.Create(tex, new Rect(k * W, 0, W, H), new Vector2((cx + 0.5f) / W, 1.5f / H), PPU, 0, SpriteMeshType.FullRect);
            spikeCache[key] = r;
            return r;
        }

        // A stone spike breaks out of the floor at a point, stands, then crumbles.
        internal static void Spike(Vector2 at, int heightPx, float hold, AlchemyPalette pal = null)
        {
            try
            {
                pal = pal ?? Stone;
                int h = Mathf.Clamp(heightPx, 8, 40);
                SpriteRenderer sr = Take(freeFlips, "HB_AlchemySpike");
                FlipInst f = new FlipInst { Sr = sr, Frames = Spikes(h, pal, UnityEngine.Random.Range(0, 3)), FrameTime = 0.04f, Durations = new[] { 0.035f, 0.035f, 0.035f, Mathf.Max(0.05f, hold), 0.05f, 0.05f, 0.05f } };
                sr.sprite = f.Frames[0];
                Player p = Elites.Player0;
                if (p != null && p.spriteRenderer != null) { sr.sortingLayerID = p.spriteRenderer.sortingLayerID; sr.sortingOrder = p.spriteRenderer.sortingOrder + (at.y < p.transform.position.y ? 4 : -4); }
                sr.transform.position = Snap(at);
                flips.Add(f);
            }
            catch (Exception ex) { Warn("spike", ex); }
        }

        static readonly Dictionary<string, Sprite[]> loopCache = new Dictionary<string, Sprite[]>();
        static Sprite[] Strip(string key, Color32[] px, int w, int h, int n, Vector2 pivot)
        {
            Sprite[] r;
            if (loopCache.TryGetValue(key, out r)) return r;
            Texture2D tex = NewTex(w * n, h);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            r = new Sprite[n];
            for (int k = 0; k < n; k++) r[k] = Sprite.Create(tex, new Rect(k * w, 0, w, h), pivot, PPU, 0, SpriteMeshType.FullRect);
            loopCache[key] = r;
            return r;
        }

        internal static Sprite[] TornadoFrames(AlchemyPalette pal)
        {
            pal = pal ?? Of(ElementType.Fire);
            string key = "tornado/" + pal.Key + "/" + PPU;
            Sprite[] r; if (loopCache.TryGetValue(key, out r)) return r;
            int stride; const int W = 34, H = 52, F = 8;
            return Strip(key, BuildTornadoStrip(W, H, F, pal, out stride), W, H, F, new Vector2(0.5f, 0.02f));
        }

        internal static Sprite[] BubbleFrames(int R, AlchemyPalette pal)
        {
            string key = "bubble/" + R + "/" + pal.Key + "/" + PPU;
            Sprite[] r; if (loopCache.TryGetValue(key, out r)) return r;
            int S, stride;
            Color32[] px = BuildBubbleStrip(R, pal, out S, out stride);
            return Strip(key, px, S, S, 54, new Vector2(0.5f, 0.5f));
        }

        internal static Sprite[] WingFramesFor(AlchemyPalette pal)
        {
            string key = "wings/" + pal.Key + "/" + PPU;
            Sprite[] r; if (loopCache.TryGetValue(key, out r)) return r;
            int W, H, F;
            Color32[] px = BuildWingStrip(pal, out W, out H, out F);
            return Strip(key, px, W, H, F, new Vector2(0.5f, 8.5f / H)); // the shoulder joint
        }

        internal static Sprite[] BeamFrames(AlchemyPalette pal)
        {
            string key = "beam/" + pal.Key + "/" + PPU;
            Sprite[] r; if (loopCache.TryGetValue(key, out r)) return r;
            int W, H, F;
            Color32[] px = BuildBeamStrip(pal, out W, out H, out F);
            return Strip(key, px, W, H, F, new Vector2(0f, 0.5f));
        }

        // v2.4.46: a slime in the game's slime style (dark goo, white eyes, a glossy highlight), for when the game's own
        // blob sprite can't be decoded.
        static readonly string[] SlimeRows = { "...####...", "..#+ooo#..", ".#+oooooo#", "#oowooowo#", "#oooooooo#", "#ooooooo.#", ".########." };
        static Sprite slime;
        internal static Sprite SlimeSprite()
        {
            if (slime != null) return slime;
            int W = SlimeRows[0].Length, H = SlimeRows.Length;
            Color32[] px = new Color32[W * H];
            for (int r = 0; r < H; r++)
                for (int c = 0; c < W; c++)
                {
                    Color32 col;
                    switch (SlimeRows[r][c])
                    {
                        case '#': col = C(14, 13, 13); break;
                        case 'o': col = r < 3 ? C(51, 50, 57) : C(40, 39, 45); break;
                        case 'w': col = C(255, 255, 255); break;
                        case '+': col = new Color32(255, 255, 255, 120); break;
                        default: continue;
                    }
                    px[(H - 1 - r) * W + c] = col;
                }
            slime = Strip("slime/" + PPU, px, W, H, 1, new Vector2(0.5f, 0f))[0];
            return slime;
        }

        internal static Sprite FeatherFor(AlchemyPalette pal)
        {
            string key = "feather/" + pal.Key + "/" + PPU;
            Sprite[] r; if (loopCache.TryGetValue(key, out r)) return r[0];
            int W, H;
            Color32[] px = BuildFeather(pal, out W, out H);
            return Strip(key, px, W, H, 1, new Vector2(0.5f, 0.5f))[0];
        }

        // A looping flipbook that follows something (a tornado on the Fire Cyclone's vortex) until it's gone or time's up.
        internal static SpriteRenderer Loop(Sprite[] frames, Transform follow, Vector2 offset, float seconds, float frameTime, int scale, int orderOffset)
        {
            try
            {
                if (frames == null || frames.Length == 0) return null;
                SpriteRenderer sr = new GameObject("HB_AlchemyLoop").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(Root, false);
                sr.sprite = frames[0];
                sr.transform.localScale = new Vector3(scale, scale, 1f);
                loops.Add(new LoopInst { Sr = sr, Frames = frames, Follow = follow, Offset = offset, Until = Time.time + seconds, FrameTime = frameTime, Order = orderOffset, Following = follow != null });
                StepLoop(loops[loops.Count - 1], 0f);
                return sr;
            }
            catch (Exception ex) { Warn("loop", ex); return null; }
        }

        sealed class LoopInst { internal SpriteRenderer Sr; internal Sprite[] Frames; internal Transform Follow; internal bool Following; internal Vector2 Offset; internal float Until, FrameTime, Age; internal int Order; }
        static readonly List<LoopInst> loops = new List<LoopInst>();

        static bool StepLoop(LoopInst l, float dt)
        {
            if (l.Sr == null) return false;
            if (Time.time >= l.Until || (l.Following && l.Follow == null)) { UnityEngine.Object.Destroy(l.Sr.gameObject); return false; }
            l.Age += dt;
            l.Sr.sprite = l.Frames[(int)(l.Age / l.FrameTime) % l.Frames.Length];
            if (l.Follow != null) l.Sr.transform.position = Snap((Vector2)l.Follow.position + l.Offset);
            Player p = Elites.Player0;
            if (p != null && p.spriteRenderer != null) { l.Sr.sortingLayerID = p.spriteRenderer.sortingLayerID; l.Sr.sortingOrder = p.spriteRenderer.sortingOrder + l.Order; }
            return true;
        }

        // ---------- running effects ----------
        sealed class BoltInst { internal SpriteRenderer Sr; internal float Age, Life; internal Color Decay; internal bool Decayed; }
        sealed class MoteInst { internal SpriteRenderer Sr; internal Vector2 Pos, Vel; internal float Age, Life; internal AlchemyPalette Pal; internal Transform Home; internal int Tone = -1; }
        sealed class FlipInst { internal SpriteRenderer Sr; internal Sprite[] Frames; internal float Age, FrameTime; internal float[] Durations; }
        sealed class Later { internal float At; internal Action Do; }

        static readonly List<AlchemyArray> arrays = new List<AlchemyArray>();
        static readonly List<BoltInst> bolts = new List<BoltInst>();
        static readonly List<MoteInst> motes = new List<MoteInst>();
        static readonly List<FlipInst> flips = new List<FlipInst>();
        static readonly List<Later> later = new List<Later>();
        const int MaxBolts = 260, MaxMotes = 220;
        const float TraceFrame = 0.045f, FadeFrame = 0.05f;

        internal static void After(float seconds, Action a) { if (a != null) later.Add(new Later { At = Time.time + seconds, Do = a }); }

        // A transmutation array on the floor at a point (or following someone), radius in world units.
        internal static AlchemyArray Circle(Design d, Vector2 at, float radius, float seconds, AlchemyPalette pal, Transform follow = null, Func<bool> bright = null, float arcRate = 5f, int glyph = -1)
        {
            try
            {
                if (pal == null) pal = Main;
                int R = Mathf.Clamp(Mathf.RoundToInt(radius * PPU), 6, 96);
                ArrayFrames f = Frames(d, R, pal, glyph);
                SpriteRenderer sr = new GameObject("HB_AlchemyArray").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(Root, false);
                sr.sprite = f.Trace[0];
                Place(sr, true, 0);
                sr.transform.position = Snap(at);
                if (!logged) { logged = true; Plugin.Log.LogInfo("ARCANA alchemy art: " + PPU + " px per unit, floor layer " + (FloorLayer != -1 ? "Shadow" : "none (under the player)") + ", palette " + pal.Key); }
                AlchemyArray a = new AlchemyArray { Sr = sr, F = f, At = at, Follow = follow, Bright = bright, Pal = pal, Secs = Mathf.Max(seconds, f.Trace.Length * TraceFrame + 0.05f), ArcRate = arcRate };
                arrays.Add(a);
                return a;
            }
            catch (Exception ex) { Warn("array", ex); return null; }
        }

        // One arc from a point in a direction (degrees); length 0, 1 or 2. Returns where it ends.
        internal static Vector2 Bolt(Vector2 at, float angleDeg, int len, AlchemyPalette pal, bool ground, float life = 0.07f)
        {
            Vector3 snapped = Snap(at);
            try
            {
                if (bolts.Count >= MaxBolts) return at;
                BoltSet set = Bolts(pal ?? Main);
                int d = ((Mathf.RoundToInt(angleDeg / 22.5f) % Dirs) + Dirs) % Dirs, l = Mathf.Clamp(len, 0, Lens.Length - 1), v = UnityEngine.Random.Range(0, Vars);
                int idx = (d * Lens.Length + l) * Vars + v;
                SpriteRenderer sr = Take(freeBolts, "HB_AlchemyArc");
                sr.sprite = set.Sprites[idx];
                Place(sr, ground, 3);
                sr.transform.position = snapped;
                Color32 m = (pal ?? Main).Mid;
                bolts.Add(new BoltInst { Sr = sr, Life = life, Decay = new Color(Mathf.Min(1f, m.r / 255f * 1.15f), Mathf.Min(1f, m.g / 255f * 1.15f), Mathf.Min(1f, m.b / 255f * 1.15f), 1f) });
                return (Vector2)snapped + set.Ends[idx] / PPU;
            }
            catch (Exception ex) { Warn("arc", ex); return at; }
        }

        // Arcs end to end from a to b, each re-aimed at b with a little wander.
        internal static void Chain(Vector2 a, Vector2 b, AlchemyPalette pal, bool ground, float wander = 28f)
        {
            Vector2 cur = a;
            for (int guard = 0; guard < 24; guard++)
            {
                Vector2 to = b - cur;
                float px = to.magnitude * PPU;
                if (px < 4f) break;
                int len = px > 24f ? 2 : px > 13f ? 1 : 0;
                float ang = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg + UnityEngine.Random.Range(-wander, wander);
                Vector2 next = Bolt(cur, ang, len, pal, ground);
                if ((next - cur).sqrMagnitude < 0.0001f) break;
                cur = next;
            }
        }

        internal static void Motes(Vector2 at, int n, AlchemyPalette pal, float spread = 0.4f, float rise = 1.6f)
        {
            try
            {
                Dots();
                for (int i = 0; i < n && motes.Count < MaxMotes; i++)
                {
                    SpriteRenderer sr = Take(freeMotes, "HB_AlchemyMote");
                    sr.sprite = UnityEngine.Random.value < 0.35f ? dot2 : dot1;
                    Place(sr, false, 4);
                    MoteInst m = new MoteInst { Sr = sr, Pos = at + UnityEngine.Random.insideUnitCircle * spread, Vel = new Vector2(UnityEngine.Random.Range(-0.3f, 0.3f), rise * UnityEngine.Random.Range(0.6f, 1.2f)), Life = UnityEngine.Random.Range(0.35f, 0.7f), Pal = pal ?? Main };
                    sr.transform.position = Snap(m.Pos);
                    motes.Add(m);
                }
            }
            catch (Exception ex) { Warn("motes", ex); }
        }

        // Motes thrown out from a point that then fly to someone (an element drawn out of an enemy, into you).
        internal static void Stream(Vector2 from, Transform to, int n, AlchemyPalette pal)
        {
            try
            {
                Dots();
                for (int i = 0; i < n && motes.Count < MaxMotes; i++)
                {
                    SpriteRenderer sr = Take(freeMotes, "HB_AlchemyMote");
                    sr.sprite = i % 3 == 0 ? dot2 : dot1;
                    Place(sr, false, 4);
                    MoteInst m = new MoteInst { Sr = sr, Pos = from + UnityEngine.Random.insideUnitCircle * 0.3f, Vel = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(1.5f, 3.5f), Life = 1.1f, Pal = pal ?? Main, Home = to };
                    sr.transform.position = Snap(m.Pos);
                    motes.Add(m);
                }
            }
            catch (Exception ex) { Warn("stream", ex); }
        }

        internal static void Ripple(Vector2 at, AlchemyPalette pal)
        {
            try
            {
                SpriteRenderer sr = Take(freeFlips, "HB_AlchemyRipple");
                FlipInst f = new FlipInst { Sr = sr, Frames = Ripples(pal ?? Main), FrameTime = 0.04f };
                sr.sprite = f.Frames[0];
                Place(sr, true, 2);
                sr.transform.position = Snap(at);
                flips.Add(f);
            }
            catch (Exception ex) { Warn("ripple", ex); }
        }

        // The reaction at the alchemist's feet: arcs leap out along the floor and up, sparks rise, a ripple.
        internal static void Clap(Vector2 at, AlchemyPalette pal, bool small = false)
        {
            pal = pal ?? Main;
            Ripple(at, pal);
            Action burst = () =>
            {
                int n = small ? 5 : 8;
                float off = UnityEngine.Random.Range(0f, 360f);
                for (int i = 0; i < n; i++)
                {
                    float a = off + i * 360f / n + UnityEngine.Random.Range(-14f, 14f);
                    Vector2 dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                    Bolt(at + dir * 0.15f, a, small ? 0 : UnityEngine.Random.Range(0, 2), pal, true);
                }
                Bolt(at, 90f + UnityEngine.Random.Range(-30f, 30f), 1, pal, false);
            };
            burst();
            After(0.05f, burst);
            if (!small) After(0.1f, burst);
            Motes(at, small ? 3 : 6, pal, 0.3f, 1.8f);
        }

        // A burst of arcs radiating from a point to a radius (the Great Work's end).
        internal static void Nova(Vector2 at, float r, AlchemyPalette pal)
        {
            pal = pal ?? Main;
            Action wave = () =>
            {
                float off = UnityEngine.Random.Range(0f, 22.5f);
                for (int i = 0; i < 16; i++)
                {
                    float a = (off + i * 22.5f) * Mathf.Deg2Rad;
                    Chain(at, at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * UnityEngine.Random.Range(0.7f, 1f), pal, true, 18f);
                }
            };
            wave();
            After(0.07f, wave);
            After(0.14f, wave);
            Ripple(at, pal);
            Motes(at, 14, pal, r * 0.4f, 2.2f);
        }

        // ---------- the frame tick (from Plugin.Update) ----------
        internal static void Tick()
        {
            if (arrays.Count == 0 && bolts.Count == 0 && motes.Count == 0 && flips.Count == 0 && later.Count == 0 && loops.Count == 0) return;
            try
            {
                float dt = Time.deltaTime, now = Time.time;
                for (int i = later.Count - 1; i >= 0; i--)
                {
                    if (i >= later.Count || now < later[i].At) continue;
                    Action a = later[i].Do;
                    later.RemoveAt(i);
                    try { a(); } catch (Exception) { }
                }

                for (int i = bolts.Count - 1; i >= 0; i--)
                {
                    BoltInst b = bolts[i];
                    if (b.Sr == null) { Drop(bolts, i); continue; }
                    b.Age += dt;
                    if (b.Age >= b.Life) { Give(freeBolts, b.Sr); Drop(bolts, i); }
                    else if (!b.Decayed && b.Age >= b.Life * 0.5f) { b.Sr.color = b.Decay; b.Decayed = true; }
                }

                for (int i = motes.Count - 1; i >= 0; i--)
                {
                    MoteInst m = motes[i];
                    if (m.Sr == null) { Drop(motes, i); continue; }
                    m.Age += dt;
                    bool done = m.Age >= m.Life;
                    if (m.Home != null)
                    {
                        Vector2 d = (Vector2)m.Home.position + new Vector2(0f, 0.4f) - m.Pos;
                        if (d.magnitude < 0.25f) done = true;
                        m.Vel += d.normalized * 22f * dt;
                        m.Vel *= Mathf.Clamp01(1f - 2.5f * dt);
                    }
                    if (done) { Give(freeMotes, m.Sr); Drop(motes, i); continue; }
                    m.Pos += m.Vel * dt;
                    m.Sr.transform.position = Snap(m.Pos);
                    float f = m.Age / m.Life;
                    int tone = f < 0.2f ? 4 : f < 0.45f ? 3 : f < 0.7f ? 2 : 1;
                    if (tone != m.Tone) { m.Tone = tone; m.Sr.color = m.Pal.Tone(tone); }
                }

                for (int i = flips.Count - 1; i >= 0; i--)
                {
                    FlipInst f = flips[i];
                    if (f.Sr == null) { Drop(flips, i); continue; }
                    f.Age += dt;
                    int k = (int)(f.Age / f.FrameTime);
                    if (f.Durations != null) { float acc = 0f; k = f.Durations.Length; for (int q = 0; q < f.Durations.Length; q++) { acc += f.Durations[q]; if (f.Age < acc) { k = q; break; } } }
                    if (k >= f.Frames.Length) { Give(freeFlips, f.Sr); Drop(flips, i); continue; }
                    f.Sr.sprite = f.Frames[k];
                }

                for (int i = loops.Count - 1; i >= 0; i--) if (!StepLoop(loops[i], dt)) Drop(loops, i);

                for (int i = arrays.Count - 1; i >= 0; i--)
                {
                    AlchemyArray a = arrays[i];
                    if (a.Sr == null) { Drop(arrays, i); continue; }
                    if (!StepArray(a, dt, now)) { UnityEngine.Object.Destroy(a.Sr.gameObject); Drop(arrays, i); }
                }
            }
            catch (Exception ex) { Warn("tick", ex); }
        }

        static void Drop<T>(List<T> l, int i) { int last = l.Count - 1; l[i] = l[last]; l.RemoveAt(last); }

        static bool StepArray(AlchemyArray a, float dt, float now)
        {
            a.Age += dt;
            if (a.Follow != null) a.At = a.Follow.position;
            a.Sr.transform.position = Snap(a.At);
            float rim = a.F.R / PPU;
            if (a.Ending)
            {
                a.EndAge += dt;
                int k = (int)(a.EndAge / FadeFrame);
                if (k >= a.F.Fade.Length) return false;
                a.Sr.sprite = a.F.Fade[k];
                return true;
            }
            float trace = a.F.Trace.Length * TraceFrame;
            if (a.Age < trace)
            {
                int k = Mathf.Min((int)(a.Age / TraceFrame), a.F.Trace.Length - 1);
                a.Sr.sprite = a.F.Trace[k];
                // arcs chase the tip of the outer ring as it's drawn
                if (now >= a.NextTip)
                {
                    a.NextTip = now + 0.03f;
                    float deg = 90f - Mathf.Clamp01(a.Age / (trace * 0.4f)) * 360f;
                    Vector2 rimAt = a.At + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * rim;
                    Bolt(rimAt, deg - 90f + UnityEngine.Random.Range(-20f, 20f), rim > 1.5f ? 1 : 0, a.Pal, true);
                }
                return true;
            }
            if (a.Age >= a.Secs) { a.End(); return true; }
            bool bright = false;
            try { bright = a.Bright != null && a.Bright(); } catch (Exception) { }
            if (now >= a.NextPulse) { a.PulseUntil = now + 0.09f; a.NextPulse = now + (bright ? 0.3f : 0.9f) + UnityEngine.Random.Range(0f, 0.12f); }
            a.Sr.sprite = now < a.PulseUntil ? a.F.IdleB : a.F.IdleA;
            if (a.ArcRate > 0f && now >= a.NextArc)
            {
                a.NextArc = now + 1f / (a.ArcRate * (bright ? 1.6f : 1f));
                float deg = UnityEngine.Random.Range(0f, 360f);
                Vector2 rimAt = a.At + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * rim;
                if (UnityEngine.Random.value < 0.6f) Bolt(rimAt, deg + (UnityEngine.Random.value < 0.5f ? 90f : -90f), UnityEngine.Random.Range(0, 2), a.Pal, true);
                else { Bolt(rimAt, 90f + UnityEngine.Random.Range(-35f, 35f), UnityEngine.Random.Range(0, 2), a.Pal, false); Motes(rimAt, 1, a.Pal, 0.1f, 1.2f); }
            }
            return true;
        }
    }
}
