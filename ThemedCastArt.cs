using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.90: the Radiance and Prism stages' casts, drawn on the same six enemies (their slot maps, CLAUDE.md v2.4.72-75)
    // by one engine: every slot keeps the original's brightness (its tone, read from the dumps' palettes) and takes its
    // theme's material for its part (cloth, metal, accent, glow, dark), then the theme's motif is drawn over the frame.
    //   Radiance  ivory cloth, gold armour, white-gold eyes; a halo floating over each head; glints of light on the gold;
    //             light-feather wings at the Knight's shoulders
    //   Prism     dark crystal cloth, pale glass armour; a rim of refracted light in spectrum order round the upper edges;
    //             bands of spectrum across the glass; a floating prism shard over each head
    // Preview: tools/drawn_preview.ps1 -Art ThemedCastArt.cs -Part 1..12 (1-6 Radiance, 7-12 Prism: Knight, Mage,
    // Archer, Rogue, Summoner, Ghoul).
    internal static class ThemedCast
    {
        #region pure
        internal enum R { Keep, Dark, Cloth, Metal, Accent, Glow, Light }

        // each sheet's slots: their part, and their tone (the original's brightness, 0-4)
        internal static readonly int[] KnightTone = { 4, 0, 2, 3, 4, 4, 2, 2, 3, 2, 2, 3, 4, 1, 1, 1, 2, 2, 2, 3, 1, 0, 1, 2, 3, 3, 0, 0, 0, 1, 2, 2, 3, 1, 2, 1, 1, 1, 0, 1, 1, 2, 2, 3, 1, 2, 2, 3, 3 };
        internal static readonly int[] MageTone = { 3, 2, 1, 0, 1, 3, 2, 4, 2, 2, 3, 2, 1, 2, 2, 2, 0, 1, 1, 1, 1, 0, 3, 2, 2, 1, 0, 0, 3, 4, 2, 2, 2, 0, 0, 0, 2, 2, 1, 1, 1, 1, 0, 0 };
        internal static readonly int[] ArcherTone = { 3, 2, 1, 0, 1, 3, 2, 4, 1, 3, 2, 2, 1, 1, 2, 2, 1, 1, 1, 1, 1, 0, 3, 2, 2, 2, 0, 1, 3, 4, 2, 2, 3, 1, 0, 0, 2, 2, 2, 1, 1, 1, 0, 0 };
        internal static readonly int[] RogueTone = { 3, 2, 1, 0, 1, 3, 2, 4, 1, 2, 3, 2, 1, 1, 2, 2, 1, 1, 1, 0, 1, 0, 2, 2, 2, 2, 0, 3, 3, 4, 2, 2, 2, 4, 0, 0, 2, 2, 1, 1, 1, 1, 2, 4 };
        internal static readonly int[] SummonerTone = { 4, 0, 2, 2, 1, 3, 2, 2, 1, 1, 1, 1, 1, 2, 2, 1, 1, 1, 3, 2, 2, 2, 2, 0, 1, 2, 1, 3, 1, 0, 3, 0, 0, 1, 2, 1, 1, 1, 0, 0, 0, 1, 1 };
        internal static readonly int[] GhoulTone = { 0, 1, 2, 4, 4, 4, 3, 4, 4 };
        // v2.4.95: the Lancer, the Coffin Knight and the blob (slots from the Prefabs dump)
        internal static readonly int[] LancerTone = { 4, 0, 0, 0, 0, 0, 0, 0, 1, 1, 2, 2, 3, 0, 0, 0, 1, 2, 3, 3, 1, 2, 1, 2, 2, 3, 1, 2, 2, 3, 2, 2, 2, 2, 2, 3, 1, 1, 2, 1, 1, 1, 2, 3, 4, 1, 2, 2, 2, 4, 3, 2, 3, 2, 1, 4, 0 };
        internal static readonly int[] CoffinTone = { 4, 0, 3, 2, 2, 1, 0, 0, 3, 3, 1, 3, 2, 2, 1, 1, 0, 0, 0, 3, 2, 2, 2, 1, 1, 1, 2, 1, 0, 1, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 2, 2, 1, 1, 1, 0, 0, 0, 4, 0, 0 };
        internal static readonly int[] BlobTone = { 4, 4, 4, 4, 0, 0, 0, 1, 2, 3, 1 };

        static void Set(R[] p, R r, params int[] slots) { foreach (int s in slots) p[s] = r; }
        internal static R[] Parts(string sheet)
        {
            R[] p;
            switch (sheet)
            {
                case "Knight":
                    p = new R[49]; Set(p, R.Dark, 1, 13, 14, 15, 26, 27, 28, 29, 30); Set(p, R.Metal, 2, 3, 4, 5, 6, 7, 8, 10, 11, 12, 17, 18, 19, 20, 21, 22, 23, 24, 25, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47);
                    Set(p, R.Accent, 31, 32, 33, 34); Set(p, R.Cloth, 35, 36, 37); Set(p, R.Glow, 9, 16); return p;
                case "Mage":
                    p = new R[44]; Set(p, R.Cloth, 23, 24, 30, 31, 36, 39, 40, 8, 26, 27); Set(p, R.Accent, 37, 9, 28, 16); Set(p, R.Dark, 35, 33, 19, 34); Set(p, R.Glow, 29, 7, 21);
                    Set(p, R.Metal, 22, 32, 38, 41, 42, 25, 0, 1, 2, 3, 4, 5, 6); Set(p, R.Light, 10, 13, 17, 14, 12); return p;
                case "Archer":
                    p = new R[44]; Set(p, R.Cloth, 23, 24, 30, 31, 36, 39, 40, 22, 25, 14, 10, 26, 8, 12); Set(p, R.Accent, 37, 32, 9); Set(p, R.Dark, 35, 27, 33, 38, 28, 34, 19); Set(p, R.Glow, 29, 7, 13, 41);
                    Set(p, R.Metal, 0, 1, 2, 3, 4, 5, 6, 17); return p;
                case "Rogue":
                    p = new R[44]; Set(p, R.Cloth, 10, 14, 23, 24, 30, 31, 36, 37, 39, 40, 0, 1, 2, 3, 4, 5, 6, 8, 12, 16); Set(p, R.Dark, 35, 26, 38, 32, 41, 42); Set(p, R.Glow, 29, 22, 7, 11);
                    Set(p, R.Metal, 27, 33); Set(p, R.Accent, 9, 13, 15, 17, 18); return p; // its free slots as extra accents
                case "Summoner":
                    p = new R[43]; Set(p, R.Metal, 5, 6, 7, 8, 9, 10, 11, 12, 25, 26, 27, 32, 33, 38, 39, 40); Set(p, R.Glow, 13, 14, 15, 0, 20); Set(p, R.Dark, 1); Set(p, R.Accent, 16, 17, 2, 21, 30, 31);
                    Set(p, R.Cloth, 22, 24, 3, 4, 18, 19, 28, 29); Set(p, R.Light, 34, 35, 36, 41); return p;
                case "Ghoul":
                    p = new R[9]; Set(p, R.Cloth, 0, 1, 2); Set(p, R.Glow, 6, 7); return p;
                case "Lancer":
                    p = new R[57]; Set(p, R.Dark, 1, 2, 3, 4, 5, 6, 7, 13, 14, 15); Set(p, R.Metal, 8, 9, 10, 11, 12, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 45, 46);
                    Set(p, R.Accent, 36, 37, 38, 47, 48); Set(p, R.Cloth, 39, 40, 41); Set(p, R.Light, 42, 43, 44, 49, 51, 52); Set(p, R.Glow, 0, 50, 53); return p;
                case "CoffinKnight":
                    p = new R[54]; Set(p, R.Dark, 1, 6, 7, 16, 17, 18, 25, 28, 42, 48, 49, 50, 52); Set(p, R.Metal, 2, 3, 4, 5, 8, 9, 10, 19, 20, 21, 22, 29);
                    Set(p, R.Cloth, 23, 24); Set(p, R.Accent, 26, 27, 11, 12); Set(p, R.Glow, 0, 51, 13);
                    for (int i = 30; i <= 47; i++) if (i != 42) p[i] = R.Light; return p;
                case "Blob":
                    p = new R[11]; Set(p, R.Glow, 0); Set(p, R.Light, 1, 2, 3); Set(p, R.Dark, 4, 5, 6); Set(p, R.Cloth, 7, 8, 9); return p;
            }
            return null;
        }
        internal static int[] Tones(string sheet)
        {
            switch (sheet) { case "Knight": return KnightTone; case "Mage": return MageTone; case "Archer": return ArcherTone; case "Rogue": return RogueTone; case "Summoner": return SummonerTone; case "Lancer": return LancerTone; case "CoffinKnight": return CoffinTone; case "Blob": return BlobTone; default: return GhoulTone; }
        }
        internal static int BackgroundOf(string sheet) { switch (sheet) { case "Knight": return 48; case "Summoner": return 42; case "Ghoul": return 8; case "Lancer": return 56; case "CoffinKnight": return 53; case "Blob": return 10; default: return 43; } }
        internal static int SlotsOf(string sheet) { switch (sheet) { case "Knight": return 49; case "Summoner": return 43; case "Ghoul": return 9; case "Lancer": return 57; case "CoffinKnight": return 54; case "Blob": return 11; default: return 44; } }

        // a theme's materials, five tones each
        // v2.4.94: the five elements too (the giants on elemental stages)
        static readonly Dictionary<string, int[][]> ElementRamps = new Dictionary<string, int[][]>
        {
            //                         Cloth                                                     Light                                                     Metal                                                     Accent                                                    Glow                                                      Dark
            { "Fire",      new[] { new[] { 0x3A0A06, 0x6E1A0E, 0xA82A14, 0xD84A1C, 0xFF7A2E }, new[] { 0xA84A1C, 0xD86A28, 0xF09A3A, 0xFFC860, 0xFFE8A0 }, new[] { 0x2A2224, 0x463A3A, 0x6A5450, 0x8E7268, 0xB89480 }, new[] { 0xD8781E, 0xF09A2A, 0xFFC850, 0xFFE08A, 0xFFF4C8 }, new[] { 0xFFB040, 0xFFD070, 0xFFE8A0, 0xFFF8DC, 0xFFFFFF }, new[] { 0x160A08, 0x241210, 0x341A16, 0x46241E, 0x5A3026 } } },
            { "Water",     new[] { new[] { 0x08183A, 0x10306A, 0x1C4E9A, 0x2E74C8, 0x5AA0E8 }, new[] { 0x5A8ED0, 0x7EB0E8, 0xA8D0F8, 0xD4ECFF, 0xF4FCFF }, new[] { 0x3A4A62, 0x5A6E8C, 0x7E96B4, 0xA8C0DA, 0xD8E8F8 }, new[] { 0x8AD0F0, 0xB4E4FA, 0xDCF4FF, 0xF4FCFF, 0xFFFFFF }, new[] { 0xA8E8FF, 0xC8F4FF, 0xE4FAFF, 0xF8FEFF, 0xFFFFFF }, new[] { 0x06101E, 0x0C1A2E, 0x142640, 0x1E3454, 0x2A446A } } },
            { "Earth",     new[] { new[] { 0x1C2A12, 0x2E4220, 0x46602E, 0x627E3E, 0x86A058 }, new[] { 0x8A7A52, 0xAA9A6C, 0xC8B88A, 0xE0D4AA, 0xF4ECD0 }, new[] { 0x3A2A1A, 0x5A4228, 0x7E5E38, 0xA2804E, 0xC8A46E }, new[] { 0xB88A34, 0xD8A848, 0xF0C866, 0xFFE08A, 0xFFF0C0 }, new[] { 0x9AE07A, 0xB8F09A, 0xD8FAC0, 0xF0FFE4, 0xFFFFFF }, new[] { 0x140E08, 0x22180E, 0x322416, 0x44321E, 0x584228 } } },
            { "Air",       new[] { new[] { 0x14403A, 0x22665A, 0x3A8E7E, 0x5CB6A2, 0x8ADCC6 }, new[] { 0xA8D8CC, 0xC4E8DE, 0xDCF4EE, 0xF0FCF8, 0xFFFFFF }, new[] { 0x5A6E70, 0x7C9294, 0xA2B8B8, 0xC8DCDA, 0xEEF8F6 }, new[] { 0xC8F4E4, 0xE0FAF0, 0xF4FFFA, 0xFFFFFF, 0xFFFFFF }, new[] { 0xB4FFE0, 0xD0FFEC, 0xE8FFF6, 0xF8FFFC, 0xFFFFFF }, new[] { 0x0A1E1C, 0x122C2A, 0x1C3C38, 0x284E4A, 0x36625C } } },
            { "Necro",     new[] { new[] { 0x160C20, 0x261638, 0x3C2650, 0x56386E, 0x74508E }, new[] { 0x8A7E72, 0xAEA296, 0xD2C8B8, 0xEEE8DA, 0xFFFFF6 }, new[] { 0x3A3036, 0x5A4C52, 0x80726E, 0xAEA296, 0xD2C8B8 }, new[] { 0x3CB47C, 0x7AE0A6, 0xB4FFCC, 0xDCFFE8, 0xFFFFFF }, new[] { 0x7AE0A6, 0xB4FFCC, 0xDCFFE8, 0xF4FFF8, 0xFFFFFF }, new[] { 0x0A0610, 0x140C1C, 0x1E1428, 0x2A1C36, 0x382646 } } },
            { "Alchemy",   new[] { new[] { 0x4A0E14, 0x701A20, 0x962A2C, 0xB84038, 0xD8604A }, new[] { 0x9C9484, 0xC8C0AE, 0xE8E3D4, 0xF6F2E8, 0xFFFFFF }, new[] { 0x452C10, 0x6A451A, 0x946626, 0xBE8C36, 0xF0C866 }, new[] { 0xD8A440, 0xF0C050, 0xFFE08A, 0xFFF0C0, 0xFFFFFF }, new[] { 0xF0962A, 0xFFC864, 0xFFE8A0, 0xFFF4D0, 0xFFFFFF }, new[] { 0x160C06, 0x241608, 0x34200C, 0x462C12, 0x5A3A18 } } },
            { "Chaos",     new[] { new[] { 0x1E1430, 0x2C1E46, 0x3C2A5E, 0x523C7C, 0x6C52A0 }, new[] { 0x6C52A0, 0x8C6EC4, 0xA88AE0, 0xC8B0F4, 0xE8DCFF }, new[] { 0x3C2A5E, 0x523C7C, 0x6C52A0, 0x8C6EC4, 0xA88AE0 }, new[] { 0x9A5CF0, 0xC8A0FF, 0xFF6AD0, 0xFFC8F0, 0xFFFFFF }, new[] { 0xFF6AD0, 0xFFB0E8, 0xFFE0F6, 0xFFF4FC, 0xFFFFFF }, new[] { 0x0A0612, 0x120A1C, 0x1A1028, 0x241838, 0x30204A } } },
            { "Lightning", new[] { new[] { 0x1E1438, 0x2E2056, 0x443078, 0x5E46A0, 0x7E64C4 }, new[] { 0xB8A0E0, 0xD0BCF0, 0xE4D8FA, 0xF4EEFF, 0xFFFFFF }, new[] { 0x6A5214, 0x9A7A1E, 0xD0AA2A, 0xF4D44A, 0xFFF08A }, new[] { 0xFFE24A, 0xFFEE80, 0xFFF8B8, 0xFFFFE4, 0xFFFFFF }, new[] { 0xFFF6A0, 0xFFFAC8, 0xFFFDE8, 0xFFFFF8, 0xFFFFFF }, new[] { 0x0E0A1C, 0x18122C, 0x241A40, 0x322456, 0x42306E } } },
        };
        internal static bool Supports(string theme) { return theme == "Radiance" || theme == "Prism" || ElementRamps.ContainsKey(theme); }

        internal static int[] Ramp(string theme, R r)
        {
            int[][] er;
            if (ElementRamps.TryGetValue(theme, out er))
                switch (r) { case R.Cloth: return er[0]; case R.Light: return er[1]; case R.Metal: return er[2]; case R.Accent: return er[3]; case R.Glow: return er[4]; case R.Dark: return er[5]; }
            if (theme == "Radiance")
                switch (r)
                {
                    case R.Cloth: return new[] { 0x8A7E70, 0xBAB09E, 0xDCD4C2, 0xF2EEE2, 0xFFFFFA };
                    case R.Light: return new[] { 0xC8BEAC, 0xE4DCCA, 0xF4F0E4, 0xFFFCF2, 0xFFFFFF };
                    case R.Metal: return new[] { 0x7A5418, 0xB4842C, 0xE0B448, 0xFFDC7E, 0xFFF4C8 };
                    case R.Accent: return new[] { 0xB4842C, 0xE0B448, 0xFFDC7E, 0xFFF0B0, 0xFFFFFF };
                    case R.Glow: return new[] { 0xFFE08A, 0xFFF0B0, 0xFFF8DC, 0xFFFFF4, 0xFFFFFF };
                    case R.Dark: return new[] { 0x3A2C1E, 0x4E3E2C, 0x6A5840, 0x8A7458, 0xA89070 };
                }
            else
                switch (r)
                {
                    case R.Cloth: return new[] { 0x14142E, 0x222248, 0x34346A, 0x4A4A90, 0x6A6AB8 };
                    case R.Light: return new[] { 0x4A4A90, 0x6A6AB8, 0x9090D8, 0xC0C0F4, 0xF0F0FF };
                    case R.Metal: return new[] { 0x5A5AA0, 0x8080C8, 0xACACEC, 0xD6D6FF, 0xFFFFFF };
                    case R.Accent: return new[] { 0xC060F0, 0x4AC8F0, 0xFFE24A, 0xFF9A3A, 0xFF4A5A };
                    case R.Glow: return new[] { 0xE0E0FF, 0xF0F0FF, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF };
                    case R.Dark: return new[] { 0x08081A, 0x0E0E24, 0x16163A, 0x20204E, 0x2C2C62 };
                }
            return null;
        }
        static readonly int[] Spectrum = { 0xFF4A5A, 0xFF9A3A, 0xFFE24A, 0x5AE070, 0x4AC8F0, 0x6A7CFF, 0xC060F0 };

        internal static int[] Colours(string sheet, string theme)
        {
            R[] parts = Parts(sheet); int[] tones = Tones(sheet);
            int[] c = new int[parts.Length];
            int ak = 0;
            for (int i = 0; i < c.Length; i++)
            {
                if (parts[i] == R.Keep) { c[i] = -1; continue; }
                if (theme == "Prism" && parts[i] == R.Accent) { c[i] = Spectrum[(ak++ * 2) % Spectrum.Length]; continue; } // each accent slot a colour of the spectrum
                int t = Math.Max(0, Math.Min(4, tones[i] + (parts[i] == R.Cloth || parts[i] == R.Metal ? 1 : 0)));
                c[i] = Ramp(theme, parts[i])[t];
            }
            return c;
        }

        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }

        // the motif. The free slots it draws with: the sheet's own glow / accent slots (set above)
        internal static int[] Edit(string sheet, string theme, int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            const int Clear = -1;
            R[] parts = Parts(sheet);
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            int glow = -1, accent = -1, light = -1, metal = -1;
            for (int i = parts.Length - 1; i >= 0; i--) { if (parts[i] == R.Glow && glow < 0) glow = i; if (parts[i] == R.Accent && accent < 0) accent = i; if (parts[i] == R.Light && light < 0) light = i; if (parts[i] == R.Metal && metal < 0) metal = i; }
            List<int> accents = new List<int>();
            for (int i = 0; i < parts.Length; i++) if (parts[i] == R.Accent) accents.Add(i);
            int minY = h, maxY = -1, minX = w, maxX = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x] != Clear) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            if (maxY < 0) return s;
            bool body = maxY - minY >= 20 && w >= 24;
            // the head's top: the topmost row's span
            for (int x = 0; x < w; x++) if (src[minY * w + x] != Clear || (minY + 1 < h && src[(minY + 1) * w + x] != Clear)) { minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); }
            int cx = (minX + maxX) / 2;

            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = src[y * w + x]; if (v == Clear || v >= parts.Length) continue;
                uint hs = Hash(x, y, seed);
                bool lit = orig(x - 1, y) == Clear || orig(x, y - 1) == Clear;
                if (theme == "Radiance")
                {
                    if (parts[v] == R.Metal && hs % 13 == 0 && glow >= 0) s[y * w + x] = glow;           // glints on the gold
                    else if (parts[v] == R.Cloth && lit && accent >= 0 && y < minY + (maxY - minY) / 2) s[y * w + x] = accent; // a lit rim, upper half
                }
                else if (theme == "Prism")
                {
                    if (lit && (parts[v] == R.Cloth || parts[v] == R.Metal) && accents.Count > 0) s[y * w + x] = accents[((x + y) / 2) % accents.Count]; // a refracted rim, its colours running round
                    else if (parts[v] == R.Metal && (x + y) % 5 == 0 && light >= 0) s[y * w + x] = light;
                }
                else if (theme == "Fire")
                {
                    if (parts[v] == R.Metal && hs % 11 == 0 && glow >= 0) s[y * w + x] = glow;                   // embers glowing in the iron
                    else if (parts[v] == R.Cloth && lit && accent >= 0) s[y * w + x] = accent;                    // the cloth's edges catching fire
                }
                else if (theme == "Water")
                {
                    if (lit && (parts[v] == R.Cloth || parts[v] == R.Metal) && glow >= 0) s[y * w + x] = glow;   // a rim of frost
                }
                else if (theme == "Earth")
                {
                    if (parts[v] == R.Metal && (x % 3 == 0 || y % 3 == 0) && Hash(x / 3, y / 3, 13) % 3 == 0 && light >= 0) s[y * w + x] = light; // stone plates
                    else if (lit && parts[v] == R.Cloth && glow >= 0 && hs % 2 == 0) s[y * w + x] = glow;      // moss on the top edges
                }
                else if (theme == "Air")
                {
                    if ((parts[v] == R.Cloth || parts[v] == R.Metal) && (x + y) % 6 == 0 && hs % 3 != 0 && glow >= 0) s[y * w + x] = glow; // bands of wind
                }
                else if (theme == "Necro")
                {
                    if ((parts[v] == R.Cloth || parts[v] == R.Metal) && hs % 19 == 0 && glow >= 0) s[y * w + x] = glow; // grave-green specks
                }
                else if (theme == "Alchemy")
                {
                    if (parts[v] == R.Metal && hs % 13 == 0 && glow >= 0) s[y * w + x] = glow;                  // glints on the brass
                    else if (parts[v] == R.Cloth && lit && accent >= 0) s[y * w + x] = accent;                  // a gold hem
                }
                else if (theme == "Chaos")
                {
                    if (parts[v] == R.Cloth && Hash(x, y, 7) % 8 == 0 && light >= 0) s[y * w + x] = light;     // stars in the void
                    else if (lit && (parts[v] == R.Cloth || parts[v] == R.Metal) && accent >= 0) s[y * w + x] = accent; // a violet rim
                }
                else if (theme == "Lightning")
                {
                    if ((parts[v] == R.Cloth || parts[v] == R.Metal) && (y + Math.Abs(x % 6 - 3)) % 7 == 0 && Hash(x / 6, y / 7, seed / 3) % 2 == 0 && glow >= 0) s[y * w + x] = glow; // bolts zigzagging through
                }
            }
            if (!body) return s;
            // the halo / the floating shard over the head, on empty pixels
            int hy = minY - 3;
            if (hy >= 1 && glow >= 0)
            {
                if (theme == "Radiance")
                {
                    for (int dx = -3; dx <= 3; dx++) { int x = cx + dx; int y = hy + (Math.Abs(dx) == 3 ? 0 : (Math.Abs(dx) == 2 ? -1 : -1)); if (x >= 0 && x < w && y >= 0 && orig(x, y) == Clear) s[y * w + x] = Math.Abs(dx) <= 1 ? glow : (accent >= 0 ? accent : glow); }
                    for (int dx = -2; dx <= 2; dx++) { int x = cx + dx, y = hy; if (x >= 0 && x < w && orig(x, y) == Clear && Math.Abs(dx) == 2) s[y * w + x] = glow; }
                }
                else if (theme == "Prism")
                {
                    for (int j = 0; j < 3; j++) for (int dx = -j; dx <= j; dx++) { int x = cx + dx, y = hy - 2 + j; if (x >= 0 && x < w && y >= 0 && orig(x, y) == Clear) s[y * w + x] = j == 2 ? (accent >= 0 ? accent : glow) : glow; }
                }
                else if (theme == "Fire")
                {
                    // a crown of flame licking up off the head
                    for (int dx = -2; dx <= 2; dx++) { int len = 3 - Math.Abs(dx) + (int)(Hash(dx, 1, seed) % 2); for (int k = 0; k < len; k++) { int x = cx + dx, y = minY - 1 - k; if (x >= 0 && x < w && y >= 0 && orig(x, y) == Clear) s[y * w + x] = k == len - 1 ? glow : (accent >= 0 ? accent : glow); } }
                }
                else if (theme == "Lightning")
                {
                    // a spark arcing over the head
                    int[] zx = { -2, -1, 0, 1, 2 }, zy = { 0, -1, 0, -1, 0 };
                    for (int k = 0; k < zx.Length; k++) { int x = cx + zx[k], y = hy + zy[k]; if (x >= 0 && x < w && y >= 0 && orig(x, y) == Clear) s[y * w + x] = glow; }
                }
                else if (theme == "Air")
                {
                    // a little whorl of wind circling the head
                    for (int dx = -3; dx <= 3; dx++) { int x = cx + dx, y = hy + (Math.Abs(dx) >= 2 ? 1 : 0); if (x >= 0 && x < w && y >= 0 && orig(x, y) == Clear && dx != 0) s[y * w + x] = Math.Abs(dx) == 3 ? glow : (accent >= 0 ? accent : glow); }
                }
                else if (theme == "Water")
                {
                    // droplets beading off the head and shoulders
                    for (int k = 0; k < 3; k++) { int x = cx - 2 + k * 2, y = hy + 1 - (k == 1 ? 1 : 0); if (x >= 0 && x < w && y >= 0 && orig(x, y) == Clear) s[y * w + x] = glow; }
                }
                else if (theme == "Earth")
                {
                    // a crown of small stone points
                    for (int dx = -2; dx <= 2; dx += 2) for (int k = 0; k < 2; k++) { int x = cx + dx, y = minY - 1 - k; if (x >= 0 && x < w && y >= 0 && orig(x, y) == Clear) s[y * w + x] = k == 1 ? (accent >= 0 ? accent : glow) : (metal >= 0 ? metal : glow); }
                }
            }
            // light-feather wings at the Radiant Knight's shoulders
            if (theme == "Radiance" && sheet == "Knight" && glow >= 0)
            {
                int sy = minY + (maxY - minY) / 3;
                int l = w, r = -1; for (int x = 0; x < w; x++) if (src[sy * w + x] != Clear) { l = Math.Min(l, x); r = Math.Max(r, x); }
                if (r - l >= 6)
                    foreach (int side in new[] { -1, 1 })
                    {
                        int bx = side < 0 ? l : r;
                        for (int f = 0; f < 3; f++) for (int k = 1; k <= 4 - f; k++)
                        {
                            int x = bx + side * k, y = sy - f * 2 - (k / 2);
                            if (x >= 0 && x < w && y >= 0 && y < h && orig(x, y) == Clear) s[y * w + x] = k == 4 - f ? glow : (accent >= 0 ? accent : glow);
                        }
                    }
            }
            return s;
        }
        #endregion
    }

    // ---- the twelve designs (thin wrappers the preview and DrawnSkin use) ----
    internal static class RadiantKnightArt { internal const string S = "Knight", T = "Radiance";
        #region pure
        internal const int Slots = 49, Clear = -1, Background = 48;
        internal static int[] Colours() { return ThemedCast.Colours("Knight", "Radiance"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Knight", "Radiance", s, w, h, seed); }
        #endregion
    }
    internal static class RadiantMageArt {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static int[] Colours() { return ThemedCast.Colours("Mage", "Radiance"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Mage", "Radiance", s, w, h, seed); }
        #endregion
    }
    internal static class RadiantArcherArt {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static int[] Colours() { return ThemedCast.Colours("Archer", "Radiance"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Archer", "Radiance", s, w, h, seed); }
        #endregion
    }
    internal static class RadiantRogueArt {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static int[] Colours() { return ThemedCast.Colours("Rogue", "Radiance"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Rogue", "Radiance", s, w, h, seed); }
        #endregion
    }
    internal static class RadiantSummonerArt {
        #region pure
        internal const int Slots = 43, Clear = -1, Background = 42;
        internal static int[] Colours() { return ThemedCast.Colours("Summoner", "Radiance"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Summoner", "Radiance", s, w, h, seed); }
        #endregion
    }
    internal static class RadiantGhoulArt {
        #region pure
        internal const int Slots = 9, Clear = -1, Background = 8;
        internal static int[] Colours() { return ThemedCast.Colours("Ghoul", "Radiance"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Ghoul", "Radiance", s, w, h, seed); }
        #endregion
    }
    internal static class PrismKnightArt {
        #region pure
        internal const int Slots = 49, Clear = -1, Background = 48;
        internal static int[] Colours() { return ThemedCast.Colours("Knight", "Prism"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Knight", "Prism", s, w, h, seed); }
        #endregion
    }
    internal static class PrismMageArt {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static int[] Colours() { return ThemedCast.Colours("Mage", "Prism"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Mage", "Prism", s, w, h, seed); }
        #endregion
    }
    internal static class PrismArcherArt {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static int[] Colours() { return ThemedCast.Colours("Archer", "Prism"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Archer", "Prism", s, w, h, seed); }
        #endregion
    }
    internal static class PrismRogueArt {
        #region pure
        internal const int Slots = 44, Clear = -1, Background = 43;
        internal static int[] Colours() { return ThemedCast.Colours("Rogue", "Prism"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Rogue", "Prism", s, w, h, seed); }
        #endregion
    }
    internal static class PrismSummonerArt {
        #region pure
        internal const int Slots = 43, Clear = -1, Background = 42;
        internal static int[] Colours() { return ThemedCast.Colours("Summoner", "Prism"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Summoner", "Prism", s, w, h, seed); }
        #endregion
    }
    internal static class PrismGhoulArt {
        #region pure
        internal const int Slots = 9, Clear = -1, Background = 8;
        internal static int[] Colours() { return ThemedCast.Colours("Ghoul", "Prism"); } internal static int[] Alphas() { return null; }
        internal static int[] Edit(int[] s, int w, int h, int seed) { return ThemedCast.Edit("Ghoul", "Prism", s, w, h, seed); }
        #endregion
    }
}
