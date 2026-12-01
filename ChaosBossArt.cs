using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.87: the Chaos stage's giant and its Council boss, drawn on the enemies' own frames (preview with
    // tools/drawn_preview.ps1 -Art ChaosBossArt.cs -Part 0 (Void Colossus, Knight sheet) or -Part 1 (Herald, Summoner)).

    // The Void Colossus (on the Super Knight: the Knight's sheet, scaled up): an obsidian titan split open down its chest
    // by a rift of white-violet light; a single great rose eye in its visor; long crystal horns; a greatblade of crystal; a
    // tabard of void flecked with starlight, torn deep; violet light in the cracks of its legs.
    internal static class VoidColossusArt
    {
        #region pure
        internal const int Slots = 49, Clear = -1, Background = 48;
        internal static readonly int[] Horns = { 2, 3, 4, 5 }, VisorRim = { 6, 7, 8 }, Blade = { 11, 12 }, Plate = { 17, 18, 19 }, Pauldrons = { 20, 21, 22, 23, 24, 25 },
            Belt = { 29, 30, 31, 32 }, Trim = { 33, 34 }, Tabard = { 35, 36, 37 }, Greaves = { 38, 39, 40, 41, 42, 43 };
        internal const int Outline = 1, Rose = 9, Core = 16;
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[1] = 0x0A0612;
            c[2] = 0x6430B0; c[3] = 0x9A5CF0; c[4] = 0xC8A0FF; c[5] = 0xF0E4FF;        // crystal horns
            c[6] = 0x3C2A5E; c[7] = 0x523C7C; c[8] = 0x8C6EC4;                         // the visor's rim
            c[9] = 0xFF6AD0;                                                          // rose: the eye, the rift's edge
            c[10] = 0x2C1E46;
            c[11] = 0x6430B0; c[12] = 0xDCC0FF;                                       // a crystal greatblade
            c[13] = 0x1E1430; c[14] = 0x160E24; c[15] = 0x2C1E46; c[16] = 0xF0E4FF;   // void; 16 = the rift's white core
            c[17] = 0x3C2A5E; c[18] = 0x6C52A0; c[19] = 0xA88AE0;                     // obsidian plate, glassy
            c[20] = 0x3C2A5E; c[21] = 0x1E1430; c[22] = 0x523C7C; c[23] = 0x6C52A0; c[24] = 0x8C6EC4; c[25] = 0xC8A0FF;
            c[26] = 0x120A1C; c[27] = 0x120A1C; c[28] = 0x120A1C;
            c[29] = 0x2C1E46; c[30] = 0x3C2A5E; c[31] = 0x9A5CF0; c[32] = 0xF0E4FF;
            c[33] = 0x9A5CF0; c[34] = 0xE8DCFF;                                       // trim violet; 34 doubles as stars
            c[35] = 0x1E1430; c[36] = 0x2C1E46; c[37] = 0x46326C;                     // the tabard: void
            c[38] = 0x1E1430; c[39] = 0x523C7C; c[40] = 0x3C2A5E; c[41] = 0x523C7C; c[42] = 0x6C52A0; c[43] = 0xA88AE0;
            c[44] = 0x3C2A5E; c[45] = 0x6C52A0; c[46] = 0x9A5CF0; c[47] = 0xC8A0FF;   // crystal-tipped hands
            return c;
        }
        internal static int[] Alphas() { return null; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { if (s[i] == Core) s[i] = 15; if (s[i] == Rose) s[i] = 17; }
            // ---- the visor: dark, one great rose eye at its heart, a violet ring round it ----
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
                int ex = (fx0 + fx1) / 2, ey = (fy0 + fy1) / 2;
                foreach (int i in face) { int x = i % w, y = i / w; int d = Math.Abs(x - ex) + Math.Abs(y - ey); s[i] = d == 0 ? Core : d == 1 ? Rose : d == 2 ? 33 : 14; }
            }
            // ---- crystal horns grown three pixels, a white tip ----
            for (int x = 0; x < w; x++)
            {
                int top = -1;
                for (int y = 0; y < h; y++) if (In(Horns, src[y * w + x])) { top = y; break; }
                if (top < 0) continue;
                bool tip = orig(x - 1, top) == Clear && orig(x + 1, top) == Clear || orig(x, top - 1) == Clear;
                if (!tip) continue;
                for (int d = 1; d <= 3 && top - d >= 0; d++) if (orig(x, top - d) == Clear) s[(top - d) * w + x] = d == 3 ? 5 : d == 2 ? 4 : 3;
            }
            // ---- the rift down its chest: a white core, rose edges, from below the visor to the belt ----
            int beltTop = h, bx = 0, bn = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(Belt, src[y * w + x])) { if (y < beltTop) beltTop = y; bx += x; bn++; }
            if (ry1 >= 0 && bn > 0 && beltTop - ry1 >= 4)
            {
                int cx = bx / bn;
                for (int y = ry1 + 1; y < beltTop; y++)
                {
                    int wob = (int)(Hash(y / 2, 3, seed / 9) % 3) - 1;
                    int x = cx + wob;
                    if (In(Plate, orig(x, y)) || In(Pauldrons, orig(x, y))) s[y * w + x] = Core;
                    foreach (int ox in new[] { -1, 1 }) if (In(Plate, orig(x + ox, y))) s[y * w + x + ox] = Rose;
                }
            }
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x, v = s[i];
                if (v == Clear) continue;
                uint hs = Hash(x, y, seed);
                if (In(Tabard, v) && hs % 8 == 0) s[i] = 34;                                   // stars in the void
                else if (In(Greaves, v) && v != 38 && hs % 21 == 0) s[i] = 33;                 // light in the cracks
                else if (In(Pauldrons, v) && v >= 22 && (x + y * 2) % 9 == 0 && hs % 2 == 0) s[i] = 25; // crystal facets
            }
            // ---- the tabard torn deep ----
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = h - 1; y >= 0; y--) { int v = orig(x, y); if (In(Tabard, v) || In(Trim, v)) { low = y; break; } }
                if (low < 0) continue;
                int tear = (int)(Hash(x, 7, seed / 7) % 5);
                for (int y = low; y > low - tear && y >= 0; y--) if (In(Tabard, s[y * w + x]) || In(Trim, s[y * w + x])) s[y * w + x] = Clear;
            }
            // ---- the slab of crystal: its upper edge shining ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (!In(Blade, orig(x, y))) continue;
                s[y * w + x] = orig(x, y - 1) == Clear ? 12 : (Hash(x, y, seed + 5) % 7 == 0 ? 12 : 11);
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Knight"; }
    }

    // The Herald of Sura (on the Summoner, grown to a boss): a void priest. A crown of floating crystal spires where the
    // mitre was, shards hanging over it; a great rose eye at its brow and more eyes in its empty face; robes of nebula,
    // violet and rose drifting through the void with stars; its hem dissolving; and in place of its book a turning portal,
    // dark at the centre, a violet ring, a rose rim. Crystal claws.
    internal static class HeraldArt
    {
        #region pure
        internal const int Slots = 43, Clear = -1, Background = 42;
        internal static readonly int[] Mitre = { 5, 6, 7, 8, 9, 10, 11, 12 }, Robe = { 22, 24, 3, 4, 18, 19 }, Skirt = { 28, 29 }, Book = { 34, 35, 36, 41, 38, 39, 40 };
        internal const int Face = 1, Eyes = 0, Star = 20, Nebula = 23, Rose = 37;
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[5] = 0x3C1A6A; c[6] = 0x6430B0; c[7] = 0x9A5CF0; c[8] = 0xB27CFF; c[9] = 0xC8A0FF; c[10] = 0xF0E4FF; c[11] = 0x6430B0; c[12] = 0x9A5CF0; // crystal spires
            c[13] = 0xC03AA0; c[14] = 0xFF6AD0; c[15] = 0xFFE0F6;                     // the great eye
            c[1] = 0x020104; c[0] = 0xFF6AD0;
            c[16] = 0xD8A440; c[17] = 0xFFE08A; c[2] = 0x8A5A16; c[21] = 0x46326C;    // a gold collar: a herald's
            c[22] = 0x2C1E46; c[24] = 0x3C2A5E; c[3] = 0x1E1430; c[4] = 0x523C7C;     // robes: void
            c[18] = 0x2C1E46; c[19] = 0x3C2A5E;
            c[25] = 0x9A5CF0; c[26] = 0xC8A0FF; c[27] = 0xF0E4FF;
            c[28] = 0x1E1430; c[29] = 0x160E24;
            c[30] = 0xD8A440; c[31] = 0xFFE08A;                                       // a gold belt
            c[32] = 0x9A5CF0; c[33] = 0xDCC0FF;                                       // crystal claws
            c[34] = 0x9A5CF0; c[35] = 0x6430B0; c[36] = 0x120A1C; c[41] = 0xFF6AD0;   // the portal: violet, deep, dark, rose
            c[38] = 0x3C1A6A; c[39] = 0xC8A0FF; c[40] = 0xFF6AD0;
            c[Star] = 0xE8DCFF; c[Nebula] = 0x8A3A9A; c[Rose] = 0xC03AA0;
            return c;
        }
        internal static int[] Alphas() { return null; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == Star || v == Nebula || v == Rose) s[i] = 22; }
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;
            bool body = maxY - minY >= 20;

            // ---- nebula robes: drifting blotches of violet-rose through the void, stars ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = src[y * w + x];
                if (!In(Robe, v) && !In(Skirt, v)) continue;
                uint blob = Hash((x + y / 2) / 3, y / 3, 17);
                if (blob % 4 == 0) s[y * w + x] = Nebula;
                else if (blob % 7 == 1) s[y * w + x] = Rose;
                if (Hash(x, y, 9) % 11 == 0) s[y * w + x] = Star;
            }
            // ---- more eyes in its empty face: rose specks either side of the two ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (src[y * w + x] == Eyes) foreach (int[] d in new[] { new[] { -2, 1 }, new[] { 2, 1 }, new[] { 0, 2 } })
                    { int xx = x + d[0], yy = y + d[1]; if (orig(xx, yy) == Face && Hash(xx, yy, 3) % 2 == 0) s[yy * w + xx] = Eyes; }
            // ---- the book becomes a portal: rings round its centre ----
            int bx0 = w, by0 = h, bx1 = -1, by1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(Book, src[y * w + x])) { bx0 = Math.Min(bx0, x); by0 = Math.Min(by0, y); bx1 = Math.Max(bx1, x); by1 = Math.Max(by1, y); }
            if (bx1 >= 0)
            {
                float cx = (bx0 + bx1 + 1) / 2f, cy = (by0 + by1 + 1) / 2f, R = Math.Max(1.5f, Math.Max(bx1 - bx0 + 1, by1 - by0 + 1) / 2f);
                for (int y = by0; y <= by1; y++) for (int x = bx0; x <= bx1; x++)
                {
                    if (!In(Book, src[y * w + x])) continue;
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, r = (float)Math.Sqrt(dx * dx + dy * dy) / R;
                    double a = Math.Atan2(dy, dx) + r * 2.5 + seed % 7; // a spiral turning with the frame
                    bool arm = Math.Sin(a * 3) > 0.3;
                    s[y * w + x] = r < 0.3f ? 36 : r < 0.6f ? (arm ? 35 : 36) : r < 0.85f ? (arm ? 34 : 35) : 41;
                }
            }
            if (!body) return s;
            // ---- the crown: each spire's tip grown, a floating shard above it ----
            for (int x = 0; x < w; x++)
            {
                int top = -1;
                for (int y = 0; y < h; y++) if (In(Mitre, src[y * w + x])) { top = y; break; }
                if (top < 0) continue;
                bool tip = orig(x, top - 1) == Clear && (orig(x - 1, top) == Clear || orig(x + 1, top) == Clear);
                if (!tip) continue;
                for (int d = 1; d <= 2 && top - d >= 0; d++) if (orig(x, top - d) == Clear) s[(top - d) * w + x] = d == 2 ? 10 : 9;
                int sy = top - 4;
                if (sy >= 0 && Hash(x, 11, seed / 5) % 2 == 0) { s[sy * w + x] = 10; if (sy + 1 < h && orig(x, sy + 1) == Clear) s[(sy + 1) * w + x] = 8; }
            }
            // ---- the hem dissolving into specks ----
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = h - 1; y >= 0; y--) if (In(Skirt, orig(x, y)) || In(Robe, orig(x, y))) { low = y; break; }
                if (low < 0) continue;
                int tear = (int)(Hash(x, 5, seed / 6) % 3);
                for (int y = low; y > low - tear && y >= 0; y--) if (In(Skirt, s[y * w + x]) || In(Robe, s[y * w + x]) || s[y * w + x] == Nebula || s[y * w + x] == Rose || s[y * w + x] == Star) s[y * w + x] = Clear;
                if (low + 1 < h && orig(x, low + 1) == Clear && Hash(x, 6, seed) % 3 == 0) s[(low + 1) * w + x] = Star;
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Summoner"; }
    }
}
