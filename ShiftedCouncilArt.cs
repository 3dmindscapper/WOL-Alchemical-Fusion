using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.88: the shifted Council (EXPANSION_PLAN.md section 5): when a Master fights infused with another element, or as
    // a variant (Radiant, Prismatic, Pure, Infused, Chaos), it's drawn so, on its own frames, not tinted. Each Master's
    // own colours are told apart (its element's garment, the Council's shared gold trim, skin, the dark, its magic) and
    // only the garment, trim and magic change, onto the shift's materials, with that shift's motif drawn over it:
    //   Fire      the garment in flame colours, flames licking up from its upper edges, embers
    //   Water     deep blues, a rim of frost on its edges, droplets falling from its hem
    //   Earth     umber and bronze, the cloth broken into stone plates, moss on the top edges
    //   Air       jade, bands of light wind across it, wisps trailing off its sides
    //   Lightning gold and white, bolts zigzagging through the cloth, sparks at its edges
    //   Chaos     void violet, full of stars, a violet rim
    //   Radiant   gold, glints of light, a bright rim
    //   Pure      white marble cloth with gold filigree
    //   Prism     every hue in bands across it
    // tools/shift_preview.ps1 -Member <FireBoss|IceBoss|EarthBoss|AirBoss|LightningBoss> -Theme <...> renders it.
    internal static class ShiftedCouncilArt
    {
        #region pure
        public static string Member = "IceBoss", Theme = "Fire"; // the preview's choice (the game passes its own)

        internal static Color32[] Repaint(Color32[] src, int w, int h, int seed) { return Draw(src, w, h, seed, Member, Theme); }

        static readonly Dictionary<string, int[]> Ramps = new Dictionary<string, int[]>
        {
            { "Fire",      new[] { 0x3A0A06, 0x8A1E0E, 0xD8481A, 0xFF9A3A, 0xFFE08A } },
            { "Water",     new[] { 0x0A1E4A, 0x16408A, 0x2A78D0, 0x7CC0F8, 0xE0F4FF } },
            { "Earth",     new[] { 0x2A1A0C, 0x523418, 0x7E5A2C, 0xAE8A50, 0xDCC28A } },
            { "Air",       new[] { 0x123A32, 0x24705E, 0x46A88C, 0x8ADCC0, 0xE4FFF4 } },
            { "Lightning", new[] { 0x3A2E06, 0x7A6210, 0xD8B428, 0xFFE860, 0xFFFFD8 } },
            { "Chaos",     new[] { 0x120A1C, 0x3C2A5E, 0x6C52A0, 0xB27CFF, 0xF0E4FF } },
            { "Radiant",   new[] { 0x6A4A16, 0xB88A34, 0xF0C866, 0xFFF0B0, 0xFFFFF4 } },
            { "Pure",      new[] { 0x4A4A58, 0x8A8C9C, 0xC8CAD6, 0xEEF0F6, 0xFFFFFF } },
            { "Prism",     new[] { 0x303030, 0x707070, 0xA0A0A0, 0xD0D0D0, 0xFFFFFF } },
            { "Necro",     new[] { 0x1A1028, 0x3A2A50, 0x6E5E86, 0xBEB4A8, 0xF0ECE0 } }, // v2.4.92: violet-black to bone
            { "Alchemy",   new[] { 0x3A2A16, 0x7A5A2A, 0xB8904A, 0xE8D8B4, 0xFFF8EC } }, // v2.4.92: brass to marble
        };
        static readonly Dictionary<string, int> Accents = new Dictionary<string, int>
        {
            { "Fire", 0xFFC850 }, { "Water", 0xD8E4F0 }, { "Earth", 0xB87A3A }, { "Air", 0xF4FFF8 }, { "Lightning", 0xFFFFFF },
            { "Chaos", 0xFF6AD0 }, { "Radiant", 0xFFE08A }, { "Pure", 0xE8B648 }, { "Prism", 0xFFFFFF }, { "Necro", 0x7AE0A6 }, { "Alchemy", 0xFFDC7E },
        };
        internal const int Moss = 0x5A8A3A;

        enum P { None, Dark, Skin, Trim, Garment, Fx, Keep }

        static void Hsv(Color32 c, out float h, out float s, out float v)
        {
            float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn;
            v = mx; s = mx <= 0f ? 0f : d / mx;
            if (d <= 0f) h = 0f; else if (mx == r) h = ((g - b) / d % 6f) / 6f; else if (mx == g) h = ((b - r) / d + 2f) / 6f; else h = ((r - g) / d + 4f) / 6f;
            if (h < 0f) h += 1f;
        }
        static float Lum(Color32 c) { return (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f; }
        static Color32 Rgb(int v, byte a) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, a); }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static Color32 HueRgb(float hue, float lum, byte a)
        {
            float r = Math.Abs(hue * 6f - 3f) - 1f, g = 2f - Math.Abs(hue * 6f - 2f), b = 2f - Math.Abs(hue * 6f - 4f);
            r = Math.Max(0f, Math.Min(1f, r)); g = Math.Max(0f, Math.Min(1f, g)); b = Math.Max(0f, Math.Min(1f, b));
            float k = 0.25f + lum * 0.9f;
            return new Color32((byte)Math.Min(255f, (r * 0.75f + 0.25f) * k * 255f), (byte)Math.Min(255f, (g * 0.75f + 0.25f) * k * 255f), (byte)Math.Min(255f, (b * 0.75f + 0.25f) * k * 255f), a);
        }

        // Which part a Master's pixel is.
        static P Classify(Color32 c, string member)
        {
            if (c.a == 0) return P.None;
            float h, s, v; Hsv(c, out h, out s, out v);
            if (c.a < 200 || (v > 0.97f && s < 0.12f)) return P.Fx;                                   // its magic: glows, white flashes
            if (h > 0.08f && h < 0.12f && s > 0.55f && v > 0.5f && v < 0.72f) return P.Trim;          // the Council's shared gold trim
            if (h > 0.02f && h < 0.11f && s > 0.15f && s < 0.48f && v > 0.48f) return P.Skin;
            if (v < 0.2f) return P.Dark;
            switch (member)
            {
                case "FireBoss": if ((h < 0.045f || h > 0.95f) && s > 0.45f) return P.Garment; if (h > 0.12f && h < 0.18f && s > 0.5f && v > 0.85f) return P.Fx; break;
                case "IceBoss": if (h > 0.48f && h < 0.64f && s > 0.12f) return P.Garment; break;
                case "EarthBoss": if (h > 0.18f && h < 0.34f && s > 0.2f) return P.Garment; break;
                case "AirBoss": if (s < 0.1f && v > 0.28f && v < 0.9f) return P.Garment; if (h > 0.78f && h < 0.9f && s > 0.8f) return P.Trim; break;
                case "Generic": if (s > 0.28f && v > 0.18f) return P.Garment; break; // v2.4.92: any drawing: its coloured parts
                case "All": if (v > 0.14f) return P.Garment; break;                  // v2.4.94: a giant redrawn whole on its stage's theme
                case "LightningBoss": if (h > 0.11f && h < 0.18f && s > 0.4f && v > 0.7f) return P.Garment; if (s < 0.08f && v >= 0.2f && v < 0.5f) return P.Garment; break;
            }
            return P.Keep;
        }

        internal static Color32[] Draw(Color32[] src, int w, int h, int seed, string member, string theme)
        {
            Color32[] o = (Color32[])src.Clone();
            int[] ramp; if (!Ramps.TryGetValue(theme, out ramp)) return o;
            int accent = Accents[theme];
            P[] part = new P[src.Length];
            int top = h, bottom = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; part[i] = Classify(src[i], member); if (part[i] != P.None) { top = Math.Min(top, y); bottom = Math.Max(bottom, y); } }
            if (bottom < 0) return o;
            bool body = bottom - top + 1 >= 30;
            Func<int, int, P> Pt = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? part[y * w + x] : P.None;

            // ---- the garment, trim and magic onto the shift's materials ----
            float gmin = 1f, gmax = 0f;
            for (int i = 0; i < src.Length; i++) if (part[i] == P.Garment) { float l = Lum(src[i]); gmin = Math.Min(gmin, l); gmax = Math.Max(gmax, l); }
            float span = Math.Max(0.05f, gmax - gmin);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; Color32 c = src[i];
                switch (part[i])
                {
                    case P.Garment:
                    {
                        float t = (Lum(c) - gmin) / span; // the garment's own shading, stretched over the ramp
                        int k = Math.Max(0, Math.Min(4, (int)Math.Round(t * 3.6f + 0.2f)));
                        o[i] = theme == "Prism" ? HueRgb(((x + y * 0.6f) / 14f + seed % 5 * 0.03f) % 1f, t, c.a) : Rgb(ramp[k], c.a);
                        break;
                    }
                    case P.Trim: o[i] = Rgb(Lum(c) > 0.45f ? accent : ramp[2], c.a); break;
                    case P.Fx: o[i] = Rgb(Lum(c) > 0.8f ? ramp[4] : ramp[3], c.a); break;
                }
            }
            if (!body) return o;

            // ---- the motif ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (part[i] != P.Garment) continue;
                uint hs = Hash(x, y, seed);
                bool upEmpty = Pt(x, y - 1) == P.None, leftEmpty = Pt(x - 1, y) == P.None, rightEmpty = Pt(x + 1, y) == P.None;
                switch (theme)
                {
                    case "Fire":
                        if (upEmpty && Hash(x, 1, seed / 4) % 5 < 2)
                        {
                            int len = 1 + (int)(Hash(x, 2, seed / 4) % 3);
                            for (int d = 1; d <= len; d++) { int yy = y - d; if (yy >= 0 && part[yy * w + x] == P.None) o[yy * w + x] = Rgb(d == len ? ramp[4] : ramp[3], (byte)(d == len ? 200 : 255)); }
                        }
                        else if (hs % 37 == 0) o[i] = Rgb(ramp[4], 255); // an ember in the cloth
                        break;
                    case "Water":
                        if (upEmpty || leftEmpty) o[i] = Rgb(ramp[4], 255);
                        if (Pt(x, y + 1) == P.None && Hash(x, 3, seed / 5) % 4 == 0 && y + 2 < h && part[(y + 2) * w + x] == P.None) o[(y + 2) * w + x] = Rgb(ramp[3], 230);
                        break;
                    case "Earth":
                    {
                        uint blk = Hash(x / 3, y / 3, 13);
                        if (blk % 3 == 0) o[i] = Rgb((x % 3 == 0 || y % 3 == 0) ? ramp[3] : ramp[1], 255);
                        if (upEmpty && hs % 2 == 0) o[i] = Rgb(Moss, 255);
                        break;
                    }
                    case "Air":
                        if ((x + y) % 6 == 0 && hs % 3 != 0) o[i] = Rgb(ramp[4], 255);
                        if ((leftEmpty || rightEmpty) && Hash(y, 4, seed / 3) % 4 == 0)
                        {
                            int dx = leftEmpty ? -1 : 1;
                            for (int d = 1; d <= 2; d++) { int xx = x + dx * d, yy = y + (d == 2 ? 1 : 0); if (xx >= 0 && xx < w && yy < h && part[yy * w + xx] == P.None) o[yy * w + xx] = Rgb(ramp[3], 160); }
                        }
                        break;
                    case "Lightning":
                        if ((y + Math.Abs(x % 6 - 3)) % 7 == 0 && Hash(x / 6, y / 7, seed / 3) % 2 == 0) o[i] = Rgb(ramp[4], 255);
                        if ((upEmpty || leftEmpty || rightEmpty) && hs % 11 == 0)
                        {
                            int xx = x + (leftEmpty ? -1 : rightEmpty ? 1 : 0), yy = y - (upEmpty ? 1 : 0);
                            if (xx >= 0 && yy >= 0 && xx < w && part[yy * w + xx] == P.None) o[yy * w + xx] = Rgb(0xFFFFFF, 255);
                        }
                        break;
                    case "Chaos":
                        if (upEmpty || leftEmpty) o[i] = Rgb(ramp[3], 255);
                        else if (Hash(x, y, 9) % 9 == 0) o[i] = Rgb(0xE8DCFF, 255);
                        break;
                    case "Radiant":
                        if (upEmpty || leftEmpty) o[i] = Rgb(ramp[4], 255);
                        else if (hs % 13 == 0) o[i] = Rgb(0xFFFFFF, 255);
                        break;
                    case "Pure":
                        if (upEmpty || leftEmpty) o[i] = Rgb(ramp[4], 255);
                        else if ((x + 2 * y) % 7 == 0 && Hash(x / 4, y / 4, 21) % 2 == 0) o[i] = Rgb(accent, 255);
                        break;
                    case "Prism":
                        if (upEmpty || leftEmpty) o[i] = Rgb(0xFFFFFF, 255);
                        break;
                    case "Necro": // grave-green wisps off the edges, ecto specks
                        if (hs % 23 == 0) o[i] = Rgb(accent, 255);
                        if ((leftEmpty || rightEmpty) && Hash(y, 6, seed / 3) % 4 == 0)
                        {
                            int dx = leftEmpty ? -1 : 1;
                            for (int d = 1; d <= 2; d++) { int xx = x + dx * d, yy = y - d + 1; if (xx >= 0 && xx < w && yy >= 0 && part[yy * w + xx] == P.None) o[yy * w + xx] = Rgb(accent, 150); }
                        }
                        break;
                    case "Alchemy": // gold seams through the cloth (kintsugi), a gold rim
                        if (upEmpty || leftEmpty) o[i] = Rgb(accent, 255);
                        else if ((x * 2 + y + seed % 3) % 11 == 0 && hs % 2 == 0) o[i] = Rgb(accent, 255);
                        break;
                }
            }
            return o;
        }
        #endregion

        // v2.4.89: a theme's medallion colours on the loading board (its dark as the disc, its light as the rim)
        internal static void DiscColours(string theme, out int bg, out int rim)
        {
            int[] r; if (!Ramps.TryGetValue(theme, out r)) { bg = 0x303030; rim = 0xC0C0C0; return; }
            bg = theme == "Prism" ? 0x3A2A5A : r[1]; rim = theme == "Prism" ? 0xFFFFFF : r[3];
        }

        // v2.4.92: a colour shifted onto a theme (its saturated colours by brightness; greys, skin and darks kept)
        internal static int ShiftColour(int c, string theme)
        {
            int[] ramp; if (c < 0 || theme == null || !Ramps.TryGetValue(theme, out ramp)) return c;
            Color32 k = Rgb(c, 255); float h, s, v; Hsv(k, out h, out s, out v);
            if (s < 0.28f || v < 0.18f) return c;
            float l = Lum(k);
            if (theme == "Prism") { Color32 p = HueRgb((h + 0.5f) % 1f, l, 255); return (p.r << 16) | (p.g << 8) | p.b; }
            return ramp[Math.Max(0, Math.Min(4, (int)(l * 5.2f)))];
        }
        // v2.4.94: any colour onto a theme by brightness (a giant's whole palette): darks kept, the rest mostly the theme's
        internal static Color32 MapAll(Color32 c, string theme)
        {
            int[] ramp; if (theme == null || !Ramps.TryGetValue(theme, out ramp)) return c;
            float l = Lum(c);
            if (l < 0.08f) return c;
            Color32 t;
            if (theme == "Prism") { float h, s, v; Hsv(c, out h, out s, out v); t = HueRgb((h + l) % 1f, l, c.a); }
            else t = Rgb(ramp[Math.Max(0, Math.Min(4, (int)(l * 5.4f)))], c.a);
            return new Color32((byte)(c.r + (t.r - c.r) * 0.85f), (byte)(c.g + (t.g - c.g) * 0.85f), (byte)(c.b + (t.b - c.b) * 0.85f), c.a);
        }
        internal static int[] ShiftColours(int[] cols, string theme) { if (theme == null || cols == null) return cols; int[] o = new int[cols.Length]; for (int i = 0; i < o.Length; i++) o[i] = ShiftColour(cols[i], theme); return o; }

        // The game side: a Council member's id to its body's sheet, the fight's shift to a theme.
        internal static string SheetOf(string member)
        {
            switch (member) { case "FireBoss": return "FireBoss"; case "IceBoss": return "IceBoss"; case "EarthBoss": return "EarthBoss"; case "AirBoss": return "AirBoss"; case "LightningBoss": return "LightningBoss2"; }
            return null;
        }
        internal static string ThemeOf(ElementType el)
        {
            switch (el) { case ElementType.Fire: return "Fire"; case ElementType.Water: case ElementType.Ice: return "Water"; case ElementType.Earth: return "Earth"; case ElementType.Air: return "Air"; case ElementType.Lightning: return "Lightning"; case ElementType.Chaos: return "Chaos"; }
            return null;
        }
        internal static string ThemeOf(StageVariant v)
        {
            switch (v)
            {
                case StageVariant.Chaos: return "Chaos";
                case StageVariant.Radiant: return "Radiant";
                case StageVariant.Prism: return "Prism";
                case StageVariant.Pure: return "Pure";
                case StageVariant.Necro: return "Necro";      // v2.4.95
                case StageVariant.Athanor: return "Alchemy";  // v2.4.95
                case StageVariant.Infused: try { return ThemeOf(InfusedStages.Current.ElA); } catch (Exception) { return "Prism"; }
            }
            return null;
        }
        internal static string MemberOf(Boss b)
        {
            if (b == null) return null;
            for (Type t = b.GetType(); t != null && t != typeof(Boss); t = t.BaseType)
                switch (t.Name) { case "FireBoss": case "IceBoss": case "EarthBoss": case "AirBoss": case "LightningBoss": return t.Name; }
            return null;
        }

        // Dresses a Master in its shift: a TrueSkin on its body sheet with this member and theme. True when worn.
        internal static bool Wear(Boss b, string theme)
        {
            string member = MemberOf(b), sheet = SheetOf(member);
            if (member == null || sheet == null || theme == null) return false;
            TrueSkin skin = b.gameObject.AddComponent<TrueSkin>();
            skin.SheetName = sheet; skin.Swap = null; skin.Name = "Shift_" + member + "_" + theme;
            string m = member, th = theme;
            skin.Repaint = (src, w, h, seed) => Draw(src, w, h, seed, m, th);
            Plugin.Log.LogInfo("COUNCIL " + member + " drawn shifted: " + theme);
            return true;
        }
    }
}
