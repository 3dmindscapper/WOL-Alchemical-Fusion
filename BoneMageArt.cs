using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.73: the Bone Mage, the Ossuary's lich, drawn on the Mage's own pose data (the game's Mage is already a hooded
    // skeleton mage, so this goes further): every frame, part by part (slots mapped from the Alt+D dump):
    //   hood      deep violet with bone trim, a crown of bone spikes on top
    //   face      in the hood's dark a skull shows: burning green eyes, a nose, teeth
    //   body      tattered violet robes, the hem torn, green runes glowing down the front; bone shoulder spikes; a bone belt
    //             with a skull buckle; bandaged feet
    //   magic     the white swirls round its hands turn to green ectoplasm
    internal static class BoneMageArt
    {
        #region pure (no Unity objects: tools/drawn_preview.ps1 renders every frame)
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static readonly int[] Hood = { 23, 24, 30, 31, 36, 39, 40 }, Robe = { 8, 16 }, Panel = { 10, 13, 17, 14, 12 };
        internal const int Face = 35, Eyes = 29, Glow = 11, Rune = 15, Crown = 22, CrownTip = 18;

        internal static int[] Colours()
        {
            int[] c = new int[Slots];
            for (int i = 0; i < Slots; i++) c[i] = -1;
            c[0] = 0x9A8C80; c[1] = 0x6E6058; c[2] = 0x80726E; c[3] = 0x2A2026; c[4] = 0x54464A; c[5] = 0xC2B6A4; c[6] = 0x6E6058; // bandaged feet
            c[7] = 0x8AFFC0;                                                          // its magic: green ectoplasm (the swirls keep their see-through)
            c[8] = 0x2E1A40; c[16] = 0x140A1C;                                        // the robe's skirt, its hem
            c[9] = 0xC2B6A4;                                                          // collar: bone
            c[10] = 0x4A2E66; c[13] = 0x36204C; c[17] = 0x2A1838; c[14] = 0x5A3A7A; c[12] = 0x3A2450; // the front panel: violet
            c[11] = 0xB8FFD0; c[15] = 0x5AD69A; c[18] = 0xF0E8D8;                     // freed slots: glow, rune, the crown's tips
            c[19] = 0x8A7C70; c[34] = 0x2A2026; c[28] = 0xE6DCCB;                     // belt of bone, a skull buckle
            c[22] = 0xC2B6A4; c[32] = 0x9A8C80; c[38] = 0xE6DCCB; c[41] = 0x54464A; c[42] = 0xE6DCCB; c[25] = 0x80726E; // shoulder spikes: bone
            c[23] = 0x3A2450; c[24] = 0x2E1A40; c[30] = 0x4A2E66; c[31] = 0x5A3A7A; c[36] = 0x241436; c[39] = 0x180C24; c[40] = 0x2E1A40; // the hood
            c[37] = 0xAEA296;                                                         // the hood's rim: bone trim
            c[26] = 0x0C0612; c[27] = 0x1E1028;                                       // sleeves
            c[29] = 0xB8FFD0;                                                         // the eyes: green fire
            c[33] = 0x1A0E24; c[35] = 0x050308;                                       // the chest's shadow, the hood's dark
            return c;
        }

        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            Func<int, int, int> at = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? s[y * w + x] : Clear;
            // free the slots the design takes over
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == 11) s[i] = 10; else if (v == 15) s[i] = 14; else if (v == 18) s[i] = 17; else if (v == 20 || v == 21) s[i] = 19; }

            // ---- the skull in the hood: inside the dark round the eyes ----
            int ex0 = w, ey0 = h, ex1 = -1, ey1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] == Eyes) { ex0 = Math.Min(ex0, x); ey0 = Math.Min(ey0, y); ex1 = Math.Max(ex1, x); ey1 = Math.Max(ey1, y); }
            if (ex1 >= 0)
            {
                int fx0 = w, fy0 = h, fx1 = -1, fy1 = -1;
                for (int y = ey0 - 3; y <= ey1 + 5; y++) for (int x = ex0 - 3; x <= ex1 + 3; x++) if (orig(x, y) == Face) { fx0 = Math.Min(fx0, x); fy0 = Math.Min(fy0, y); fx1 = Math.Max(fx1, x); fy1 = Math.Max(fy1, y); }
                if (fx1 - fx0 >= 3 && fy1 - fy0 >= 3)
                {
                    // the skull's face, one pixel in from the hood's dark on every side
                    for (int y = Math.Max(fy0 + 1, ey0 - 1); y <= fy1 - 1; y++) for (int x = fx0 + 1; x <= fx1 - 1; x++)
                    {
                        if (orig(x, y) != Face && orig(x, y) != Eyes) continue;
                        if (orig(x, y) == Eyes) continue;
                        int c = y <= ey0 ? 9 : y == fy1 - 1 ? ((x - fx0) % 2 == 0 ? 28 : 34) : 32; // brow lit, cheeks, teeth
                        s[y * w + x] = c;
                    }
                    // dark sockets round each burning eye, a nose hole under them
                    for (int y = ey0; y <= ey1; y++) for (int x = ex0; x <= ex1; x++)
                        if (orig(x, y) == Eyes) { foreach (int dx in new[] { -1, 1 }) if (at(x + dx, y) == 32 || at(x + dx, y) == 9) s[y * w + x + dx] = 26; if (at(x, y + 1) == 32) s[(y + 1) * w + x] = 26; }
                    int nx = (ex0 + ex1) / 2;
                    if (at(nx, ey1 + 1) == 32 || at(nx, ey1 + 1) == 26) s[(ey1 + 1) * w + nx] = 34;
                }
            }

            // ---- a crown of bone spikes on the hood ----
            int top = -1, hx0 = w, hx1 = -1;
            for (int y = 0; y < h && top < 0; y++) for (int x = 0; x < w; x++) if (In(Hood, orig(x, y)) || orig(x, y) == 37) { top = y; break; }
            int bottom = -1;
            for (int y = h - 1; y >= 0 && bottom < 0; y--) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { bottom = y; break; }
            if (top >= 0 && bottom - top >= 26) // standing (not slumped in death)
            {
                int band = Math.Min(h - 1, top + 3);
                for (int x = 0; x < w; x++) if (In(Hood, orig(x, band)) || orig(x, band) == 37 || orig(x, band) == Face) { hx0 = Math.Min(hx0, x); hx1 = Math.Max(hx1, x); }
                if (hx1 - hx0 >= 3)
                {
                    for (int x = hx0; x <= hx1; x++) if (at(x, band) != Clear) s[band * w + x] = Crown; // the band round the hood
                    int[] px = { hx0, (hx0 + hx1) / 2, hx1 }; int[] tall = { 2, 4, 2 };
                    for (int k = 0; k < 3; k++)
                        for (int d = 1; d <= tall[k]; d++)
                        {
                            int y = band - d; if (y < 0) break;
                            s[y * w + px[k]] = d == tall[k] ? CrownTip : Crown;
                        }
                }
            }

            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x, v = s[i];
                if (v == Clear) continue;
                uint hs = Hash(x, y, seed);
                if (v == 8 && hs % 19 == 0) s[i] = 16;                                   // the robe moth-eaten
            }

            // ---- runes glowing down the front panel's middle ----
            for (int y = 0; y < h; y++)
            {
                int l = -1, r = -1;
                for (int x = 0; x < w; x++) if (src[y * w + x] == 10) { if (l < 0) l = x; r = x; }
                if (l < 0 || r - l > 6) continue;
                int mx = (l + r) / 2;
                if ((y + seed) % 4 == 0 && s[y * w + mx] == 10) { s[y * w + mx] = Rune; if (at(mx, y - 1) == 10) s[(y - 1) * w + mx] = Glow; }
            }

            // ---- the hem torn away, column by column ----
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = h - 1; y >= 0; y--) if (In(Robe, orig(x, y))) { low = y; break; }
                if (low < 0) continue;
                int tear = (int)(Hash(x, 5, seed / 7) % 3);
                for (int y = low; y > low - tear && y >= 0; y--) if (In(Robe, s[y * w + x])) s[y * w + x] = Clear;
            }
            return s;
        }
        #endregion

        internal static bool IsMageSheet(Texture t) { return t != null && t.name == "Mage"; }
    }
}
