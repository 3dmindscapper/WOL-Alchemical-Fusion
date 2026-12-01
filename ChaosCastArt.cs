using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.86: the Chaos stage's cast, Sura's corruption worn by the same enemies as the Ossuary's and the Athanor's (slots
    // from CLAUDE.md v2.4.72-75). Pure designs for tools/drawn_preview.ps1 -Part n: 0 Void Knight, 1 Chaos Magus,
    // 2 Rift Archer, 3 Rift Stalker, 4 Chaos Cultist, 5 Void Ghoul. Their shared marks: obsidian and void cloth full of
    // stars, violet crystal for blades, rose-pink eyes, rifts of light cracking through them, and a glitch in their edges.
    internal static class ChaosCast
    {
        #region pure
        internal static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        // a glitch: some rows of the lower body shifted a pixel sideways, as if the figure skipped
        internal static void Glitch(int[] s, int w, int h, int fromY, int seed, int clear)
        {
            for (int y = fromY; y < h; y++)
            {
                if (Hash(y, seed / 3, 41) % 5 != 0) continue;
                int dir = Hash(y, seed, 43) % 2 == 0 ? 1 : -1;
                int[] row = new int[w];
                for (int x = 0; x < w; x++) { int sx = x - dir; row[x] = sx >= 0 && sx < w ? s[y * w + sx] : clear; }
                for (int x = 0; x < w; x++) s[y * w + x] = row[x];
            }
        }
        #endregion
    }

    // The Void Knight (on the Knight): obsidian plate with rifts of violet light, a visor that is one slit of light, void
    // horns tipped violet, a tabard of starry void fraying into specks, a blade of violet crystal.
    internal static class VoidKnightArt
    {
        #region pure
        internal const int Slots = 49, Clear = -1, Background = 48;
        internal static readonly int[] VisorRim = { 6, 7, 8 }, Plate = { 17, 18, 19 }, Pauldrons = { 20, 21, 22, 23, 24, 25 }, Tabard = { 35, 36, 37 }, Trim = { 33, 34 }, Greaves = { 38, 39, 40, 41, 42, 43 };
        internal const int Outline = 1, StarS = 9, Light = 16;
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[1] = 0x08040E;
            c[2] = 0x3C2A5E; c[3] = 0x523C7C; c[4] = 0x8C6EC4; c[5] = 0x9A5CF0;        // void horns, violet tips
            c[6] = 0x523C7C; c[7] = 0x6C52A0; c[8] = 0xA88AE0;                         // the visor's rim
            c[9] = 0xE8DCFF;                                                          // stars
            c[10] = 0x3C2A5E;
            c[11] = 0x6430B0; c[12] = 0xDCC0FF;                                       // a crystal blade
            c[13] = 0x2C1E46; c[14] = 0x1E1430; c[15] = 0x3C2A5E; c[16] = 0xC8A0FF;   // void; 16 = light
            c[17] = 0x3C2A5E; c[18] = 0x6C52A0; c[19] = 0xA88AE0;                     // obsidian plate
            c[20] = 0x3C2A5E; c[21] = 0x1E1430; c[22] = 0x523C7C; c[23] = 0x6C52A0; c[24] = 0x8C6EC4; c[25] = 0x9A5CF0; // pauldrons, violet edges
            c[26] = 0x120A1C; c[27] = 0x120A1C; c[28] = 0x120A1C;
            c[29] = 0x2C1E46; c[30] = 0x3C2A5E; c[31] = 0x6430B0; c[32] = 0xC8A0FF;   // belt, a glowing clasp
            c[33] = 0x9A5CF0; c[34] = 0xC8A0FF;                                       // trim: violet light
            c[35] = 0x1E1430; c[36] = 0x2C1E46; c[37] = 0x46326C;                     // tabard: starry void
            c[38] = 0x1E1430; c[39] = 0x523C7C; c[40] = 0x3C2A5E; c[41] = 0x523C7C; c[42] = 0x6C52A0; c[43] = 0xA88AE0;
            c[44] = 0x3C2A5E; c[45] = 0x523C7C; c[46] = 0x8C6EC4; c[47] = 0x9A5CF0;
            return c;
        }
        internal static int[] Alphas() { return null; }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { if (s[i] == Light) s[i] = 15; if (s[i] == StarS) s[i] = 17; }
            // the visor: dark, one slit of light across its middle row
            int rx0 = w, ry0 = h, rx1 = -1, ry1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(VisorRim, src[y * w + x])) { rx0 = Math.Min(rx0, x); ry0 = Math.Min(ry0, y); rx1 = Math.Max(rx1, x); ry1 = Math.Max(ry1, y); }
            if (rx1 >= 0)
            {
                List<int> face = new List<int>(); int fy0 = h, fy1 = -1;
                for (int y = ry0; y <= ry1 + 2; y++) for (int x = rx0 - 1; x <= rx1 + 1; x++)
                {
                    if (orig(x, y) != Outline) continue;
                    if (orig(x - 1, y) == Clear || orig(x + 1, y) == Clear || orig(x, y - 1) == Clear || orig(x, y + 1) == Clear) continue;
                    face.Add(y * w + x); fy0 = Math.Min(fy0, y); fy1 = Math.Max(fy1, y);
                }
                int mid = (fy0 + fy1) / 2;
                foreach (int i in face) s[i] = i / w == mid ? Light : 14;
            }
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x, v = s[i];
                if (v == Clear) continue;
                uint hs = ChaosCast.Hash(x, y, seed);
                if (In(Tabard, v) && hs % 9 == 0) s[i] = StarS;                                            // stars in the void cloth
                else if (In(Plate, v) && (x * 2 + y + (int)(ChaosCast.Hash(seed, 3, 1) % 5)) % 9 == 0 && hs % 3 != 0) s[i] = 33; // rifts of light in the plate
                else if (In(Greaves, v) && v != 38 && hs % 31 == 0) s[i] = 33;
            }
            // the tabard's hem frays into specks of starlight
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = h - 1; y >= 0; y--) { int v = orig(x, y); if (In(Tabard, v) || In(Trim, v)) { low = y; break; } }
                if (low < 0) continue;
                int tear = (int)(ChaosCast.Hash(x, 7, seed / 7) % 3);
                for (int y = low; y > low - tear && y >= 0; y--) if (In(Tabard, s[y * w + x]) || In(Trim, s[y * w + x])) s[y * w + x] = Clear;
                if (ChaosCast.Hash(x, 9, seed) % 4 == 0 && low + 2 < h && orig(x, low + 2) == Clear) s[(low + 2) * w + x] = StarS;
            }
            if (maxY - minY >= 24) ChaosCast.Glitch(s, w, h, minY + (maxY - minY) * 2 / 3, seed, Clear);
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Knight"; }
    }

    // The Chaos Magus (on the Mage): a void hood rimmed violet over a face of nothing with three rose eyes; obsidian
    // shoulder shards; Sura's chaos star burning on its front; a skirt of starry void; its magic violet.
    internal static class ChaosMagusArt
    {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static readonly int[] Panel = { 10, 13, 17, 14, 12 }, Hood = { 23, 24, 30, 31, 36, 39, 40 };
        internal const int Face = 35, Eyes = 29, StarS = 11, Sigil = 18, Eye3 = 21;
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[23] = 0x3C2A5E; c[24] = 0x2C1E46; c[30] = 0x523C7C; c[31] = 0x6C52A0; c[36] = 0x1E1430; c[39] = 0x160E24; c[40] = 0x120A1C; // the hood
            c[37] = 0x9A5CF0;                                                         // its rim
            c[35] = 0x020104; c[29] = 0xFF6AD0;                                       // nothing; rose eyes
            c[22] = 0x523C7C; c[32] = 0x8C6EC4; c[38] = 0x6430B0; c[41] = 0x3C2A5E; c[42] = 0xC8A0FF; c[25] = 0x6C52A0; // shoulder shards
            c[9] = 0x6430B0;                                                          // collar
            c[10] = 0x3C2A5E; c[13] = 0x2C1E46; c[17] = 0x523C7C; c[14] = 0x1E1430; c[12] = 0x46326C; // the front: void
            c[33] = 0x120A1C;
            c[19] = 0x2C1E46; c[34] = 0x3C2A5E; c[28] = 0xC8A0FF;                     // belt, a light at its clasp
            c[8] = 0x1E1430; c[16] = 0x9A5CF0; c[26] = 0x3C2A5E; c[27] = 0x523C7C;    // a void skirt, violet hem, sleeves
            c[0] = 0x1E1430; c[1] = 0x2C1E46; c[2] = 0x3C2A5E; c[3] = 0x120A1C; c[4] = 0x523C7C; c[5] = 0x1E1430; c[6] = 0x2C1E46; // feet
            c[7] = 0xB27CFF;                                                          // its magic: violet
            c[StarS] = 0xE8DCFF; c[Sigil] = 0xC8A0FF; c[Eye3] = 0xFF6AD0;
            return c;
        }
        internal static int[] Alphas() { return null; }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == StarS || v == Sigil || v == Eye3 || v == 15 || v == 20) s[i] = 31; }
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;
            // a third eye above and between the two
            List<int> eyes = new List<int>();
            for (int i = 0; i < src.Length; i++) if (src[i] == Eyes) eyes.Add(i);
            if (eyes.Count >= 2)
            {
                int ax = eyes[0] % w, ay = eyes[0] / w, bx = eyes[eyes.Count - 1] % w, by = eyes[eyes.Count - 1] / w;
                int mx = (ax + bx) / 2, my = Math.Min(ay, by) - 1;
                if (my >= 0 && src[my * w + mx] == Face && Math.Abs(ax - bx) >= 2) s[my * w + mx] = Eye3;
            }
            // the chaos star on the front panel: a cross and its diagonals round a point
            int px0 = w, py0 = h, px1 = -1, py1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(Panel, src[y * w + x])) { px0 = Math.Min(px0, x); py0 = Math.Min(py0, y); px1 = Math.Max(px1, x); py1 = Math.Max(py1, y); }
            if (px1 - px0 >= 3 && py1 - py0 >= 4)
            {
                int cx = (px0 + px1) / 2, cy = py0 + 3;
                for (int d = -2; d <= 2; d++)
                    foreach (int[] p in new[] { new[] { cx + d, cy }, new[] { cx, cy + d }, new[] { cx + d, cy + d }, new[] { cx + d, cy - d } })
                        if (p[0] >= 0 && p[1] >= 0 && p[0] < w && p[1] < h && In(Panel, src[p[1] * w + p[0]])) s[p[1] * w + p[0]] = Sigil;
            }
            // stars in the skirt and the hood's shadow
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = src[y * w + x];
                if ((v == 8 || v == 36 || v == 39) && ChaosCast.Hash(x, y, seed) % 9 == 0) s[y * w + x] = StarS;
            }
            if (maxY - minY >= 22) ChaosCast.Glitch(s, w, h, minY + (maxY - minY) * 2 / 3, seed, Clear);
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Mage"; }
    }

    // The Rift Archer (on the Archer): a void hood with a violet rim and rose eyes, an obsidian mantle, a deep violet tunic,
    // a crystal bow strung with rose light; its legs glitching as if half out of the world.
    internal static class RiftArcherArt
    {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal const int StarS = 41;
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[23] = 0x3C2A5E; c[24] = 0x2C1E46; c[30] = 0x523C7C; c[31] = 0x6C52A0; c[36] = 0x1E1430; c[39] = 0x160E24; c[40] = 0x120A1C;
            c[37] = 0x9A5CF0;
            c[35] = 0x020104; c[29] = 0xFF6AD0;
            c[22] = 0x3C2A5E; c[25] = 0x2C1E46; c[14] = 0x6C52A0; c[10] = 0x523C7C;   // the mantle: obsidian
            c[26] = 0x3C1A6A;                                                         // the tunic: deep violet
            c[7] = 0xC8A0FF;
            c[27] = 0x2C1E46; c[33] = 0x1E1430; c[38] = 0x3C2A5E; c[28] = 0x2C1E46; c[34] = 0x1E1430; c[32] = 0xC8A0FF;
            c[8] = 0x2C1E46; c[12] = 0x3C2A5E;
            c[0] = 0x1E1430; c[1] = 0x2C1E46; c[2] = 0x3C2A5E; c[3] = 0x120A1C; c[4] = 0x523C7C; c[5] = 0x1E1430; c[6] = 0x2C1E46;
            c[17] = 0x9A5CF0; c[19] = 0x3C2A5E; c[9] = 0xDCC0FF; c[13] = 0xFF6AD0;    // a crystal bow, a rose string
            c[StarS] = 0xE8DCFF;
            return c;
        }
        internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            for (int i = 0; i < s.Length; i++) if (s[i] == StarS || s[i] == 42) s[i] = 30;
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = src[y * w + x];
                if ((v == 36 || v == 39 || v == 22 || v == 25) && ChaosCast.Hash(x, y, seed) % 10 == 0) s[y * w + x] = StarS; // stars in the dark cloth
            }
            if (w >= 40 && maxY - minY >= 24) ChaosCast.Glitch(s, w, h, minY + (maxY - minY) * 3 / 5, seed, Clear);
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Archer"; }
    }

    // The Rift Stalker (on the Rogue): a cloak cut from the night between worlds, stars drifting in it, a violet rim of
    // light on its upper edges, rose eyes, crystal daggers.
    internal static class RiftStalkerArt
    {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static readonly int[] Cloak = { 10, 14, 23, 24, 30, 31, 36, 37, 39, 40 };
        internal const int StarS = 9, Rim = 11;
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[36] = 0x2C1E46; c[30] = 0x3C2A5E; c[31] = 0x523C7C; c[39] = 0x160E24; c[40] = 0x120A1C; c[23] = 0x3C2A5E; c[24] = 0x1E1430; c[37] = 0x6C52A0; c[10] = 0x2C1E46; c[14] = 0x46326C;
            c[35] = 0x020104; c[29] = 0xFF6AD0;
            c[26] = 0x120A1C; c[38] = 0x2C1E46; c[32] = 0x3C2A5E; c[41] = 0x1E1430; c[22] = 0xFF6AD0;
            c[27] = 0x9A5CF0; c[33] = 0xDCC0FF; c[42] = 0x3C2A5E;                     // crystal daggers
            c[8] = 0x2C1E46; c[12] = 0x1E1430; c[16] = 0x120A1C; c[1] = 0x3C2A5E; c[2] = 0x2C1E46; c[4] = 0x1E1430; c[5] = 0x523C7C; c[6] = 0x3C2A5E; c[0] = 0x3C2A5E; c[3] = 0x120A1C;
            c[7] = 0xB27CFF;
            c[StarS] = 0xE8DCFF; c[Rim] = 0x9A5CF0;
            return c;
        }
        internal static int[] Alphas() { return null; }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == 9 || v == 11 || v == 13 || v == 15 || v == 17 || v == 18 || v == 19 || v == 20 || v == 21 || v == 25) s[i] = 36; }
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = orig(x, y);
                if (!In(Cloak, v)) continue;
                if (orig(x - 1, y) == Clear || orig(x, y - 1) == Clear) s[y * w + x] = Rim;        // the rim of light
                else if (ChaosCast.Hash(x, y, 7) % 8 == 0) s[y * w + x] = StarS;                   // stars that don't move with the frame's seed
            }
            if (maxY - minY >= 24) ChaosCast.Glitch(s, w, h, minY + (maxY - minY) * 2 / 3, seed, Clear);
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Rogue"; }
    }

    // The Chaos Cultist (on the Summoner): a crown of floating violet crystal where the mitre was, a rose eye at its brow,
    // void robes trimmed with violet light, a skirt of stars, a void tome with glowing glyphs.
    internal static class ChaosCultistArt
    {
        #region pure
        internal const int Slots = 43, Clear = -1, Background = 42;
        internal static readonly int[] Pages = { 34, 35, 36, 41 };
        internal const int Glyph = 20, StarS = 23;
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[5] = 0x3C1A6A; c[6] = 0x6430B0; c[7] = 0x9A5CF0; c[8] = 0xB27CFF; c[9] = 0xC8A0FF; c[10] = 0xF0E4FF; c[11] = 0x6430B0; c[12] = 0x9A5CF0; // a crystal crown
            c[13] = 0xC03AA0; c[14] = 0xFF6AD0; c[15] = 0xFFC8F0;                     // a rose eye
            c[1] = 0x020104; c[0] = 0xFF6AD0;
            c[16] = 0x6430B0; c[17] = 0x9A5CF0; c[2] = 0x3C1A6A; c[21] = 0x46326C;    // collar
            c[22] = 0x2C1E46; c[24] = 0x3C2A5E; c[3] = 0x1E1430; c[4] = 0x523C7C;     // void robes
            c[18] = 0x2C1E46; c[19] = 0x3C2A5E;
            c[25] = 0x6430B0; c[26] = 0x9A5CF0; c[27] = 0xC8A0FF;
            c[28] = 0x1E1430; c[29] = 0x120A1C;
            c[30] = 0x6430B0; c[31] = 0x9A5CF0;                                       // a belt of light
            c[32] = 0x3C2A5E; c[33] = 0x523C7C;
            c[34] = 0x46326C; c[35] = 0x3C2A5E; c[36] = 0x2C1E46; c[41] = 0x523C7C;   // the tome's pages: void
            c[38] = 0x1E1430; c[39] = 0x2C1E46; c[40] = 0x6430B0;
            c[Glyph] = 0xC8A0FF; c[StarS] = 0xE8DCFF;
            return c;
        }
        internal static int[] Alphas() { return null; }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == Glyph || v == StarS || v == 37) s[i] = 22; }
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = src[y * w + x];
                if (In(Pages, v) && v != 36 && ((x + y * 3) % 7 == 0) && ChaosCast.Hash(x, y, seed / 5) % 2 == 0) s[y * w + x] = Glyph;                  // glyphs glowing on the pages
                else if ((v == 28 || v == 29) && ChaosCast.Hash(x, y, seed) % 8 == 0) s[y * w + x] = StarS; // a skirt of stars
            }
            if (maxY - minY >= 22) ChaosCast.Glitch(s, w, h, minY + (maxY - minY) * 3 / 4, seed, Clear);
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Summoner"; }
    }

    // The Void Ghoul (on the Ghoul): a hunched shape of void, violet light leaking through cracks and every highlight,
    // rose eyes.
    internal static class VoidGhoulArt
    {
        #region pure
        internal const int Slots = 9, Clear = -1, Background = 8;
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[0] = 0x160E24; c[1] = 0x342456; c[2] = 0x5A4288;
            c[6] = 0xB27CFF;
            c[7] = 0xFF6AD0;
            return c;
        }
        internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = src[y * w + x];
                if (v != 1 && v != 2) continue;
                // cracks of light: a diagonal lattice broken up by the hash
                if ((x + y * 2) % 7 == 0 && ChaosCast.Hash(x / 2, y / 2, seed / 9 + 3) % 3 == 0) s[y * w + x] = 6;
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Ghoul"; }
    }
}
