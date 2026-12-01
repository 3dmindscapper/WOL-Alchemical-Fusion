using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.44: robes of their own for the Alchemist, the Philosopher and the Rebis (Sol and Luna). The wizard sheet
    // ("NewWizard", 1024x1024) is palette-indexed: each pixel's grey level is one of 28 colour slots (about 9 apart; 27 is
    // the clear background), and the material's _Palette holds a row of colours per robe (WizardPalette, 56x64: two
    // columns per slot). Slots: 1-2 skin, 3-6 boots and belt leather, 7-8 tunic, 9-11 trousers, 12-19 the robe's eight
    // shades (light to dark), 20-21 the gold belt, 22-23 light details and the eye glint, 24 the face's shadow.
    // A look is (1) a palette row of its own on the body's material, so the game's shader (its hit flash...) still works,
    // and (2) each animation frame repainted in slots, the first time it's shown: a hem along the robe's bottom edge,
    // trim where the robe meets the face and hands, an emblem on the robe's back, a two-tone split (the Rebis), and a
    // crown or halo floating over the head. Frames are swapped in after the animator runs (LateUpdate).
    internal static class RobeArt
    {
        #region pure (no Unity objects: tools/robe_preview.ps1 renders these from the extracted sheet)
        internal sealed class RobeLook
        {
            internal string Name;
            internal int[] Row;                   // 28 slot colours, 0xRRGGBB (slot 27 is always clear)
            internal int HemSlot = -1, RimSlot = -1, EmblemSlot = -1, EmblemSlot2 = -1, CrownSlot = -1, GemSlot = -1;
            internal string[] Emblem, Crown;      // '#' = EmblemSlot / CrownSlot, 'o' = EmblemSlot2, '*' = GemSlot
            internal bool Split, SplitMirror;     // the robe's left half on slots 12-15, its right on 16-19 (mirrored: swapped)
            internal bool Enforce = true;         // keep the palette on (the Alchemist's true form changes it itself)
            internal bool Compress;               // v2.4.48: the robe on four shades (12-15), freeing 16-19 for other colours
            internal int[] HemBands;              // v2.4.48: the hem in these slots in turn, three pixels each (the Alchemist's elements)
            internal bool Prism;                  // v2.4.48: the robe in diagonal bands of four hues (12-13, 14-15, 16-17, 18-19: light, dark)
            internal int[] EmblemCycle;           // v2.4.48: the emblem's pixels in these slots in turn
            internal bool Ragged;                 // v2.4.48: a frayed hem (the Shade): the robe's bottom two rows torn away in places

            internal RobeLook Clone()
            {
                RobeLook c = (RobeLook)MemberwiseClone();
                c.Row = (int[])Row.Clone();
                if (HemBands != null) c.HemBands = (int[])HemBands.Clone();
                if (EmblemCycle != null) c.EmblemCycle = (int[])EmblemCycle.Clone();
                return c;
            }
        }

        internal const int Slots = 28, Pad = 6;
        internal static int SlotOf(byte r) { return Math.Min(Slots - 1, r * Slots / 256); }
        internal static byte ValueOf(int slot) { return (byte)Math.Min(254, (int)Math.Round(slot * 256.0 / Slots + 4.5)); }
        static bool Robe(int s) { return s >= 12 && s <= 19; }

        // A frame (w x h, bottom row first, slot values in red) repainted; Pad clear rows are added on top for a crown.
        internal static Color32[] Repaint(Color32[] src, int w, int h, RobeLook look, out int H)
        {
            H = h + Pad;
            int[] s = new int[w * H];
            for (int i = 0; i < s.Length; i++) s[i] = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color32 c = src[y * w + x];
                    int k = SlotOf(c.r);
                    s[y * w + x] = c.a < 8 || k == Slots - 1 ? -1 : k;
                }
            int[] o = (int[])s.Clone();

            // where the figure is
            long sx = 0, rx = 0, ry = 0; int n = 0, robeN = 0, top = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int k = s[y * w + x];
                    if (k < 0) continue;
                    sx += x; n++;
                    if (Robe(k)) { rx += x; ry += y; robeN++; }
                    if (y > top) top = y;
                }
            if (n == 0) return Pack(o, w, H);
            float cx = sx / (float)n;

            // the two-tone split
            if (look.Split)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int k = s[y * w + x];
                        if (!Robe(k)) continue;
                        int sub = (k - 12) / 2;
                        bool left = x < cx;
                        if (look.SplitMirror) left = !left;
                        o[y * w + x] = (left ? 12 : 16) + sub;
                    }

            // v2.4.48: four shades, or the prism's bands
            if (look.Compress || look.Prism)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int k = s[y * w + x];
                        if (!Robe(k)) continue;
                        if (look.Prism) o[y * w + x] = 12 + ((x + (h - y)) / 4 % 4) * 2 + (k - 12 < 4 ? 0 : 1);
                        else o[y * w + x] = 12 + (k - 12) / 2;
                    }

            // trim where the robe meets skin or the face's shadow (the hood's opening, the cuffs)
            if (look.RimSlot >= 0)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (!Robe(s[y * w + x])) continue;
                        if (Near(s, w, h, x, y, 1) || Near(s, w, h, x, y, 2) || Near(s, w, h, x, y, 24)) o[y * w + x] = look.RimSlot;
                    }

            // a hem along the robe's bottom edge
            if (look.HemSlot >= 0 || look.HemBands != null)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (Robe(s[y * w + x]) && (y == 0 || s[(y - 1) * w + x] < 0)) o[y * w + x] = look.HemBands != null ? look.HemBands[(x / 3) % look.HemBands.Length] : look.HemSlot;

            // v2.4.48: a frayed hem: from the bottom edge up two pixels, every few columns torn away
            if (look.Ragged)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (!Robe(s[y * w + x]) || (y > 0 && s[(y - 1) * w + x] >= 0)) continue;
                        int tear = (x * 7 + 3) % 5; // 0..4: how much of this column goes
                        for (int k = 0; k < 3 && y + k < h; k++) if (Robe(s[(y + k) * w + x]) && k < tear - 1) o[(y + k) * w + x] = -1;
                    }

            // an emblem at the middle of the robe, only where it lands on robe almost entirely (the back)
            if (look.Emblem != null && robeN >= 90)
            {
                int ex = (int)Math.Round(rx / (double)robeN), ey = (int)Math.Round(ry / (double)robeN);
                int eh = look.Emblem.Length, ew = look.Emblem[0].Length, total = 0, on = 0;
                for (int r = 0; r < eh; r++)
                    for (int c = 0; c < ew; c++)
                    {
                        if (look.Emblem[r][c] == '.') continue;
                        total++;
                        int x = ex - ew / 2 + c, y = ey + eh / 2 - r;
                        if (x >= 0 && y >= 0 && x < w && y < h && Robe(s[y * w + x])) on++;
                    }
                int cycle = 0;
                if (total > 0 && on >= total * 0.85f)
                    for (int r = 0; r < eh; r++)
                        for (int c = 0; c < ew; c++)
                        {
                            char ch = look.Emblem[r][c];
                            if (ch == '.') continue;
                            int x = ex - ew / 2 + c, y = ey + eh / 2 - r;
                            if (x >= 0 && y >= 0 && x < w && y < h && Robe(s[y * w + x])) o[y * w + x] = look.EmblemCycle != null && ch == '#' ? look.EmblemCycle[cycle++ % look.EmblemCycle.Length] : ch == 'o' && look.EmblemSlot2 >= 0 ? look.EmblemSlot2 : look.EmblemSlot;
                        }
            }

            // a crown or halo floating over the head
            if (look.Crown != null && top >= 0)
            {
                long hx = 0; int hn = 0;
                for (int y = Math.Max(0, top - 2); y <= top; y++) for (int x = 0; x < w; x++) if (s[y * w + x] >= 0) { hx += x; hn++; }
                int mx = hn > 0 ? (int)Math.Round(hx / (double)hn) : (int)cx;
                int chh = look.Crown.Length, cw = look.Crown[0].Length;
                for (int r = 0; r < chh; r++)
                    for (int c = 0; c < cw; c++)
                    {
                        char ch = look.Crown[r][c];
                        if (ch == '.') continue;
                        int x = mx - cw / 2 + c, y = top + 2 + (chh - 1 - r);
                        if (x >= 0 && y >= 0 && x < w && y < H) o[y * w + x] = ch == '*' && look.GemSlot >= 0 ? look.GemSlot : look.CrownSlot;
                    }
            }
            return Pack(o, w, H);
        }

        static bool Near(int[] s, int w, int h, int x, int y, int slot)
        {
            return (x > 0 && s[y * w + x - 1] == slot) || (x < w - 1 && s[y * w + x + 1] == slot) || (y > 0 && s[(y - 1) * w + x] == slot) || (y < h - 1 && s[(y + 1) * w + x] == slot);
        }

        static Color32[] Pack(int[] o, int w, int H)
        {
            Color32[] px = new Color32[w * H];
            for (int i = 0; i < px.Length; i++)
            {
                int k = o[i];
                if (k < 0) { px[i] = new Color32(255, 0, 0, 0); continue; }
                byte v = ValueOf(k);
                px[i] = new Color32(v, v, v, 255);
            }
            return px;
        }

        // ---------- the looks ----------
        static int[] R(params int[] c) { return c; }

        // The Primordial Alchemist: white (four shades), with a hint of every element: its hem banded fire, water, earth,
        // wind, thunder and chaos, the sign on its back in all six; pale gold at the hood and cuffs; a crimson tunic; a halo.
        internal static readonly RobeLook Alchemist = new RobeLook
        {
            Name = "Alchemist", Enforce = false, Compress = true,
            Row = R(0x3A3A48, 0xF2DCC8, 0xD2B49A, 0xE8E4DC, 0xC8C2B8, 0xA09888, 0x7A7264, 0xB0202C, 0x7A1424, 0x8C8EA6, 0x74768E, 0x5C5E76,
                    0xFFFFFF, 0xEEF0F8, 0xD8DAE8, 0xB4B8CC, 0xE8402A, 0x3A8CE8, 0xA87A3A, 0x7AD8A0, 0xF8D830, 0xA040D0, 0xFFF0C0, 0xFF5050, 0x0A0A10, 0xC03040, 0x1E1E28, 0x000000),
            HemBands = new[] { 16, 17, 18, 19, 20, 21 }, RimSlot = 22, EmblemSlot = 16, EmblemSlot2 = 22, CrownSlot = 22,
            EmblemCycle = new[] { 16, 17, 18, 19, 20, 21 },
            Emblem = new[] { "..#..", ".#.#.", "#.o.#", "#####", "....." },
            Crown = new[] { ".#####.", "#.....#", ".#####." },
        };
        // The Philosopher: crimson and gold, a gold sun on the back, a floating crown with a red stone.
        internal static readonly RobeLook Philosopher = new RobeLook
        {
            Name = "Philosopher",
            Row = R(0x2A0A10, 0xF0D0B0, 0xC8A27E, 0xE0B040, 0xB8862A, 0x8A5E1C, 0x5C3C12, 0x1A0A0E, 0x0E0408, 0x2A0C12, 0x200810, 0x16040A,
                    0xFF6A5A, 0xF0404A, 0xD82A3A, 0xC21E32, 0xA8182C, 0x8E1426, 0x701020, 0x520A18, 0xFFD24A, 0xC8961E, 0xFFF2B0, 0xFFE070, 0x0A0408, 0xFF3030, 0x1E0A0E, 0x000000),
            HemSlot = 20, RimSlot = 20, EmblemSlot = 20, EmblemSlot2 = 22, CrownSlot = 20, GemSlot = 25,
            Emblem = new[] { ".###.", "#...#", "#.o.#", "#...#", ".###." },
            Crown = new[] { "#.#.#", "##*##" },
        };

        // The Rebis: Sol (warm: gold and sun-orange halves, a red sun) and Luna (cool: silver and blue halves, mirrored, a gold crescent). Their tunics and
        // eyes take their own element's colour when they're dressed (Dress).
        internal static readonly RobeLook Sol = new RobeLook
        {
            Name = "Sol",
            Row = R(0x2E2410, 0xF2D8B8, 0xCCAA84, 0xE8C060, 0xC09038, 0x8E6420, 0x5E4012, 0x8A3A10, 0x5A2408, 0x2A2010, 0x201808, 0x161006,
                    0xFFE68A, 0xF2C24A, 0xD49A2A, 0xA8741C, 0xFF9A4A, 0xE86A2A, 0xB8461E, 0x862E14, 0xFFF0B0, 0xC88A2A, 0xFFF4C0, 0xFFD060, 0x0A0806, 0xE0281E, 0x1E1A10, 0x000000),
            Split = true, HemSlot = 20, RimSlot = 21, EmblemSlot = 25, EmblemSlot2 = 22, CrownSlot = 22,
            Emblem = new[] { "#.#.#", ".###.", "##o##", ".###.", "#.#.#" },
            Crown = new[] { "#.#.#", ".###." },
        };

        internal static readonly RobeLook Luna = new RobeLook
        {
            Name = "Luna",
            Row = R(0x14182A, 0xEEDDCC, 0xC4AE98, 0xB8C0D8, 0x8E98B4, 0x66708E, 0x404864, 0x1E3A7A, 0x12244E, 0x161A2A, 0x10141F, 0x0A0E16,
                    0xF0F4FF, 0xC8D0E4, 0x9EA8C4, 0x76809E, 0x6A8EE8, 0x4A68C0, 0x34489A, 0x22306E, 0xD8E8FF, 0x8AA0D0, 0xFFE8A0, 0xA0D0FF, 0x06080E, 0x6A90E0, 0x14182A, 0x000000),
            Split = true, SplitMirror = true, HemSlot = 20, RimSlot = 21, EmblemSlot = 22, EmblemSlot2 = 22, CrownSlot = 22,
            Emblem = new[] { ".###.", "#....", "#....", "#....", ".###." },
            Crown = new[] { ".###.", "#...#" },
        };
        // v2.4.48: the Primordial Archons (and your Primordial robes): each element's robe, trim, sign and crown.
        static RobeLook Primordial(string name, int[] robe8, int trim, int trimDark, int tunic, int tunicDark, int legs, int eyes, int glint, string[] emblem, string[] crown, bool prism = false)
        {
            int[] row = R(0x1A1418, 0xF0D0B0, 0xC8A27E, 0xC8A070, 0x9C7848, 0x725434, 0x4A3420, tunic, tunicDark, legs, Dim(legs, 0.8f), Dim(legs, 0.6f),
                          robe8[0], robe8[1], robe8[2], robe8[3], robe8[4], robe8[5], robe8[6], robe8[7], trim, trimDark, 0xFFF6D8, glint, 0x08060A, eyes, 0x1A1418, 0x000000);
            return new RobeLook { Name = name, Row = row, Prism = prism, HemSlot = 20, RimSlot = 21, EmblemSlot = 20, EmblemSlot2 = 22, CrownSlot = 20, GemSlot = 25, Emblem = emblem, Crown = crown };
        }

        static int Dim(int rgb, float k) { return ((int)(((rgb >> 16) & 255) * k) << 16) | ((int)(((rgb >> 8) & 255) * k) << 8) | (int)((rgb & 255) * k); }

        internal static readonly RobeLook Flame = Primordial("Flame", R(0xFFD27A, 0xFFAA3A, 0xFF7A1E, 0xE8501A, 0xC83414, 0xA0220E, 0x7A160A, 0x520C06), 0xFFE680, 0xFF8A1E, 0x3A0A06, 0x220402, 0x2A0E08, 0xFFB020, 0xFFD040,
            new[] { "..#..", ".#.#.", ".#.#.", "#...#", "#####" }, new[] { "#.#.#", "##*##" });
        internal static readonly RobeLook Frost = Primordial("Frost", R(0xF0FAFF, 0xC8E8FA, 0x9CD0F0, 0x6CB0E0, 0x4A8CCC, 0x3468AA, 0x244C86, 0x183462), 0xE8FFFF, 0x7AD8F0, 0x1A3A6A, 0x0E2244, 0x1A2438, 0x80E8FF, 0xC0F8FF,
            new[] { "#####", "#...#", ".#.#.", ".#.#.", "..#.." }, new[] { "#.#.#", ".#*#." });
        internal static readonly RobeLook Earth = Primordial("Earth", R(0xD8C098, 0xBCA078, 0xA08460, 0x86684A, 0x6E5238, 0x584028, 0x42301C, 0x2E2012), 0x9AC060, 0x6A8A3A, 0x4A3A20, 0x2E2412, 0x2A2014, 0xB8E070, 0xE0F0A0,
            new[] { "#####", "#...#", ".###.", ".#.#.", "..#.." }, new[] { "..#..", ".#*#.", "#####" });
        internal static readonly RobeLook Wind = Primordial("Wind", R(0xF4FFF8, 0xD2F4E4, 0xAEE6CE, 0x88D4B4, 0x66BC98, 0x4C9E7E, 0x387E64, 0x265E4A), 0xFFFFFF, 0xB8F0D8, 0x2E6A58, 0x1C4A3C, 0x1A2A24, 0xC8FFE8, 0xE8FFF4,
            new[] { "..#..", ".#.#.", "#####", "#...#", "#####" }, new[] { ".##.#", "#..#.", ".##.." });
        internal static readonly RobeLook Thunder = Primordial("Thunder", R(0x6E7AC8, 0x5864B0, 0x464E98, 0x383E80, 0x2C3068, 0x222452, 0x181A3C, 0x10122A), 0xFFE84E, 0xF0B820, 0x2A2A40, 0x1A1A2A, 0x14141E, 0xFFF080, 0xFFFFB0,
            new[] { "...#.", "..#..", ".###.", "..#..", ".#..." }, new[] { "#.#.#", "#####" });
        internal static readonly RobeLook Chaos = Primordial("Chaos", R(0x9A5AB8, 0x7E44A0, 0x663486, 0x50266C, 0x3E1C56, 0x2E1442, 0x200C30, 0x140820), 0xE060FF, 0xA030D0, 0x180818, 0x0C040C, 0x100810, 0xFF40FF, 0xFFA0FF,
            new[] { "#.#.#", ".###.", "##o##", ".###.", "#.#.#" }, new[] { "#.#.#", "##*##" });
        internal static readonly RobeLook Radiant = Primordial("Radiant", R(0xFFFFF0, 0xFFF6D0, 0xFFEAA8, 0xF8D880, 0xE8C060, 0xC8A040, 0xA07E28, 0x785A18), 0xFFFFFF, 0xFFD050, 0xC88A28, 0x8A5A14, 0x3A2C14, 0xFFF8C0, 0xFFFFE0,
            new[] { ".###.", "#...#", "#.o.#", "#...#", ".###." }, new[] { ".#####.", "#.....#", ".#####." });
        internal static readonly RobeLook Prism = Primordial("Prism", R(0xFF8A8A, 0xC84848, 0xFFE47A, 0xC8A030, 0x8AE88A, 0x3CA03C, 0x8AB0FF, 0x3C64C8), 0xFFFFFF, 0xE0E0FF, 0x3A2A4A, 0x241830, 0x1A1424, 0xFFFFFF, 0xFFFFFF,
            new[] { "..#..", ".#o#.", "#ooo#", ".#o#.", "..#.." }, new[] { ".#####.", "#.....#", ".#####." }, true);

        // v2.4.48: Citrinitas, the yellowing: a citrine-gold robe with white trim, a citrine gem on its back, amber eyes,
        // a gold halo. (It still takes on the colours of what it absorbs.)
        internal static readonly RobeLook Citrinitas = new RobeLook
        {
            Name = "Citrinitas", Enforce = false,
            Row = R(0x2A2008, 0xF2DCC0, 0xCCAE88, 0xF0E0B0, 0xD0BC88, 0xA89060, 0x7C6840, 0xE8C040, 0xA88420, 0x3A3018, 0x2C2410, 0x1E180A,
                    0xFFF8B0, 0xFFEC80, 0xF8D850, 0xE8C030, 0xD0A020, 0xA87E14, 0x7E5C0C, 0x543C06, 0xFFFFFF, 0xF8F0D0, 0xFFF8E0, 0xFFE8A0, 0x0A0804, 0xFF9A20, 0x1E180A, 0x000000),
            HemSlot = 20, RimSlot = 21, EmblemSlot = 25, EmblemSlot2 = 22, CrownSlot = 21,
            Emblem = new[] { "..#..", ".#o#.", "#ooo#", ".#o#.", "..#.." },
            Crown = new[] { ".#####.", "#.....#", ".#####." },
        };

        // v2.4.48: the Pure Alchemist (its fourth phase): pearl white, its hem and sign iridescent (rose, gold, mint, sky),
        // a white tunic, a crowned halo.
        internal static readonly RobeLook PureAlchemist = new RobeLook
        {
            Name = "PureAlchemist", Compress = true,
            Row = R(0x6A6A80, 0xF2DCC8, 0xD2B49A, 0xF0EEF8, 0xD8D6E8, 0xB8B6CC, 0x9896AE, 0xF4F2FF, 0xC8C6E0, 0xD8D8E8, 0xBCBCD0, 0xA0A0B8,
                    0xFFFFFF, 0xF6F4FF, 0xE6E4F4, 0xC8C6DC, 0xFFB8D8, 0xFFE8A0, 0xB8F0D0, 0xB0D8FF, 0xFFF4C8, 0xFFFFFF, 0xFFFFFF, 0xE0F0FF, 0x0A0A10, 0xFFFFFF, 0x2A2A38, 0x000000),
            HemBands = new[] { 16, 17, 18, 19 }, RimSlot = 20, EmblemSlot = 16, EmblemSlot2 = 21, CrownSlot = 20,
            EmblemCycle = new[] { 16, 17, 18, 19 },
            Emblem = new[] { "..#..", ".#.#.", "#.o.#", "#####", "....." },
            Crown = new[] { "..#.#..", ".#####.", "#.....#", ".#####." },
        };

        // v2.4.48: the Homunculus (and its lesser copies): grown in a flask, pale green skin and robe, brass trim, a brass
        // moon on its back, red eyes, a bubble floating over its head.
        internal static readonly RobeLook Homunculus = new RobeLook
        {
            Name = "Homunculus",
            Row = R(0x1E2A1A, 0xD8F0C8, 0xB0D0A0, 0xD0B878, 0xA88E50, 0x7E6834, 0x54441E, 0x5A7A4A, 0x3A5230, 0x24301E, 0x1C2618, 0x141C10,
                    0xE8F8E0, 0xD0ECC4, 0xB4DCA8, 0x98C88C, 0x7CB070, 0x62945A, 0x4A7846, 0x345A32, 0xF0D890, 0xB8A050, 0xE8FFF0, 0xFF8080, 0x0A0E08, 0xFF4040, 0x182014, 0x000000),
            HemSlot = 20, RimSlot = 21, EmblemSlot = 20, EmblemSlot2 = 22, CrownSlot = 22,
            Emblem = new[] { "..##.", ".#...", ".#...", ".#...", "..##." },
            Crown = new[] { ".#.", "#.#", ".#." },
        };

        // v2.4.51: the Alchemist rival, an adept: its robe split white and crimson (solve et coagula), gold trim, the
        // philosopher's stone on its back (a gold circle round a dark triangle), gold eyes, a dark tunic. No crown.
        internal static readonly RobeLook Adept = new RobeLook
        {
            Name = "Adept", Split = true,
            Row = R(0x1E1418, 0xF0D2B4, 0xC8A480, 0x8A5A34, 0x6E4428, 0x543018, 0x3A200E, 0x2E2A3A, 0x1E1C28, 0x2C2632, 0x221C28, 0x18141E,
                    0xFFFFFF, 0xE6E4F0, 0xC8C4D8, 0x9E9AB4, 0xF0544A, 0xC8303A, 0x9A1E2C, 0x6A1220, 0xF0C858, 0xA88028, 0xFFF4D8, 0xFFE070, 0x0A0608, 0xFFC040, 0x1E1418, 0x000000),
            HemSlot = 20, RimSlot = 21, EmblemSlot = 20, EmblemSlot2 = 26, // a dark triangle reads on both halves
            Emblem = new[] { ".###.", "#.o.#", "#ooo#", "#...#", ".###." },
        };

        // v2.4.59: the Necromancer: a violet-black robe torn at the hem, bone trim, a skull with green eyes on its back, a
        // crown of bone points with a green gem, pale grey skin, green eye glints.
        internal static readonly RobeLook Necromancer = new RobeLook
        {
            Name = "Necromancer",
            Row = R(0x140A1C, 0xC4C8BC, 0x9A9E92, 0x3A2E2A, 0x2C2220, 0x201816, 0x140E0C, 0x2A1E36, 0x1C1428, 0x221A2C, 0x1A1422, 0x120E18,
                    0x6A4A8A, 0x553872, 0x42285C, 0x321E48, 0x261638, 0x1C102A, 0x140A20, 0x0C0614, 0xD2C8B8, 0x80726E, 0xF6E8FF, 0x7AE0A6, 0x0A0608, 0x7AE0A6, 0x2A2026, 0x000000),
            HemSlot = 20, RimSlot = 21, EmblemSlot = 20, EmblemSlot2 = 25, CrownSlot = 20, GemSlot = 25, Ragged = true,
            Emblem = new[] { ".###.", "#o#o#", "#####", ".#.#.", ".###." },
            Crown = new[] { "#.#*#.#", "#######" },
        };

        // v2.4.52: the Grandmaster's Robe: the undefeated champion. Black with gold, a crimson champion's sash (the tunic),
        // the hem braided gold like a title belt, a gold trophy cup on the back, gold eyes, a floating gold laurel wreath
        // with a white star.
        internal static readonly RobeLook Grandmaster = new RobeLook
        {
            Name = "Grandmaster",
            Row = R(0x14100C, 0xF0D2B4, 0xC8A480, 0xB8862A, 0x8A6018, 0x64440E, 0x402A08, 0xD0202E, 0x86121E, 0x2A2420, 0x1E1A16, 0x14110E,
                    0x6E6878, 0x5A5464, 0x484252, 0x393444, 0x2D2836, 0x221E2A, 0x19151F, 0x110E15, 0xFFD24A, 0xB8862A, 0xFFF6D8, 0xFFFFFF, 0x0A0806, 0xFFC83A, 0x14100C, 0x000000),
            HemBands = new[] { 20, 21 }, RimSlot = 20, EmblemSlot = 20, EmblemSlot2 = 22, CrownSlot = 20, GemSlot = 23,
            Emblem = new[] { "#####", "#ooo#", ".###.", "..#..", ".###." },
            Crown = new[] { "#.#*#.#", ".#...#.", "..###.." },
        };

        // v2.4.48: the Shade of a Council Master: a ghostly near-black robe tinted with the Master's element, trim and eyes
        // glowing in it, its hem torn. (It's still half-transparent.)
        static readonly Dictionary<string, RobeLook> shades = new Dictionary<string, RobeLook>();
        internal static RobeLook ShadeFor(string prefix, int elementRgb)
        {
            RobeLook l;
            if (shades.TryGetValue(prefix ?? "", out l)) return l;
            int r = (elementRgb >> 16) & 255, g = (elementRgb >> 8) & 255, b = elementRgb & 255;
            Func<float, float, int> mix = (k, lift) => ((int)Math.Min(255, r * k + 40 * lift) << 16) | ((int)Math.Min(255, g * k + 36 * lift) << 8) | (int)Math.Min(255, b * k + 54 * lift);
            int[] robe = { mix(0.42f, 1.2f), mix(0.34f, 1f), mix(0.27f, 0.85f), mix(0.21f, 0.7f), mix(0.16f, 0.55f), mix(0.12f, 0.42f), mix(0.08f, 0.3f), mix(0.05f, 0.2f) };
            int glow = ((int)Math.Min(255, r * 0.6f + 110) << 16) | ((int)Math.Min(255, g * 0.6f + 110) << 8) | (int)Math.Min(255, b * 0.6f + 110);
            l = new RobeLook
            {
                Name = "Shade" + prefix, Ragged = true, RimSlot = 20,
                Row = R(0x0A080E, 0xB8B0C8, 0x8C84A0, 0x3A3448, 0x2C2838, 0x201C2A, 0x16121E, mix(0.1f, 0.2f), mix(0.06f, 0.1f), 0x100C16, 0x0C0912, 0x08060C,
                        robe[0], robe[1], robe[2], robe[3], robe[4], robe[5], robe[6], robe[7], glow, elementRgb, 0xE8E0FF, glow, 0x040306, glow, 0x0C0A12, 0x000000),
            };
            shades[prefix ?? ""] = l;
            return l;
        }

        // The look for an Archon prefix (Flame, Frost, Earth, Wind, Thunder, Chaos, Radiant, Prism).
        internal static RobeLook ForPrefix(string prefix)
        {
            switch (prefix)
            {
                case "Flame": return Flame;
                case "Frost": return Frost;
                case "Earth": return Earth;
                case "Wind": return Wind;
                case "Thunder": return Thunder;
                case "Chaos": return Chaos;
                case "Radiant": return Radiant;
                case "Prism": return Prism;
            }
            return null;
        }
        #endregion

        // ---------- the game side ----------
        static readonly Dictionary<int, Color32[]> sheets = new Dictionary<int, Color32[]>();
        static readonly Dictionary<int, Vector2Int2> sheetSize = new Dictionary<int, Vector2Int2>();
        struct Vector2Int2 { internal int W, H; }

        internal static Color32[] Sheet(Texture t, out int w, out int h)
        {
            w = h = 0;
            if (t == null) return null;
            Color32[] px;
            int id = t.GetInstanceID();
            if (sheets.TryGetValue(id, out px)) { Vector2Int2 d = sheetSize[id]; w = d.W; h = d.H; return px; }
            try { px = IntroUI.ReadAll(t, out w, out h); } catch (Exception ex) { Plugin.Log.LogWarning("ROBE sheet: " + ex.Message); px = null; }
            if (px != null) { sheets[id] = px; sheetSize[id] = new Vector2Int2 { W = w, H = h }; }
            return px;
        }

        // Dresses an enemy (one of the mod's wizards) in a look.
        internal static void Dress(Enemy e, RobeLook look)
        {
            if (e == null || look == null) return;
            try
            {
                RobeWearer old = e.GetComponent<RobeWearer>();
                if (old != null) UnityEngine.Object.Destroy(old);
                RobeWearer rw = e.gameObject.AddComponent<RobeWearer>();
                rw.Look = look;
                Plugin.Log.LogInfo("ROBE " + look.Name + " on " + e.name);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ROBE " + look.Name + ": " + ex.Message); }
        }

        // v2.4.48: your wizard in a robe's look (the White Mantle, the Philosopher's Robe, a Primordial robe), the same as
        // the boss it came from. Repeated calls with the same look do nothing.
        internal static void DressPlayer(Player p, RobeLook look)
        {
            if (p == null || look == null) return;
            RobeWearer cur = p.GetComponent<RobeWearer>();
            if (cur != null && cur.Look != null && cur.Look.Name == look.Name) return;
            if (cur != null) UnityEngine.Object.DestroyImmediate(cur);
            RobeLook mine = look.Clone(); mine.Enforce = true; // the game resets your palette (outfit changes): always kept on
            try { RobeWearer rw = p.gameObject.AddComponent<RobeWearer>(); rw.Look = mine; Plugin.Log.LogInfo("ROBE " + look.Name + " on you"); }
            catch (Exception ex) { Plugin.Log.LogWarning("ROBE on you: " + ex.Message); }
        }

        // Off again (only the given look, when one is named): your own palette comes back.
        internal static void Undress(Player p, RobeLook look = null)
        {
            if (p == null) return;
            RobeWearer cur = p.GetComponent<RobeWearer>();
            if (cur == null || (look != null && cur.Look != null && cur.Look.Name != look.Name)) return;
            UnityEngine.Object.DestroyImmediate(cur);
        }

        // The Rebis' pair: their tunics and eyes in their own element's colour.
        internal static RobeLook ForElement(RobeLook basis, ElementType el)
        {
            RobeLook l = basis.Clone();
            try
            {
                Color c = Infusion.ColorOf(el);
                l.Row[7] = Hex(c * 0.8f); l.Row[8] = Hex(c * 0.5f); l.Row[23] = Hex(Color.Lerp(c, Color.white, 0.5f));
            }
            catch (Exception) { }
            return l;
        }

        static int Hex(Color c) { Color32 k = c; return (k.r << 16) | (k.g << 8) | k.b; }
    }

    // v2.4.44: wears a RobeArt look: its palette on the body's material, its repainted frames swapped in each frame.
    internal class RobeWearer : MonoBehaviour
    {
        internal RobeArt.RobeLook Look;
        readonly List<SpriteRenderer> bodies = new List<SpriteRenderer>();
        readonly Dictionary<int, Sprite> made = new Dictionary<int, Sprite>();
        readonly Dictionary<int, Texture2D> palettes = new Dictionary<int, Texture2D>();
        readonly Dictionary<Material, Texture> originals = new Dictionary<Material, Texture>(); // v2.4.48: put back when it comes off
        bool ready, warned;

        void Start() { Init(); }

        void Init()
        {
            ready = true;
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null || !RecolorEngine.PaletteSprite(sr)) continue;
                bodies.Add(sr);
                ApplyPalette(sr);
            }
        }

        // The look's row on every row of a palette the size of the material's own.
        void ApplyPalette(SpriteRenderer sr)
        {
            try
            {
                Material m = sr.material;
                Texture cur = m.GetTexture("_Palette");
                if (cur == null) return;
                Texture2D mine;
                if (palettes.TryGetValue(m.GetInstanceID(), out mine) && cur == mine) return;
                int pw = cur.width, ph = cur.height;
                mine = new Texture2D(pw, ph, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_RobePalette_" + Look.Name };
                Color32[] px = new Color32[pw * ph];
                for (int x = 0; x < pw; x++)
                {
                    int slot = Mathf.Min(RobeArt.Slots - 1, x * RobeArt.Slots / pw), rgb = Look.Row[slot];
                    Color32 c = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(slot == RobeArt.Slots - 1 ? 0 : 255));
                    for (int y = 0; y < ph; y++) px[y * pw + x] = c;
                }
                mine.SetPixels32(px);
                mine.Apply(false, true);
                if (!originals.ContainsKey(m)) originals[m] = cur;
                m.SetTexture("_Palette", mine);
                palettes[m.GetInstanceID()] = mine;
            }
            catch (Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("ROBE palette: " + ex.Message); } }
        }

        void OnDestroy()
        {
            foreach (KeyValuePair<Material, Texture> kv in originals) if (kv.Key != null && kv.Value != null) try { kv.Key.SetTexture("_Palette", kv.Value); } catch (Exception) { }
            originals.Clear();
            foreach (SpriteRenderer sr in bodies) if (sr != null && sr.sprite != null && sr.sprite.name.StartsWith("HB_Robe_")) foreach (KeyValuePair<int, Sprite> kv in made) if (kv.Value == sr.sprite) { Sprite back = Back(kv.Key); if (back != null) sr.sprite = back; break; }
        }

        readonly Dictionary<int, Sprite> source = new Dictionary<int, Sprite>();
        Sprite Back(int id) { Sprite s; return source.TryGetValue(id, out s) ? s : null; }

        void LateUpdate()
        {
            if (!ready || Look == null) return;
            for (int i = 0; i < bodies.Count; i++)
            {
                SpriteRenderer sr = bodies[i];
                if (sr == null) continue;
                if (Look.Enforce) ApplyPalette(sr);
                Sprite s = sr.sprite;
                if (s == null || s.name.StartsWith("HB_Robe")) continue;
                if (s.texture == null || s.texture.name.IndexOf("Wizard", StringComparison.OrdinalIgnoreCase) < 0) continue; // v2.4.48: the wizard sheet only
                Sprite r = Frame(s);
                if (r != null) sr.sprite = r;
            }
        }

        Sprite Frame(Sprite s)
        {
            Sprite r;
            int id = s.GetInstanceID();
            if (made.TryGetValue(id, out r)) return r;
            r = null;
            try
            {
                int sw, sh;
                Color32[] sheet = RobeArt.Sheet(s.texture, out sw, out sh);
                if (sheet != null)
                {
                    Rect tr = s.rect;
                    int x0 = Mathf.RoundToInt(tr.x), y0 = Mathf.RoundToInt(tr.y), w = Mathf.RoundToInt(tr.width), h = Mathf.RoundToInt(tr.height);
                    Color32[] src = new Color32[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) src[y * w + x] = sheet[(y0 + y) * sw + (x0 + x)];
                    int H;
                    Color32[] px = RobeArt.Repaint(src, w, h, Look, out H);
                    Texture2D t = new Texture2D(w, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_Robe_" + s.name };
                    t.SetPixels32(px);
                    t.Apply(false, true);
                    Vector2 pivotPx = s.pivot;
                    r = Sprite.Create(t, new Rect(0, 0, w, H), new Vector2(pivotPx.x / w, pivotPx.y / H), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    r.name = "HB_Robe_" + s.name;
                }
            }
            catch (Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("ROBE frame: " + ex.Message); } r = null; }
            made[id] = r;
            source[id] = s;
            return r;
        }
    }
}
