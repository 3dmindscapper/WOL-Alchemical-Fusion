using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.91: the Radiance and Prism tiers' own Council bosses, drawn on their templates' frames.
    //   The Dawn Seraph (on the Lancer, palette-indexed, 57 slots; preview drawn_preview -Art LightBossArt.cs -Part 0 on
    //     Prefabs/Lancer_Lancer): gold and ivory armour, a sky-blue tabard, a spear of white sunlight, a great halo with
    //     sun-points behind its head, and six wings of light.
    //   The Prism Eye (on the Cyclops, full colour; preview drawn_true_preview -Art LightBossArt.cs on
    //     Prefabs/Cyclops_Cyclops): a giant of faceted crystal, spectrum bands running through it, a rainbow iris in its
    //     one great eye, a crystal shard for its horn, dark glass at its joints.

    // Lancer slots (mapped from the dump's idle frame): 0 eye glints, 1 visor black, 2-7 dark, 8-12 torso, 13-15 dark
    // armour lines, 16-19 helm, 20-21 hips, 22-25 legs, 26-29 arms, 30-32 crest, 33-35 chest plate, 36-37 chest emblem,
    // 38 trim, 39-41 loincloth, 42-44 / 49 / 51-52 spearhead, 45-46 shaft; free 47, 48, 50, 53, 54, 55; 56 background.
    internal static class SeraphArt
    {
        #region pure
        internal const int Slots = 57, Clear = -1, Background = 56;
        internal const int GlowGold = 47, GlowWhite = 48, Sky = 50, Feather = 53, FeatherDark = 54;
        static readonly int[] Gold = { 0x7A5418, 0xB4842C, 0xE0B448, 0xFFDC7E, 0xFFF4C8 };
        static readonly int[] Ivory = { 0x8A7E70, 0xBAB09E, 0xDCD4C2, 0xF2EEE2, 0xFFFFFA };
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[0] = 0xFFFFFF; c[1] = 0x2A1E10;
            c[2] = 0x4A3418; c[3] = 0x6A4C24; c[4] = 0x3A2A16; c[5] = 0x5A4428; c[6] = 0x5A4428; c[7] = 0x4E3C26;
            c[8] = Ivory[0]; c[9] = Ivory[1]; c[10] = Ivory[2]; c[11] = Ivory[3]; c[12] = Ivory[4];      // the torso: ivory enamel
            c[13] = 0x5A4428; c[14] = 0x5A4428; c[15] = 0x5A4428;
            c[16] = Gold[1]; c[17] = Gold[2]; c[18] = Gold[3]; c[19] = Gold[4];                          // a golden helm
            c[20] = Gold[1]; c[21] = Gold[2];
            c[22] = Ivory[1]; c[23] = Ivory[2]; c[24] = Ivory[3]; c[25] = Ivory[4];                      // ivory greaves
            c[26] = Gold[0]; c[27] = Gold[2]; c[28] = Gold[3]; c[29] = Gold[4];                          // golden arms
            c[30] = Gold[2]; c[31] = Gold[3]; c[32] = Gold[4];                                           // the crest
            c[33] = Gold[2]; c[34] = Gold[3]; c[35] = Gold[4]; c[36] = 0x8AB4E8; c[37] = 0xFFFFFF;       // the breastplate, a sky gem
            c[38] = 0xFFF0B0;                                                                            // trim: white gold
            c[39] = 0x4A78B8; c[40] = 0x6A98D8; c[41] = 0x9CC4F0;                                        // the tabard: sky blue
            c[42] = 0xFFE08A; c[43] = 0xFFF4C8; c[44] = 0xFFFFFF; c[49] = 0xFFFFFF; c[51] = 0xFFDC7E; c[52] = 0xFFF0B0; // a spear of sunlight
            c[45] = 0xB4842C; c[46] = 0xE0B448;                                                          // a golden shaft
            c[GlowGold] = 0xFFDC7E; c[GlowWhite] = 0xFFFFF4; c[Sky] = 0xBCDCF8; c[Feather] = 0xFFFCF0; c[FeatherDark] = 0xE8D8B0;
            return c;
        }
        internal static int[] Alphas() { int[] a = new int[Slots]; for (int i = 0; i < Slots; i++) a[i] = -1; a[Feather] = 235; a[FeatherDark] = 220; a[GlowWhite] = 255; return a; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;
            // glints on the gold
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = src[y * w + x];
                if ((v >= 16 && v <= 19 || v >= 26 && v <= 35) && Hash(x, y, seed) % 17 == 0) s[y * w + x] = GlowWhite;
            }
            if (maxY - minY < 22) return s;
            // the head: the helm's slots (16-19, 30-32): its centre and top
            int hx = 0, hn = 0, hTop = h, hBot = -1;
            int headLimit = minY + (maxY - minY) * 35 / 100; // the head is in the top third: the helm's tones show elsewhere too
            for (int y = 0; y <= headLimit && y < h; y++) for (int x = 0; x < w; x++) { int v = src[y * w + x]; if (v == 1 || v >= 16 && v <= 19 || v >= 30 && v <= 32) { hx += x; hn++; hTop = Math.Min(hTop, y); hBot = Math.Max(hBot, y); } }
            if (hn == 0) return s;
            float cx = hx / (float)hn + 0.5f, cy = (hTop + hBot) / 2f + 0.5f;
            // six wings of light: three long feathers each side, fanning up and out from the shoulders
            int shoulderY = hBot + 2;
            int l = w, r = -1; if (shoulderY < h) for (int x = 0; x < w; x++) if (src[shoulderY * w + x] != Clear) { l = Math.Min(l, x); r = Math.Max(r, x); }
            if (r - l >= 6)
                foreach (int side in new[] { -1, 1 })
                {
                    float bx = side < 0 ? l + 1 : r;
                    for (int f = 0; f < 3; f++)
                    {
                        float ang = (float)((side < 0 ? Math.PI : 0) + side * -(0.35 + f * 0.42)); // up and out
                        float len = 9f - f * 1.5f;
                        for (float t = 0; t <= len; t += 0.5f)
                        {
                            float px = bx + (float)Math.Cos(ang) * t, py = shoulderY + (float)Math.Sin(ang) * t;
                            float wid = 1.4f * (1f - t / (len + 1f)) + 0.4f;
                            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                            {
                                int x = (int)(px + dx * wid * 0.6f), y = (int)(py + dy * wid * 0.6f);
                                if (x < 0 || y < 0 || x >= w || y >= h || orig(x, y) != Clear) continue;
                                s[y * w + x] = t > len - 1.2f ? GlowWhite : (dx + dy > 0 ? FeatherDark : Feather);
                            }
                        }
                    }
                }
            // the halo: a ring behind the head with sun-points, only on empty pixels
            float R = Math.Max(3.5f, (hBot - hTop) * 0.6f + 1.5f);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (orig(x, y) != Clear || s[y * w + x] != Clear) continue;
                float dx = x + 0.5f - cx, dy = y + 0.5f - (cy - 1f), d = (float)Math.Sqrt(dx * dx + dy * dy);
                double a = Math.Atan2(dy, dx);
                if (d > R - 0.7f && d < R + 0.5f) s[y * w + x] = dy < 0 ? GlowWhite : GlowGold;
                else if (d >= R + 0.5f && d < R + 2.2f && Math.Abs(Math.Sin(a * 4)) > 0.96) s[y * w + x] = GlowGold;
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Lancer"; }
    }

}
