using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.52: pixel art for the transmutation arcana (ExpansionWave4), drawn in code like AlchemyArt:
    //   - Stone Fist: a stone forearm and fist with an alchemist's glowing mark, emerging from the floor in frames;
    //   - The Red Lion: a lion of fire running (four frames, its flames flickering differently each) and leaping;
    //   - Conjunction: a braided beam of two (or three) element strands twisting around a glowing seam;
    //   - Tria Prima: salt, sulphur and mercury as small orbs.
    internal static class TransmuteArt
    {
        #region pure (no Unity objects: tools/transmute_preview.ps1 renders these to PNG)
        // ramps: deep, dark, mid, light, core
        internal static readonly int[] StoneRamp = { 0x2A2420, 0x4E443A, 0x766A5A, 0xA09482, 0xCCC2B0 };
        internal static readonly int[] FlameRamp = { 0x5A1408, 0xB8300C, 0xF0701A, 0xFFB43A, 0xFFF0A0 };
        internal static readonly int[] GoldRamp = { 0x6A4410, 0xB07818, 0xF0B830, 0xFFE070, 0xFFF6C0 };
        internal static readonly int[] SaltRamp = { 0x4A5868, 0x8898A8, 0xC4D0DC, 0xEAF2FA, 0xFFFFFF };
        internal static readonly int[] MercuryRamp = { 0x34384A, 0x646A7E, 0x9AA0B4, 0xCCD2E2, 0xF6F8FF };
        internal static readonly int[] SulphurRamp = { 0x6A4A08, 0xC08A10, 0xF4C82A, 0xFFE878, 0xFFFAD0 };
        internal static readonly int[] RuneRamp = { 0x7A1626, 0xD0303C, 0xFF8C7A, 0xFFE4DA, 0xFFFFFF };

        static Color32 Rgb(int v) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255); }
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static int Bayer(int x, int y) { return Bayer4[(y & 3) * 4 + (x & 3)]; }

        static bool In(bool[] m, int W, int H, int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && m[y * W + x]; }

        // Distance (in pixels, 4-way) from each inside pixel to the outside, capped.
        static int[] EdgeDistance(bool[] m, int W, int H, int cap)
        {
            int[] d = new int[W * H];
            for (int i = 0; i < d.Length; i++) d[i] = m[i] ? cap : -1;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                if (m[y * W + x] && (!In(m, W, H, x - 1, y) || !In(m, W, H, x + 1, y) || !In(m, W, H, x, y - 1) || !In(m, W, H, x, y + 1))) d[y * W + x] = 0;
            for (int pass = 1; pass < cap; pass++)
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (d[i] <= pass) continue;
                    bool next = (x > 0 && d[i - 1] == pass - 1) || (x < W - 1 && d[i + 1] == pass - 1) || (y > 0 && d[i - W] == pass - 1) || (y < H - 1 && d[i + W] == pass - 1);
                    if (next) d[i] = pass;
                }
            return d;
        }

        static void Line(Color32[] px, int W, int H, float x0, float y0, float x1, float y1, Color32 c, bool[] onlyIn)
        {
            int steps = (int)Math.Ceiling(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) * 2) + 1;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = (int)Math.Round(x0 + (x1 - x0) * t), y = (int)Math.Round(y0 + (y1 - y0) * t);
                if (x < 0 || y < 0 || x >= W || y >= H) continue;
                if (onlyIn != null && !onlyIn[y * W + x]) continue;
                px[y * W + x] = c;
            }
        }

        // ---------- Aurum Fist (bottom row first, y up) ----------
        // v2.4.53: a fist of gold (was stone: Earth already has stone): polished metal, each knuckle a plate, the fingers
        // grooved, a thumb with a nail glint, an engraved cuff set with a ruby, a transmutation circle engraved on the back
        // of the hand round the philosopher's stone, rising out of a heap of gold nuggets.
        internal const int FistW = 36, FistH = 50, FistRiseFrames = 8, FistGlintFrames = 6;
        internal static readonly int[] AurumRamp = { 0x3A2008, 0x7A4A10, 0xB07818, 0xE0A830, 0xFFD860, 0xFFF0A8, 0xFFFFFF }; // outline .. specular

        static readonly float[][] Knuckles = { new[] { 9.6f, 43.8f }, new[] { 15.2f, 44.8f }, new[] { 20.8f, 44.8f }, new[] { 26.4f, 43.8f } };

        static float ArmHalf(float y) { return 6.6f + (22f - y) / 19f * 1.2f; }

        // 0 nothing, 1 hand and arm, 2 cuff, 3 nuggets
        static int FistPart(float x, float y)
        {
            foreach (float[] k in Knuckles) if (Sq((x - k[0]) / 3.3f) + Sq((y - k[1]) / 2.7f) <= 1f) return 1; // broad, flat knuckles
            float qx = Math.Abs(x - 18f) - 8.2f, qy = Math.Abs(y - 37f) - 3.6f, ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
            if (Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) <= 3f) return 1; // a squarer, heavier grip
            if (Sq((x - 5.8f) / 5.2f) + Sq((y - 34.2f) / 6.2f) <= 1f) return 1; // the thumb's base (v2.4.54: bigger)
            if (Seg(x, y, 5.6f, 33.5f, 10.4f, 40.6f, 2.7f)) return 1; // the thumb, folded up across the index finger
            if (y > 28.5f && y <= 32f && Math.Abs(x - 18f) <= 6.8f) return 1; // the wrist
            if (y >= 20.5f && y <= 28.5f && x >= 8.5f && x <= 27.5f && !((y < 21.5f || y > 27.5f) && (x < 9.5f || x > 26.5f))) return 2;
            if (y >= 2.5f && y < 21f && Math.Abs(x - 18f) <= ArmHalf(y)) return 1;
            float[][] nug = { new[] { 8f, 2f, 2.8f }, new[] { 13f, 1.6f, 2.6f }, new[] { 18f, 2.4f, 3.2f }, new[] { 23f, 1.6f, 2.6f }, new[] { 28f, 2f, 2.8f }, new[] { 4.5f, 1f, 1.8f }, new[] { 31.5f, 1f, 1.8f } };
            foreach (float[] n in nug) if (Sq(x - n[0]) + Sq(y - n[1]) <= n[2] * n[2]) return 3;
            return 0;
        }

        internal static Color32[] Fist() { return GoldFist(-100f); }

        // The fist; glint = where a diagonal shine crosses it (off the fist for none).
        internal static Color32[] GoldFist(float glint)
        {
            int W = FistW, H = FistH;
            int[] part = new int[W * H];
            bool[] m = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { part[y * W + x] = FistPart(x + 0.5f, y + 0.5f); m[y * W + x] = part[y * W + x] != 0; }
            int[] d = EdgeDistance(m, W, H, 5);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (!m[i]) { px[i] = Clear; continue; }
                    if (d[i] == 0) { px[i] = Rgb(AurumRamp[0]); continue; }
                    float L = 0.3f + 0.1f * Math.Min(d[i], 4);
                    if (!In(m, W, H, x - 2, y + 2)) L += 0.32f;
                    if (!In(m, W, H, x + 2, y - 2)) L -= 0.28f;
                    if (!In(m, W, H, x + 3, y - 3)) L -= 0.08f;
                    if (part[i] == 2) L -= 0.08f;
                    L += (Bayer(x, y) / 16f - 0.5f) * 0.12f;
                    int tone = L < 0.3f ? 1 : L < 0.48f ? 2 : L < 0.66f ? 3 : L < 0.84f ? 4 : 5;
                    if (part[i] == 1 && y < 21.5f && y > 4 && Math.Abs(x + 0.5f - (18f - ArmHalf(y) + 2.4f)) < 0.6f) tone = 6; // the arm's shine
                    float g = (x + 0.5f) + (y + 0.5f) * 0.6f - glint;
                    if (part[i] != 3 && Math.Abs(g) < 1.1f) tone = 6; else if (part[i] != 3 && Math.Abs(g) < 2.3f) tone = Math.Max(tone, 5);
                    px[i] = Rgb(AurumRamp[tone]);
                }
            Color32 engrave = Rgb(AurumRamp[1]), dim = Rgb(AurumRamp[2]);
            foreach (float gx in new[] { 12.4f, 18f, 23.6f }) Line(px, W, H, gx, 40f, gx, 47.6f, engrave, m);   // between the fingers
            Line(px, W, H, 8f, 40.5f, 28.5f, 40.5f, dim, m);                                                            // the finger joints
            Line(px, W, H, 8.4f, 31.2f, 12.6f, 37.8f, engrave, m);                                                 // where the thumb meets the hand
            Line(px, W, H, 3.6f, 31f, 7.6f, 38.6f, dim, m);                                                        // the thumb's knuckle line
            for (int y = 39; y <= 42; y++) for (int x = 9; x <= 12; x++) { float dd = Sq(x + 0.5f - 10.6f) + Sq(y + 0.5f - 40.6f); if (dd <= 2.2f && m[y * W + x]) px[y * W + x] = Rgb(dd < 0.8f ? AurumRamp[6] : AurumRamp[5]); } // the thumbnail
            foreach (float[] k in Knuckles) { int kx = (int)(k[0] - 1.2f), ky = (int)(k[1] + 1.4f); if (In(m, W, H, kx, ky)) px[ky * W + kx] = Rgb(AurumRamp[6]); }

            // the engraved circle on the back of the hand, the philosopher's stone at its heart
            for (int y = 29; y < 42; y++) for (int x = 11; x < 26; x++)
            {
                float dd = (float)Math.Sqrt(Sq(x + 0.5f - 18.3f) + Sq(y + 0.5f - 35.4f));
                if (Math.Abs(dd - 4.3f) < 0.55f && m[y * W + x]) px[y * W + x] = engrave;
                if (dd <= 1.8f) px[y * W + x] = Rgb(dd < 0.8f ? RuneRamp[2] : RuneRamp[1]);
            }
            px[35 * W + 17] = Rgb(RuneRamp[4]);
            for (int k = 0; k < 3; k++) { float a = (float)(Math.PI / 2 + k * 2 * Math.PI / 3); Line(px, W, H, 18.3f + 4.3f * (float)Math.Cos(a), 35.4f + 4.3f * (float)Math.Sin(a), 18.3f + 4.3f * (float)Math.Cos(a + 2 * Math.PI / 3), 35.4f + 4.3f * (float)Math.Sin(a + 2 * Math.PI / 3), engrave, m); }
            // the cuff: an engraved band of runes, a ruby in its middle
            for (int x = 10; x <= 26; x++) { if (x % 3 == 0) { px[24 * W + x] = engrave; px[25 * W + x] = engrave; } else if (x % 3 == 1) px[26 * W + x] = engrave; }
            for (int y = 22; y <= 27; y++) for (int x = 15; x <= 21; x++) { float dd = (float)Math.Sqrt(Sq(x + 0.5f - 18.5f) + Sq(y + 0.5f - 24.6f)); if (dd <= 1.9f) px[y * W + x] = Rgb(dd < 0.9f ? RuneRamp[2] : RuneRamp[1]); }
            px[25 * W + 17] = Rgb(RuneRamp[4]);
            // sparkles on the nuggets
            foreach (int[] s in new[] { new[] { 7, 3 }, new[] { 17, 4 }, new[] { 27, 3 } }) if (m[s[1] * W + s[0]]) px[s[1] * W + s[0]] = Rgb(AurumRamp[6]);
            return px;
        }

        // n frames of the fist rising out of its heap (frame k shows its top (k+1)/n), side by side, bottom anchored.
        internal static Color32[] FistRise(int n)
        {
            Color32[] full = Fist();
            int W = FistW, H = FistH;
            Color32[] strip = new Color32[W * n * H];
            for (int k = 0; k < n; k++)
            {
                int show = Math.Max(3, (int)Math.Round(H * (k + 1) / (float)n));
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int srcY = y + (H - show);
                        Color32 c = y < show && srcY < H ? full[srcY * W + x] : Clear;
                        if (y < 2 && c.a > 0 && k < n - 1) c = Rgb(AurumRamp[(x + k) % 2 == 0 ? 5 : 4]); // molten gold where it breaks the floor
                        strip[y * W * n + k * W + x] = c;
                    }
            }
            return strip;
        }

        // The standing fist with a shine sweeping across it.
        internal static Color32[] FistGlint(int n)
        {
            int W = FistW, H = FistH;
            Color32[] strip = new Color32[W * n * H];
            for (int k = 0; k < n; k++)
            {
                Color32[] fr = GoldFist(6f + k * 9f);
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) strip[y * W * n + k * W + x] = fr[y * W + x];
            }
            return strip;
        }

        // ---------- Grabbing hands (v2.4.57, bottom row first, y up) ----------
        // The Aurum Fist's grabbers: an open gold hand rising out of the floor, palm toward you and fingers spread like a
        // claw, then the fingers curl in and close round what it holds. Two layers: the whole hand (drawn behind the
        // enemy) and the curled fingers alone (drawn in front of it, so they wrap round it).
        internal const int HandRiseFrames = 5, HandGripFrames = 4, HandFrames = HandRiseFrames + HandGripFrames;
        static readonly float[] FingerX = { 11.2f, 15.8f, 20.4f, 25f }, FingerA = { -22f, -7f, 7f, 21f }, FingerL = { 10.4f, 12.4f, 11.8f, 9.4f };

        // 0 none, 1 palm and arm, 2 cuff, 3 nuggets, 4 finger, 5 a finger curled over the palm (the front layer)
        static int HandPart(float x, float y, float curl)
        {
            const float Deg = (float)Math.PI / 180f;
            for (int i = 0; i < 4; i++)
            {
                float side = FingerA[i] < 0f ? 1f : -1f; // the left fingers curl clockwise, toward the middle
                float a0 = FingerA[i] * (1f - 0.55f * curl) * Deg, a1 = a0 + side * curl * 150f * Deg;
                float bx = FingerX[i], by = 39.2f, l1 = FingerL[i] * 0.55f, l2 = FingerL[i] * 0.5f;
                float jx = bx + (float)Math.Sin(a0) * l1, jy = by + (float)Math.Cos(a0) * l1;
                float tx = jx + (float)Math.Sin(a1) * l2, ty = jy + (float)Math.Cos(a1) * l2;
                if (Seg(x, y, jx, jy, tx, ty, 2.2f)) return curl > 0.45f ? 5 : 4;
                if (Seg(x, y, bx, by - 1.5f, jx, jy, 2.45f)) return 4;
            }
            {
                float a0 = (-64f + 30f * curl) * Deg, a1 = a0 + curl * 115f * Deg;
                float bx = 9.6f, by = 33.6f, jx = bx + (float)Math.Sin(a0) * 5.6f, jy = by + (float)Math.Cos(a0) * 5.6f;
                float tx = jx + (float)Math.Sin(a1) * 4.6f, ty = jy + (float)Math.Cos(a1) * 4.6f;
                if (Seg(x, y, jx, jy, tx, ty, 2.05f)) return curl > 0.45f ? 5 : 4;
                if (Seg(x, y, bx, by, jx, jy, 2.5f)) return 4;
            }
            float qx = Math.Abs(x - 18f) - 7.2f, qy = Math.Abs(y - 34.6f) - 3.6f, ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
            if (Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) <= 2.8f) return 1; // the palm
            if (y > 28.5f && y <= 31f && Math.Abs(x - 18f) <= 6.8f) return 1;                   // the wrist
            if (y >= 20.5f && y <= 28.5f && x >= 8.5f && x <= 27.5f && !((y < 21.5f || y > 27.5f) && (x < 9.5f || x > 26.5f))) return 2;
            if (y >= 2.5f && y < 21f && Math.Abs(x - 18f) <= ArmHalf(y)) return 1;
            float[][] nug = { new[] { 8f, 2f, 2.8f }, new[] { 13f, 1.6f, 2.6f }, new[] { 18f, 2.4f, 3.2f }, new[] { 23f, 1.6f, 2.6f }, new[] { 28f, 2f, 2.8f }, new[] { 4.5f, 1f, 1.8f }, new[] { 31.5f, 1f, 1.8f } };
            foreach (float[] n in nug) if (Sq(x - n[0]) + Sq(y - n[1]) <= n[2] * n[2]) return 3;
            return 0;
        }

        // The hand at a curl (0 open .. 1 closed); front = only the fingers curled over the palm.
        internal static Color32[] GoldHand(float curl, bool front)
        {
            int W = FistW, H = FistH;
            int[] part = new int[W * H];
            bool[] m = new bool[W * H], fing = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; part[i] = HandPart(x + 0.5f, y + 0.5f, curl); m[i] = part[i] != 0; fing[i] = part[i] >= 4; }
            int[] d = EdgeDistance(m, W, H, 5);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (!m[i] || (front && part[i] != 5)) { px[i] = Clear; continue; }
                    if (d[i] == 0) { px[i] = Rgb(AurumRamp[0]); continue; }
                    // a finger lying over the palm: a dark fold where it leaves it
                    if (fing[i] && (!In(fing, W, H, x, y - 1) || !In(fing, W, H, x - 1, y) || !In(fing, W, H, x + 1, y)) && part[i] == 5) { px[i] = Rgb(AurumRamp[1]); continue; }
                    if (part[i] == 1 && (In(fing, W, H, x, y + 1) || In(fing, W, H, x - 1, y + 1)) && curl > 0.2f) { px[i] = Rgb(AurumRamp[1]); continue; } // the shadow the fingers cast
                    float L = 0.3f + 0.1f * Math.Min(d[i], 4);
                    if (!In(m, W, H, x - 2, y + 2)) L += 0.32f;
                    if (!In(m, W, H, x + 2, y - 2)) L -= 0.28f;
                    if (part[i] == 2) L -= 0.08f;
                    if (part[i] == 1 && y > 30) L -= 0.1f; // the cupped palm sits a little in shade
                    L += (Bayer(x, y) / 16f - 0.5f) * 0.12f;
                    int tone = L < 0.3f ? 1 : L < 0.48f ? 2 : L < 0.66f ? 3 : L < 0.84f ? 4 : 5;
                    if (part[i] == 1 && y < 21.5f && y > 4 && Math.Abs(x + 0.5f - (18f - ArmHalf(y) + 2.4f)) < 0.6f) tone = 6;
                    px[i] = Rgb(AurumRamp[tone]);
                }
            if (!front)
            {
                Color32 engrave = Rgb(AurumRamp[1]);
                // the palm's engraved circle and the philosopher's stone (hidden as the fingers close over it)
                for (int y = 29; y < 41; y++) for (int x = 12; x < 25; x++)
                {
                    int i = y * W + x;
                    if (part[i] != 1) continue;
                    float dd = (float)Math.Sqrt(Sq(x + 0.5f - 18f) + Sq(y + 0.5f - 34.4f));
                    if (Math.Abs(dd - 3.6f) < 0.5f) px[i] = engrave;
                    if (dd <= 1.6f) px[i] = Rgb(dd < 0.7f ? RuneRamp[3] : RuneRamp[1]);
                }
                for (int x = 10; x <= 26; x++) { if (x % 3 == 0) { px[24 * W + x] = engrave; px[25 * W + x] = engrave; } else if (x % 3 == 1) px[26 * W + x] = engrave; } // the cuff's runes
                for (int y = 22; y <= 27; y++) for (int x = 15; x <= 21; x++) { float dd = (float)Math.Sqrt(Sq(x + 0.5f - 18.5f) + Sq(y + 0.5f - 24.6f)); if (dd <= 1.9f) px[y * W + x] = Rgb(dd < 0.9f ? RuneRamp[2] : RuneRamp[1]); }
                foreach (int[] s in new[] { new[] { 7, 3 }, new[] { 17, 4 }, new[] { 27, 3 } }) if (m[s[1] * W + s[0]]) px[s[1] * W + s[0]] = Rgb(AurumRamp[6]);
            }
            // a glint on each fingertip
            for (int i = 0; i < W * H; i++) if (fing[i] && px[i].a > 0 && !In(fing, W, H, i % W, i / W + 1) && !In(fing, W, H, i % W - 1, i / W + 1) && d[i] > 0 && Hash(i % W, i / W, 3) % 3 == 0) px[i] = Rgb(AurumRamp[6]);
            return px;
        }

        // HandFrames side by side: rising open (cropped like the fist), then the fingers closing.
        internal static Color32[] HandStrip(bool front)
        {
            int W = FistW, H = FistH, n = HandFrames;
            Color32[] open = GoldHand(0f, front);
            Color32[] strip = new Color32[W * n * H];
            for (int k = 0; k < n; k++)
            {
                Color32[] fr = k < HandRiseFrames ? open : GoldHand((k - HandRiseFrames + 1) / (float)HandGripFrames, front);
                int show = k < HandRiseFrames ? Math.Max(3, (int)Math.Round(H * (k + 1) / (float)HandRiseFrames)) : H;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int srcY = y + (H - show);
                        Color32 c = y < show && srcY < H ? fr[srcY * W + x] : Clear;
                        if (!front && y < 2 && c.a > 0 && k < HandRiseFrames - 1) c = Rgb(AurumRamp[(x + k) % 2 == 0 ? 5 : 4]); // molten gold where it breaks the floor
                        strip[y * W * n + k * W + x] = c;
                    }
            }
            return strip;
        }

        // ---------- The Red Lion (bottom row first; drawn facing right) ----------
        internal const int LionW = 30, LionH = 20, LionFrames = 5; // 4 running, 1 leaping

        static float Sq(float v) { return v * v; }

        // design space: y down from the top. The three layers: body (with legs and tail), mane, face.
        static bool LionHead(float x, float y)
        {
            if (Sq((x - 25.4f) / 3.4f) + Sq((y - 8.8f) / 3f) <= 1f) return true;
            return x >= 27.2f && x <= 29.9f && y >= 8.9f && y <= 11.6f;                   // muzzle
        }

        static bool LionMane(float x, float y, int f)
        {
            float cx = 22.2f, cy = 8f, rx = 5.4f, ry = 6.2f;
            float e = Sq((x - cx) / rx) + Sq((y - cy) / ry);
            if (e <= 1f) return true;
            // flames radiating out of the mane (behind, over the top, to the front of the brow), flickering per frame
            double a = Math.Atan2(y - cy, x - cx) * 180 / Math.PI; // 0 = front, -90 = up
            if (a > 40 && a < 150) return false;                    // not under the chin / into the chest
            int bucket = (int)Math.Floor((a + 180) / 18);
            float len = 0.35f + (Hash(bucket, f, 13) % 4) * 0.22f;
            return e <= Sq(1f + len) && Math.Abs((a + 180) - (bucket * 18 + 9)) < 5.5;
        }

        static bool LionInside(float x, float y, int f)
        {
            if (Sq((x - 13f) / 8.5f) + Sq((y - 11.2f) / 3.3f) <= 1f) return true;         // body
            if (Sq((x - 19f) / 4.2f) + Sq((y - 11f) / 3.6f) <= 1f) return true;           // chest
            // legs: thick lines from shoulder / hip to the paws
            double ph = f * Math.PI / 2;
            float s1 = (float)(2.6 * Math.Sin(ph)), s2 = (float)(2.6 * Math.Sin(ph + Math.PI / 2));
            float[][] legs = f == 4
                ? new[] { new[] { 20f, 13f, 25.5f, 15.5f }, new[] { 18.5f, 13f, 23.5f, 16.5f }, new[] { 8f, 13f, 2.5f, 15.5f }, new[] { 6.5f, 13f, 1.5f, 14.5f } }
                : new[] { new[] { 20f, 13f, 20f + s1, 18.8f }, new[] { 18.5f, 13f, 18.5f - s1 * 0.8f, 18.8f }, new[] { 8f, 13f, 8f - s2, 18.8f }, new[] { 6.5f, 13f, 6.5f + s2 * 0.8f, 18.8f } };
            foreach (float[] l in legs)
            {
                float dx = l[2] - l[0], dy = l[3] - l[1], len2 = dx * dx + dy * dy;
                float t = Math.Max(0f, Math.Min(1f, ((x - l[0]) * dx + (y - l[1]) * dy) / len2));
                if (Sq(x - (l[0] + dx * t)) + Sq(y - (l[1] + dy * t)) <= 1.15f) return true;
            }
            // the tail, a curve ending in a flame tuft
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f, u = 1f - t;
                float tx = u * u * 5f + 2 * u * t * 0f + t * t * 1f, ty = u * u * 10f + 2 * u * t * 11f + t * t * 4f;
                if (Sq(x - tx) + Sq(y - ty) <= 0.7f) return true;
            }
            if (Sq(x - 1f) + Sq(y - 3.4f) <= 3f) return true;
            return false;
        }

        // the mane: deep crimson to orange (darker than the body, so the face stands out)
        static readonly int[] ManeRamp = { 0x4A0C06, 0xA82A0A, 0xE0581A, 0xF89030, 0xFFC050 };
        // the face: bright, white-hot at the muzzle
        static readonly int[] FaceRamp = { 0x5A1408, 0xF0901A, 0xFFC848, 0xFFE890, 0xFFFAE0 };

        internal static Color32[] LionFrame(int f)
        {
            int W = LionW, H = LionH;
            bool[] body = new bool[W * H], mane = new bool[W * H], head = new bool[W * H]; // y up
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x + 0.5f, dy = (H - 1 - y) + 0.5f;
                    head[y * W + x] = LionHead(dx, dy);
                    mane[y * W + x] = !head[y * W + x] && LionMane(dx, dy, f);
                    body[y * W + x] = LionInside(dx, dy, f);
                }
            // flames licking up along the back, different each frame
            for (int x = 6; x < 18; x++)
            {
                int top = -1;
                for (int y = H - 1; y >= 0; y--) if (body[y * W + x]) { top = y; break; }
                if (top < 0) continue;
                int t = (int)(Hash(x, f, 11) % 3u);
                for (int k = 1; k <= t && top + k < H; k++) body[(top + k) * W + x] = true;
            }
            int[] db = EdgeDistance(body, W, H, 3), dm = EdgeDistance(mane, W, H, 4), dh = EdgeDistance(head, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++)
            {
                if (head[i]) px[i] = Rgb(FaceRamp[dh[i] == 0 ? 0 : Math.Min(4, dh[i] + 1 + ((i % W) >= 27 ? 1 : 0))]); // the muzzle hottest
                else if (mane[i]) px[i] = Rgb(ManeRamp[Math.Min(4, dm[i] + ((Hash(i, f, 5) % 7) == 0 ? 1 : 0))]);
                else if (body[i]) px[i] = Rgb(FlameRamp[Math.Min(3, db[i] + ((Hash(i, f, 9) % 9) == 0 ? 1 : 0))]);
                else px[i] = Clear;
            }
            foreach (int[] e in new[] { new[] { 26, 7 }, new[] { 27, 7 } }) { int y = H - 1 - e[1]; if (head[y * W + e[0]]) px[y * W + e[0]] = Rgb(0x3A0804); } // the eye, narrowed
            for (int x = 27; x <= 29; x++) { int y = H - 1 - 11; if (head[y * W + x]) px[y * W + x] = Rgb(FaceRamp[0]); } // the mouth
            { int y = H - 1 - 9; if (head[y * W + 29]) px[y * W + 29] = Rgb(FaceRamp[0]); }                                       // the nose
            return px;
        }

        internal static Color32[] LionStrip()
        {
            int W = LionW, H = LionH, n = LionFrames;
            Color32[] strip = new Color32[W * n * H];
            for (int f = 0; f < n; f++)
            {
                Color32[] fr = LionFrame(f);
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) strip[y * W * n + f * W + x] = fr[y * W + x];
            }
            return strip;
        }

        // ---------- Conjunction (bottom row first) ----------
        internal const int BraidH = 15, BraidFrames = 6;

        // A braid L pixels long: the strands twist around a glowing seam where they meet; frames turn the twist.
        internal static Color32[] BraidStrip(int L, int[][] ramps)
        {
            int H = BraidH, n = BraidFrames, s = ramps.Length;
            Color32[] strip = new Color32[L * n * H];
            int[] seam = new int[3];
            for (int ch = 0; ch < 3; ch++) { int sum = 0; foreach (int[] r in ramps) sum += (r[4] >> (16 - 8 * ch)) & 255; seam[ch] = sum / s; }
            for (int f = 0; f < n; f++)
            {
                double phase = 2 * Math.PI * f / n;
                for (int x = 0; x < L; x++)
                {
                    float fade = Math.Min(1f, x / 4f);
                    int sy = H / 2;
                    if ((x + f) % 2 == 0) strip[sy * L * n + f * L + x] = new Color32((byte)seam[0], (byte)seam[1], (byte)seam[2], (byte)(170 * fade));
                    // back strands first, then front ones
                    for (int pass = 0; pass < 2; pass++)
                        for (int k = 0; k < s; k++)
                        {
                            double a = 2 * Math.PI * x / 22.0 + phase + 2 * Math.PI * k / s;
                            bool front = Math.Cos(a) > 0;
                            if (front != (pass == 1)) continue;
                            float amp = 4.2f * fade;
                            int yc = (int)Math.Round(H / 2 + amp * Math.Sin(a));
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                int y = yc + dy;
                                if (y < 0 || y >= H) continue;
                                int tone = dy == 0 ? (front ? 4 : 3) : (front ? 2 : 1);
                                strip[y * L * n + f * L + x] = Rgb(ramps[k][tone]);
                            }
                        }
                }
            }
            return strip;
        }

        // ---------- The Two Dragons (bottom row first; heads face right) ----------
        // v2.4.53: alchemy's two dragons, Solve (white-silver) and Coagula (crimson, gold eyes and spines).
        internal static readonly int[] AlbedoRamp = { 0x3E4458, 0x7E88A2, 0xBCC6DA, 0xE8EEF8, 0xFFFFFF };
        internal static readonly int[] CrimsonRamp = { 0x4A0812, 0x961A28, 0xD8383A, 0xFF7A5A, 0xFFD2B0 };
        internal const int HeadW = 20, HeadH = 14;

        static bool Seg(float x, float y, float x0, float y0, float x1, float y1, float r)
        {
            float dx = x1 - x0, dy = y1 - y0, t = Math.Max(0f, Math.Min(1f, ((x - x0) * dx + (y - y0) * dy) / (dx * dx + dy * dy)));
            return Sq(x - (x0 + dx * t)) + Sq(y - (y0 + dy * t)) <= r * r;
        }

        static bool HeadInside(float x, float y) // design space: y down
        {
            if (Sq((x - 6.5f) / 4.6f) + Sq((y - 6.6f) / 4.1f) <= 1f) return true;               // skull
            if (x >= 9f && x <= 18.6f && y >= 4.7f + (x - 9f) * 0.13f && y <= 8.1f) return true; // upper snout, tapering
            if (x >= 9f && x <= 16.2f && y >= 9.3f && y <= 10.9f - Math.Max(0f, x - 14.5f) * 0.6f) return true; // lower jaw (the mouth open)
            if (x >= 7.5f && x <= 10.5f && y >= 7.5f && y <= 10.9f) return true;                 // the hinge
            if (Seg(x, y, 5.4f, 3.2f, 0.8f, 0.6f, 1.05f) || Seg(x, y, 7.8f, 2.8f, 4.2f, 0.4f, 0.9f)) return true; // horns, swept back
            for (int i = 0; i < 3; i++) if (Seg(x, y, 2.6f, 5.6f + i * 2f, 0.4f, 6.4f + i * 2.2f, 0.75f)) return true; // the neck frill
            return false;
        }

        internal static Color32[] DragonHead(int[] ramp, int eye)
        {
            int W = HeadW, H = HeadH;
            bool[] m = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) m[y * W + x] = HeadInside(x + 0.5f, (H - 1 - y) + 0.5f);
            int[] d = EdgeDistance(m, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (!m[i]) { px[i] = Clear; continue; }
                    int tone = d[i] == 0 ? 0 : !In(m, W, H, x - 1, y + 2) ? 4 : Math.Min(3, d[i] + 1);
                    px[i] = Rgb(ramp[tone]);
                }
            Func<int, int, int> at = (x, yd) => (H - 1 - yd) * W + x;
            for (int x = 8; x <= 10; x++) px[at(x, 4)] = Rgb(ramp[0]);                       // the brow
            px[at(9, 5)] = Rgb(eye); px[at(10, 5)] = Rgb(eye); px[at(10, 6)] = Rgb(ramp[0]); // the eye
            px[at(17, 5)] = Rgb(ramp[0]);                                                     // a nostril
            foreach (int x in new[] { 11, 13, 15, 17 }) if (m[at(x, 8)]) px[at(x, 8)] = Rgb(0xFFFFFF); // upper fangs
            foreach (int x in new[] { 12, 14 }) if (m[at(x, 9)]) px[at(x, 9)] = Rgb(0xFFFFFF);         // lower fangs
            return px;
        }
        // A body section, seen from the side (v2.4.56: the Aqua Dragon's teardrop segments read as beads): a scaled
        // cylinder with belly plates underneath and a dorsal spine on top, soft-shaded like the game's dragons (no dark
        // outline). Turned along the body's curve, the sections bend like a dragon's body.
        internal const int SegW = 14, SegH = 12;
        internal static Color32[] DragonSegment(int[] ramp, int spine)
        {
            int W = SegW, H = SegH;
            bool[] body = new bool[W * H], fin = new bool[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float cx = x + 0.5f, cy = y + 0.5f;
                    float qx = Math.Abs(cx - 7f) - 4f, qy = Math.Abs(cy - 5f) - 0.6f, ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
                    body[y * W + x] = Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) <= 3f;            // a capsule
                    fin[y * W + x] = !body[y * W + x] && cy >= 7.5f && Math.Abs(cx - 7.5f) <= (11.8f - cy) * 0.9f;    // the dorsal spine
                }
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (fin[i]) { px[i] = Rgb(y >= H - 2 ? 0xFFFFFF : spine); continue; }
                    if (!body[i]) { px[i] = Clear; continue; }
                    bool top = !In(body, W, H, x, y + 1) || !In(body, W, H, x, y + 2), bottom = !In(body, W, H, x, y - 1);
                    int tone = bottom ? 1 : top ? 4 : y <= 3 ? 3 : 2;                    // lit from above, the belly paler
                    if (y <= 3 && !bottom && x % 3 == 0) tone = 2;                        // belly plates
                    if (y >= 5 && y <= 6 && (x + y) % 3 == 0 && !top) tone = 1;          // scales
                    if ((x == 0 || x == W - 1) && tone > 2) tone = 2;
                    px[i] = Rgb(ramp[tone]);
                }
            return px;
        }
        // ---------- the gilded wave (v2.4.56) ----------
        static Color32[] Shade(bool[] m, int W, int H, int[] ramp)
        {
            int[] d = EdgeDistance(m, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (!m[i]) { px[i] = Clear; continue; }
                int tone = d[i] == 0 ? 1 : !In(m, W, H, x - 1, y + 1) ? 4 : !In(m, W, H, x + 1, y - 1) ? 2 : 3;
                px[i] = Rgb(ramp[tone]);
            }
            return px;
        }

        // Auric Cleaver (v2.4.57: 24x24, was 13): a crescent blade of polished gold, a bright cutting edge on the outer
        // curve, an engraved fuller along it and a ruby set at the grip in the middle of its back.
        internal const int BladeS = 24;
        internal static Color32[] Blade()
        {
            int S = BladeS; bool[] m = new bool[S * S];
            const float cx = 12f, cy = 12f, R = 11f, ix = 15.6f, iy = 15f, IR = 9.4f;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float a = Sq(x + 0.5f - cx) + Sq(y + 0.5f - cy), b = Sq(x + 0.5f - ix) + Sq(y + 0.5f - iy);
                m[y * S + x] = a <= R * R && b > IR * IR;
            }
            int[] d = EdgeDistance(m, S, S, 4);
            Color32[] px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                int i = y * S + x;
                if (!m[i]) { px[i] = Clear; continue; }
                float outer = R - (float)Math.Sqrt(Sq(x + 0.5f - cx) + Sq(y + 0.5f - cy)), inner = (float)Math.Sqrt(Sq(x + 0.5f - ix) + Sq(y + 0.5f - iy)) - IR;
                int tone;
                if (outer < 1f) tone = 6;                        // the cutting edge
                else if (outer < 2f) tone = 5;
                else if (inner < 1f) tone = 1;                   // the blade's back, in shade
                else if (Math.Abs(outer - inner) < 0.7f) tone = 2; // the fuller, engraved down the middle
                else tone = (x + 0.5f) + (S - y) * 0.3f < 13f ? 4 : 3;
                if (d[i] == 0 && outer >= 1f) tone = 0;
                if (tone == 3 && Bayer(x, y) > 12) tone = 4;
                px[i] = Rgb(AurumRamp[tone]);
            }
            // the ruby at the back's middle
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float dd = Sq(x + 0.5f - 7.2f) + Sq(y + 0.5f - 7.6f); if (dd <= 2.4f && m[y * S + x]) px[y * S + x] = Rgb(dd < 0.8f ? RuneRamp[3] : RuneRamp[1]); }
            return px;
        }

        // Mint Step's coin (20x20): a thick rim, the sun stamped in the middle with rays, lit from the upper left.
        internal const int CoinS = 20;
        internal static Color32[] Coin()
        {
            int S = CoinS; Color32[] px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float dx = x + 0.5f - 10f, dy = y + 0.5f - 10f, dd = (float)Math.Sqrt(dx * dx + dy * dy);
                int i = y * S + x;
                if (dd > 9.6f) { px[i] = Clear; continue; }
                int tone;
                if (dd > 8.8f) tone = 0;
                else if (dd > 7f) tone = dx - dy < -2f ? 5 : dx - dy > 4f ? 2 : 4;   // the rim
                else if (dd > 6.3f) tone = 1;                                        // the rim's inner groove
                else tone = dx - dy < -1f ? 4 : 3;
                double a = Math.Atan2(dy, dx);
                if (dd < 6f && dd > 3.2f && Math.Abs(Math.Sin(a * 4)) > 0.93) tone = tone >= 4 ? 5 : 2; // the rays
                if (dd <= 2.6f) tone = dd < 1.2f ? 6 : 5;                            // the sun
                if (tone == 3 && Bayer(x, y) > 13) tone = 4;
                px[i] = Rgb(AurumRamp[tone]);
            }
            px[14 * S + 6] = Rgb(AurumRamp[6]); px[15 * S + 7] = Rgb(AurumRamp[6]);
            return px;
        }

        // A leaf of gold (7x5), with its vein.
        internal static Color32[] Leaf()
        {
            int W = 7, H = 5; bool[] m = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) m[y * W + x] = Sq((x + 0.5f - 3.5f) / 3.4f) + Sq((y + 0.5f - 2.5f) / 2f) <= 1f;
            Color32[] px = Shade(m, W, H, AurumRamp);
            for (int x = 1; x < 6; x++) px[2 * W + x] = Rgb(AurumRamp[2]);
            return px;
        }

        // A gold ingot (11x7): a trapezoid bar, its top face lit.
        internal static Color32[] Ingot()
        {
            int W = 11, H = 7; bool[] m = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float inset = y * 0.35f; m[y * W + x] = x + 0.5f >= inset && x + 0.5f <= W - inset; }
            Color32[] px = Shade(m, W, H, AurumRamp);
            for (int x = 2; x < 9; x++) px[(H - 2) * W + x] = Rgb(AurumRamp[5]);
            px[(H - 2) * W + 3] = Rgb(AurumRamp[6]);
            for (int x = 0; x < W; x++) if (m[x]) px[x] = Rgb(AurumRamp[1]);
            return px;
        }

        // A bar of the Golden Cage (5x26): a gold pole with rings and a spear tip; frames rise out of the floor.
        internal const int BarW = 5, BarH = 26, BarFrames = 6;
        internal static Color32[] Bar()
        {
            int W = BarW, H = BarH; bool[] m = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                bool pole = x >= 1 && x <= 3 && y < H - 4;
                bool ring = (y == 4 || y == 14) && x >= 0 && x <= 4;
                bool tip = y >= H - 4 && Math.Abs(x + 0.5f - 2.5f) <= (H - y) * 0.45f;
                m[y * W + x] = pole || ring || tip;
            }
            Color32[] px = Shade(m, W, H, AurumRamp);
            for (int y = 2; y < H - 5; y++) if (m[y * W + 1]) px[y * W + 1] = Rgb(AurumRamp[5]);
            return px;
        }
        internal static Color32[] BarRise()
        {
            Color32[] full = Bar(); int W = BarW, H = BarH, n = BarFrames;
            Color32[] strip = new Color32[W * n * H];
            for (int k = 0; k < n; k++)
            {
                int show = Math.Max(2, (int)Math.Round(H * (k + 1) / (float)n));
                for (int y = 0; y < show; y++) for (int x = 0; x < W; x++) strip[y * W * n + k * W + x] = full[(y + H - show) * W + x];
            }
            return strip;
        }

        // The Crucible's pool of molten gold (44x22), bubbling over 4 frames.
        internal const int PoolW = 44, PoolH = 22, PoolFrames = 4;
        internal static Color32[] Pool()
        {
            int W = PoolW, H = PoolH, n = PoolFrames;
            Color32[] strip = new Color32[W * n * H];
            for (int f = 0; f < n; f++)
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float e = Sq((x + 0.5f - 22f) / 21.5f) + Sq((y + 0.5f - 11f) / 10.5f);
                        if (e > 1f) continue;
                        int tone;
                        if (e > 0.86f) tone = 1;
                        else
                        {
                            double wave = Math.Sin(x * 0.45 + f * 1.6) + Math.Cos(y * 0.7 - f * 1.1) + Math.Sin((x + y) * 0.25 + f);
                            tone = wave > 1.6 ? 6 : wave > 0.8 ? 5 : wave > -0.2 ? 4 : wave > -1.2 ? 3 : 2;
                        }
                        if (tone >= 3 && Hash(x, y, f + 21) % 37 == 0) tone = 6; // a bubble catching the light
                        strip[y * W * n + f * W + x] = Rgb(AurumRamp[tone]);
                    }
            return strip;
        }
        // ---------- v2.4.58: Gold Leaf Storm's leaves, the Gemini twins ----------
        // A big gold leaf (14x12) tumbling over 4 frames: face on, turning, edge on, its underside. Serrated edge, a
        // midrib and side veins, lit on its upper half.
        internal const int LeafW = 16, LeafH = 14, LeafFrames = 4;
        internal static Color32[] LeafTumble()
        {
            int W = LeafW, H = LeafH, n = LeafFrames;
            float[] sx = { 1f, 0.62f, 0.22f, 0.7f };
            Color32[] strip = new Color32[W * n * H];
            double ca = Math.Cos(0.55), sa = Math.Sin(0.55);
            for (int f = 0; f < n; f++)
            {
                bool[] m = new bool[W * H]; float[] vv = new float[W * H], uu = new float[W * H];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float dx = x + 0.5f - 8f, dy = y + 0.5f - 7f;
                    float u = (float)(dx * ca + dy * sa), v = (float)(-dx * sa + dy * ca) / sx[f];
                    float w = u > -6.6f && u < 6.6f ? 4.1f * (float)Math.Sqrt(1 - Sq(u / 6.6f)) : -1f;
                    if (w > 0 && ((int)Math.Floor(u * 1.4f + 10) % 2 == 0)) w -= 0.45f;      // serrated
                    bool stem = u <= -5.8f && u >= -7.6f && Math.Abs(v * sx[f]) < 0.6f;
                    int i = y * W + x; m[i] = Math.Abs(v) <= w || stem; vv[i] = v; uu[i] = u;
                }
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (!m[i]) continue;
                    bool edge = !In(m, W, H, x - 1, y) || !In(m, W, H, x + 1, y) || !In(m, W, H, x, y - 1) || !In(m, W, H, x, y + 1);
                    int tone;
                    if (edge) tone = f == 3 ? 1 : 2;
                    else if (Math.Abs(vv[i]) < 0.45f) tone = f == 3 ? 3 : 2;                                   // the midrib
                    else if (Math.Abs(vv[i] - (uu[i] * 0.55f - 1.2f) % 2.2f) < 0.3f && f != 2) tone = 3;      // side veins
                    else tone = (vv[i] > 0) != (f == 3) ? 5 : 4;
                    if (f == 2) tone = Math.Max(2, tone - 1);
                    if (tone == 5 && Hash(x, y, f) % 7 == 0) tone = 6;
                    strip[y * W * n + f * W + x] = Rgb(AurumRamp[tone]);
                }
            }
            return strip;
        }

        // The Gemini twins (24x30): floating hooded agents in the way of the game's own agents (a mantle with points
        // at the shoulders, a tattered hem, a soft glow round them), Castor in gold with a sun mask and rayed halo, Pollux
        // in silver with a moon mask and a crescent. Frames: 2 idle (the hem flutters), 1 casting (an arm thrust out, an
        // orb at the fingers).
        internal const int TwinW = 24, TwinH = 33, TwinFrames = 3;
        internal static readonly int[] SilverRamp7 = { 0x262A38, 0x4A5064, 0x767E94, 0xA6AEC2, 0xD0D6E6, 0xEEF2FA, 0xFFFFFF };

        static int TwinPart(float x, float y, int f)
        {
            // 0 none, 1 robe, 2 hood, 3 face (dark), 4 arm, 5 orb, 6 halo
            float dh = Sq(x - 12f) + Sq(y - 21.5f);
            if (Sq((x - 12f) / 2.5f) + Sq((y - 20.8f) / 2.9f) <= 1f) return 3;                           // the face, in shadow
            if (dh <= 4.8f * 4.8f || (y > 24f && y < 28.6f && Math.Abs(x - 12f) <= (28.6f - y) * 0.9f)) return 2; // a pointed hood
            float hr = Sq((x - 12f) / 5f) + Sq((y - 27.6f) / 1.5f);
            if (hr <= 1f && hr >= 0.45f) return 6;                                                        // the halo, a ring behind the hood
            if (Math.Abs(x - 12f) <= 0.5f && y > 29f && y < 32.5f) return 6;                              // its top ray
            if (f == 2) { if (Seg(x, y, 17f, 15.5f, 21f, 18.5f, 1.5f)) return 4; if (Sq(x - 21.6f) + Sq(y - 19.6f) <= 3.2f) return 5; }
            else if (Seg(x, y, 17.2f, 15f, 18.4f, 9.5f, 1.4f)) return 4;
            if (Seg(x, y, 6.8f, 15f, 5.6f, 9.5f, 1.4f)) return 4;
            if (y >= 13f && y <= 18.5f && Math.Abs(x - 12f) <= 6.2f + (y - 13f) * 0.2f && !(y > 17.5f && Math.Abs(x - 12f) > 5.6f)) return 1;   // the mantle
            if ((Math.Abs(x - 5.2f) + Math.Abs(y - 18.6f) * 0.7f <= 1.6f) || (Math.Abs(x - 18.8f) + Math.Abs(y - 18.6f) * 0.7f <= 1.6f)) return 1; // its points
            float half = 5.2f - (13f - y) * 0.18f;
            int tear = (int)(Hash((int)x, f, 9) % 3);
            if (y >= 3f + tear * 0.8f && y < 13f && Math.Abs(x - 12f) <= half) return 1;                     // the robe, a tattered hem
            return 0;
        }

        internal static Color32[] TwinStrip(bool silver)
        {
            int W = TwinW, H = TwinH, n = TwinFrames;
            int[] R = silver ? SilverRamp7 : AurumRamp;
            Color32[] strip = new Color32[W * n * H];
            for (int f = 0; f < n; f++)
            {
                int[] part = new int[W * H]; bool[] m = new bool[W * H];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; part[i] = TwinPart(x + 0.5f, y + 0.5f, f == 1 ? 1 : f); m[i] = part[i] != 0 && part[i] != 6; }
                int[] d = EdgeDistance(m, W, H, 4);
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, o = y * W * n + f * W + x;
                    if (part[i] == 6) { strip[o] = Rgb(R[silver ? 5 : 6]); continue; }
                    if (!m[i])
                    {
                        // the soft glow round the agent, like the game's
                        if (In(m, W, H, x - 1, y) || In(m, W, H, x + 1, y) || In(m, W, H, x, y - 1) || In(m, W, H, x, y + 1)) { Color32 g = Rgb(R[5]); g.a = 110; strip[o] = g; }
                        continue;
                    }
                    int tone;
                    if (part[i] == 3) tone = 0;
                    else if (part[i] == 5) tone = Sq(x + 0.5f - 21.6f) + Sq(y + 0.5f - 19.6f) < 1.2f ? 6 : 5;
                    else if (d[i] == 0) tone = 1;
                    else
                    {
                        float L = 0.35f + 0.1f * Math.Min(d[i], 3);
                        if (!In(m, W, H, x - 2, y + 2)) L += 0.3f;
                        if (!In(m, W, H, x + 2, y - 2)) L -= 0.25f;
                        if (part[i] == 1 && y < 13 && (x == 9 || x == 14)) L -= 0.2f; // folds
                        L += (Bayer(x, y) / 16f - 0.5f) * 0.1f;
                        tone = L < 0.3f ? 1 : L < 0.48f ? 2 : L < 0.66f ? 3 : L < 0.84f ? 4 : 5;
                    }
                    strip[o] = Rgb(R[tone]);
                }
                // the mask in the hood: a sun (gold) or a crescent moon (silver)
                for (int y = 18; y < 24; y++) for (int x = 9; x < 15; x++)
                {
                    float dx = x + 0.5f - 12f, dy = y + 0.5f - 20.8f;
                    bool mask = silver ? (Sq(dx) + Sq(dy) <= 3.2f && Sq(dx - 0.9f) + Sq(dy - 0.4f) > 2.2f) : Sq(dx) + Sq(dy) <= 2.4f;
                    if (mask) strip[y * W * n + f * W + x] = Rgb(R[Sq(dx + 0.4f) + Sq(dy - 0.4f) < 0.8f ? 6 : 5]);
                }
            }
            return strip;
        }

        // A twin's shot (9x9): a bright core in a soft metal glow.
        internal static Color32[] TwinShot(bool silver)
        {
            int[] R = silver ? SilverRamp7 : AurumRamp;
            Color32[] px = new Color32[81];
            for (int y = 0; y < 9; y++) for (int x = 0; x < 9; x++)
            {
                float dd = (float)Math.Sqrt(Sq(x + 0.5f - 4.5f) + Sq(y + 0.5f - 4.5f));
                if (dd > 4.3f) continue;
                Color32 c = Rgb(dd < 1.3f ? R[6] : dd < 2.3f ? R[5] : dd < 3.3f ? R[4] : R[3]);
                if (dd >= 3.3f) c.a = 150;
                px[y * 9 + x] = c;
            }
            return px;
        }

        // ---------- Tria Prima (7x7 orbs, bottom row first) ----------
        internal static Color32[] Orb(int[] ramp)
        {
            string[] rows = { "..111..", ".12321.", "1234321", "1234431", "1223321", ".11221.", "..111.." }; // top row first
            Color32[] px = new Color32[49];
            for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++) { char ch = rows[6 - y][x]; px[y * 7 + x] = ch == '.' ? Clear : Rgb(ramp[ch - '0']); }
            return px;
        }

        // ---------- v2.4.70: Quicksilver Lance: you as a streak of living mercury ----------
        // A chrome droplet drawn out into a lance (32x12, 4 frames, pointing right): a round head with a mirror highlight,
        // the dark horizon band mercury reflects across its middle, a tapering tail that ripples and sheds droplets.
        internal const int LanceW = 32, LanceH = 16, LanceFrames = 4;
        internal static readonly int[] ChromeRamp = { 0x141824, 0x2C3244, 0x4E566C, 0x7C869E, 0xAEB8CC, 0xDCE4F0, 0xFFFFFF };
        static Color32 Rgba(int v, int a) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, (byte)a); }
        internal static Color32[] MercuryLance(int f)
        {
            int W = LanceW, H = LanceH; Color32[] px = new Color32[W * H];
            double ph = f * Math.PI / 2;
            for (int x = 0; x < W; x++)
            {
                float cx = x + 0.5f;
                float cy = 8f + 0.8f * (float)Math.Sin(cx * 0.45 - ph) * Math.Max(0f, (16f - cx) / 16f); // the tail ripples
                float half;
                if (cx >= 15f) { float u = (cx - 15f) / 16.5f; half = 6.4f * (float)Math.Pow(Math.Max(0.0, 1.0 - Math.Pow(u, 2.4)), 0.62); } // the bulb, drawn to a spear point
                else { float u = cx / 15f; half = 0.7f + 5.7f * (float)Math.Pow(u, 1.5) + 0.45f * (float)Math.Sin(cx * 0.9 + ph) * (1f - u); }   // the tail
                for (int y = 0; y < H; y++)
                {
                    float cy2 = y + 0.5f, v = (cy2 - cy) / Math.Max(0.6f, half);
                    if (Math.Abs(v) > 1f) continue;
                    int t;
                    if (Math.Abs(v) > 0.82f) t = 1;                       // the dark rim
                    else if (v > 0.38f) t = cx > 17f && v > 0.55f ? 6 : 5;              // the sky it reflects, on top
                    else if (v > 0.08f) t = 4;
                    else if (v > -0.22f) t = 1;                            // the horizon band
                    else if (v > -0.55f) t = 3;
                    else t = 2;
                    if (cx < 6f && Bayer(x, y) < (int)((6f - cx) * 2.2f)) t = Math.Max(1, t - 1); // the tail thins out
                    px[y * W + x] = Rgb(ChromeRamp[t]);
                }
            }
            // the head's specular glint
            int gx = 22 + (f % 2), gy = 12;
            px[gy * W + gx] = Rgb(0xFFFFFF); px[gy * W + gx - 1] = Rgb(ChromeRamp[5]); px[(gy - 1) * W + gx + 1] = Rgb(ChromeRamp[5]);
            // droplets shed off the tail, drifting back frame by frame
            for (int d = 0; d < 3; d++)
            {
                int dx = 4 - ((f * 3 + d * 5) % 9), dy = 8 + (d == 1 ? 3 : d == 2 ? -3 : 1);
                if (dx >= 0 && dx < W && dy >= 0 && dy < H) { px[dy * W + dx] = Rgb(ChromeRamp[4]); if (dx + 1 < W) px[dy * W + dx + 1] = Rgb(ChromeRamp[2]); }
            }
            return px;
        }
        internal static Color32[] MercuryLanceStrip() { Color32[][] fr = new Color32[LanceFrames][]; for (int k = 0; k < LanceFrames; k++) fr[k] = MercuryLance(k); return Strip(fr, LanceW, LanceH); }

        // The splash (28x16, 5 frames): the mercury hits, a crown of beads flies out over the floor, then they roll back
        // in and the puddle stands up again as you (the last frame's puddle is small and bright).
        internal const int SplashW = 28, SplashH = 16, SplashFrames = 5;
        internal static Color32[] MercurySplash(int f)
        {
            int W = SplashW, H = SplashH; Color32[] px = new Color32[W * H];
            float[] puddle = { 6.5f, 8.5f, 7f, 5f, 3f }, ring = { 3f, 7f, 10.5f, 8f, 4.5f };
            float pr = puddle[f];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = x + 0.5f - 14f, dy = (y + 0.5f - 6f) * 2f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                if (r > pr) continue;
                float v = dy / Math.Max(1f, pr);
                int t = r > pr - 1.1f ? 1 : v > 0.3f ? 5 : v > -0.1f ? 3 : v > -0.45f ? 1 : 2;
                px[y * W + x] = Rgb(ChromeRamp[t]);
            }
            // the crown of beads
            int n = 9;
            for (int k = 0; k < n; k++)
            {
                double a = k * Math.PI * 2 / n + f * 0.18;
                float bx = 14f + (float)Math.Cos(a) * ring[f], by = 6f + (float)Math.Sin(a) * ring[f] * 0.5f + (f == 1 || f == 2 ? 2.5f * (float)Math.Abs(Math.Sin(a)) + 1.5f : 0f);
                int ix = (int)bx, iy = (int)by, size = f <= 1 ? 2 : 1;
                for (int yy = iy; yy < iy + size; yy++) for (int xx = ix; xx < ix + size; xx++)
                    if (xx >= 0 && yy >= 0 && xx < W && yy < H) px[yy * W + xx] = Rgb(ChromeRamp[yy == iy + size - 1 ? 5 : 3]);
            }
            if (f >= 3) { px[(6 + 2) * W + 14] = Rgb(0xFFFFFF); }
            return px;
        }
        internal static Color32[] MercurySplashStrip() { Color32[][] fr = new Color32[SplashFrames][]; for (int k = 0; k < SplashFrames; k++) fr[k] = MercurySplash(k); return Strip(fr, SplashW, SplashH); }

        static Color32[] Strip(Color32[][] frames, int W, int H)
        {
            int n = frames.Length; Color32[] s = new Color32[W * n * H];
            for (int k = 0; k < n; k++) for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) s[y * W * n + k * W + x] = frames[k][y * W + x];
            return s;
        }
        #endregion

        // ---------- the game side: sprites, cached ----------
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        static Sprite[] Make(string key, Func<Color32[]> pixels, int w, int h, int n, Vector2 pivot)
        {
            Sprite[] r;
            if (cache.TryGetValue(key, out r) && r != null && r.Length > 0 && r[0] != null) return r;
            Texture2D t = new Texture2D(w * n, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_Transmute_" + key };
            t.SetPixels32(pixels()); // v2.4.60: built only on a cache miss (it was built on every call: Grave Leap lagged)
            t.Apply(false, true);
            r = new Sprite[n];
            for (int k = 0; k < n; k++) r[k] = Sprite.Create(t, new Rect(k * w, 0, w, h), pivot, AlchemyArt.PPU, 0, SpriteMeshType.FullRect);
            cache[key] = r;
            return r;
        }

        internal static Sprite[] FistFrames() { return Make("aurumfist", () => FistRise(FistRiseFrames), FistW, FistH, FistRiseFrames, new Vector2(0.5f, 0f)); }
        internal static Sprite[] FistShine() { return Make("aurumglint", () => FistGlint(FistGlintFrames), FistW, FistH, FistGlintFrames, new Vector2(0.5f, 0f)); }
        internal static Sprite[] MercuryLances() { return Make("mlance", () => MercuryLanceStrip(), LanceW, LanceH, LanceFrames, new Vector2(0.62f, 0.5f)); } // v2.4.70
        internal static Sprite[] MercurySplashes() { return Make("msplash", () => MercurySplashStrip(), SplashW, SplashH, SplashFrames, new Vector2(0.5f, 0.38f)); }
        internal static Sprite[] LionSprites() { return Make("lion", () => LionStrip(), LionW, LionH, LionFrames, new Vector2(0.5f, 0.1f)); }
        // v2.4.53: the game's own dragon art, recoloured at runtime (nothing shipped): the Dragon Arc's side-view heads
        // (flame streaks trailing from the horns and mane) and the Aqua Dragon's body segment, on the Pure ramp (white:
        // Solve) or Rubedo (crimson and gold: Coagula). Null if the game's sheets can't be read: the drawn ones are used.
        static readonly Dictionary<string, Sprite[]> gameDragon = new Dictionary<string, Sprite[]>();
        internal static Sprite[] GameDragonHeads(bool coagula)
        {
            string key = coagula ? "headsC" : "headsS";
            Sprite[] r;
            if (gameDragon.TryGetValue(key, out r)) return r;
            r = null;
            try
            {
                Sprite[] all = ChaosBundle.GetWithSubAssets<Sprite>("Assets/Sprites/Projectiles/DragonArc.png");
                List<Sprite> side = new List<Sprite>();
                if (all != null) foreach (Sprite s in all) if (s != null && s.rect.width >= s.rect.height * 1.3f && s.rect.width >= 24f) side.Add(s);
                side.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                if (side.Count > 4) side.RemoveRange(4, side.Count - 4);
                if (side.Count > 0)
                {
                    r = new Sprite[side.Count];
                    for (int i = 0; i < side.Count; i++) r[i] = RecolorEngine.Twin(side[i], coagula ? "Radiant" : "Pure") ?? side[i];
                }
                Plugin.Log.LogInfo("DRAGONS: " + (r != null ? r.Length + " game heads (" + side[0].name + " " + side[0].rect.width + "x" + side[0].rect.height + ")" : "game heads not found, drawn ones used"));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("DRAGONS heads: " + ex.Message); r = null; }
            gameDragon[key] = r;
            return r;
        }

        internal static Sprite GameDragonBody(bool coagula)
        {
            string key = coagula ? "bodyC" : "bodyS";
            Sprite[] r;
            if (gameDragon.TryGetValue(key, out r)) return r != null ? r[0] : null;
            r = null;
            try
            {
                Sprite[] all = ChaosBundle.GetWithSubAssets<Sprite>("Assets/Sprites/Effects/Water/AquaDragonBody.png");
                if (all != null && all.Length > 0 && all[0] != null) r = new[] { RecolorEngine.Twin(all[0], coagula ? "Radiant" : "Pure") ?? all[0] };
            }
            catch (Exception ex) { Plugin.Log.LogWarning("DRAGONS body: " + ex.Message); r = null; }
            gameDragon[key] = r;
            return r != null ? r[0] : null;
        }
        internal static Sprite DragonHeadSprite(bool coagula) { return Make(coagula ? "headC" : "headS", () => DragonHead(coagula ? GoldRamp : AlbedoRamp, coagula ? 0xFF5A3A : 0x46A8FF), HeadW, HeadH, 1, new Vector2(0.4f, 0.45f))[0]; }
        // v2.4.77: the Bone Wyrm Magus's skeletal dragons: the same serpent in bone, its eye burning green
        static readonly int[] BoneDragonRamp = { 0x54464A, 0x80726E, 0xAEA296, 0xD2C8B8, 0xF0E8DA };
        internal static Sprite BoneDragonHeadSprite() { return Make("headBone", () => DragonHead(BoneDragonRamp, 0x7AE0A6), HeadW, HeadH, 1, new Vector2(0.4f, 0.45f))[0]; }
        internal static Sprite BoneDragonSegmentSprite() { return Make("segBone", () => DragonSegment(BoneDragonRamp, 0x9CFFC8), SegW, SegH, 1, new Vector2(0.5f, 0.42f))[0]; }
        internal static Sprite DragonSegmentSprite(bool coagula) { return Make(coagula ? "segC3" : "segS2", () => DragonSegment(coagula ? GoldRamp : AlbedoRamp, coagula ? 0xFFF6C0 : 0xBFE4FF), SegW, SegH, 1, new Vector2(0.5f, 0.42f))[0]; }
        internal static Sprite BladeSprite() { return Make("blade2", () => Blade(), BladeS, BladeS, 1, new Vector2(0.5f, 0.5f))[0]; }
        internal static Sprite[] LeafTumbleSprites() { return Make("leaf2", () => LeafTumble(), LeafW, LeafH, LeafFrames, new Vector2(0.5f, 0.5f)); }
        internal static Sprite[] TwinSprites(bool silver) { return Make(silver ? "twinS" : "twinG", () => TwinStrip(silver), TwinW, TwinH, TwinFrames, new Vector2(0.5f, 0.1f)); }
        internal static Sprite TwinShotSprite(bool silver) { return Make(silver ? "shotS" : "shotG", () => TwinShot(silver), 9, 9, 1, new Vector2(0.5f, 0.5f))[0]; }
        internal static Sprite CoinSprite() { return Make("coin", () => Coin(), CoinS, CoinS, 1, new Vector2(0.5f, 0.5f))[0]; }
        internal static Sprite[] HandBackSprites() { return Make("handback", () => HandStrip(false), FistW, FistH, HandFrames, new Vector2(0.5f, 0f)); }
        internal static Sprite[] HandFrontSprites() { return Make("handfront", () => HandStrip(true), FistW, FistH, HandFrames, new Vector2(0.5f, 0f)); }
        internal static Sprite LeafSprite() { return Make("leaf", () => Leaf(), 7, 5, 1, new Vector2(0.5f, 0.5f))[0]; }
        internal static Sprite IngotSprite() { return Make("ingot", () => Ingot(), 11, 7, 1, new Vector2(0.5f, 0.2f))[0]; }
        internal static Sprite[] BarFramesSprites() { return Make("bar", () => BarRise(), BarW, BarH, BarFrames, new Vector2(0.5f, 0f)); }
        internal static Sprite[] PoolSprites() { return Make("pool", () => Pool(), PoolW, PoolH, PoolFrames, new Vector2(0.5f, 0.5f)); }        internal static Sprite OrbSprite(string name, int[] ramp) { return Make("orb" + name, () => Orb(ramp), 7, 7, 1, new Vector2(0.5f, 0.5f))[0]; }

        internal static Sprite[] Braid(int lengthPx, int[][] ramps, string key)
        {
            int L = Mathf.Clamp((lengthPx + 7) / 8 * 8, 16, 192);
            return Make("braid/" + key + "/" + L, () => BraidStrip(L, ramps), L, BraidH, BraidFrames, new Vector2(0f, 0.5f));
        }

        // The game's icon ramp for an element (TomixArt's), as the braid's strands.
        internal static int[] RampOf(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: return TomixArt.Ramps[TomixArt.Fire];
                case ElementType.Water: case ElementType.Ice: return TomixArt.Ramps[TomixArt.Water];
                case ElementType.Earth: return TomixArt.Ramps[TomixArt.Earth];
                case ElementType.Air: return TomixArt.Ramps[TomixArt.Air];
                case ElementType.Lightning: return TomixArt.Ramps[TomixArt.Lightning];
                default: return TomixArt.Ramps[TomixArt.Chaos];
            }
        }

        // A renderer for these, sorted with the player (in front of it, or behind when it's above them on screen).
        internal static SpriteRenderer Renderer(string name, Sprite s, Vector2 at)
        {
            SpriteRenderer sr = new GameObject("HB_" + name).AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.transform.position = AlchemyArt.SnapTo(at);
            Sort(sr, at);
            UnityEngine.Object.Destroy(sr.gameObject, 12f); // never left behind
            return sr;
        }

        internal static void Sort(SpriteRenderer sr, Vector2 at)
        {
            Player p = Elites.Player0;
            if (sr == null || p == null || p.spriteRenderer == null) return;
            sr.sortingLayerID = p.spriteRenderer.sortingLayerID;
            sr.sortingOrder = p.spriteRenderer.sortingOrder + (at.y < p.transform.position.y ? 6 : -6);
        }
    }
}
