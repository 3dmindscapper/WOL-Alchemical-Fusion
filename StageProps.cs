using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.95: the special stages' props, drawn by us in place of their host stage's (which only took a recolour). Each
    // decoration keeps its place, size, pivot and collider; its picture becomes one of the stage's own, chosen by its
    // shape (tall, wide or squarish), drawn to fit its rectangle:
    //   the Ossuary   a bone pillar crowned with a skull and a green candle; a stone sarcophagus with a skull relief;
    //                 a pile of skulls and bones
    //   the Athanor   a brass furnace chimney glowing at its door; a workbench of flasks and tubes; an alembic flask of
    //                 amber on a brass stand
    //   Chaos         an obsidian obelisk with a violet rune; a floating slab of rubble; a cluster of violet crystal
    //   Radiance      a white pillar with a gold capital; an altar of white stone with candles; a golden brazier of light
    //   Prism         a crystal spire; a row of crystal shards; a prism on a pedestal
    // Animated, breakable, interactive and tiny (decal) sprites keep their own picture (and the stage's tint).
    internal static class StageProps
    {
        #region pure
        // a canvas in paper coordinates (y down), ARGB ints, 0 = clear
        sealed class Canvas
        {
            internal readonly int W, H; internal readonly int[] C;
            internal Canvas(int w, int h) { W = w; H = h; C = new int[w * h]; }
            internal void Set(int x, int y, int c) { if (x >= 0 && y >= 0 && x < W && y < H) C[y * W + x] = c; }
            internal int Get(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H ? C[y * W + x] : 0; }
            // a filled rectangle in fractions of the canvas, shaded lit-left with the ramp (dark..light)
            internal void Box(float x0, float y0, float x1, float y1, int[] ramp, bool bevel = true)
            {
                int ax = (int)(x0 * W), ay = (int)(y0 * H), bx = Math.Max(ax + 1, (int)(x1 * W)), by = Math.Max(ay + 1, (int)(y1 * H));
                for (int y = ay; y < by; y++) for (int x = ax; x < bx; x++)
                {
                    float u = (x - ax + 0.5f) / Math.Max(1, bx - ax);
                    int k = u < 0.25f ? ramp.Length - 1 : u < 0.6f ? ramp.Length - 2 : u < 0.85f ? ramp.Length - 3 : Math.Max(0, ramp.Length - 4);
                    if (bevel && y == ay) k = Math.Min(ramp.Length - 1, k + 1);
                    Set(x, y, ramp[Math.Max(0, k)]);
                }
            }
            internal void Ellipse(float cx, float cy, float rx, float ry, int[] ramp)
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f) / W - cx, dy = (y + 0.5f) / H - cy, d = (dx * dx) / (rx * rx) + (dy * dy) / (ry * ry);
                    if (d > 1f) continue;
                    float lit = -dx / rx * 0.6f - dy / ry * 0.4f;
                    int k = (int)Math.Round((ramp.Length - 1) * Math.Max(0f, Math.Min(1f, 0.45f + lit * 0.55f)));
                    Set(x, y, ramp[k]);
                }
            }
            internal void Tri(float ax, float ay, float bx, float by, float cx, float cy, int[] ramp)
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float px = (x + 0.5f) / W, py = (y + 0.5f) / H;
                    float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by), d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy), d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
                    if ((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0)) continue;
                    float mid = (ax + bx + cx) / 3f;
                    Set(x, y, ramp[px < mid ? ramp.Length - 1 : px < mid + 0.06f ? ramp.Length - 2 : Math.Max(0, ramp.Length - 3)]);
                }
            }
            internal void Px(float fx, float fy, int c) { Set((int)(fx * W), (int)(fy * H), c); }
            // a dark outline round everything drawn
            internal void Outline(int c)
            {
                int[] o = (int[])C.Clone();
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    if (C[y * W + x] != 0) continue;
                    if (Get(x - 1, y) != 0 || Get(x + 1, y) != 0 || Get(x, y - 1) != 0 || Get(x, y + 1) != 0) o[y * W + x] = c;
                }
                Array.Copy(o, C, C.Length);
            }
        }
        static int A(int rgb) { return unchecked((int)0xFF000000) | rgb; }
        static int[] R(params int[] rgb) { int[] r = new int[rgb.Length]; for (int i = 0; i < r.Length; i++) r[i] = A(rgb[i]); return r; }

        static readonly int[] Bone = R(0x54464A, 0x80726E, 0xAEA296, 0xD2C8B8, 0xEEE8DA);
        static readonly int[] GraveStone = R(0x1A171A, 0x332E31, 0x4F484C, 0x6C6468, 0x8A8286);
        static readonly int[] Ecto = R(0x1E7E58, 0x3CB47C, 0x7AE0A6, 0xC0FAD4);
        static readonly int[] Brass = R(0x452C10, 0x6A451A, 0x946626, 0xBE8C36, 0xF0C866);
        static readonly int[] MarbleW = R(0x77716A, 0x979187, 0xB7B1A4, 0xD3CDBE, 0xE8E3D4);
        static readonly int[] Glass = R(0x36525A, 0x5E8A92, 0x9CC6CA, 0xE2F4F4);
        static readonly int[] Amber = R(0xB05E0E, 0xE8962A, 0xFFC864, 0xFFEEB4);
        static readonly int[] Obsidian = R(0x0D0814, 0x1F142E, 0x2A1C3C, 0x37264C, 0x46325E);
        static readonly int[] Violet = R(0x6430B0, 0x9A5CF0, 0xC8A0FF, 0xF0E4FF);
        static readonly int[] Ivory = R(0xAEA496, 0xCCC4B4, 0xE4DECE, 0xF4F0E4, 0xFFFCF4);
        static readonly int[] Gold = R(0x7A5418, 0xB4842C, 0xE0B448, 0xFFDC7E, 0xFFF4C8);
        static readonly int[] Crystal = R(0x3A3A70, 0x5A5AA0, 0x8686CC, 0xB4B4EC, 0xE4E4FF);
        static readonly int[] Spec = R(0xFF4A5A, 0xFF9A3A, 0xFFE24A, 0x5AE070, 0x4AC8F0, 0x6A7CFF, 0xC060F0);

        // shape: 0 tall, 1 wide, 2 squarish; returns ARGB paper pixels
        internal static int[] Draw(string stage, int w, int h, int shape, int seed)
        {
            Canvas c = new Canvas(w, h);
            switch (stage)
            {
                case "Necro":
                    if (shape == 0) { c.Box(0.32f, 0.3f, 0.68f, 1f, Bone); c.Box(0.25f, 0.88f, 0.75f, 1f, GraveStone); c.Ellipse(0.5f, 0.2f, 0.2f, 0.11f, Bone); c.Px(0.43f, 0.2f, A(0x7AE0A6)); c.Px(0.57f, 0.2f, A(0x7AE0A6)); c.Box(0.46f, 0.02f, 0.54f, 0.08f, Ecto); for (float y = 0.38f; y < 0.86f; y += 0.12f) c.Box(0.3f, y, 0.7f, y + 0.03f, GraveStone, false); }
                    else if (shape == 1) { c.Box(0.06f, 0.35f, 0.94f, 1f, GraveStone); c.Box(0.04f, 0.28f, 0.96f, 0.4f, GraveStone); c.Ellipse(0.5f, 0.62f, 0.1f, 0.16f, Bone); c.Px(0.47f, 0.6f, A(0x140E14)); c.Px(0.53f, 0.6f, A(0x140E14)); }
                    else { for (int k = 0; k < 5; k++) { float x = 0.22f + (k % 3) * 0.28f, y = k < 3 ? 0.72f : 0.45f; if (k >= 3) x += 0.14f; c.Ellipse(x, y, 0.15f, 0.15f, Bone); c.Px(x - 0.05f, y, A(0x140E14)); c.Px(x + 0.05f, y, A(0x140E14)); } c.Box(0.1f, 0.88f, 0.9f, 0.96f, Bone, false); }
                    break;
                case "Athanor":
                    if (shape == 0) { c.Box(0.28f, 0.1f, 0.72f, 1f, Brass); c.Box(0.22f, 0.04f, 0.78f, 0.12f, Brass); c.Ellipse(0.5f, 0.76f, 0.13f, 0.08f, Amber); for (float y = 0.2f; y < 0.66f; y += 0.15f) c.Box(0.26f, y, 0.74f, y + 0.025f, Brass, false); }
                    else if (shape == 1) { c.Box(0.04f, 0.55f, 0.96f, 0.68f, Brass); c.Box(0.08f, 0.68f, 0.16f, 1f, Brass); c.Box(0.84f, 0.68f, 0.92f, 1f, Brass); c.Ellipse(0.25f, 0.4f, 0.1f, 0.14f, Glass); c.Ellipse(0.25f, 0.46f, 0.08f, 0.07f, Amber); c.Ellipse(0.58f, 0.36f, 0.09f, 0.18f, Glass); c.Ellipse(0.58f, 0.44f, 0.07f, 0.09f, R(0x2E8A4A, 0x5AC870, 0xB4FFC0)); c.Box(0.32f, 0.2f, 0.52f, 0.24f, Brass, false); c.Ellipse(0.82f, 0.45f, 0.06f, 0.09f, Glass); }
                    else { c.Box(0.3f, 0.82f, 0.7f, 1f, Brass); c.Box(0.46f, 0.62f, 0.54f, 0.84f, Brass); c.Ellipse(0.5f, 0.42f, 0.3f, 0.26f, Glass); c.Ellipse(0.5f, 0.5f, 0.24f, 0.16f, Amber); c.Box(0.45f, 0.05f, 0.55f, 0.2f, Glass); c.Px(0.42f, 0.34f, A(0xFFFFFF)); }
                    break;
                case "Chaos":
                    if (shape == 0) { c.Tri(0.5f, 0f, 0.22f, 1f, 0.78f, 1f, Obsidian); for (float y = 0.35f; y < 0.8f; y += 0.13f) c.Px(0.5f, y, Violet[2]); c.Px(0.5f, 0.3f, Violet[3]); }
                    else if (shape == 1) { c.Box(0.08f, 0.3f, 0.92f, 0.62f, Obsidian); c.Tri(0.2f, 0.62f, 0.5f, 0.92f, 0.8f, 0.62f, Obsidian); for (float x = 0.15f; x < 0.9f; x += 0.17f) c.Px(x, 0.33f, Violet[1]); }
                    else { c.Tri(0.5f, 0.05f, 0.32f, 1f, 0.62f, 1f, Violet); c.Tri(0.25f, 0.35f, 0.12f, 1f, 0.38f, 1f, Violet); c.Tri(0.76f, 0.3f, 0.62f, 1f, 0.9f, 1f, Violet); c.Px(0.47f, 0.2f, A(0xF0E4FF)); }
                    break;
                case "Radiant":
                    if (shape == 0) { c.Box(0.3f, 0.15f, 0.7f, 0.92f, Ivory); c.Box(0.22f, 0.06f, 0.78f, 0.16f, Gold); c.Box(0.22f, 0.9f, 0.78f, 1f, Gold); for (float x = 0.36f; x < 0.66f; x += 0.1f) c.Box(x, 0.18f, x + 0.02f, 0.9f, Ivory, false); }
                    else if (shape == 1) { c.Box(0.08f, 0.45f, 0.92f, 1f, Ivory); c.Box(0.04f, 0.4f, 0.96f, 0.5f, Gold); for (int k = 0; k < 3; k++) { float x = 0.25f + k * 0.25f; c.Box(x - 0.03f, 0.2f, x + 0.03f, 0.4f, Ivory, false); c.Px(x, 0.14f, Gold[4]); c.Px(x, 0.17f, Gold[3]); } }
                    else { c.Box(0.4f, 0.55f, 0.6f, 1f, Gold); c.Ellipse(0.5f, 0.5f, 0.32f, 0.12f, Gold); c.Ellipse(0.5f, 0.3f, 0.18f, 0.22f, R(0xFFDC7E, 0xFFF0B0, 0xFFFAE0, 0xFFFFFF)); }
                    break;
                case "Prism":
                    if (shape == 0) { c.Tri(0.5f, 0f, 0.26f, 1f, 0.74f, 1f, Crystal); for (float y = 0.25f; y < 0.95f; y += 0.12f) c.Px(0.5f + (y - 0.6f) * 0.1f, y, Spec[(int)(y * 10) % 7]); }
                    else if (shape == 1) { for (int k = 0; k < 5; k++) { float x = 0.12f + k * 0.19f, top = 0.2f + (k % 2) * 0.25f; c.Tri(x, top, x - 0.08f, 1f, x + 0.08f, 1f, Crystal); c.Px(x, top + 0.15f, Spec[k % 7]); } }
                    else { c.Box(0.3f, 0.75f, 0.7f, 1f, Crystal); c.Tri(0.5f, 0.1f, 0.26f, 0.75f, 0.74f, 0.75f, Crystal); for (int k = 0; k < 4; k++) c.Px(0.36f + k * 0.09f, 0.7f, Spec[k * 2 % 7]); }
                    break;
            }
            c.Outline(A(0x0A0812));
            return c.C;
        }
        #endregion

        // ---------- the game side ----------
        static readonly Dictionary<string, Sprite> made = new Dictionary<string, Sprite>();
        internal static string StageOf(StageVariant v)
        {
            switch (v) { case StageVariant.Necro: return "Necro"; case StageVariant.Athanor: return "Athanor"; case StageVariant.Chaos: return "Chaos"; case StageVariant.Radiant: return "Radiant"; case StageVariant.Prism: return "Prism"; }
            return null;
        }

        // A prop for this decoration, or null when it keeps its own (animated, breakable, interactive, tiny).
        internal static Sprite For(StageVariant v, SpriteRenderer sr)
        {
            string stage = StageOf(v);
            if (stage == null || sr == null || sr.sprite == null || RecolorEngine.PaletteSprite(sr)) return null;
            if (sr.GetComponentInParent<Animator>() != null || sr.GetComponentInParent<Entity>() != null) return null;
            if (sr.GetComponentInParent<Collider2D>() != null && sr.GetComponentInParent<Rigidbody2D>() != null) return null; // pushed / broken things
            Rect r = sr.sprite.rect;
            int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
            if (w < 10 || h < 10 || w > 96 || h > 128) return null; // decals and big set pieces keep their own
            int shape = h > w * 1.35f ? 0 : w > h * 1.35f ? 1 : 2;
            string key = stage + "|" + w + "x" + h + "|" + shape + "|" + sr.sprite.pivot.x + "," + sr.sprite.pivot.y + "|" + sr.sprite.pixelsPerUnit;
            Sprite s;
            if (made.TryGetValue(key, out s)) return s;
            try
            {
                int[] paper = Draw(stage, w, h, shape, key.GetHashCode());
                Color32[] px = new Color32[w * h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int c = paper[y * w + x]; px[(h - 1 - y) * w + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)((c >> 24) & 255)); }
                Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_Prop_" + stage };
                t.SetPixels32(px); t.Apply(false, true);
                s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(sr.sprite.pivot.x / w, sr.sprite.pivot.y / h), sr.sprite.pixelsPerUnit);
                s.name = "HB_Prop_" + stage;
            }
            catch (Exception) { s = null; }
            made[key] = s;
            return s;
        }
    }
}
