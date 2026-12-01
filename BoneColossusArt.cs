using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.76: the Bone Colossus, the Ossuary's giant, drawn on the Super Knight's frames (the giant uses the Knight's
    // sheet, scaled up). A towering dead champion, not the Grave Knight grown:
    //   head      a skull in the visor's place, burning green, under long bone horns
    //   torso     the plate broken open on a bare ribcage, green soul-fire burning in it
    //   shoulders each pauldron a carved skull with burning sockets
    //   weapon    a great cleaver of bone, green runes down it
    //   limbs     bone legs and hands; green cracks glowing through the bone
    //   shroud    the tabard torn far deeper than the Grave Knight's
    internal static class BoneColossusArt
    {
        #region pure
        internal const int Slots = 49, Clear = -1, Background = 48;
        internal static readonly int[] Horns = { 2, 3, 4, 5 }, VisorRim = { 6, 7, 8 }, Blade = { 11, 12 }, Armour = { 17, 18, 19 }, Pauldrons = { 20, 21, 22, 23, 24, 25 },
            Belt = { 29, 30, 31, 32 }, Trim = { 33, 34 }, Tabard = { 35, 36, 37 }, Greaves = { 38, 39, 40, 41, 42, 43 }, Hands = { 44, 45, 46, 47 };
        internal const int Outline = 1, Rune = 9, Glow = 16;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[1] = 0x0A0610;
            c[2] = 0x80726E; c[3] = 0xAEA296; c[4] = 0xD2C8B8; c[5] = 0xF0E8DA;      // horns
            c[6] = 0x2E2630; c[7] = 0x2E2630; c[8] = 0x5A4C52;                         // what's left of the helm's rim
            c[9] = 0x7CF4B0;                                                          // runes
            c[10] = 0x6E6058;                                                         // the cleaver's grip
            c[11] = 0xBEB2A0; c[12] = 0xE8E0CE;                                       // the cleaver: bone
            c[13] = 0x2C2430; c[14] = 0x241E28; c[15] = 0x3A3038; c[16] = 0xC8FFDC;   // dark; 16 = soul-fire
            c[17] = 0x4A4052; c[18] = 0x645868; c[19] = 0x84788A;                     // broken plate
            c[20] = 0x6E6058; c[21] = 0x3A2E32; c[22] = 0x9A8C80; c[23] = 0xC2B6A4; c[24] = 0xE0D6C4; c[25] = 0xF6F0E2; // skull pauldrons
            c[26] = 0x120C14; c[27] = 0x120C14; c[28] = 0x120C14;
            c[29] = 0x6E6058; c[30] = 0x9A8C80; c[31] = 0x54464A; c[32] = 0xC2B6A4;   // a belt of vertebrae
            c[33] = 0x2A1E36; c[34] = 0x46345A;                                       // the shroud's hem
            c[35] = 0x1C1026; c[36] = 0x2A1A3A; c[37] = 0x3E2A54;                     // the shroud
            c[38] = 0x3A2E32; c[39] = 0x9A8C80; c[40] = 0x6E6058; c[41] = 0xAEA296; c[42] = 0xD2C8B8; c[43] = 0xF0E8DA; // bone legs
            c[44] = 0x6E6058; c[45] = 0xAEA296; c[46] = 0xD2C8B8; c[47] = 0xF0E8DA;   // bone hands
            return c;
        }
        internal static int[] Alphas() { return null; }

        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            Func<int, int, int> at = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? s[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) if (s[i] == Glow) s[i] = 15;

            // ---- the skull in the visor's place ----
            int rx0 = w, ry0 = h, rx1 = -1, ry1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(VisorRim, src[y * w + x])) { rx0 = Math.Min(rx0, x); ry0 = Math.Min(ry0, y); rx1 = Math.Max(rx1, x); ry1 = Math.Max(ry1, y); }
            if (rx1 >= 0)
            {
                List<int> face = new List<int>(); int fx0 = w, fy0 = h, fx1 = -1, fy1 = -1;
                for (int y = ry0; y <= ry1 + 2; y++) for (int x = rx0 - 1; x <= rx1 + 1; x++)
                {
                    if (orig(x, y) != Outline) continue;
                    if (orig(x - 1, y) == Clear || orig(x + 1, y) == Clear || orig(x, y - 1) == Clear || orig(x, y + 1) == Clear) continue;
                    face.Add(y * w + x); fx0 = Math.Min(fx0, x); fy0 = Math.Min(fy0, y); fx1 = Math.Max(fx1, x); fy1 = Math.Max(fy1, y);
                }
                if (face.Count >= 4)
                {
                    int fw = fx1 - fx0 + 1, fh = fy1 - fy0 + 1;
                    foreach (int i in face) { int x = i % w, y = i / w; s[i] = y == fy0 ? 25 : x == fx0 ? 24 : y == fy1 ? 23 : 24; }
                    int ey = fy0 + (fh >= 4 ? 1 : 0), ex0 = fx0 + Math.Max(0, fw / 4), ex1 = fx1 - Math.Max(0, fw / 4);
                    if (ex1 - ex0 < 2) { ex0 = fx0; ex1 = fx1; }
                    foreach (int ex in new[] { ex0, ex1 }) if (at(ex, ey) != Clear) { s[ey * w + ex] = Glow; if (fh >= 4 && at(ex, ey + 1) != Clear) s[(ey + 1) * w + ex] = 21; }
                    if (fh >= 3) for (int x = fx0; x <= fx1; x++) if (at(x, fy1) != Clear) s[fy1 * w + x] = (x - fx0) % 2 == 0 ? 25 : 21;
                }
            }

            // ---- longer horns: each horn's top pixel grown two higher ----
            for (int x = 0; x < w; x++)
            {
                int top = -1;
                for (int y = 0; y < h; y++) if (In(Horns, src[y * w + x])) { top = y; break; }
                if (top < 0) continue;
                bool tip = orig(x - 1, top) == Clear && orig(x + 1, top) == Clear || orig(x, top - 1) == Clear;
                if (!tip) continue;
                for (int d = 1; d <= 2 && top - d >= 0; d++) if (orig(x, top - d) == Clear) s[(top - d) * w + x] = d == 2 ? 5 : 4;
            }

            // ---- the ribcage: the plate between the head and the belt, broken open ----
            int beltTop = h, bx = 0, bn = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(Belt, src[y * w + x])) { if (y < beltTop) beltTop = y; bx += x; bn++; }
            if (ry1 >= 0 && bn > 0 && beltTop - ry1 >= 5)
            {
                int cx = bx / bn, r0 = ry1 + 2, r1 = beltTop - 1;
                for (int y = r0; y <= r1; y++) for (int x = cx - 4; x <= cx + 4; x++)
                {
                    if (!In(Armour, orig(x, y))) continue;
                    s[y * w + x] = Math.Abs(x - cx) == 0 ? 22 : (y - r0) % 2 == 0 ? 24 : 26; // breastbone, ribs, the dark between
                }
                // soul-fire in the cage
                int hy = (r0 + r1) / 2;
                for (int y = hy; y <= hy + 1; y++) for (int x = cx - 1; x <= cx; x++) if (at(x, y) == 26 || at(x, y) == 24) s[y * w + x] = Glow;
            }

            // ---- skull pauldrons: two burning sockets and a jaw on each big pauldron ----
            bool[] seen = new bool[w * h];
            for (int y0 = 0; y0 < h; y0++) for (int x0 = 0; x0 < w; x0++)
            {
                int i0 = y0 * w + x0;
                if (seen[i0] || !In(Pauldrons, src[i0])) continue;
                List<int> comp = new List<int>(); Queue<int> q = new Queue<int>(); q.Enqueue(i0); seen[i0] = true;
                while (q.Count > 0)
                {
                    int i = q.Dequeue(); comp.Add(i); int x = i % w, y = i / w;
                    foreach (int[] d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                    {
                        int xx = x + d[0], yy = y + d[1]; if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                        int j = yy * w + xx; if (seen[j] || !In(Pauldrons, src[j])) continue; seen[j] = true; q.Enqueue(j);
                    }
                }
                if (comp.Count < 14) continue;
                int mx = 0, my = 0; foreach (int i in comp) { mx += i % w; my += i / w; }
                mx /= comp.Count; my /= comp.Count;
                foreach (int dx in new[] { -1, 1 }) { int ex = mx + dx, ey = my - 1; if (In(Pauldrons, orig(ex, ey))) s[ey * w + ex] = (Hash(mx, my, seed) % 2 == 0) ? Glow : 21; }
                for (int dx = -1; dx <= 1; dx++) if (In(Pauldrons, orig(mx + dx, my + 1))) s[(my + 1) * w + mx + dx] = dx == 0 ? 25 : 21;
            }

            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x, v = s[i];
                if (v == Clear) continue;
                uint hs = Hash(x, y, seed);
                if ((In(Greaves, v) || In(Hands, v)) && v != 38 && v != 44 && hs % 29 == 0) s[i] = Glow; // green cracks in the bone
                if (In(Tabard, v) && hs % 11 == 0) s[i] = 35;                                          // holes in the shroud
            }

            // ---- runes down the cleaver ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (!In(Blade, orig(x, y))) continue;
                bool inner = In(Blade, orig(x - 1, y)) && In(Blade, orig(x + 1, y)) || In(Blade, orig(x, y - 1)) && In(Blade, orig(x, y + 1));
                if (inner && (x + y * 3 + seed) % 7 == 0) s[y * w + x] = Rune;
            }

            // ---- the shroud torn deep ----
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = h - 1; y >= 0; y--) { int v = orig(x, y); if (In(Tabard, v) || In(Trim, v)) { low = y; break; } }
                if (low < 0) continue;
                int tear = (int)(Hash(x, 7, seed / 7) % 6);
                for (int y = low; y > low - tear && y >= 0; y--) { int v = s[y * w + x]; if (In(Tabard, v) || In(Trim, v)) s[y * w + x] = Clear; }
            }
            return s;
        }
        #endregion
    }
}
