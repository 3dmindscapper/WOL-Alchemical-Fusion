using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // The Prism Eye (on the Cyclops' full-colour sheet).
    internal static class PrismEyeArt
    {
        #region pure
        static readonly int[] Crystal = { 0x3A3A70, 0x5A5AA0, 0x8686CC, 0xB4B4EC, 0xE4E4FF };
        static readonly int[] DeepGlass = { 0x0A0A1E, 0x14142E, 0x1E1E44, 0x2A2A5A };
        static readonly int[] Spectrum = { 0xFF4A5A, 0xFF9A3A, 0xFFE24A, 0x5AE070, 0x4AC8F0, 0x6A7CFF, 0xC060F0 };
        static Color32 Rgb(int v, byte a) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, a); }
        static void Hsv(Color32 c, out float h, out float s, out float v)
        {
            float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn;
            v = mx; s = mx <= 0f ? 0f : d / mx;
            if (d <= 0f) h = 0f; else if (mx == r) h = ((g - b) / d % 6f) / 6f; else if (mx == g) h = ((b - r) / d + 2f) / 6f; else h = ((r - g) / d + 4f) / 6f;
            if (h < 0f) h += 1f;
        }
        static float Lum(Color32 c) { return (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f; }

        internal static Color32[] Repaint(Color32[] src, int w, int h, int seed)
        {
            Color32[] o = (Color32[])src.Clone();
            int top = h, bottom = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x].a > 0) { top = Math.Min(top, y); bottom = Math.Max(bottom, y); }
            if (bottom < 0) return o;
            int tall = bottom - top + 1;
            // the eye: black pixels in the head (upper 40%), enclosed by body on both sides
            int ex = 0, ey = 0, en = 0;
            for (int y = top; y < top + tall * 0.4f; y++) for (int x = 1; x < w - 1; x++)
            {
                Color32 c = src[y * w + x];
                if (c.a == 0 || c.r + c.g + c.b > 30) continue;
                if (src[y * w + x - 1].a == 0 || src[y * w + x + 1].a == 0) continue;
                bool litL = false, litR = false;
                for (int k = 1; k <= 3; k++) { if (x - k >= 0 && Lum(src[y * w + x - k]) > 0.45f) litL = true; if (x + k < w && Lum(src[y * w + x + k]) > 0.45f) litR = true; }
                if (litL || litR) { ex += x; ey += y; en++; }
            }
            float ecx = en > 0 ? ex / (float)en + 0.5f : -99f, ecy = en > 0 ? ey / (float)en + 0.5f : -99f;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; Color32 c = src[i]; if (c.a == 0) continue;
                float hh, ss, vv; Hsv(c, out hh, out ss, out vv);
                float l = Lum(c);
                float edx = x + 0.5f - ecx, edy = y + 0.5f - ecy, ed = (float)Math.Sqrt(edx * edx + edy * edy);
                if (en > 0 && ed < 2.6f)
                {
                    // the great eye: a white core, a rainbow iris turning round it
                    double a = Math.Atan2(edy, edx) + seed % 5;
                    o[i] = ed < 0.9f ? Rgb(0xFFFFFF, c.a) : ed < 2f ? Rgb(Spectrum[(int)((a / (Math.PI * 2) + 1) * 7) % 7], c.a) : Rgb(DeepGlass[0], c.a);
                    continue;
                }
                if (vv < 0.08f) { o[i] = Rgb(0x080816, c.a); continue; }                                   // outline
                if (hh > 0.1f && hh < 0.15f && ss > 0.6f) { o[i] = Rgb(Spectrum[((x + y) / 2) % 7], c.a); continue; } // gold trim: the spectrum
                if (hh > 0.54f && hh < 0.64f && ss > 0.2f) { o[i] = Rgb(DeepGlass[Math.Min(3, (int)(l * 9))], c.a); continue; } // joints: dark glass
                if (hh > 0.68f && hh < 0.8f && ss < 0.15f) { o[i] = Rgb((x + y * 2) % 9 == 0 ? Spectrum[(y / 2) % 7] : DeepGlass[Math.Min(3, (int)(l * 7))], c.a); continue; } // loincloth: dark glass, a stripe of colour
                // the armour: faceted crystal, its tones by brightness, spectrum bands running diagonally through it
                int k = Math.Max(0, Math.Min(4, (int)(l * 6.2f)));
                int col = Crystal[k];
                if (k >= 2 && (x + y + seed % 3) % 9 == 0) col = Spectrum[((x - y) / 3 % 7 + 7) % 7];
                bool rim = (y > 0 && src[(y - 1) * w + x].a == 0) || (x > 0 && src[y * w + x - 1].a == 0);
                if (rim && k >= 2) col = 0xFFFFFF;
                o[i] = Rgb(col, c.a);
            }
            return o;
        }
        #endregion
    }
}
