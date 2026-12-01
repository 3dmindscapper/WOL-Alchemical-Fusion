using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.74: the Wraith Archer, the Ossuary's spectral hunter, drawn on the Archer's own pose data (body, pull arms and
    // bow pieces all share the Archer sheet):
    //   hood     violet-black, a void for a face with two green pinpoint eyes; a lilac spectral rim on its upper edges
    //   shroud   the mantle a pale, torn ghost-shroud
    //   body     its legs dissolve into wisps (it floats, no feet), the lower body see-through
    //   bow      bone, with a glowing green string
    internal static class WraithArcherArt
    {
        #region pure (no Unity objects: tools/drawn_preview.ps1 renders every frame)
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static readonly int[] Hood = { 23, 24, 30, 31, 36, 37, 39, 40 }, Shroud = { 10, 14, 22, 25 }, Legs = { 0, 1, 2, 3, 4, 5, 6, 8, 12 };
        internal const int Wisp = 41, Rim = 42;

        internal static int[] Colours()
        {
            int[] c = new int[Slots];
            for (int i = 0; i < Slots; i++) c[i] = -1;
            c[36] = 0x52407C; c[39] = 0x3C2C60; c[40] = 0x30224E; c[30] = 0x6A5496; c[31] = 0x7E68AC; c[23] = 0x6A5496; c[24] = 0x52407C; c[37] = 0xA894DA; // hood
            c[35] = 0x040208; c[29] = 0xB4FFD0;                                       // the void, its eyes
            c[22] = 0xC4B8E8; c[25] = 0xA294CC; c[14] = 0x7A6CA6; c[10] = 0x8E80BA;   // the shroud
            c[26] = 0x120A1E; c[7] = 0x8AFFC0;                                        // tunic; the faint highlights glow green
            c[27] = 0x2A1E38; c[33] = 0x1E142C; c[32] = 0x8AFFC0; c[38] = 0x4A3A5A; c[28] = 0x6E5E86; c[34] = 0x1E142C; // belt, a green-glowing clasp
            c[8] = 0x3E3060; c[12] = 0x30244E;                                        // trousers
            c[0] = 0x7A6CA6; c[1] = 0x605290; c[2] = 0x52447E; c[4] = 0x42366C; c[3] = 0x2A2046; c[5] = 0x8E80BA; c[6] = 0x7A6CA6; // legs, fading
            c[17] = 0xAEA296; c[19] = 0x6E6058; c[13] = 0x8A7C70; c[9] = 0x9CFFC8;    // a bow of bone, its string glowing
            c[Wisp] = 0x6E60A0; c[Rim] = 0xC0B0F0;
            return c;
        }

        // see-through: the upper body a little, the legs a lot, the wisps most (the palette's alpha; -1 keeps the game's)
        internal static int[] Alphas()
        {
            int[] a = new int[Slots];
            for (int i = 0; i < Slots; i++) a[i] = -1;
            foreach (int s in Hood) a[s] = 235;
            foreach (int s in Shroud) a[s] = 220;
            a[26] = 215; a[27] = 215; a[33] = 215; a[38] = 215; a[28] = 215; a[34] = 215;
            foreach (int s in Legs) a[s] = 170;
            a[Wisp] = 135; a[Rim] = 240;
            return a;
        }

        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == 11 || v == 15 || v == 16 || v == 18 || v == 20 || v == 21 || v == Wisp || v == Rim) s[i] = 17; }
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;
            bool body = w >= 40 && maxY - minY >= 24; // the arm and bow pieces are small: they only take the colours
            if (!body) return s;
            int tall = maxY - minY + 1;
            Func<int, int, bool> edge = (x, y) => orig(x - 1, y) == Clear || orig(x + 1, y) == Clear || orig(x, y - 1) == Clear || orig(x, y + 1) == Clear;

            // ---- a spectral rim on the hood and shroud's outer edges ----
            for (int y = minY; y < minY + tall / 2; y++) for (int x = 0; x < w; x++)
            {
                int v = orig(x, y);
                if ((In(Hood, v) || In(Shroud, v)) && edge(x, y) && v != 37) s[y * w + x] = Rim;
            }

            // ---- the shroud torn along its lower edge ----
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = maxY; y >= minY; y--) if (In(Shroud, orig(x, y))) { low = y; break; }
                if (low < 0) continue;
                int tear = (int)(Hash(x, 3, seed / 5) % 3);
                for (int y = low; y > low - tear; y--) if (In(Shroud, s[y * w + x])) s[y * w + x] = Clear;
            }

            // ---- no feet: the lower body dissolves into wisps, each column waving ----
            int fadeTop = minY + (int)(tall * 0.58f);
            float span = Math.Max(1, maxY - fadeTop);
            for (int y = fadeTop; y <= maxY; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (s[i] == Clear) continue;
                float t = (y - fadeTop) / span; // 0 at the fade's top, 1 at the bottom
                float wave = (float)Math.Sin(x * 0.9 + seed * 0.37) * 0.15f;
                float b = Bayer4[(y & 3) * 4 + (x & 3)] / 16f;
                if (b < t * 1.25f - 0.3f + wave) s[i] = Clear;
                else if (b < t * 1.25f + wave || edge(x, y)) s[i] = Wisp;
            }
            return s;
        }
        #endregion

        internal static bool IsArcherSheet(Texture t) { return t != null && t.name == "Archer"; }
    }
}
