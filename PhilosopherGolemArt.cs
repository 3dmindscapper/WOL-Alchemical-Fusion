using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.84: the Philosopher's Golem drawn on the giant golem's own frames (the SuperGolem sheet, full colour, from the
    // Alt+D prefab dump), the user's "start with the golem enemy look". Its slate is redrawn part by part:
    //   stone        polished white marble in five tones, warm in the shadows
    //   seams        every thin dark seam between its blocks filled with gold (kintsugi), lit on its upper side
    //   runes        its red runes and eyes burn white-gold, their glow amber
    //   face, moss   the purple-grey stone of its face plate and joints turned to brass
    //   spikes       the spikes along its shoulders and back tipped in gold
    //   a stone mode its stone phase: the same frames cooled to dull grey with dark cracks (Repaint with cooled = true)
    internal static class PhilosopherGolemArt
    {
        #region pure (tools/drawn_true_preview.ps1 renders every frame)
        internal static readonly int[] Marble = { 0x2E2924, 0x5E574E, 0x9A9286, 0xC9C1B0, 0xEEE8D8 };
        internal static readonly int[] Cooled = { 0x2A2A2E, 0x3E3E44, 0x56565C, 0x6C6C72, 0x84848A };
        internal static readonly int[] Gold = { 0x8A5A16, 0xC08A2A, 0xE8B648, 0xFFDC7E, 0xFFF4C8 };
        internal static readonly int[] Brass = { 0x3A2410, 0x5E3E1A, 0x8A6428, 0xB48A3A, 0xD8B05A };

        static Color32 Rgb(int v, byte a) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, a); }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }

        // The golem's slate tones (lightest last), from the sheet: 41, 55, 70, 84, 107 in red.
        static int StoneTone(Color32 c)
        {
            if (c.b < c.r || c.g < c.r || c.r > 120) return -1; // the blue-grey slate only (its purple and red parts aren't)
            int r = c.r;
            return r < 48 ? 0 : r < 62 ? 1 : r < 77 ? 2 : r < 95 ? 3 : 4;
        }
        static bool Rune(Color32 c) { return c.r > 140 && c.g < 90 && c.r - c.b > 60; }
        static bool Purple(Color32 c) { return c.a > 0 && StoneTone(c) < 0 && !Rune(c) && c.r >= 60 && c.r <= 140; }
        static float Lum(Color32 c) { return (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f; }

        // A frame redrawn (paper coordinates, y DOWN). cooled: its stone phase (dull grey, dark cracks, no gold light).
        internal static Color32[] Repaint(Color32[] src, int w, int h, int seed) { return Draw(src, w, h, seed, false); }
        internal static Color32[] RepaintCooled(Color32[] src, int w, int h, int seed) { return Draw(src, w, h, seed, true); }

        static Color32[] Draw(Color32[] src, int w, int h, int seed, bool cooled)
        {
            Color32[] o = new Color32[src.Length];
            int top = h, bottom = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x].a > 0) { top = Math.Min(top, y); bottom = Math.Max(bottom, y); }
            if (bottom < 0) return (Color32[])src.Clone();
            int tall = bottom - top + 1;
            int[] tone = new int[src.Length];
            for (int i = 0; i < src.Length; i++) tone[i] = src[i].a == 0 ? -2 : StoneTone(src[i]);
            Func<int, int, int> T = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? tone[y * w + x] : -2;
            int[] stone = cooled ? Cooled : Marble;

            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; Color32 c = src[i];
                if (c.a == 0) { o[i] = c; continue; }
                int t = tone[i];
                if (t >= 0)
                {
                    // a thin dark seam between lighter blocks: kintsugi gold (cooled: a dark crack)
                    Func<int, int, bool> lighter = (a1, a2) => a1 >= t + 1 && a2 >= t + 1 && Math.Max(a1, a2) >= 2;
                    bool seam = t <= 1 && y > top + 2 && (lighter(T(x - 1, y), T(x + 1, y)) || lighter(T(x, y - 1), T(x, y + 1))
                        || (T(x, y - 1) >= 3 && T(x, y + 1) >= 0 && T(x, y + 1) <= 1 && Hash(x / 2, y, seed) % 5 < 3)); // the lip of a wider seam under a lit block
                    if (seam)
                    {
                        bool lit = T(x, y - 1) >= 3 || T(x - 1, y) >= 3;
                        o[i] = cooled ? Rgb(0x1A1A1E, c.a) : Rgb(Gold[lit ? 3 : 2], c.a);
                        continue;
                    }
                    int k = t;
                    if (!cooled && t >= 3 && Hash(x, y, seed) % 41 == 0) k = 2;                         // a grey vein in the marble
                    if (!cooled && t == 4 && (x + y) % 9 == 0 && Hash(x / 3, y / 3, 7) % 3 == 0) k = 3;  // veins running diagonally
                    o[i] = Rgb(stone[k], c.a);
                    // the spikes along its shoulders and back tipped in gold: the topmost stone pixels of the top band
                    if (!cooled && y < top + tall * 0.3f && T(x, y - 1) == -2 && T(x, y - 2) == -2 && (T(x - 1, y) == -2 || T(x + 1, y) == -2)) o[i] = Rgb(Gold[3], c.a);
                    continue;
                }
                if (Rune(c))
                {
                    // the runes and eyes: white-gold, amber where the red was darker; cooled: barely embers
                    bool hot = c.r > 220;
                    if (cooled) o[i] = Rgb(hot ? 0x8A5A2A : 0x5A3A22, c.a);
                    else o[i] = c.a < 200 ? Rgb(Gold[3], c.a) : Rgb(hot ? Gold[4] : Gold[2], c.a);
                    continue;
                }
                if (Purple(c))
                {
                    int b = Lum(c) < 0.3f ? 0 : Lum(c) < 0.36f ? 1 : Lum(c) < 0.42f ? 2 : Lum(c) < 0.48f ? 3 : 4;
                    o[i] = Rgb(cooled ? stone[Math.Min(4, b)] : Brass[b], c.a);
                    continue;
                }
                o[i] = c;
            }
            return o;
        }
        #endregion
    }
}
