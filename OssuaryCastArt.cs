using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.75: the rest of the Ossuary's cast, drawn on their own pose data like the Grave Knight (slots mapped from the
    // Alt+D dumps). Each is a pure design (Slots, Clear, Background, Colours, Alphas, Edit) that
    // tools/drawn_preview.ps1 renders over every frame.

    // The Shade (on the Rogue): a living shadow. A near-black cloak with a violet rim-light on its upper edges, green slit
    // eyes, obsidian daggers with green edges; its lower body thins into smoke and smoke curls off its edges.
    internal static class ShadeArt
    {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static readonly int[] Cloak = { 10, 14, 23, 24, 30, 31, 36, 37, 39, 40 }, Legs = { 0, 1, 2, 3, 4, 5, 6, 8, 12, 16 };
        internal const int Smoke = 9, Rim = 11, Eyes = 29, Face = 35;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[36] = 0x241C34; c[30] = 0x302640; c[31] = 0x3C3054; c[39] = 0x120E1A; c[40] = 0x0E0A14; c[23] = 0x2E2440; c[24] = 0x1A1424; c[37] = 0x4A3A66; c[10] = 0x2A2236; c[14] = 0x3A2E4C; // the cloak
            c[35] = 0x020104; c[29] = 0x9CFFC0;                                       // the void, slit eyes
            c[26] = 0x0A070E; c[38] = 0x241A2A; c[32] = 0x2E2238; c[41] = 0x1A1220; c[22] = 0x6AFF9E; // chest, straps, a green gem
            c[27] = 0x3A3448; c[33] = 0x9CFFC8; c[42] = 0x241A2A;                     // obsidian daggers, green edges
            c[8] = 0x1E1828; c[12] = 0x161220; c[16] = 0x100C18; c[1] = 0x2A2236; c[2] = 0x221C2E; c[4] = 0x1A1424; c[5] = 0x3A2E4C; c[6] = 0x2A2236; c[0] = 0x2A2236; c[3] = 0x0A070E; // legs
            c[7] = 0x8AFFC0;                                                          // its slashes: green
            c[Smoke] = 0x3A2E52; c[Rim] = 0x7A66B4;
            return c;
        }
        internal static int[] Alphas()
        {
            int[] a = new int[Slots]; for (int i = 0; i < Slots; i++) a[i] = -1;
            foreach (int s in Cloak) a[s] = 235;
            foreach (int s in Legs) a[s] = 160;
            a[Smoke] = 120; a[Rim] = 245;
            return a;
        }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == 9 || v == 11 || v == 13 || v == 15 || v == 17 || v == 18 || v == 19 || v == 20 || v == 21 || v == 25) s[i] = 36; }
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0 || maxY - minY < 24) return s;
            int tall = maxY - minY + 1;
            // slit eyes: each eye drawn out one pixel to the side, into the void
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (src[y * w + x] == Eyes) foreach (int dx in new[] { -1, 1 }) if (orig(x + dx, y) == Face && orig(x - dx, y) != Face) s[y * w + x + dx] = Eyes;
            // the rim-light: cloak pixels lit from the upper left (their left or upper neighbour empty), the upper 60%
            for (int y = minY; y < minY + tall * 6 / 10; y++) for (int x = 0; x < w; x++)
                if (In(Cloak, orig(x, y)) && (orig(x - 1, y) == Clear || orig(x, y - 1) == Clear)) s[y * w + x] = Rim;
            // smoke curling off the edges: now and then a puff a pixel or two outside, drifting up
            for (int y = minY + 2; y <= maxY; y++) for (int x = 0; x < w; x++)
            {
                if (orig(x, y) == Clear) continue;
                bool edge = orig(x + 1, y) == Clear || orig(x - 1, y) == Clear;
                if (!edge || Hash(x, y, seed) % 6 != 0) continue;
                int dx = orig(x + 1, y) == Clear ? 1 : -1, d = 1 + (int)(Hash(x, y, seed + 1) % 2);
                int px = x + dx * d, py = y - (int)(Hash(x, y, seed + 2) % 2);
                if (px >= 0 && px < w && py >= 0 && orig(px, py) == Clear) s[py * w + px] = Smoke;
            }
            // the lower body thins into smoke
            int fadeTop = minY + (int)(tall * 0.66f);
            float span = Math.Max(1, maxY - fadeTop);
            for (int y = fadeTop; y <= maxY; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; if (s[i] == Clear || src[i] == Clear) continue;
                float t = (y - fadeTop) / span, b = Bayer4[(y & 3) * 4 + (x & 3)] / 16f;
                if (b < t * 0.95f - 0.35f) s[i] = Clear; else if (b < t * 0.95f) s[i] = Smoke;
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Rogue"; }
    }

    // The Gravecaller (on the Summoner): a grave-priest. A reliquary mitre of bone and iron set with a green soul-gem,
    // green eyes in its hood's void, funeral-black robes with bone trim, a grave-stained skirt torn at the hem, and a
    // dark grimoire whose parchment glows with green glyphs.
    internal static class GravecallerArt
    {
        #region pure
        internal const int Slots = 43, Clear = -1, Background = 42;
        internal static readonly int[] Skirt = { 28, 29 }, Pages = { 34, 35, 36, 41 }, Gem = { 13, 14, 15 };
        internal const int Glyph = 20, Eyes = 0;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[5] = 0xE6DCCB; c[6] = 0xC2B6A4; c[7] = 0x9A8C80; c[8] = 0x6E6058; c[9] = 0x54464A; c[10] = 0x2E2832; c[11] = 0x6E6058; c[12] = 0x54464A; // the mitre: bone over iron
            c[13] = 0xC8FFE0; c[14] = 0x6AF0A8; c[15] = 0x2EA870;                   // its soul-gem
            c[1] = 0x020104; c[0] = 0x9CFFC0;                                         // the void, its eyes
            c[16] = 0xAEA296; c[17] = 0x6E6058; c[2] = 0x9A8C80; c[21] = 0x9A8C80;   // collar: bone
            c[22] = 0x1E1626; c[24] = 0x140E1C; c[3] = 0x2A2034; c[4] = 0x181020;   // funeral robes
            c[18] = 0x2E2438; c[19] = 0x241C2E;                                       // sleeves
            c[25] = 0xE6DCCB; c[26] = 0xAEA296; c[27] = 0xC2B6A4;                     // a bone clasp
            c[28] = 0x2E2228; c[29] = 0x1C1418;                                       // the grave-stained skirt
            c[30] = 0xAEA296; c[31] = 0x3A2E32;                                       // belt
            c[32] = 0x0A060C; c[33] = 0x5A4E50;                                       // the bare hand
            c[34] = 0xC8BC98; c[35] = 0xA89A74; c[36] = 0x7A6C50; c[41] = 0x8E8062;   // parchment
            c[38] = 0x1E2A22; c[39] = 0x14201A; c[40] = 0x0C140F;                     // the grimoire's dark leather
            c[Glyph] = 0x6AF0A8;                                                     // glyphs (a slot it never showed)
            return c;
        }
        internal static int[] Alphas() { return null; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { if (s[i] == 20) s[i] = 19; if (s[i] == 23) s[i] = 24; if (s[i] == 37) s[i] = 38; }
            // glyphs glowing on the open pages
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (In(Pages, src[y * w + x]) && (x + y * 2 + seed) % 5 == 0 && Hash(x, y, seed) % 3 != 0) s[y * w + x] = Glyph;
            // the skirt's hem torn, column by column, and grave dirt on it
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = h - 1; y >= 0; y--) if (In(Skirt, orig(x, y))) { low = y; break; }
                if (low < 0) continue;
                int tear = (int)(Hash(x, 5, seed / 7) % 3);
                for (int y = low; y > low - tear && y >= 0; y--) if (In(Skirt, s[y * w + x])) s[y * w + x] = Clear;
                for (int y = low - tear; y > low - tear - 4 && y >= 0; y--) if (s[y * w + x] == 28 && Hash(x, y, seed) % 3 == 0) s[y * w + x] = 29;
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Summoner"; }
    }

    // The Plague Ghoul (on the Ghoul): rotting grey-green flesh, its ribs bare, eyes glowing a sick yellow-green, oozing
    // pustules, a green rot-glow at its edges, ooze dripping under it.
    internal static class PlagueGhoulArt
    {
        #region pure
        internal const int Slots = 9, Clear = -1, Background = 8;
        internal static readonly int[] Flesh = { 0, 1, 2, 6 };
        internal const int Eyes = 7;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[0] = 0x5E6A4E; c[1] = 0x2C3424; c[2] = 0x161C12; c[6] = 0xA2AE84;     // rotting flesh
            c[3] = 0x9AE070; c[4] = 0xB4F088; c[5] = 0xC8FF9C;                       // its rim: a sick green glow (keeps its see-through)
            c[7] = 0xEAFF6A;                                                          // eyes: yellow-green
            return c;
        }
        internal static int[] Alphas() { return null; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            int minY = h, maxY = -1, minX = w, maxX = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(Flesh, src[y * w + x])) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); }
            if (maxY < 0) return s;
            int tall = maxY - minY + 1;
            // the bare ribs: a short cage on the chest's middle (centred under the head), three ribs with dark gaps
            if (tall >= 24)
            {
                int hx = 0, hn = 0;
                for (int y = minY; y < minY + 4; y++) for (int x = 0; x < w; x++) if (In(Flesh, orig(x, y))) { hx += x; hn++; }
                int cx = hn > 0 ? hx / hn : (minX + maxX) / 2;
                int r0 = minY + tall / 4 + 1;
                for (int k = 0; k < 6; k++)
                {
                    int y = r0 + k, half = k < 2 ? 2 : 3;
                    for (int x = cx - half; x <= cx + half; x++)
                    {
                        if (!In(Flesh, orig(x, y)) || !In(Flesh, orig(x - 1, y)) || !In(Flesh, orig(x + 1, y))) continue;
                        s[y * w + x] = k % 2 == 0 ? 6 : 2;
                    }
                    if (k % 2 == 0 && In(Flesh, orig(cx, y))) s[y * w + cx] = 1; // the breastbone
                }
            }
            // pustules: a bright head on a dark ring, here and there on the flesh
            for (int y = minY + 2; y <= maxY - 2; y++) for (int x = minX + 1; x <= maxX - 1; x++)
            {
                if (orig(x, y) != 0 || Hash(x, y, seed) % 37 != 0) continue;
                s[y * w + x] = 5;
                if (orig(x, y + 1) == 0) s[(y + 1) * w + x] = 2;
            }
            // ooze dripping under it (a few strands below the figure's lowest flesh)
            for (int x = minX; x <= maxX; x++)
            {
                if (Hash(x, 1, seed) % 5 != 0) continue;
                int low = -1;
                for (int y = h - 1; y >= 0; y--) if (In(Flesh, orig(x, y))) { low = y; break; }
                if (low < 0 || low >= h - 2) continue;
                int len = 1 + (int)(Hash(x, 2, seed) % 2);
                for (int y = low + 1; y <= low + len && y < h; y++) if (orig(x, y) == Clear || orig(x, y) == 3 || orig(x, y) == 4) s[y * w + x] = 3;
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Ghoul"; }
    }
}
