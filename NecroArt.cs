using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.59: the necromancy (Nigredo) pixel art, drawn in code in the game's style: soft ramps with dark same-hue edges
    // (never black outlines), light from the upper left, a faint glow where the game's effects glow, bottom row first.
    internal static class NecroArt
    {
        #region pure (no Unity objects: tools/necro_preview.ps1 renders these to PNG)
        internal static readonly int[] BoneRamp = { 0x2A2026, 0x54464A, 0x80726E, 0xAEA296, 0xD2C8B8, 0xEEE8DA, 0xFFFFF6 };
        internal static readonly int[] VioletRamp = { 0x140A1C, 0x2E1640, 0x52286E, 0x7C44A0, 0xA874C8, 0xD4AEEA, 0xF6E8FF };
        internal static readonly int[] EctoRamp = { 0x06201A, 0x0E4A36, 0x1E7E58, 0x3CB47C, 0x7AE0A6, 0xC0FAD4, 0xF4FFF8 };
        internal static readonly int[] SteelRamp = { 0x14121C, 0x2C2A3A, 0x4C4A60, 0x76748C, 0xA4A2B8, 0xD2D0E0, 0xFFFFFF };
        internal static readonly int[] BronzeRamp = { 0x1C120C, 0x3E2818, 0x664226, 0x8E6034, 0xB68848, 0xDAB070, 0xFFE8B0 };
        internal static readonly int[] DirtRamp = { 0x18120E, 0x30241A, 0x4A3828, 0x664E38, 0x86684A, 0xA88A64, 0xC8AE88 };
        internal static readonly int[] WoodRamp = { 0x160E0A, 0x2E1E14, 0x4A3020, 0x66462E, 0x84603E, 0xA27E54, 0xC2A07A };

        static Color32 Rgb(int v) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255); }
        static Color32 Rgba(int v, int a) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, (byte)a); }
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static float Sq(float v) { return v * v; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static int Bayer(int x, int y) { return Bayer4[(y & 3) * 4 + (x & 3)]; }
        static bool In(bool[] m, int W, int H, int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && m[y * W + x]; }
        static bool Seg(float x, float y, float x0, float y0, float x1, float y1, float r)
        {
            float vx = x1 - x0, vy = y1 - y0, l = vx * vx + vy * vy;
            float u = l > 0f ? Math.Max(0f, Math.Min(1f, ((x - x0) * vx + (y - y0) * vy) / l)) : 0f;
            return Sq(x - x0 - u * vx) + Sq(y - y0 - u * vy) <= r * r;
        }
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
                    if ((x > 0 && d[i - 1] == pass - 1) || (x < W - 1 && d[i + 1] == pass - 1) || (y > 0 && d[i - W] == pass - 1) || (y < H - 1 && d[i + W] == pass - 1)) d[i] = pass;
                }
            return d;
        }

        // The standard lit shading on a 7-tone ramp: dark edge, light from the upper left, dithered mid-tones.
        static int Lit(bool[] m, int[] d, int W, int H, int x, int y, float bias)
        {
            if (d[y * W + x] == 0) return 1;
            float L = 0.32f + 0.1f * Math.Min(d[y * W + x], 3) + bias;
            if (!In(m, W, H, x - 2, y + 2)) L += 0.3f;
            if (!In(m, W, H, x + 2, y - 2)) L -= 0.26f;
            L += (Bayer(x, y) / 16f - 0.5f) * 0.12f;
            return L < 0.3f ? 1 : L < 0.48f ? 2 : L < 0.66f ? 3 : L < 0.84f ? 4 : 5;
        }

        static void Glow(Color32[] px, bool[] m, int W, int H, int colour, int alpha)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (m[i] || px[i].a > 0) continue;
                if (In(m, W, H, x - 1, y) || In(m, W, H, x + 1, y) || In(m, W, H, x, y - 1) || In(m, W, H, x, y + 1)) px[i] = Rgba(colour, alpha);
            }
        }

        static Color32[] Strip(Color32[][] frames, int W, int H)
        {
            int n = frames.Length; Color32[] s = new Color32[W * n * H];
            for (int k = 0; k < n; k++) for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) s[y * W * n + k * W + x] = frames[k][y * W + x];
            return s;
        }

        // ---------- the Doom mark (13x13, 2 frames): a bone skull, green fire in its eyes ----------
        internal const int SkullS = 13;
        internal static Color32[] SkullMark(int f)
        {
            int W = SkullS, H = SkullS; bool[] m = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float cx = x + 0.5f, cy = y + 0.5f;
                bool cran = Sq((cx - 6.5f) / 5f) + Sq((cy - 7.6f) / 4.6f) <= 1f;
                bool jaw = cy >= 1.5f && cy < 5f && Math.Abs(cx - 6.5f) <= 3.2f - (5f - cy) * 0.25f;
                m[y * W + x] = cran || jaw;
            }
            int[] d = EdgeDistance(m, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; if (m[i]) px[i] = Rgb(BoneRamp[Lit(m, d, W, H, x, y, 0.1f)]); }
            // eye sockets with the glow, the nose, the teeth
            foreach (int ex in new[] { 4, 8 }) for (int y = 5; y <= 7; y++) for (int x = ex - 1; x <= ex + 1; x++) { if (Math.Abs(x - ex) + Math.Abs(y - 6) <= 1) px[y * W + x] = Rgb(VioletRamp[0]); }
            px[6 * W + 4] = Rgb(EctoRamp[f == 0 ? 4 : 6]); px[6 * W + 8] = Rgb(EctoRamp[f == 0 ? 4 : 6]);
            if (f == 1) { px[7 * W + 4] = Rgb(EctoRamp[3]); px[7 * W + 8] = Rgb(EctoRamp[3]); }
            px[4 * W + 6] = Rgb(BoneRamp[1]); px[5 * W + 6] = Rgb(BoneRamp[2]);
            for (int x = 4; x <= 8; x++) px[2 * W + x] = Rgb(x % 2 == 0 ? BoneRamp[1] : BoneRamp[5]);
            px[10 * W + 4] = Rgb(BoneRamp[6]);
            Glow(px, m, W, H, VioletRamp[4], f == 0 ? 90 : 150);
            return px;
        }
        internal static Color32[] SkullMarkStrip() { return Strip(new[] { SkullMark(0), SkullMark(1) }, SkullS, SkullS); }

        // ---------- the Corpse Burst's skull (22x22, 6 frames): it forms out of violet smoke, screams, dissolves ----------
        internal const int PuffS = 22, PuffFrames = 6;
        internal static Color32[] SkullPuff(int f)
        {
            int W = PuffS, H = PuffS; Color32[] px = new Color32[W * H];
            float grow = f == 0 ? 0.55f : f == 1 ? 0.85f : 1f, fade = f < 3 ? 0f : (f - 2) / 4f;
            float jawDrop = f >= 2 && f <= 3 ? 2f : f == 4 ? 1f : 0f;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float cx = (x + 0.5f - 11f) / grow, cy = (y + 0.5f - 11f) / grow;
                bool cran = Sq(cx / 6.8f) + Sq((cy - 2f) / 6.2f) <= 1f;
                bool jaw = cy <= -2.5f && cy >= -7.4f - jawDrop && Math.Abs(cx) <= 4.4f - (-2.5f - cy) * 0.2f;
                bool socket = (Sq((cx - 2.8f) / 1.9f) + Sq((cy - 1.4f) / 2.2f) <= 1f) || (Sq((cx + 2.8f) / 1.9f) + Sq((cy - 1.4f) / 2.2f) <= 1f);
                bool nose = cy <= -0.6f && cy >= -2.6f && Math.Abs(cx) <= (cy + 2.6f) * 0.45f;
                bool mouth = jawDrop > 0 && cy < -2.5f && cy > -3.2f - jawDrop && Math.Abs(cx) <= 3.2f;
                float wisp = (float)Math.Sqrt(cx * cx + Sq(cy - 1f));
                bool smoke = wisp <= 9.5f + f * 0.4f && wisp > 6.5f && Hash(x, y, f * 7) % 13 < (f < 3 ? 3 + f : 7 - f);
                int i = y * W + x;
                if (fade > 0 && Bayer(x, y) / 16f < fade * 1.15f && (cran || jaw)) { if (Bayer(x, y) / 16f > fade * 0.85f) px[i] = Rgba(VioletRamp[4], 150); continue; } // dissolving into wisps
                if (socket || mouth) { px[i] = Rgb(VioletRamp[0]); continue; }
                if (nose && (cran || jaw)) { px[i] = Rgb(BoneRamp[1]); continue; }
                if (cran || jaw)
                {
                    float l = -cx * 0.12f + cy * 0.1f;
                    int t = l > 0.5f ? 5 : l > 0.05f ? 4 : l > -0.4f ? 3 : 2;
                    if (Sq(cx / 6.8f) + Sq((cy - 2f) / 6.2f) > 0.82f && !jaw) t = Math.Min(t, 2);
                    px[i] = Rgb(BoneRamp[t]);
                    continue;
                }
                if (smoke) px[i] = Rgba(VioletRamp[f < 3 ? 4 : 3], 140);
            }
            // the green fire in its eyes
            if (f >= 1 && f <= 4) foreach (int s in new[] { -1, 1 }) { int ex = (int)Math.Round(11 + s * 2.8f * grow - 0.5f), ey = (int)Math.Round(11 + 1.4f * grow - 0.5f); px[ey * W + ex] = Rgb(EctoRamp[6]); px[(ey + 1) * W + ex] = Rgb(EctoRamp[4]); }
            return px;
        }
        internal static Color32[] SkullPuffStrip() { Color32[][] f = new Color32[PuffFrames][]; for (int k = 0; k < PuffFrames; k++) f[k] = SkullPuff(k); return Strip(f, PuffS, PuffS); }

        // ---------- Reaper's Scythe (40x40, v2.4.60: all bone) ----------
        // The haft is a spine (vertebrae with dark joints and little spurs), a tailbone at the grip; at the top a horned
        // skull, and out of its jaw the blade: a long sweep of sharpened bone with a steel edge and rib spurs on its back.
        internal const int ScytheS = 40;
        internal static Color32[] Scythe()
        {
            int W = ScytheS, H = ScytheS; int[] part = new int[W * H]; bool[] m = new bool[W * H];
            const float ax = 5f, ay = 3f, bx = 29.5f, by = 29.5f; // the spine, bottom-left to the skull
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float cx = x + 0.5f, cy = y + 0.5f; int p = 0;
                float vx = bx - ax, vy = by - ay, L = (float)Math.Sqrt(vx * vx + vy * vy), u = ((cx - ax) * vx + (cy - ay) * vy) / (L * L);
                float dist = Math.Abs((cx - ax) * vy - (cy - ay) * vx) / L;
                if (u >= 0f && u <= 1f)
                {
                    float seg = (u * L) % 3.2f;                  // a vertebra every 3.2 px
                    float half = seg < 0.7f ? 1.1f : 1.75f;      // narrow at the joints
                    if (dist <= half) p = seg < 0.7f ? 2 : 1;
                    if (seg > 1.4f && seg < 2.1f && dist <= 2.6f && u > 0.12f && u < 0.85f) p = 1; // the spurs
                }
                if (Seg(cx, cy, 3.2f, 1.2f, 5.6f, 3.6f, 1.3f)) p = 1; // the tailbone
                // the blade: a long crescent from the skull's jaw, sweeping left and down to a point
                float a = Sq(cx - 19f) + Sq(cy - 26.5f), b = Sq(cx - 21.5f) + Sq(cy - 22.6f);
                if (a <= 15.5f * 15.5f && b > 12f * 12f && cy > 24.5f && cx < 31f) p = 3;
                if (p == 3 && b < 13.2f * 13.2f && ((int)(cx * 0.7f)) % 3 == 0 && cy > 29f) p = 5;        // rib spurs on its back
                // the horned skull
                if (Sq((cx - 30.5f) / 4.2f) + Sq((cy - 31.2f) / 3.6f) <= 1f) p = 4;
                if (Seg(cx, cy, 33.2f, 33f, 37f, 37.5f, 1f) || Seg(cx, cy, 28f, 33.6f, 26.2f, 38f, 1f)) p = 6;  // its horns
                part[y * W + x] = p; m[y * W + x] = p != 0;
            }
            int[] d = EdgeDistance(m, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x; if (!m[i]) continue;
                int t = Lit(m, d, W, H, x, y, 0.05f);
                switch (part[i])
                {
                    case 2: px[i] = Rgb(BoneRamp[1]); break;                                    // the joints
                    case 3:
                        float outer = 15.5f - (float)Math.Sqrt(Sq(x + 0.5f - 19f) + Sq(y + 0.5f - 26.5f));
                        px[i] = Rgb(outer < 1f ? SteelRamp[6] : outer < 2.2f ? SteelRamp[5] : BoneRamp[Math.Min(5, t + 1)]); break; // a steel edge on a bone blade
                    case 5: px[i] = Rgb(BoneRamp[2]); break;
                    case 6: px[i] = Rgb(BoneRamp[Math.Max(1, t - 1)]); break;
                    default: px[i] = Rgb(BoneRamp[Math.Min(6, t + 1)]); break;
                }
            }
            // the skull's face: sockets with green fire, the nose
            foreach (int[] e in new[] { new[] { 29, 31 }, new[] { 32, 31 } }) { px[e[1] * W + e[0]] = Rgb(EctoRamp[5]); px[(e[1] + 1) * W + e[0]] = Rgb(VioletRamp[0]); px[e[1] * W + e[0] - 1 + (e[0] == 29 ? 0 : 2)] = Rgb(VioletRamp[0]); }
            px[29 * W + 30] = Rgb(BoneRamp[1]); px[28 * W + 31] = Rgb(BoneRamp[1]);
            Glow(px, m, W, H, EctoRamp[4], 70);
            return px;
        }

        // ---------- a bone dart (12x6): a sharpened shard with a knuckle knob ----------
        internal static Color32[] BoneDart()
        {
            int W = 12, H = 6; bool[] m = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float cx = x + 0.5f, cy = y + 0.5f;
                m[y * W + x] = (cx >= 3f && Math.Abs(cy - 3f) <= (12f - cx) * 0.16f + 0.4f) || Sq(cx - 2.6f) + Sq(cy - 3f) <= 4.2f;
            }
            int[] d = EdgeDistance(m, W, H, 2);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; if (m[i]) px[i] = Rgb(BoneRamp[Math.Min(6, Lit(m, d, W, H, x, y, 0.15f) + (y >= 3 ? 1 : 0))]); }
            px[3 * W + 10] = Rgb(BoneRamp[6]); px[3 * W + 11] = Rgb(BoneRamp[5]);
            Glow(px, m, W, H, EctoRamp[4], 80);
            return px;
        }

        // ---------- skeletal grabbing hands (36x50; 5 rising frames, 4 gripping), two layers like the Aurum Fist's ----------
        // Bone fingers (three phalanges with joints), the palm's metacarpals with gaps between them, the wrist's carpals, the
        // forearm's two bones, rising out of a mound of grave dirt.
        internal const int HandW = 36, HandH = 50, HandRise = 5, HandGrip = 4, HandFrames = HandRise + HandGrip;
        static readonly float[] FX = { 11.6f, 15.8f, 20.2f, 24.4f }, FA = { -22f, -7f, 7f, 21f }, FL = { 10.6f, 12.6f, 12f, 9.6f };

        // 0 none, 1 bone, 4 finger, 5 a curled finger (front), 6 a joint, 7 dirt
        static int BonePart(float x, float y, float curl)
        {
            const float Deg = (float)Math.PI / 180f;
            for (int i = 0; i < 4; i++)
            {
                float side = FA[i] < 0f ? 1f : -1f;
                float a0 = FA[i] * (1f - 0.55f * curl) * Deg, a1 = a0 + side * curl * 155f * Deg;
                float bx = FX[i], by = 37.5f, l1 = FL[i] * 0.55f, l2 = FL[i] * 0.5f;
                float jx = bx + (float)Math.Sin(a0) * l1, jy = by + (float)Math.Cos(a0) * l1;
                float tx = jx + (float)Math.Sin(a1) * l2, ty = jy + (float)Math.Cos(a1) * l2;
                if (Sq(x - jx) + Sq(y - jy) <= 2.1f * 2.1f) return 6;                         // the middle knuckle
                if (Sq(x - bx) + Sq(y - by) <= 2.2f * 2.2f) return 6;                         // the base knuckle
                if (Seg(x, y, jx, jy, tx, ty, 1.35f)) return curl > 0.45f ? 5 : 4;
                if (Seg(x, y, bx, by, jx, jy, 1.45f)) return 4;
            }
            {
                float a0 = (-64f + 30f * curl) * Deg, a1 = a0 + curl * 120f * Deg;
                float bx = 10f, by = 31.6f, jx = bx + (float)Math.Sin(a0) * 5.6f, jy = by + (float)Math.Cos(a0) * 5.6f;
                float tx = jx + (float)Math.Sin(a1) * 4.6f, ty = jy + (float)Math.Cos(a1) * 4.6f;
                if (Sq(x - jx) + Sq(y - jy) <= 2f * 2f) return 6;
                if (Seg(x, y, jx, jy, tx, ty, 1.35f)) return curl > 0.45f ? 5 : 4;
                if (Seg(x, y, bx, by, jx, jy, 1.5f)) return 4;
            }
            for (int i = 0; i < 4; i++) if (Seg(x, y, 15.6f + i * 1.6f, 29.5f, FX[i], 37.5f, 1.25f)) return 1;   // metacarpals, gaps between
            if (Sq((x - 18f) / 4.6f) + Sq((y - 28f) / 2.2f) <= 1f) return 1;                                     // the carpals
            if (Sq((x - 18f) / 3.2f) + Sq((y - 26.6f) / 1.6f) <= 1f) return 6;
            if (Seg(x, y, 15.6f, 5f, 16.2f, 26f, 1.6f) || Seg(x, y, 20.4f, 5f, 19.8f, 26f, 1.5f)) return 1;       // radius and ulna
            float[][] dirt = { new[] { 8f, 1.6f, 3.4f }, new[] { 13f, 2.4f, 3.6f }, new[] { 18f, 3f, 4f }, new[] { 23f, 2.4f, 3.6f }, new[] { 28f, 1.6f, 3.4f }, new[] { 4f, 0.8f, 2.2f }, new[] { 32f, 0.8f, 2.2f } };
            foreach (float[] n in dirt) if (Sq(x - n[0]) + Sq(y - n[1]) <= n[2] * n[2]) return 7;
            return 0;
        }

        internal static Color32[] BoneHand(float curl, bool front)
        {
            int W = HandW, H = HandH; int[] part = new int[W * H]; bool[] m = new bool[W * H], fing = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; part[i] = BonePart(x + 0.5f, y + 0.5f, curl); m[i] = part[i] != 0; fing[i] = part[i] == 4 || part[i] == 5; }
            int[] d = EdgeDistance(m, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (!m[i] || (front && part[i] != 5)) continue;
                if (part[i] == 7) { int t = Lit(m, d, W, H, x, y, -0.05f); if (Hash(x, y, 5) % 11 == 0) t = Math.Min(6, t + 2); px[i] = Rgb(DirtRamp[t]); continue; } // grave dirt, a pebble here and there
                if (part[i] == 5 && (!In(fing, W, H, x, y - 1) || !In(fing, W, H, x - 1, y) || !In(fing, W, H, x + 1, y))) { px[i] = Rgb(BoneRamp[1]); continue; }
                int tone = Lit(m, d, W, H, x, y, part[i] == 6 ? 0.15f : 0.05f);
                if (part[i] == 6 && tone < 6) tone++;          // the knuckles catch the light
                px[i] = Rgb(BoneRamp[tone]);
            }
            if (!front)
            {
                for (int i = 0; i < W * H; i++) if (fing[i] && px[i].a > 0 && d[i] > 0 && !In(fing, W, H, i % W, i / W + 1) && Hash(i % W, i / W, 3) % 3 == 0) px[i] = Rgb(BoneRamp[6]); // fingertip glints
                bool[] bone = new bool[W * H]; for (int i = 0; i < W * H; i++) bone[i] = m[i] && part[i] != 7;
                Glow(px, bone, W, H, EctoRamp[4], 90); // the faint green of a raised dead thing
            }
            return px;
        }

        internal static Color32[] HandStrip(bool front)
        {
            int W = HandW, H = HandH, n = HandFrames;
            Color32[] open = BoneHand(0f, front);
            Color32[] strip = new Color32[W * n * H];
            for (int k = 0; k < n; k++)
            {
                Color32[] fr = k < HandRise ? open : BoneHand((k - HandRise + 1) / (float)HandGrip, front);
                int show = k < HandRise ? Math.Max(4, (int)Math.Round(H * (k + 1) / (float)HandRise)) : H;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int srcY = y + (H - show);
                        Color32 c = y < show && srcY < H ? fr[srcY * W + x] : Clear;
                        if (!front && y < 3 && k < HandRise - 1 && c.a > 0) c = Rgb(DirtRamp[(x + k) % 3 + 1]); // breaking out of the dirt
                        strip[y * W * n + k * W + x] = c;
                    }
            }
            return strip;
        }

        // ---------- Death's Toll (44x48, v2.4.60: regal) ----------
        // A dark iron bell banded in gold: a great skull in relief on its face, whose jaw is the bell's toothed rim; open-
        // jawed horned skulls on its shoulders; a yoke of vertebrae with a skull finial on top; a little skull for a clapper.
        internal const int BellW = 44, BellH = 48;
        internal static Color32[] Bell()
        {
            int W = BellW, H = BellH; int[] part = new int[W * H]; bool[] m = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float cx = x + 0.5f, cy = y + 0.5f; int p = 0;
                if (cy >= 8f && cy <= 38f) { float half = 8.5f + (float)Math.Pow((38f - cy) / 30f, 2.2) * 11.5f; if (Math.Abs(cx - 22f) <= half) p = 1; }   // the bell
                if (cy >= 4f && cy < 9f && Math.Abs(cx - 22f) <= 20.5f - (9f - cy) * 0.6f) p = 2;                                                       // the toothed rim
                if (cy > 38f && cy <= 41.5f && Math.Abs(cx - 22f) <= 12f) p = ((int)(cx / 2.2f)) % 2 == 0 ? 3 : 8;                                       // the yoke of vertebrae
                if (Sq((cx - 22f) / 3.2f) + Sq((cy - 44.2f) / 2.8f) <= 1f) p = 4;                                                                       // the skull finial
                foreach (float sx in new[] { 8.6f, 35.4f })
                {
                    float o = sx < 22f ? -1f : 1f;
                    if (Sq((cx - sx) / 4.4f) + Sq((cy - 33.4f) / 3.8f) <= 1f) p = 5;                                                                    // shoulder skulls
                    if (cy < 30.5f && cy > 26.4f && Math.Abs(cx - (sx + o * 0.8f)) <= 3f - (30.5f - cy) * 0.2f) p = 6;                                  // their open jaws
                    if (Seg(cx, cy, sx + o * 2.6f, 35.6f, sx + o * 5.4f, 40f, 1f)) p = 7;                                                              // horns
                }
                if (Sq((cx - 22f) / 2.6f) + Sq((cy - 2.4f) / 2.2f) <= 1f) p = 9;                                                                         // the clapper skull
                part[y * W + x] = p; m[y * W + x] = p != 0;
            }
            int[] d = EdgeDistance(m, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x; if (!m[i]) continue;
                int t = Lit(m, d, W, H, x, y, 0f);
                Color32 c;
                switch (part[i])
                {
                    case 1:
                        c = Rgb(SteelRamp[Math.Max(1, t - 1)]);                                                       // dark iron
                        if (y == 34 || y == 35 || y == 12 || y == 13) c = Rgb(BronzeRamp[Math.Min(6, t + 1)]);        // gold bands
                        if (Math.Abs(x + 0.5f - 13.5f + (38 - y) * 0.2f) < 0.7f && y > 14 && y < 33) c = Rgb(SteelRamp[5]); // its long shine
                        break;
                    case 2: c = Rgb(((x + 1) / 2) % 2 == 0 ? BoneRamp[Math.Min(6, t + 1)] : SteelRamp[0]); if (y <= 4) c = Rgb(BronzeRamp[3]); break; // teeth round the mouth
                    case 3: c = Rgb(BoneRamp[Math.Min(6, t + 1)]); break;
                    case 8: c = Rgb(BoneRamp[1]); break;
                    case 6: c = Rgb(BoneRamp[Math.Max(1, t)]); break;
                    case 7: c = Rgb(BoneRamp[Math.Max(1, t - 1)]); break;
                    default: c = Rgb(BoneRamp[Math.Min(6, t + 1)]); break;
                }
                px[i] = c;
            }
            // the great skull on its face, in relief: bone over the iron, deep sockets with green fire
            for (int y = 14; y < 32; y++) for (int x = 12; x < 32; x++)
            {
                float dx = x + 0.5f - 22f, dy = y + 0.5f - 24.5f; int i = y * W + x;
                bool cran = Sq(dx / 7.2f) + Sq((dy - 0.8f) / 6.4f) <= 1f, cheek = dy < -3f && dy > -7f && Math.Abs(dx) <= 4.8f - (-3f - dy) * 0.3f;
                if (!(cran || cheek)) continue;
                bool socket = Sq((dx - 2.9f) / 2.1f) + Sq((dy - 0.4f) / 2.3f) <= 1f || Sq((dx + 2.9f) / 2.1f) + Sq((dy - 0.4f) / 2.3f) <= 1f;
                bool nose = dy < -2f && dy > -4.4f && Math.Abs(dx) <= (dy + 4.4f) * 0.4f;
                if (socket) { float e = Math.Min(Sq(dx - 2.9f) + Sq(dy - 0.2f), Sq(dx + 2.9f) + Sq(dy - 0.2f)); px[i] = Rgb(e < 0.9f ? EctoRamp[6] : e < 2.2f ? EctoRamp[4] : VioletRamp[0]); continue; }
                if (nose) { px[i] = Rgb(VioletRamp[0]); continue; }
                bool edge = Sq(dx / 7.2f) + Sq((dy - 0.8f) / 6.4f) > 0.8f && !cheek;
                px[i] = Rgb(edge ? BoneRamp[2] : dx - dy < -3f ? BoneRamp[6] : dx - dy > 4f ? BoneRamp[3] : BoneRamp[5]);
            }
            // eyes for the finial, the shoulder skulls and the clapper
            int[][] eyes = { new[] { 21, 44 }, new[] { 23, 44 }, new[] { 7, 34 }, new[] { 10, 34 }, new[] { 34, 34 }, new[] { 37, 34 }, new[] { 21, 2 }, new[] { 23, 2 } };
            foreach (int[] e in eyes) px[e[1] * W + e[0]] = Rgb(EctoRamp[5]);
            Glow(px, m, W, H, VioletRamp[4], 80);
            return px;
        }

        // ---------- a grave portal (30x38, 6 frames): a standing ring of green fire round a violet dark, its arms turning ----------
        internal const int PortalW = 30, PortalH = 38, PortalFrames = 6;
        internal static Color32[] GravePortal(int f)
        {
            int W = PortalW, H = PortalH; Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - 15f) / 12.5f, dy = (y + 0.5f - 19f) / 16.5f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                if (r > 1f) continue;
                int i = y * W + x;
                if (r > 0.86f) { px[i] = Rgb(r > 0.95f ? EctoRamp[2] : EctoRamp[(x + y + f) % 3 == 0 ? 6 : 5]); continue; }   // the burning rim
                double a = Math.Atan2(dy, dx);
                double arm = Math.Sin(3 * a + r * 7 - f * (Math.PI * 2 / PortalFrames));
                int t = arm > 0.7 ? 4 : arm > 0.3 ? 3 : arm > -0.2 ? 2 : 1;
                Color32 c = r < 0.3f ? Rgb(VioletRamp[r < 0.15f ? 0 : 1]) : (t >= 3 ? Rgb(EctoRamp[t]) : Rgb(VioletRamp[t + 1]));
                c.a = (byte)(r < 0.3f ? 255 : 230);
                if (Hash(x, y, f + 40) % 41 == 0) c = Rgb(EctoRamp[6]); // sparks
                px[i] = c;
            }
            return px;
        }
        internal static Color32[] GravePortalStrip() { Color32[][] fr = new Color32[PortalFrames][]; for (int k = 0; k < PortalFrames; k++) fr[k] = GravePortal(k); return Strip(fr, PortalW, PortalH); }

        // ---------- the giant Revenant's spectral helm (30x24): a horned skull helm, green fire in its slits ----------
        internal const int HelmW = 30, HelmH = 24;
        internal static Color32[] Helm()
        {
            int W = HelmW, H = HelmH; int[] part = new int[W * H]; bool[] m = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float cx = x + 0.5f, cy = y + 0.5f; int p = 0;
                if (Sq((cx - 15f) / 8.6f) + Sq((cy - 11f) / 7.6f) <= 1f && cy > 3.5f) p = 1;               // the dome
                if (cy >= 2f && cy < 6f && Math.Abs(cx - 15f) <= 6.5f - (6f - cy) * 0.6f) p = 2;             // the jaw guard
                if (Seg(cx, cy, 8f, 13.5f, 3.6f, 17.5f, 1.8f) || Seg(cx, cy, 3.6f, 17.5f, 2.2f, 22.5f, 1.2f)) p = 3; // horns, curling up
                if (Seg(cx, cy, 22f, 13.5f, 26.4f, 17.5f, 1.8f) || Seg(cx, cy, 26.4f, 17.5f, 27.8f, 22.5f, 1.2f)) p = 3;
                if (Math.Abs(cx - 15f) < 0.8f && cy > 12f && cy < 19.5f) p = 4;                               // the crest ridge
                part[y * W + x] = p; m[y * W + x] = p != 0;
            }
            int[] d = EdgeDistance(m, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x; if (!m[i]) continue;
                int t = Lit(m, d, W, H, x, y, 0f);
                px[i] = Rgb(part[i] == 3 ? BoneRamp[Math.Min(6, t + 1)] : part[i] == 4 ? BronzeRamp[5] : part[i] == 2 ? SteelRamp[t] : SteelRamp[Math.Min(5, t + 1)]);
            }
            for (int x = 9; x <= 20; x++) if (x < 13 || x > 16) { px[9 * W + x] = Rgb(EctoRamp[x % 2 == 0 ? 6 : 4]); px[10 * W + x] = Rgb(EctoRamp[3]); } // the eye slits
            for (int x = 8; x <= 21; x++) if (m[6 * W + x]) px[6 * W + x] = Rgb(BronzeRamp[4]); // a gold band
            Glow(px, m, W, H, EctoRamp[4], 110);
            return px;
        }

        // ---------- a soul wisp (9x12, 3 frames): a green flame with a bright heart, flickering ----------
        internal const int WispW = 9, WispH = 12, WispFrames = 3;
        internal static Color32[] Wisp(int f)
        {
            int W = WispW, H = WispH; Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float cx = x + 0.5f - 4.5f + (float)Math.Sin(y * 0.7 + f * 2.1) * (y / 12f) * 1.2f, cy = y + 0.5f;
                float half = cy < 4.5f ? 3.6f * (float)Math.Sqrt(Math.Max(0f, 1 - Sq((cy - 4.5f) / 4f))) : 3.6f * (1f - (cy - 4.5f) / 7.5f);
                if (Math.Abs(cx) > half || half <= 0f) continue;
                float r = Math.Abs(cx) / Math.Max(0.1f, half);
                int t = cy < 5f && r < 0.4f ? 6 : r < 0.5f ? 5 : r < 0.8f ? 4 : 3;
                px[y * W + x] = Rgba(EctoRamp[t], t <= 3 ? 170 : 255);
            }
            return px;
        }
        internal static Color32[] WispStrip() { return Strip(new[] { Wisp(0), Wisp(1), Wisp(2) }, WispW, WispH); }

        // ---------- v2.4.62: Nigredo's black sun (64x64, 6 frames) ----------
        // An eclipse: a disc of pure black with a hairline of white-green fire at its limb, a "diamond" of light running
        // round the rim, and a corona of violet flame tongues licking outward (green streaks in it), sparks drifting.
        internal const int SunS = 64, SunFrames = 6;
        internal static Color32[] BlackSun(int f)
        {
            int W = SunS, H = SunS; Color32[] px = new Color32[W * H];
            double ph = f * (Math.PI * 2 / SunFrames);
            double diamond = ph * 1.0 + 0.6;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = x + 0.5f - 32f, dy = y + 0.5f - 32f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                double a = Math.Atan2(dy, dx);
                int i = y * W + x;
                if (r <= 12.4f) { px[i] = Rgb(r > 11.2f ? VioletRamp[0] : 0x040108); continue; }                       // the dead disc
                if (r <= 14.1f)                                                                                           // the limb's hairline of fire
                {
                    bool hot = r < 13.3f || Hash(x, y, f + 3) % 5 == 0;
                    px[i] = Rgb(hot ? EctoRamp[6] : EctoRamp[4]);
                    continue;
                }
                float rr = r - 14.1f;
                double tongue = 5.5 + 4.5 * (0.5 + 0.5 * Math.Sin(7 * a + ph)) + 4.0 * (0.5 + 0.5 * Math.Sin(3 * a - ph * 0.5 + 1.3)) + 2.5 * (0.5 + 0.5 * Math.Sin(13 * a + ph * 2));
                if (rr < tongue)
                {
                    float t = (float)(rr / tongue);
                    if (Bayer(x, y) / 16f < t * 1.1f - 0.45f) continue;                                                  // ragged tips
                    bool green = Math.Sin(5 * a - ph + 0.4) > 0.86;
                    int c = green ? (t < 0.4f ? EctoRamp[5] : t < 0.75f ? EctoRamp[4] : EctoRamp[3])
                                  : (t < 0.18f ? VioletRamp[6] : t < 0.4f ? VioletRamp[5] : t < 0.62f ? VioletRamp[4] : t < 0.82f ? VioletRamp[3] : VioletRamp[2]);
                    px[i] = Rgba(c, (int)(255 * (1f - t * 0.55f)));
                    continue;
                }
                if (r < 31f && r > 22f && Hash(x, y, f * 11 + 5) % 53 == 0) px[i] = Rgba(Hash(x, y, 9) % 2 == 0 ? EctoRamp[5] : VioletRamp[5], 220); // drifting sparks
            }
            // the diamond ring: a blaze on the rim with four short rays
            int bx = (int)Math.Round(32 + Math.Cos(diamond) * 13.4 - 0.5), by = (int)Math.Round(32 + Math.Sin(diamond) * 13.4 - 0.5);
            for (int k = -4; k <= 4; k++)
            {
                int a0 = Math.Abs(k);
                int col = a0 <= 1 ? 0xFFFFFF : a0 <= 2 ? EctoRamp[6] : EctoRamp[5];
                foreach (int[] q in new[] { new[] { bx + k, by }, new[] { bx, by + k } })
                    if (q[0] >= 0 && q[1] >= 0 && q[0] < W && q[1] < H && (a0 <= 2 || Bayer(q[0], q[1]) < 10)) px[q[1] * W + q[0]] = Rgb(col);
            }
            for (int yy = by - 1; yy <= by + 1; yy++) for (int xx = bx - 1; xx <= bx + 1; xx++) if (xx >= 0 && yy >= 0 && xx < W && yy < H) px[yy * W + xx] = Rgb(0xFFFFFF);
            return px;
        }
        internal static Color32[] BlackSunStrip() { Color32[][] fr = new Color32[SunFrames][]; for (int k = 0; k < SunFrames; k++) fr[k] = BlackSun(k); return Strip(fr, SunS, SunS); }

        // ---------- v2.4.62: a tendril of the blackening (14x44, 6 frames): it bursts out of a tar pool, rises swaying,
        // whips over, and sinks back. Black-violet flesh lit from the upper left, green-glowing suckers on its inside.
        internal const int TendrilW = 18, TendrilH = 44, TendrilFrames = 6;
        internal static Color32[] Tendril(int f)
        {
            int W = TendrilW, H = TendrilH; bool[] m = new bool[W * H]; bool[] sucker = new bool[W * H];
            float[] heights = { 9f, 22f, 36f, 43f, 41f, 24f };
            float hgt = heights[f];
            for (int y = 0; y < H; y++)
            {
                float cy = y + 0.5f; if (cy > hgt) break;
                float u = cy / hgt;
                float cx = 9f + (float)Math.Sin(cy * 0.2f + f * 0.9f) * 2.6f * u + (f == 4 ? u * u * 5.2f : f == 3 ? -u * u * 2f : 0f);
                float half = 4.6f * (1f - u * 0.86f) + 0.6f;
                for (int x = 0; x < W; x++)
                {
                    float dx = x + 0.5f - cx;
                    if (Math.Abs(dx) <= half) { m[y * W + x] = true; if (dx > half - 1.3f && y % 5 == 2 && u < 0.85f) sucker[y * W + x] = true; }
                }
            }
            int[] d = EdgeDistance(m, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x; if (!m[i]) continue;
                int t = Lit(m, d, W, H, x, y, -0.12f);
                px[i] = Rgb(sucker[i] ? EctoRamp[4] : VioletRamp[Math.Max(0, t - 1)]);
            }
            // the tar pool it tears out of
            for (int y = 0; y < 4; y++) for (int x = 0; x < W; x++)
            {
                float e = Sq((x + 0.5f - 9f) / 8.8f) + Sq((y + 0.5f - 1.5f) / 2.2f);
                int i = y * W + x;
                if (e <= 1f && !m[i]) px[i] = Rgba(e > 0.7f ? VioletRamp[2] : VioletRamp[0], 235);
            }
            Glow(px, m, W, H, VioletRamp[4], 70);
            return px;
        }
        internal static Color32[] TendrilStrip() { Color32[][] fr = new Color32[TendrilFrames][]; for (int k = 0; k < TendrilFrames; k++) fr[k] = Tendril(k); return Strip(fr, TendrilW, TendrilH); }

        // ---------- v2.4.62: the black shockwave (64x32, 5 frames): a ring of darkness racing out over the floor ----------
        internal const int RingW = 64, RingH = 32, RingFrames = 5;
        internal static Color32[] DarkRing(int f)
        {
            int W = RingW, H = RingH; Color32[] px = new Color32[W * H];
            float R = 9f + f * 5.2f, th = 6.4f - f * 0.75f, fade = 1f - f / 5.5f;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = x + 0.5f - 32f, dy = (y + 0.5f - 16f) * 2f, e = (float)Math.Sqrt(dx * dx + dy * dy);
                float k = (e - (R - th)) / (2f * th); // 0 inner edge .. 1 outer edge
                if (k < 0f || k > 1f) continue;
                if (f >= 3 && Hash(x, y, f) % 7 < f - 2) continue; // it frays as it fades
                int c = k < 0.12f ? EctoRamp[5] : k < 0.22f ? EctoRamp[3] : k < 0.34f ? VioletRamp[3] : k < 0.8f ? VioletRamp[k < 0.58f ? 0 : 1] : k < 0.9f ? VioletRamp[4] : VioletRamp[5];
                px[y * W + x] = Rgba(c, (int)(250 * fade));
            }
            return px;
        }
        internal static Color32[] DarkRingStrip() { Color32[][] fr = new Color32[RingFrames][]; for (int k = 0; k < RingFrames; k++) fr[k] = DarkRing(k); return Strip(fr, RingW, RingH); }

        // ---------- v2.4.62: the blackened ground (48x24, 3 frames): a pool of tar, its edge crawling, bubbles of green
        // rot rising and popping.
        internal const int PoolW = 48, PoolH = 24, PoolFrames = 3;
        internal static Color32[] BlightPool(int f)
        {
            int W = PoolW, H = PoolH; Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - 24f) / 22.5f, dy = (y + 0.5f - 12f) / 10.5f;
                double a = Math.Atan2(dy, dx);
                float edge = 1f - 0.09f * (float)(Math.Sin(5 * a + f * 0.8) + 0.6 * Math.Sin(9 * a - f * 1.3));
                float e = (float)Math.Sqrt(dx * dx + dy * dy) / edge;
                if (e > 1f) { if (e < 1.12f && Hash(x, y, f + 21) % 4 == 0) px[y * W + x] = Rgba(VioletRamp[1], 140); continue; } // spatters
                int c = e > 0.86f ? VioletRamp[2] : e > 0.7f ? VioletRamp[1] : 0x07030C;
                if (e < 0.7f && Hash(x, y, 77) % 29 == 0) c = VioletRamp[2];                                             // oily sheen
                if (dy > 0.25f && dy < 0.45f && Math.Abs(dx) < 0.5f && Bayer(x, y) < 4) c = VioletRamp[3];               // a highlight on its far side
                px[y * W + x] = Rgba(c, 240);
            }
            // bubbles of rot: a few per frame, each a ring of green round a dark heart
            for (int b = 0; b < 5; b++)
            {
                uint h = Hash(b, f, 313);
                int bx = 8 + (int)(h % 32), by = 6 + (int)((h >> 8) % 12);
                int rad = (int)((h >> 16) % 2) + 1;
                for (int y = by - rad; y <= by + rad; y++) for (int x = bx - rad; x <= bx + rad; x++)
                {
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    int dd = Math.Abs(x - bx) + Math.Abs(y - by);
                    if (dd == rad) px[y * W + x] = Rgb(EctoRamp[dd == 1 ? 4 : 3]);
                    else if (dd < rad) px[y * W + x] = Rgb(VioletRamp[0]);
                }
                if (by + rad + 1 < H) px[(by + rad + 1) * W + bx] = Rgb(EctoRamp[5]);
            }
            return px;
        }
        internal static Color32[] BlightPoolStrip() { Color32[][] fr = new Color32[PoolFrames][]; for (int k = 0; k < PoolFrames; k++) fr[k] = BlightPool(k); return Strip(fr, PoolW, PoolH); }

        // ---------- v2.4.77: the Bone Wyrm Magus (96x96, 11 frames, facing right, bottom row first) ----------
        // A skeletal dragon-mage hovering off the ground: a dragon's skull with swept horns and a burning green eye, wings
        // of bare bone with torn violet membranes, a lich's robe open on its ribs and trailing into wisps (no legs), a
        // bone staff crowned with a green flame. Frames: 0-3 hover (wings beating), 4-5 cast (staff raised, jaws open on
        // green fire), 6 hurt, 7-10 death (wings fold, it falls into a heap of bones).
        internal const int WyrmS = 96, WyrmFrames = 11;
        const int PRobe = 1, PBone = 2, PMemB = 3, PBoneB = 4, PMem = 5, PWingBone = 6, PStaff = 7, POrb = 8, PEye = 10, PDark = 11, PFlame = 12, PWisp = 13;

        static void Rot(float x, float y, float ox, float oy, float deg, out float rx, out float ry)
        {
            double a = deg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            rx = ox + (float)((x - ox) * c - (y - oy) * s); ry = oy + (float)((x - ox) * s + (y - oy) * c);
        }

        static void Tri(int[] part, int W, int H, float ax, float ay, float bx, float by, float cx, float cy, int p, int seed, int holes)
        {
            int x0 = (int)Math.Max(0, Math.Min(ax, Math.Min(bx, cx))), x1 = (int)Math.Min(W - 1, Math.Max(ax, Math.Max(bx, cx)));
            int y0 = (int)Math.Max(0, Math.Min(ay, Math.Min(by, cy))), y1 = (int)Math.Min(H - 1, Math.Max(ay, Math.Max(by, cy)));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by), d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy), d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
                bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                if (neg && pos) continue;
                if (holes > 0 && Hash(x, y, seed) % (uint)holes == 0) continue;
                part[y * W + x] = p;
            }
        }

        static void Line(int[] part, int W, int H, float x0, float y0, float x1, float y1, float r, int p)
        {
            int ax = (int)Math.Max(0, Math.Min(x0, x1) - r - 1), bx = (int)Math.Min(W - 1, Math.Max(x0, x1) + r + 1);
            int ay = (int)Math.Max(0, Math.Min(y0, y1) - r - 1), by = (int)Math.Min(H - 1, Math.Max(y0, y1) + r + 1);
            for (int y = ay; y <= by; y++) for (int x = ax; x <= bx; x++) if (Seg(x + 0.5f, y + 0.5f, x0, y0, x1, y1, r)) part[y * W + x] = p;
        }

        static void Disc(int[] part, int W, int H, float cx, float cy, float rx, float ry, int p)
        {
            for (int y = (int)Math.Max(0, cy - ry - 1); y <= Math.Min(H - 1, cy + ry + 1); y++) for (int x = (int)Math.Max(0, cx - rx - 1); x <= Math.Min(W - 1, cx + rx + 1); x++)
                if (Sq((x + 0.5f - cx) / rx) + Sq((y + 0.5f - cy) / ry) <= 1f) part[y * W + x] = p;
        }

        // one wing: from the shoulder, bone arm and fingers with torn membrane between; side -1 = the far (left) wing
        static void Wing(int[] part, int W, int H, float sx, float sy, float deg, int side, bool far, int seed)
        {
            float[][] pts = { new[] { -11f, 10f }, new[] { -19f, 17f }, new[] { -27f, 27f }, new[] { -22f, 30f }, new[] { -14f, 28f }, new[] { -7f, 22f } };
            float[] X = new float[6], Y = new float[6];
            float mir = side < 0 ? 1f : -1f, rot = side < 0 ? -deg : deg; // the far wing reaches left, the near one right; both rise with deg
            for (int i = 0; i < 6; i++) Rot(sx + pts[i][0] * mir, sy + pts[i][1], sx, sy, rot, out X[i], out Y[i]);
            int mem = far ? PMemB : PMem, bone = far ? PBoneB : PWingBone;
            // membrane between the fingers, torn
            Tri(part, W, H, X[1], Y[1], X[2], Y[2], X[3], Y[3], mem, seed, 13);
            Tri(part, W, H, X[1], Y[1], X[3], Y[3], X[4], Y[4], mem, seed + 1, 11);
            Tri(part, W, H, X[0], Y[0], X[4], Y[4], X[5], Y[5], mem, seed + 2, 9);
            float lx, ly; Rot(sx - 5f * mir, sy - 6f, sx, sy, rot, out lx, out ly);
            Tri(part, W, H, sx, sy, X[0], Y[0], X[5], Y[5], mem, seed + 3, 9);
            Tri(part, W, H, sx, sy, X[5], Y[5], lx, ly, mem, seed + 4, 7);
            // bones
            Line(part, W, H, sx, sy, X[0], Y[0], 1.6f, bone);
            Line(part, W, H, X[0], Y[0], X[1], Y[1], 1.3f, bone);
            for (int i = 2; i < 6; i++) Line(part, W, H, X[1], Y[1], X[i], Y[i], 0.8f, bone);
            Disc(part, W, H, X[0], Y[0], 1.8f, 1.8f, bone); // the elbow knuckle
        }

        internal static Color32[] Wyrm(int f)
        {
            int W = WyrmS, H = WyrmS; int[] part = new int[W * H];
            float wing = 0f, arm = 0f, jaw = 0f, fall = 0f, rec = 0f; bool fire = false;
            switch (f)
            {
                case 0: wing = 14f; break; case 1: wing = 2f; break; case 2: wing = -16f; break; case 3: wing = 2f; break;
                case 4: wing = -4f; arm = 1f; jaw = 1f; fire = true; break; case 5: wing = -8f; arm = 1f; jaw = 0.85f; fire = true; break;
                case 6: wing = 26f; arm = 0.25f; jaw = 0.6f; rec = -3f; break;
                default: { float k = (f - 6) / 4f; fall = k; wing = -24f - 66f * k; jaw = 0.85f; break; }
            }
            float cx = 46f + rec, dy = -fall * 22f, sq = 1f - fall * 0.6f;
            Func<float, float> Y = y => 4f + (y - 4f) * sq + dy * (1f - fall * 0.2f); // the fall: everything drops, the robe squashes
            // ---- wings (far, then near): heavy bone, membrane sagging between the fingers ----
            WingL(part, W, H, cx - 7f, Y(47f), wing, true, f);
            WingL(part, W, H, cx + 9f, Y(47f), wing, false, f);
            // ---- the robe ----
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float yy = (y - 4f - dy * (1f - fall * 0.2f)) / sq + 4f; // back to the standing pose
                if (yy > 47f || yy < 3f) continue;
                float hw = 8f + (47f - yy) * 0.27f, sway = (float)Math.Sin(yy * 0.3 + f * 1.2) * 1.1f;
                float u = x + 0.5f - cx - sway;
                if (Math.Abs(u) > hw) continue;
                float hem = 14f + Hash(x, 3, 5) % 5;
                if (yy >= hem) part[y * W + x] = Math.Abs(Math.Abs(u) - 3.5f) < 0.8f && yy > 20f && yy < 44f ? PBone : PRobe; // bone trim down the opening
                else if (fall < 0.6f && Hash(x, y, f + 11) % 3 != 0 && Bayer(x, y) < (int)((yy - 3f) * 1.4f)) part[y * W + x] = PWisp;
            }
            // the open chest (ribs over a spine), the vertebrae belt
            for (int yy = 36; yy <= 45; yy++)
            {
                int y = (int)Y(yy); if (y < 0 || y >= H) continue;
                float hw2 = (46 - yy) * 0.35f + 1.5f;
                for (int x = (int)(cx - hw2); x <= (int)(cx + hw2); x++) if (x >= 0 && x < W) part[y * W + x] = Math.Abs(x + 0.5f - cx) < 0.8f ? PBone : (yy % 2 == 0 ? PBone : PDark);
            }
            for (int x = (int)cx - 9; x <= (int)cx + 9; x++) { int y = (int)Y(34f); if (x >= 0 && x < W && y >= 0 && part[y * W + x] == PRobe) part[y * W + x] = (x % 3 == 0) ? PDark : PBone; }
            // the neck: vertebrae up to the skull
            for (int k = 0; k < 3; k++) Disc(part, W, H, cx + 1f + k * 0.8f, Y(48.5f + k * 2.6f), 2.2f, 1.5f, PBone);
            // skull pauldrons
            Disc(part, W, H, cx - 9f, Y(45f), 4f, 3.2f, PBone); Disc(part, W, H, cx + 10f, Y(45f), 4f, 3.2f, PBone);
            foreach (float px0 in new[] { cx - 10f, cx - 8f, cx + 9f, cx + 11f }) { int ix = (int)px0, iy = (int)Y(45.5f); if (ix >= 0 && ix < W && iy >= 0 && iy < H) part[iy * W + ix] = PDark; }
            // the far arm: a sleeve and a claw
            Line(part, W, H, cx - 10f, Y(43f), cx - 15f, Y(30f), 3f, PRobe);
            Line(part, W, H, cx - 15f, Y(29f), cx - 17f, Y(25f), 1f, PBone); Line(part, W, H, cx - 15f, Y(29f), cx - 14f, Y(24.5f), 0.8f, PBone);
            // ---- the head: a dragon's skull ----
            float hx = cx + 4f, hy = Y(58f) - fall * 4f;
            // horns swept back, crest spikes
            Line(part, W, H, hx - 3f, hy + 4f, hx - 12f, hy + 6f, 2f, PBone); Line(part, W, H, hx - 12f, hy + 6f, hx - 18f, hy + 12f, 1.4f, PBone); Line(part, W, H, hx - 18f, hy + 12f, hx - 19f, hy + 17f, 0.9f, PBone);
            Line(part, W, H, hx - 1f, hy + 5f, hx - 7f, hy + 10f, 1.4f, PBone); Line(part, W, H, hx - 7f, hy + 10f, hx - 9f, hy + 15f, 0.9f, PBone);
            for (int k = 0; k < 3; k++) Line(part, W, H, hx + k * 3f, hy + 5.5f, hx + k * 3f - 1f, hy + 8.5f - k * 0.6f, 0.7f, PBone);
            Disc(part, W, H, hx, hy, 8.5f, 7f, PBone);
            // the snout: a long wedge, its brow over the eye
            for (int y = (int)(hy - 4f); y <= (int)(hy + 4f); y++) for (int x = (int)hx + 3; x <= (int)hx + 30; x++)
            {
                float u = (x - hx - 3f) / 27f, top = hy + 4.5f - u * 3.2f, bot = hy - 3.5f + u * 1.4f;
                if (x >= 0 && x < W && y >= 0 && y < H && y + 0.5f >= bot && y + 0.5f <= top) part[y * W + x] = PBone;
            }
            // the jaw, hinged under the eye
            float jx0 = hx + 2f, jy0 = hy - 3.5f, jx1, jy1; Rot(jx0 + 22f, jy0, jx0, jy0, -jaw * 24f, out jx1, out jy1);
            Line(part, W, H, jx0, jy0, jx1, jy1, 1.6f, PBone);
            if (jaw > 0.2f) Tri(part, W, H, jx0 + 2f, jy0 + 0.5f, hx + 26f, hy - 2.5f, jx1, jy1 + 1.5f, PDark, 0, 0);
            for (int k = 0; k < 8; k++)
            {
                int tx = (int)(hx + 8f + k * 2.4f), ty = (int)(hy - 3.6f + k * 0.12f);
                if (tx >= 0 && tx < W && ty >= 0 && ty < H) part[ty * W + tx] = (k % 2 == 0) ? PBone : PDark;
                if (jaw > 0.2f) { float u = (k + 1) / 9f; int jx = (int)(jx0 + (jx1 - jx0) * u), jy = (int)(jy0 + (jy1 - jy0) * u) + 2; if (jx >= 0 && jx < W && jy >= 0 && jy < H && k % 2 == 0) part[jy * W + jx] = PBone; }
            }
            // the eye under its brow, burning; the nostril
            Disc(part, W, H, hx + 4f, hy + 1f, 2.4f, 2f, PDark);
            Line(part, W, H, hx + 1f, hy + 3.4f, hx + 8f, hy + 2.6f, 0.9f, PBone); // the brow ridge
            int ex = (int)(hx + 4.5f), ey = (int)(hy + 1f);
            if (ex >= 0 && ex + 1 < W && ey >= 0 && ey < H) { part[ey * W + ex] = PEye; part[ey * W + ex + 1] = PEye; }
            int nx = (int)(hx + 25f), ny = (int)(hy + 0.5f); if (nx < W && ny >= 0 && ny < H) part[ny * W + nx] = PDark;
            // ---- the near arm and the staff ----
            float hand = Y(34f + arm * 18f);
            Line(part, W, H, cx + 11f, Y(43f), cx + 19f, hand, 3f, PRobe);
            float sx0 = cx + 21f;
            if (fall < 0.6f)
            {
                float st0 = hand - 24f, st1 = hand + 30f;
                Line(part, W, H, sx0, st0, sx0, st1, 1.1f, PStaff);
                // the claw head holding the orb
                Line(part, W, H, sx0, st1, sx0 - 3f, st1 + 4f, 0.8f, PStaff); Line(part, W, H, sx0, st1, sx0 + 3f, st1 + 4f, 0.8f, PStaff);
                Disc(part, W, H, sx0, st1 + 5f, arm > 0 ? 4f : 3.2f, arm > 0 ? 4f : 3.2f, POrb);
                Line(part, W, H, cx + 19f, hand, sx0, hand, 1.2f, PBone);
            }
            else
            {
                for (int k = 0; k < 6; k++) Line(part, W, H, 22f + k * 9f, 3f + (k % 2), 28f + k * 9f, 4.5f - (k % 3), 1f, PBone); // a heap of bones
            }
            if (fire)
            {
                float fx = hx + 31f, fy = hy - 3f;
                Disc(part, W, H, fx, fy, 4.5f, 3.5f, PFlame); Disc(part, W, H, fx + 7f, fy + (f % 2), 3.5f, 2.8f, PFlame); Disc(part, W, H, fx + 12f, fy - (f % 2), 2.2f, 2f, PFlame);
            }

            // ---- colour ----
            bool[] bone = new bool[W * H], robe = new bool[W * H];
            for (int i = 0; i < part.Length; i++) { bone[i] = part[i] == PBone || part[i] == PWingBone || part[i] == PBoneB || part[i] == PStaff; robe[i] = part[i] == PRobe; }
            int[] db = EdgeDistance(bone, W, H, 3), dr = EdgeDistance(robe, W, H, 3);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x, p = part[i];
                switch (p)
                {
                    case PRobe:
                    {
                        int t = Lit(robe, dr, W, H, x, y, -0.02f);
                        float fold = (float)Math.Sin((x - cx) * 0.55 + Math.Sin(y * 0.12) * 1.4); // soft, wavering folds
                        if (fold > 0.88f) t++; else if (fold < -0.92f && t > 1) t--;
                        px[i] = Rgb(VioletRamp[Math.Max(1, Math.Min(4, t))]); break;
                    }
                    case PBone: case PWingBone: { int t = db[i] == 0 ? 1 : Lit(bone, db, W, H, x, y, 0.1f) + 1; px[i] = Rgb(BoneRamp[Math.Min(6, t)]); break; }
                    case PBoneB: { int t = db[i] == 0 ? 0 : Lit(bone, db, W, H, x, y, -0.15f); px[i] = Rgb(BoneRamp[Math.Max(0, Math.Min(5, t))]); break; }
                    case PStaff: { int t = db[i] == 0 ? 1 : Lit(bone, db, W, H, x, y, -0.05f); px[i] = Rgb(BoneRamp[Math.Max(1, Math.Min(5, t))]); break; }
                    case PMem: { bool vein = Hash(x / 2, y / 5, 3) % 5 == 0; px[i] = Rgba(vein ? VioletRamp[1] : Bayer(x, y) < 5 ? VioletRamp[4] : VioletRamp[3], 230); break; }
                    case PMemB: px[i] = Rgba(Bayer(x, y) < 5 ? VioletRamp[3] : VioletRamp[2], 215); break;
                    case POrb: case PFlame:
                    {
                        int n = 0; for (int dy2 = -2; dy2 <= 2; dy2++) for (int dx2 = -2; dx2 <= 2; dx2++) { int xx = x + dx2, yy = y + dy2; if (xx >= 0 && yy >= 0 && xx < W && yy < H && part[yy * W + xx] == p) n++; }
                        px[i] = Rgb(EctoRamp[n >= 23 ? 6 : n >= 18 ? 5 : n >= 12 ? 4 : 3]); break;
                    }
                    case PEye: px[i] = Rgb(EctoRamp[6]); break;
                    case PDark: px[i] = Rgb(VioletRamp[0]); break;
                    case PWisp: px[i] = Rgba(VioletRamp[3], 150); break;
                }
            }
            // a dark outline round the figure (the game's sprites have one), then the green glows
            Color32[] o = (Color32[])px.Clone();
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x; if (px[i].a > 0) continue;
                bool next = false;
                for (int k = 0; k < 4 && !next; k++) { int xx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), yy = y + (k == 2 ? 1 : k == 3 ? -1 : 0); if (xx >= 0 && yy >= 0 && xx < W && yy < H && px[yy * W + xx].a > 160 && part[yy * W + xx] != PWisp) next = true; }
                if (next) o[i] = Rgb(0x0A0610);
            }
            bool[] hot = new bool[W * H]; for (int i = 0; i < part.Length; i++) hot[i] = part[i] == POrb || part[i] == PFlame || part[i] == PEye;
            Glow(o, hot, W, H, EctoRamp[4], 130);
            return o;
        }

        // A wing from its shoulder: a heavy arm (shoulder, elbow, wrist), four fingers, the membrane sagging between them.
        static void WingL(int[] part, int W, int H, float sx, float sy, float deg, bool far, int seed)
        {
            float[][] pts = { new[] { -14f, 13f }, new[] { -25f, 20f }, new[] { -38f, 29f }, new[] { -36f, 37f }, new[] { -28f, 40f }, new[] { -17f, 36f } };
            float mir = far ? 1f : -1f, rot = far ? -deg : deg;
            float[] X = new float[6], Yy = new float[6];
            for (int i = 0; i < 6; i++) Rot(sx + pts[i][0] * mir, sy + pts[i][1] * 0.9f, sx, sy, rot, out X[i], out Yy[i]);
            int mem = far ? PMemB : PMem, bone = far ? PBoneB : PWingBone;
            // between each pair of fingers the membrane sags toward the wrist (a scalloped trailing edge)
            for (int k = 2; k < 5; k++)
            {
                float mx = (X[k] + X[k + 1]) / 2f * 0.7f + X[1] * 0.3f, my = (Yy[k] + Yy[k + 1]) / 2f * 0.7f + Yy[1] * 0.3f;
                Tri(part, W, H, X[1], Yy[1], X[k], Yy[k], X[k + 1], Yy[k + 1], mem, seed * 7 + k, 29);
                Tri(part, W, H, X[k], Yy[k], X[k + 1], Yy[k + 1], mx, my, 0, 0, 0); // cut the sag back out
            }
            float lx, ly; Rot(sx - 8f * mir, sy - 8f, sx, sy, rot, out lx, out ly);
            Tri(part, W, H, sx, sy, X[0], Yy[0], X[5], Yy[5], mem, seed * 7 + 1, 29);
            Tri(part, W, H, X[0], Yy[0], X[1], Yy[1], X[5], Yy[5], mem, seed * 7 + 2, 29);
            Tri(part, W, H, sx, sy, X[5], Yy[5], lx, ly, mem, seed * 7 + 3, 23);
            Line(part, W, H, sx, sy, X[0], Yy[0], 2.2f, bone);
            Line(part, W, H, X[0], Yy[0], X[1], Yy[1], 1.8f, bone);
            for (int i = 2; i < 6; i++) Line(part, W, H, X[1], Yy[1], X[i], Yy[i], 1.1f, bone);
            Disc(part, W, H, X[0], Yy[0], 2.6f, 2.6f, bone); Disc(part, W, H, X[1], Yy[1], 2f, 2f, bone);
            for (int i = 2; i < 6; i++) Disc(part, W, H, X[i], Yy[i], 1.3f, 1.3f, bone); // claw tips
        }
        internal static Color32[] WyrmStrip() { Color32[][] fr = new Color32[WyrmFrames][]; for (int k = 0; k < WyrmFrames; k++) fr[k] = Wyrm(k); return Strip(fr, WyrmS, WyrmS); }
        #endregion

        // ---------- the game side: sprites, cached ----------
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();
        static Sprite[] Make(string key, Func<Color32[]> pixels, int w, int h, int n, Vector2 pivot)
        {
            Sprite[] r;
            if (cache.TryGetValue(key, out r) && r != null && r.Length > 0 && r[0] != null) return r;
            Texture2D t = new Texture2D(w * n, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_Necro_" + key };
            t.SetPixels32(pixels()); // v2.4.60: built only on a cache miss (it was built on every call: Grave Leap lagged)
            t.Apply(false, true);
            r = new Sprite[n];
            for (int k = 0; k < n; k++) r[k] = Sprite.Create(t, new Rect(k * w, 0, w, h), pivot, AlchemyArt.PPU, 0, SpriteMeshType.FullRect);
            cache[key] = r;
            return r;
        }

        internal static Sprite[] SkullMarks() { return Make("skull", () => SkullMarkStrip(), SkullS, SkullS, 2, new Vector2(0.5f, 0f)); }
        internal static Sprite[] SkullPuffs() { return Make("puff", () => SkullPuffStrip(), PuffS, PuffS, PuffFrames, new Vector2(0.5f, 0.3f)); }
        internal static Sprite ScytheSprite() { return Make("scythe2", () => Scythe(), ScytheS, ScytheS, 1, new Vector2(0.12f, 0.06f))[0]; } // held at the tailbone
        internal static Sprite DartSprite() { return Make("dart", () => BoneDart(), 12, 6, 1, new Vector2(0.5f, 0.5f))[0]; }
        internal static Sprite[] HandBack() { return Make("bonehand", () => HandStrip(false), HandW, HandH, HandFrames, new Vector2(0.5f, 0f)); }
        internal static Sprite[] HandFront() { return Make("bonehandF", () => HandStrip(true), HandW, HandH, HandFrames, new Vector2(0.5f, 0f)); }
        internal static Sprite BellSprite() { return Make("bell2", () => Bell(), BellW, BellH, 1, new Vector2(0.5f, 0.97f))[0]; } // hung from its finial
        internal static Sprite[] Portals() { return Make("portal", () => GravePortalStrip(), PortalW, PortalH, PortalFrames, new Vector2(0.5f, 0.1f)); }
        internal static Sprite HelmSprite() { return Make("helm", () => Helm(), HelmW, HelmH, 1, new Vector2(0.5f, 0.15f))[0]; }
        internal static Sprite[] Wisps() { return Make("wisp", () => WispStrip(), WispW, WispH, WispFrames, new Vector2(0.5f, 0.3f)); }
        internal static Sprite[] Suns() { return Make("blacksun", () => BlackSunStrip(), SunS, SunS, SunFrames, new Vector2(0.5f, 0.5f)); }
        internal static Sprite[] Tendrils() { return Make("tendril", () => TendrilStrip(), TendrilW, TendrilH, TendrilFrames, new Vector2(0.5f, 0.03f)); }
        internal static Sprite[] DarkRings() { return Make("darkring", () => DarkRingStrip(), RingW, RingH, RingFrames, new Vector2(0.5f, 0.5f)); }
        internal static Sprite[] WyrmSprites() { return Make("wyrm", () => WyrmStrip(), WyrmS, WyrmS, WyrmFrames, new Vector2(0.47f, 0.02f)); } // v2.4.77
        internal static Sprite[] BlightPools() { return Make("blight", () => BlightPoolStrip(), PoolW, PoolH, PoolFrames, new Vector2(0.5f, 0.5f)); }

        // v2.4.62: a soft dark vignette with a clear hole in the middle (1 unit across; scale it): Nigredo's darkening.
        // Not pixel art (an overlay), so it's smooth.
        static Sprite vignette;
        internal static Sprite Vignette()
        {
            if (vignette != null) return vignette;
            const int N = 256;
            Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "HB_Necro_vignette" };
            Color32[] px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / (N / 2f) - 1f, dy = (y + 0.5f) / (N / 2f) - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(VignetteHole, VignetteHole * 1.9f, r));
                px[y * N + x] = new Color32(8, 2, 14, (byte)(255 * a));
            }
            t.SetPixels32(px); t.Apply(false, true);
            vignette = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N, 0, SpriteMeshType.FullRect);
            return vignette;
        }
        internal const float VignetteHole = 0.1f; // the clear hole's radius, as a share of the sprite's half-width
    }
}
