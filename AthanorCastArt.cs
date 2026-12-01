using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.82: the Athanor's cast, drawn on the same enemies' own pose data as the Ossuary's (slots mapped from the Alt+D
    // dumps, see CLAUDE.md v2.4.72-75). Each is a pure design (Slots, Clear, Background, Colours, Alphas, Edit) that
    // tools/drawn_preview.ps1 -Part n renders over every frame: 0 Alembic Knight, 1 Adept, 2 Quicksilver Archer,
    // 3 Gilded Thief, 4 Homunculus Breeder, 5 Leaden Ghoul.

    // The Alembic Knight (on the Knight): a laboratory's guard in cream enamel and polished brass. Its visor is a glass
    // pane full of glowing amber distillate, bubbles rising; riveted brass pauldrons and gauntlets; a crimson tabard with
    // a gold transmutation circle; a steel blade with a gilded edge.
    internal static class AlembicKnightArt
    {
        #region pure
        internal const int Slots = 49, Clear = -1, Background = 48;
        internal static readonly int[] VisorRim = { 6, 7, 8 }, Pauldrons = { 20, 21, 22, 23, 24, 25 }, Tabard = { 35, 36, 37 }, Trim = { 33, 34 }, Plate = { 17, 18, 19 }, Hands = { 44, 45, 46, 47 };
        internal const int Outline = 1, Amber = 9, Glint = 16;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[1] = 0x160C06;                                                          // outline: a warm brown-black
            c[2] = 0x6A451A; c[3] = 0x946626; c[4] = 0xBE8C36; c[5] = 0xF0C866;        // the crest: brass fins
            c[6] = 0x946626; c[7] = 0xBE8C36; c[8] = 0xF0C866;                         // the visor's rim: polished brass
            c[9] = 0xF0962A;                                                          // amber distillate behind the glass
            c[10] = 0x946626;                                                         // the hilt: brass
            c[11] = 0x9AA2B4; c[12] = 0xFFDE7A;                                       // the blade: steel, a gilded edge
            c[13] = 0x2C2830; c[14] = 0x242028; c[15] = 0x3A343E; c[16] = 0xFFF2C4;   // dark steel; 16 = the glass's glint
            c[17] = 0x9C9484; c[18] = 0xC8C0AE; c[19] = 0xEEE8D8;                     // the plate: cream enamel
            c[20] = 0x452C10; c[21] = 0x261608; c[22] = 0x6A451A; c[23] = 0x946626; c[24] = 0xBE8C36; c[25] = 0xF0C866; // pauldrons: brass
            c[26] = 0x1A0E08; c[27] = 0x1A0E08; c[28] = 0x1A0E08;
            c[29] = 0x3A2414; c[30] = 0x553620; c[31] = 0xBE8C36; c[32] = 0xF0C866;   // a leather belt, a brass buckle
            c[33] = 0xD8A440; c[34] = 0xFFE08A;                                       // trim: gold
            c[35] = 0x4A0E14; c[36] = 0x701A20; c[37] = 0x962A2C;                     // tabard: crimson (the Rubedo)
            c[38] = 0x241C16; c[39] = 0x6A451A; c[40] = 0x3A2C1E; c[41] = 0x9C9484; c[42] = 0xC8C0AE; c[43] = 0xEEE8D8; // greaves: enamel, brass knees
            c[44] = 0x452C10; c[45] = 0x946626; c[46] = 0xBE8C36; c[47] = 0xF0C866;   // gauntlets: brass
            return c;
        }
        internal static int[] Alphas() { int[] a = new int[Slots]; for (int i = 0; i < Slots; i++) a[i] = -1; return a; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { if (s[i] == Glint) s[i] = 15; if (s[i] == Amber) s[i] = 17; }

            // ---- the visor: a pane of glass full of glowing amber, a glint on its upper edge, bubbles ----
            int rx0 = w, ry0 = h, rx1 = -1, ry1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(VisorRim, src[y * w + x])) { rx0 = Math.Min(rx0, x); ry0 = Math.Min(ry0, y); rx1 = Math.Max(rx1, x); ry1 = Math.Max(ry1, y); }
            if (rx1 >= 0)
            {
                List<int> face = new List<int>(); int fx0 = w, fy0 = h, fx1 = -1;
                for (int y = ry0; y <= ry1 + 2; y++) for (int x = rx0 - 1; x <= rx1 + 1; x++)
                {
                    if (orig(x, y) != Outline) continue;
                    if (orig(x - 1, y) == Clear || orig(x + 1, y) == Clear || orig(x, y - 1) == Clear || orig(x, y + 1) == Clear) continue;
                    face.Add(y * w + x); fx0 = Math.Min(fx0, x); fy0 = Math.Min(fy0, y); fx1 = Math.Max(fx1, x);
                }
                if (face.Count >= 3)
                    foreach (int i in face)
                    {
                        int x = i % w, y = i / w;
                        bool glint = y == fy0 && x <= (fx0 + fx1) / 2;              // light on the glass, top left
                        bool bubble = !glint && y > fy0 && Hash(x, y, seed / 3) % 5 == 0;
                        s[i] = glint || bubble ? Glint : Amber;
                    }
            }

            int bx0 = w, by0 = h, bx1 = -1, by1 = -1; // the tabard's box (for its emblem)
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x, v = s[i];
                if (v == Clear) continue;
                uint hsh = Hash(x, y, seed);
                // ---- rivets in the brass: a bright head, a dark underside ----
                if ((In(Pauldrons, v) || In(Hands, v)) && v >= 22 && (x + y * 3 + (int)(Hash(seed, 1, 5) % 4)) % 5 == 0 && hsh % 2 == 0)
                {
                    s[i] = 25; if (y + 1 < h && In(Pauldrons, s[i + w])) s[i + w] = 21;
                }
                // ---- a seam in the enamel plate now and then ----
                else if (In(Plate, v) && hsh % 29 == 0) s[i] = 17;
                if (In(Tabard, src[i])) { bx0 = Math.Min(bx0, x); by0 = Math.Min(by0, y); bx1 = Math.Max(bx1, x); by1 = Math.Max(by1, y); }
            }

            // ---- a gold circle on the tabard, a point at its heart (only where the tabard is big enough) ----
            if (bx1 - bx0 >= 4 && by1 - by0 >= 4)
            {
                float cx = (bx0 + bx1 + 1) / 2f, cy = by0 + Math.Min(4.5f, (by1 - by0 + 1) / 2f);
                for (int y = by0; y <= by1; y++) for (int x = bx0; x <= bx1; x++)
                {
                    int i = y * w + x; if (!In(Tabard, src[i])) continue;
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > 1.6f && r < 2.6f) s[i] = 33;
                    else if (r < 0.75f) s[i] = 34;
                }
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Knight"; }
    }

    // The Adept (on the Mage, the game's hooded skeleton): a scholar of the Work. A deep azure hood rimmed in gold over a
    // shadowed face with round brass goggles glowing amber; brass shoulder plates; a cream front panel embroidered with
    // a gold transmutation circle; glass vials hanging from its belt; its magic in gold.
    internal static class AdeptArt
    {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static readonly int[] Hood = { 23, 24, 30, 31, 36, 39, 40 }, Spikes = { 22, 32, 38, 41, 42, 25 }, Panel = { 10, 13, 17, 14, 12 }, Belt = { 19, 34 };
        internal const int Face = 35, Eyes = 29, Rim = 37, Frame = 20, Gold = 21, Glass = 11, Potion = 15, Cork = 18;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[23] = 0x1A2A56; c[24] = 0x14204A; c[30] = 0x22346A; c[31] = 0x2C4282; c[36] = 0x101838; c[39] = 0x0C122C; c[40] = 0x0A0E22; // the hood: azure
            c[37] = 0xE2B455;                                                         // its rim: gold
            c[35] = 0x0A0812; c[29] = 0xFFC864;                                       // the shadowed face; amber lenses
            c[22] = 0x6A451A; c[32] = 0x946626; c[38] = 0xBE8C36; c[41] = 0x452C10; c[42] = 0xF0C866; c[25] = 0x946626; // brass shoulder plates
            c[9] = 0xE2B455;                                                          // the collar: gold
            c[10] = 0xD3CDBE; c[13] = 0xB7B1A4; c[17] = 0xE8E3D4; c[14] = 0x979187; c[12] = 0xC4BEB0; // the panel: cream
            c[33] = 0x0E1430;                                                         // chest shadow
            c[19] = 0x3A2414; c[34] = 0x553620; c[28] = 0xF0C866;                     // the belt, a gold buckle
            c[8] = 0x1A2A56; c[16] = 0x2C4282; c[26] = 0x22346A; c[27] = 0x2C4282;    // the skirt and sleeves azure (the gold hem is drawn on)
            c[0] = 0x2A1A10; c[1] = 0x3A2414; c[2] = 0x4A3020; c[3] = 0x1A100A; c[4] = 0x5A3C28; c[5] = 0x2A1A10; c[6] = 0x3A2414; // boots: leather
            c[7] = 0xFFD870;                                                          // its magic: gold
            c[Frame] = 0x946626; c[Gold] = 0xF0C866; c[Glass] = 0x9CC6CA; c[Potion] = 0x7AE07A; c[Cork] = 0x8A6A4A;
            return c;
        }
        internal static int[] Alphas() { int[] a = new int[Slots]; for (int i = 0; i < Slots; i++) a[i] = -1; return a; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == Frame || v == Gold || v == Glass || v == Potion || v == Cork) s[i] = 31; }
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;

            // ---- goggles: a brass ring round each lens, in the face's shadow ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (src[y * w + x] != Eyes) continue;
                foreach (int dx in new[] { -1, 1 }) { int xx = x + dx; if (orig(xx, y) == Face) s[y * w + xx] = Frame; } // the rims beside each lens (and the bridge between them)
            }

            // ---- a gold transmutation circle embroidered on the panel ----
            int px0 = w, py0 = h, px1 = -1, py1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(Panel, src[y * w + x])) { px0 = Math.Min(px0, x); py0 = Math.Min(py0, y); px1 = Math.Max(px1, x); py1 = Math.Max(py1, y); }
            if (px1 - px0 >= 3 && py1 - py0 >= 4)
            {
                float cx = (px0 + px1 + 1) / 2f, cy = py0 + 3f;
                for (int y = py0; y <= py1; y++) for (int x = px0; x <= px1; x++)
                {
                    if (!In(Panel, src[y * w + x])) continue;
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if ((r > 1.4f && r < 2.4f) || r < 0.6f) s[y * w + x] = Gold;
                }
                // a gold seam down the panel below the circle
                int mx = (int)cx;
                for (int y = (int)cy + 3; y <= py1; y++) if (In(Panel, src[y * w + mx]) && y % 2 == 0) s[y * w + mx] = Gold;
            }

            // ---- a gold hem along the robe's lowest pixel in each column ----
            for (int x = 0; x < w; x++)
                for (int y = h - 1; y >= 0; y--) { int v = orig(x, y); if (v == 8 || v == 16 || In(Hood, v)) { s[y * w + x] = Gold; break; } if (v != Clear && v > 6) break; }

            // ---- glass vials hanging from the belt (whole figures only) ----
            if (maxY - minY >= 22)
            {
                List<int> cols = new List<int>(); int beltY = -1;
                for (int y = 0; y < h && beltY < 0; y++) for (int x = 0; x < w; x++) if (In(Belt, src[y * w + x])) { beltY = y; break; }
                if (beltY >= 0)
                {
                    int bl = w, br = -1; for (int x = 0; x < w; x++) if (In(Belt, src[beltY * w + x]) || (beltY + 1 < h && In(Belt, src[(beltY + 1) * w + x]))) { bl = Math.Min(bl, x); br = Math.Max(br, x); }
                    foreach (int vx in new[] { bl + 1, br - 1 })
                    {
                        if (vx <= bl - 1 || vx >= w) continue;
                        int top = beltY + 2;
                        int[] look = { Cork, Glass, Potion, Potion };
                        for (int k = 0; k < look.Length; k++) { int y = top + k; if (y < h && orig(vx, y) != Clear) s[y * w + vx] = look[k]; }
                    }
                }
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Mage"; }
    }

    // The Quicksilver Archer (on the Archer): a hunter whose hood and mantle shine like poured mercury, with droplets of it
    // running off the hem; silver eyes in the hood's shadow; a teal tunic; a brass bow strung with a glowing quicksilver line.
    internal static class QuicksilverArcherArt
    {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static readonly int[] Hood = { 23, 24, 30, 31, 36, 39, 40 }, Mantle = { 22, 25, 14, 10 };
        internal const int Face = 35, Eyes = 29, Rim = 37, Drop = 41, DropDark = 42, Sheen = 16;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[23] = 0x7C8498; c[24] = 0x5C6478; c[30] = 0x9AA2B6; c[31] = 0xBAC2D4; c[36] = 0x464C5E; c[39] = 0x343848; c[40] = 0x262A36; // the hood: mercury
            c[37] = 0xF2F6FF;                                                         // its rim: a bright sheen
            c[35] = 0x0C0E16; c[29] = 0xE6EEFF;                                       // the shadow; silver eyes
            c[22] = 0x3C4254; c[25] = 0x2E3242; c[14] = 0x6A7286; c[10] = 0x525A6C;   // the mantle: dark silver
            c[26] = 0x1E4A4A;                                                         // the tunic: deep teal
            c[7] = 0xDCE4F6;                                                          // faint highlights
            c[27] = 0x3A2414; c[33] = 0x2A1A10; c[38] = 0x553620; c[28] = 0x3A2414; c[34] = 0x2A1A10; c[32] = 0xD8DEEA; // belt, a silver buckle
            c[8] = 0x22262E; c[12] = 0x2E333E;                                        // trousers
            c[0] = 0x2A1A10; c[1] = 0x3A2414; c[2] = 0x4A3020; c[3] = 0x1A100A; c[4] = 0x5A3C28; c[5] = 0x2A1A10; c[6] = 0x3A2414; // boots
            c[17] = 0xBE8C36; c[19] = 0x3A2414; c[9] = 0xF0C866; c[13] = 0xE8F2FF;    // a brass bow, a leather grip, gold tips, a quicksilver string
            c[Drop] = 0xE2EAF8; c[DropDark] = 0x7C8498; c[Sheen] = 0xFFFFFF;
            return c;
        }
        internal static int[] Alphas() { int[] a = new int[Slots]; for (int i = 0; i < Slots; i++) a[i] = -1; a[Drop] = 255; a[DropDark] = 255; return a; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == Drop || v == DropDark || v == Sheen) s[i] = 30; }
            int minY = h, maxY = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;
            bool body = w >= 40 && maxY - minY >= 24;

            // ---- a liquid sheen: a bright diagonal glint across the hood and mantle, and on their upper-left edges ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = orig(x, y);
                if (!In(Hood, v) && !In(Mantle, v)) continue;
                if (((x + y) % 6 == 0) && (v == 30 || v == 31 || v == 14)) s[y * w + x] = Sheen; // a sheen on the lit cloth only
                else if (orig(x - 1, y) == Clear && orig(x, y - 1) == Clear) s[y * w + x] = Rim;
            }
            if (!body) return s;

            // ---- quicksilver running off the mantle's lowest edge: droplets falling in a column below ----
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = h - 1; y >= 0; y--) { int v = orig(x, y); if (In(Mantle, v) || In(Hood, v)) { low = y; break; } }
                if (low < 0 || Hash(x, 5, seed / 4) % 4 != 0) continue;
                int len = 1 + (int)(Hash(x, 6, seed / 4) % 3);
                for (int k = 1; k <= len; k++) { int y = low + k; if (y < h && orig(x, y) == Clear) s[y * w + x] = k == len ? Drop : DropDark; else if (y < h && orig(x, y) != Clear) s[y * w + x] = k == len ? Drop : s[y * w + x]; }
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Archer"; }
    }

    // The Gilded Thief (on the Rogue): a cutpurse of the Work in a wine-dark cloak hemmed with gold, its face a polished
    // gold mask with narrow black eye slits; coins strung on its straps; gilded daggers; a ruby at its chest.
    internal static class GildedThiefArt
    {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static readonly int[] Cloak = { 10, 14, 23, 24, 30, 31, 36, 37, 39, 40 }, Legs = { 0, 1, 2, 3, 4, 5, 6, 8, 12, 16 }, Straps = { 38, 32, 41 };
        internal const int Face = 35, Eyes = 29, MaskLight = 9, MaskMid = 11, MaskDark = 13, Hem = 15, Coin = 17;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[36] = 0x5A1A30; c[30] = 0x762440; c[31] = 0x963052; c[39] = 0x3E1022; c[40] = 0x2E0A18; c[23] = 0x6E2240; c[24] = 0x481428; c[37] = 0xB0446A; c[10] = 0x5E1C32; c[14] = 0x842A48; // the cloak: wine
            c[35] = 0x2A1A06; c[29] = 0x060404;                                       // behind the mask; the eye slits
            c[26] = 0x1C0A10;                                                         // chest
            c[38] = 0x3A2414; c[32] = 0x553620; c[41] = 0x2A1A10; c[22] = 0xE8304A;   // leather straps, a ruby
            c[27] = 0xF0C866; c[33] = 0xFFF0B0; c[42] = 0x6A451A;                     // gilded daggers, a brass handle
            c[8] = 0x3A2430; c[12] = 0x2E1C26; c[16] = 0x22141C; c[1] = 0x4A2A3A; c[2] = 0x3E2230; c[4] = 0x301A26; c[5] = 0x5A3448; c[6] = 0x4A2A3A; c[0] = 0x4A2A3A; c[3] = 0x160A10; // legs
            c[7] = 0x4A2C0E;                                                          // its slashes and puffs: dark bronze
            c[MaskLight] = 0xFFF4C0; c[MaskMid] = 0xF4C850; c[MaskDark] = 0xC89030; c[Hem] = 0xD8A440; c[Coin] = 0xFFE08A;
            return c;
        }
        internal static int[] Alphas() { int[] a = new int[Slots]; for (int i = 0; i < Slots; i++) a[i] = -1; return a; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == 9 || v == 11 || v == 13 || v == 15 || v == 17 || v == 18 || v == 19 || v == 20 || v == 21 || v == 25) s[i] = 36; }

            // ---- the gold mask: the face's dark filled with polished gold, lit from the top left; eye slits stay black ----
            int fx0 = w, fy0 = h, fx1 = -1, fy1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] == Face) { fx0 = Math.Min(fx0, x); fy0 = Math.Min(fy0, y); fx1 = Math.Max(fx1, x); fy1 = Math.Max(fy1, y); }
            if (fx1 >= 0)
                for (int y = fy0; y <= fy1; y++) for (int x = fx0; x <= fx1; x++)
                {
                    if (src[y * w + x] != Face) continue;
                    bool lit = y == fy0 || orig(x, y - 1) != Face;
                    bool low = y == fy1 && fy1 - fy0 >= 2 && x > fx0;
                    s[y * w + x] = low ? MaskDark : lit ? MaskLight : MaskMid;
                }
            // the eye slits drawn out sideways across the mask
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (src[y * w + x] == Eyes) foreach (int dx in new[] { -1, 1 }) if (orig(x + dx, y) == Face && orig(x - dx, y) != Face) s[y * w + x + dx] = Eyes;

            // ---- a gold hem along the cloak's lowest pixel in each column ----
            for (int x = 0; x < w; x++)
                for (int y = h - 1; y >= 0; y--) { int v = orig(x, y); if (In(Cloak, v)) { s[y * w + x] = Hem; break; } if (v != Clear) break; }

            // ---- coins strung on the straps ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (In(Straps, src[y * w + x]) && Hash(x, y, seed) % 4 == 0) s[y * w + x] = Coin;
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Rogue"; }
    }

    // The Homunculus Breeder (on the Summoner): a brewer of little lives. A copper distilling hood with a green glass bulb
    // where the mitre's gem was, amber goggles, a stained leather apron over a brown robe, a brass-bound journal; and on its
    // back a great round flask of green fluid with a tiny pink homunculus curled inside.
    internal static class HomunculusBreederArt
    {
        #region pure
        internal const int Slots = 43, Clear = -1, Background = 42;
        internal static readonly int[] Mitre = { 5, 6, 7, 8, 9, 10, 11, 12 }, Gem = { 13, 14, 15 }, Robe = { 22, 24, 3, 4 }, Pages = { 34, 35, 36, 41 };
        internal const int Face = 1, Eyes = 0, Glass = 20, Fluid = 23, Homunculus = 37;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[5] = 0x3A1E10; c[6] = 0x5A2E16; c[7] = 0x7A4020; c[8] = 0xA0582C; c[9] = 0xC87440; c[10] = 0xE89A5E; c[11] = 0x6A3A1E; c[12] = 0x8A4C26; // the hood: copper
            c[13] = 0x2E8A4A; c[14] = 0x5AC870; c[15] = 0xB4FFC0;                     // a green glass bulb
            c[1] = 0x0C0806; c[0] = 0xFFC864;                                         // the shadow; amber goggles
            c[16] = 0xBE8C36; c[17] = 0xF0C866; c[2] = 0x946626; c[21] = 0x6A451A;    // the collar: brass
            c[22] = 0x4A3020; c[24] = 0x5E3E28; c[3] = 0x3A2418; c[4] = 0x6E4A30;     // the robe: brown
            c[18] = 0x4A3020; c[19] = 0x5E3E28;                                       // sleeves
            c[25] = 0x946626; c[26] = 0xBE8C36; c[27] = 0xF0C866;                     // clasp: brass
            c[28] = 0x6A4A2A; c[29] = 0x52381E;                                       // the apron: stained leather
            c[30] = 0x2A1A10; c[31] = 0x3A2414;                                       // belt
            c[32] = 0x6A451A; c[33] = 0x946626;                                       // gloved hands
            c[34] = 0xE8E0C8; c[35] = 0xC8BEA4; c[36] = 0xA89E86; c[41] = 0xF8F2E0;   // the journal's pages
            c[38] = 0x6A451A; c[39] = 0x946626; c[40] = 0xBE8C36;                     // its brass binding
            c[Glass] = 0xA8D8D4; c[Fluid] = 0x4AB46A; c[Homunculus] = 0xF0A0A8;
            return c;
        }
        internal static int[] Alphas() { int[] a = new int[Slots]; for (int i = 0; i < Slots; i++) a[i] = -1; a[Glass] = 255; a[Fluid] = 230; return a; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { int v = s[i]; if (v == Glass || v == Fluid || v == Homunculus) s[i] = 22; }
            int minY = h, maxY = -1, minX = w, maxX = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); }
            if (maxY < 0) return s;

            // ---- stains on the apron, scorch on the robe ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = src[y * w + x];
                if ((v == 28 || v == 29) && Hash(x / 2, y / 2, seed / 5) % 9 == 0) s[y * w + x] = 3;
                if (In(Pages, v) && (y % 2 == 0) && Hash(x, y, seed) % 3 == 0) s[y * w + x] = 36; // lines of notes
            }
            if (maxY - minY < 22) return s;

            // ---- the great flask on its back: a round bulb of green fluid with a homunculus inside, a neck and a cork,
            // drawn behind the figure (only on empty pixels), rising over one shoulder ----
            int mitreY = -1, mx0 = w, mx1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(Mitre, src[y * w + x])) { if (mitreY < 0) mitreY = y; mx0 = Math.Min(mx0, x); mx1 = Math.Max(mx1, x); }
            if (mitreY < 0) return s;
            int side = Hash(seed, 9, 2) % 2 == 0 ? 1 : 1; // always behind its right shoulder (it faces with flips)
            float fcx = mx1 + 3.2f * side, fcy = mitreY + (maxY - mitreY) * 0.35f + 2f, R = 5.2f;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (src[y * w + x] != Clear) continue;
                float dx = x + 0.5f - fcx, dy = y + 0.5f - fcy, r = (float)Math.Sqrt(dx * dx + dy * dy);
                bool neck = Math.Abs(dx) < 1.2f && dy < -R + 0.8f && dy > -R - 1.8f;
                bool cork = Math.Abs(dx) < 1.4f && dy <= -R - 1.8f && dy > -R - 3f;
                if (cork) s[y * w + x] = 4;
                else if (neck) s[y * w + x] = Glass;
                else if (r < R)
                {
                    if (r > R - 1f) s[y * w + x] = Face;                                  // the glass's dark edge
                    else if (dy < -R * 0.2f) s[y * w + x] = Glass; // air above the fluid
                    else s[y * w + x] = Fluid;
                    // the homunculus curled in the fluid: a round head and a bean of a body
                    float hx = dx + 0.6f, hy = dy - 0.4f;
                    if (hx * hx + (hy + 0.8f) * (hy + 0.8f) < 1.3f || (hx - 0.6f) * (hx - 0.6f) * 0.8f + (hy - 1.1f) * (hy - 1.1f) < 1.5f) if (r < R - 1f && dy > -R * 0.35f) s[y * w + x] = Homunculus;
                    if (r < R - 1f && dx < -1.6f && dy < -R * 0.35f + 1f && dy > -R * 0.35f - 1f) s[y * w + x] = 15; // a glint
                }
            }
            // bubbles in the fluid
            for (int k = 0; k < 3; k++)
            {
                int bx = (int)(fcx + 1.6f - k), by = (int)(fcy + 1f - k * 1.4f);
                if (bx >= 0 && by >= 0 && bx < w && by < h && s[by * w + bx] == Fluid && Hash(k, seed, 3) % 2 == 0) s[by * w + bx] = 15;
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Summoner"; }
    }

    // The Leaden Ghoul (on the Ghoul): a ghoul half-turned by the Work. Its flesh gone to dull lead, gold breaking through
    // in crusted patches and on every highlight, its eyes molten amber.
    internal static class LeadenGhoulArt
    {
        #region pure
        internal const int Slots = 9, Clear = -1, Background = 8;
        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[0] = 0x2C2E36; c[1] = 0x464A56; c[2] = 0x666C7A;                        // lead
            c[6] = 0xF0C050;                                                          // its highlights: gold
            c[7] = 0xFFB040;                                                          // molten amber eyes
            return c;
        }
        internal static int[] Alphas() { int[] a = new int[Slots]; for (int i = 0; i < Slots; i++) a[i] = -1; return a; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            // ---- gold crusting through the lead in patches (blocks of 3x3 pick it; their upper-left pixels lit) ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = src[y * w + x];
                if (v != 1 && v != 2) continue;
                uint blk = Hash(x / 3, y / 3, seed / 9 + 3);
                if (blk % 5 != 0) continue;
                bool lit = orig(x - 1, y) == Clear || orig(x, y - 1) == Clear || (x % 3 == 0 && y % 3 == 0);
                s[y * w + x] = lit ? 6 : (Hash(x, y, seed) % 3 == 0 ? 6 : 0);
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Ghoul"; }
    }

    // v2.4.83: the Athanor Colossus (on the Super Knight's frames: the Knight's sheet, scaled up), the stage's giant. A
    // walking furnace in gilded plate: its visor a grate with the fire roaring behind the bars, its chest a furnace door
    // with a round window of fire, brass chimney horns, riveted brass pauldrons, a soot-black apron, and a great slab of
    // iron for a blade, its edge glowing hot; fire showing through cracks in its dark iron legs.
    internal static class AthanorColossusArt
    {
        #region pure
        internal const int Slots = 49, Clear = -1, Background = 48;
        internal static readonly int[] Horns = { 2, 3, 4, 5 }, VisorRim = { 6, 7, 8 }, Blade = { 11, 12 }, Plate = { 17, 18, 19 }, Pauldrons = { 20, 21, 22, 23, 24, 25 },
            Belt = { 29, 30, 31, 32 }, Tabard = { 35, 36, 37 }, Greaves = { 38, 39, 40, 41, 42, 43 }, Hands = { 44, 45, 46, 47 };
        internal const int Outline = 1, Fire = 9, Core = 16;

        internal static int[] Colours()
        {
            int[] c = new int[Slots]; for (int i = 0; i < Slots; i++) c[i] = -1;
            c[1] = 0x140A04;
            c[2] = 0x261608; c[3] = 0x452C10; c[4] = 0x6A451A; c[5] = 0x946626;        // chimneys: dark brass, sooted
            c[6] = 0x946626; c[7] = 0xBE8C36; c[8] = 0xF0C866;                         // the grate's frame: brass
            c[9] = 0xF07820;                                                          // fire
            c[10] = 0x3A2C22;                                                         // the grip
            c[11] = 0x34302E; c[12] = 0xFF9A3A;                                       // the iron slab, a red-hot edge
            c[13] = 0x241E1A; c[14] = 0x1C1814; c[15] = 0x302822; c[16] = 0xFFE89A;   // dark iron; 16 = the fire's white core
            c[17] = 0xB8862E; c[18] = 0xE0AE48; c[19] = 0xFFDE86;                     // gilded plate
            c[20] = 0x452C10; c[21] = 0x261608; c[22] = 0x6A451A; c[23] = 0x946626; c[24] = 0xBE8C36; c[25] = 0xF0C866; // brass pauldrons
            c[26] = 0x120A06; c[27] = 0x120A06; c[28] = 0x120A06;
            c[29] = 0x2A1A10; c[30] = 0x3A2414; c[31] = 0xBE8C36; c[32] = 0xF0C866;   // a leather belt, a brass buckle
            c[33] = 0x946626; c[34] = 0xBE8C36;                                       // the apron's brass trim
            c[35] = 0x1A1612; c[36] = 0x26201A; c[37] = 0x342C24;                     // the apron: sooty leather
            c[38] = 0x1C1814; c[39] = 0x3A322A; c[40] = 0x2A241E; c[41] = 0x4A4036; c[42] = 0x5E5244; c[43] = 0x766858; // dark iron legs
            c[44] = 0x452C10; c[45] = 0x6A451A; c[46] = 0x946626; c[47] = 0xBE8C36;   // brass gauntlets
            return c;
        }
        internal static int[] Alphas() { return null; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) { if (s[i] == Core) s[i] = 15; if (s[i] == Fire) s[i] = 13; }

            // ---- the visor: a furnace grate, bars of dark iron across fire ----
            int rx0 = w, ry0 = h, rx1 = -1, ry1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(VisorRim, src[y * w + x])) { rx0 = Math.Min(rx0, x); ry0 = Math.Min(ry0, y); rx1 = Math.Max(rx1, x); ry1 = Math.Max(ry1, y); }
            if (rx1 >= 0)
            {
                int fy0 = h; List<int> face = new List<int>();
                for (int y = ry0; y <= ry1 + 2; y++) for (int x = rx0 - 1; x <= rx1 + 1; x++)
                {
                    if (orig(x, y) != Outline) continue;
                    if (orig(x - 1, y) == Clear || orig(x + 1, y) == Clear || orig(x, y - 1) == Clear || orig(x, y + 1) == Clear) continue;
                    face.Add(y * w + x); fy0 = Math.Min(fy0, y);
                }
                foreach (int i in face) { int y = i / w, x = i % w; s[i] = (y - fy0) % 2 == 1 ? 14 : ((x + y) % 3 == 0 ? Core : Fire); }
            }

            // ---- chimney horns: each horn's top grown into a stack, its mouth black with soot ----
            for (int x = 0; x < w; x++)
            {
                int top = -1;
                for (int y = 0; y < h; y++) if (In(Horns, src[y * w + x])) { top = y; break; }
                if (top < 0) continue;
                bool tip = orig(x - 1, top) == Clear && orig(x + 1, top) == Clear || orig(x, top - 1) == Clear;
                if (!tip) continue;
                for (int d = 1; d <= 2 && top - d >= 0; d++) if (orig(x, top - d) == Clear) s[(top - d) * w + x] = d == 2 ? Outline : 4;
            }

            // ---- the chest: a furnace door between the head and the belt, a round window of fire in a brass frame ----
            int beltTop = h, bx = 0, bn = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(Belt, src[y * w + x])) { if (y < beltTop) beltTop = y; bx += x; bn++; }
            if (ry1 >= 0 && bn > 0 && beltTop - ry1 >= 5)
            {
                float cx = bx / (float)bn + 0.5f, cy = (ry1 + 2 + beltTop - 1) / 2f + 0.5f;
                float R = Math.Min(3.4f, (beltTop - ry1 - 2) / 2f + 0.6f);
                for (int y = ry1 + 1; y < beltTop; y++) for (int x = (int)cx - 5; x <= (int)cx + 5; x++)
                {
                    if (!In(Plate, orig(x, y))) continue;
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r < R - 1f) s[y * w + x] = r < R * 0.35f ? Core : Fire;      // the fire, white at its heart
                    else if (r < R) s[y * w + x] = dy < 0 ? 25 : 23;                   // the brass frame
                    else if (r < R + 0.9f && Hash(x, y, 3) % 3 == 0) s[y * w + x] = 25; // rivets round it
                }
            }

            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x, v = s[i];
                if (v == Clear) continue;
                uint hs = Hash(x, y, seed);
                if (In(Greaves, v) && v != 38 && hs % 23 == 0) s[i] = Fire;                                  // fire through cracks
                else if (In(Pauldrons, v) && v >= 22 && (x + y * 3) % 5 == 0 && hs % 2 == 0) s[i] = 25;      // rivets
                else if (In(Tabard, v) && hs % 13 == 0) s[i] = 13;                                          // scorch
                else if (In(Plate, v) && hs % 37 == 0) s[i] = 17;                                           // seams in the gilding
            }
            // ---- the slab's edge glowing hot: its outermost pixels, a white-hot fleck now and then ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (!In(Blade, orig(x, y))) continue;
                bool edge = orig(x, y - 1) == Clear && orig(x, y + 1) != Clear; // its top edge only: the slab stays dark iron
                s[y * w + x] = edge ? (Hash(x, y, seed + 5) % 6 == 0 ? Core : 12) : 11;
            }
            return s;
        }
        #endregion
        internal static bool IsSheet(Texture t) { return t != null && t.name == "Knight"; }
    }
}
