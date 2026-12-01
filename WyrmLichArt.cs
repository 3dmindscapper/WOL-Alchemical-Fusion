using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.79: the Bone Wyrm Magus redrawn on Freiya's own frames (the Frost Master's IceBoss sheet, full colour, from the
    // Alt+D Council dump): the user's "Freiya, but an anthro bone-dragon lich". Her parts are told apart by colour and
    // each is redrawn:
    //   ice crown   a crest of bone horns            face      a bone skull, green-burning sockets, fangs
    //   teal coat   a violet lich's robe             gown      shadow-dark, its hem torn into wisps
    //   gold trim   tarnished gold, a green soul-gem sleeves   ribbed bone arms; skeletal hands
    //   ice drips   ectoplasm                         and folded bone wings rising behind her shoulders
    internal static class WyrmLichArt
    {
        #region pure (tools/drawn_true_preview.ps1 renders every frame)
        internal static readonly int[] Bone = { 0x2A2026, 0x54464A, 0x80726E, 0xAEA296, 0xD2C8B8, 0xEEE8DA, 0xFFFFF6 };
        internal static readonly int[] Violet = { 0x120818, 0x24123A, 0x3A1E56, 0x562E78, 0x744696, 0x9668B4 };
        internal static readonly int[] Gown = { 0x0A0610, 0x120A1A, 0x1C1028, 0x261638 };
        internal static readonly int[] Gold = { 0x4A3A16, 0x6E5A26, 0x947C3A, 0xB89C56 };
        internal static readonly int[] Ecto = { 0x1E7E58, 0x3CB47C, 0x7AE0A6, 0xC0FAD4, 0xF4FFF8 };
        internal const int Outline = 0x0A0610;

        enum P { None, Line, Ice, Coat, Skirt, Gold, Gem, Sleeve, Skin, Hand, Drip }

        static void Hsv(Color32 c, out float h, out float s, out float v)
        {
            float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn;
            v = mx; s = mx <= 0f ? 0f : d / mx;
            if (d <= 0f) h = 0f;
            else if (mx == r) h = ((g - b) / d % 6f) / 6f;
            else if (mx == g) h = ((b - r) / d + 2f) / 6f;
            else h = ((r - g) / d + 4f) / 6f;
            if (h < 0f) h += 1f;
        }
        static float Lum(Color32 c) { return (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f; }
        static Color32 Rgb(int v, byte a) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, a); }
        static int Ramp(int[] r, float t) { int i = (int)Math.Round(Math.Max(0f, Math.Min(1f, t)) * (r.Length - 1)); return r[i]; }
        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        static P Classify(Color32 c, int y, int top, int tall)
        {
            if (c.a == 0) return P.None;
            float h, s, v; Hsv(c, out h, out s, out v);
            if (v < 0.07f) return P.Line;
            if (h > 0.5f && h < 0.68f && v > 0.5f && s < 0.55f) return y > top + tall * 0.78f ? P.Drip : P.Ice; // ice: the crown, or drips under the gown
            if (h > 0.47f && h < 0.6f && s > 0.35f && v >= 0.18f) return P.Coat;
            if (v < 0.27f && s < 0.35f) return P.Skirt;
            if (h > 0.08f && h < 0.17f && s > 0.5f && v > 0.82f) return P.Gem;
            if (h > 0.07f && h < 0.17f && s > 0.42f && v >= 0.5f) return P.Gold;
            if (s < 0.1f && v >= 0.4f) return P.Sleeve;
            if (h < 0.11f && s > 0.42f && v < 0.52f) return P.Hand;
            if (h < 0.11f || h > 0.95f) return P.Skin;
            return P.Coat;
        }

        // A frame redrawn. Paper coordinates (y DOWN); returns new pixels the same size.
        internal static Color32[] Repaint(Color32[] src, int w, int h, int seed)
        {
            Color32[] o = new Color32[src.Length];
            int top = h, bottom = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x].a > 0) { top = Math.Min(top, y); bottom = Math.Max(bottom, y); }
            if (bottom < 0) return (Color32[])src.Clone();
            int tall = bottom - top + 1;
            P[] part = new P[src.Length];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) part[y * w + x] = Classify(src[y * w + x], y, top, tall);
            bool body = tall >= 30; // whole figures (the small arm and icicle pieces take colours only)

            // the face: the skin pixels; its darkest ones in the upper half are the sockets
            int fx0 = w, fy0 = h, fx1 = -1, fy1 = -1;
            for (int i = 0; i < src.Length; i++) if (part[i] == P.Skin) { int x = i % w, y = i / w; fx0 = Math.Min(fx0, x); fy0 = Math.Min(fy0, y); fx1 = Math.Max(fx1, x); fy1 = Math.Max(fy1, y); }

            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; Color32 c = src[i]; float l = Lum(c);
                switch (part[i])
                {
                    case P.None: o[i] = c; break;
                    case P.Line: o[i] = Rgb(Outline, c.a); break;
                    case P.Ice:
                    {
                        // a crest of bone horns: the crystals' facets as light and shadow, each horn edged dark
                        float t = (l - 0.62f) * 2.6f + 0.3f;
                        if (src[i].b - src[i].r > 70) t -= 0.2f;
                        bool edge = false;
                        for (int k = 0; k < 4 && !edge; k++) { int xx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), yy = y + (k == 2 ? 1 : k == 3 ? -1 : 0); if (xx < 0 || yy < 0 || xx >= w || yy >= h || part[yy * w + xx] != P.Ice) edge = true; else if (Lum(src[yy * w + xx]) - l > 0.09f) t -= 0.12f; }
                        o[i] = Rgb(edge ? Bone[1] : Ramp(Bone, t), c.a); break;
                    }
                    case P.Coat: o[i] = Rgb(Ramp(Violet, (l - 0.08f) * 1.9f), c.a); break;                    // the lich's robe
                    case P.Skirt: o[i] = Rgb(Ramp(Gown, (l - 0.05f) * 5f), c.a); break;                       // the shadowed gown
                    case P.Gold: o[i] = Rgb(Ramp(Gold, (l - 0.3f) * 2.4f), c.a); break;                       // tarnished gold
                    case P.Gem: o[i] = Rgb(Ecto[(x + y) % 2 == 0 ? 3 : 2], c.a); break;                      // the soul-gem
                    case P.Sleeve: o[i] = Rgb(Ramp(Bone, (l - 0.3f) * 1.6f + (y % 2 == 0 ? 0.12f : -0.05f)), c.a); break; // ribbed bone arms
                    case P.Hand: o[i] = Rgb(Ramp(Bone, (l - 0.2f) * 1.8f), c.a); break;                       // skeletal hands
                    case P.Skin:
                    {
                        bool socket = y < (fy0 + fy1) / 2 + 1 && l < 0.33f;
                        o[i] = socket ? Rgb(Ecto[(x + seed) % 2 == 0 ? 4 : 2], c.a) : Rgb(Ramp(Bone, (l - 0.25f) * 1.6f + 0.35f), c.a);
                        if (!socket && y == fy1 && fy1 - fy0 >= 3) o[i] = Rgb(x % 2 == 0 ? Bone[5] : Bone[0], c.a); // fangs
                        break;
                    }
                    case P.Drip: o[i] = Rgb(Ecto[l > 0.75f ? 3 : 1], c.a); break;
                }
            }
            if (!body) return o;

            // ---- the gown's hem torn into wisps ----
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = h - 1; y >= 0; y--) if (part[y * w + x] == P.Skirt) { low = y; break; }
                if (low < 0) continue;
                int tear = (int)(Hash(x, 3, seed) % 3);
                for (int y = low; y > low - tear && y >= 0; y--) if (part[y * w + x] == P.Skirt) o[y * w + x] = new Color32(0, 0, 0, 0);
                for (int d = 1; d <= 3; d++) { int y = low + d; if (y < h && src[y * w + x].a == 0 && Bayer4[(y & 3) * 4 + (x & 3)] < 9 - d * 3) o[y * w + x] = Rgb(Violet[2], 150); }
            }

            // ---- folded bone wings behind the shoulders: drawn only where nothing of her is ----
            int cy0 = -1, cl = w, cr = -1;
            for (int y = 0; y < h && cy0 < 0; y++) for (int x = 0; x < w; x++) if (part[y * w + x] == P.Coat) { cy0 = y; break; }
            if (cy0 >= 0)
            {
                for (int y = cy0; y <= Math.Min(h - 1, cy0 + 4); y++) for (int x = 0; x < w; x++) if (part[y * w + x] == P.Coat) { cl = Math.Min(cl, x); cr = Math.Max(cr, x); }
                if (cr - cl >= 6)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        float sx = side < 0 ? cl + 1.5f : cr - 0.5f, sy = cy0 + 2.5f;
                        float ex = sx + side * 7f, ey = sy - 6f;   // the folded wing's top joint, up beside the head
                        float tx = sx + side * 11f, ty = sy + 5f;    // a finger trailing down
                        float mx = sx + side * 5f, my = sy + 10f;      // the membrane's low corner
                        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                        {
                            int i = y * w + x; if (src[i].a > 0) continue;
                            float px = x + 0.5f, py = y + 0.5f;
                            bool spar = Near(px, py, sx, sy, ex, ey, 0.75f) || Near(px, py, ex, ey, tx, ty, 0.55f) || Near(px, py, ex, ey, mx, my, 0.5f);
                            bool claw = (px - ex) * (px - ex) + (py - ey + 1.5f) * (py - ey + 1.5f) <= 1.6f;
                            bool mem = InTri(px, py, sx, sy, ex, ey, tx, ty) || InTri(px, py, sx, sy, tx, ty, mx, my);
                            if (spar || claw) o[i] = Rgb(Bone[(side < 0 ? px < ex : px > ex) ? 3 : 2], 255);
                            else if (mem && Hash(x, y, seed + side) % 11 != 0) o[i] = Rgb(Bayer4[(y & 3) * 4 + (x & 3)] < 6 ? Violet[3] : Violet[2], 225);
                        }
                    }
                    // a dark outline round the wings, as the game's sprites have
                    Color32[] w2 = (Color32[])o.Clone();
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x; if (o[i].a > 0) continue;
                        for (int k = 0; k < 4; k++) { int xx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), yy = y + (k == 2 ? 1 : k == 3 ? -1 : 0); if (xx >= 0 && yy >= 0 && xx < w && yy < h && o[yy * w + xx].a > 200 && src[yy * w + xx].a == 0) { w2[i] = Rgb(Outline, 255); break; } }
                    }
                    o = w2;
                }
            }

            // ---- v2.4.80: her ice crown is gone; a dragon's swept horns grow from a bone brow in its place ----
            int ix0 = w, iy0 = h, ix1 = -1, iy1 = -1;
            for (int i = 0; i < src.Length; i++) if (part[i] == P.Ice) { int x = i % w, y = i / w; ix0 = Math.Min(ix0, x); iy0 = Math.Min(iy0, y); ix1 = Math.Max(ix1, x); iy1 = Math.Max(iy1, y); }
            int robe = 0; for (int i = 0; i < src.Length; i++) if (part[i] == P.Skirt || part[i] == P.Gold) robe++;
            if (ix1 >= 0 && iy1 - iy0 >= 4 && cy0 >= 0 && robe >= 15) // figures only (her ice props keep their recolour)
            {
                bool[] crown = new bool[src.Length];
                for (int i = 0; i < src.Length; i++) if (part[i] == P.Ice || (part[i] == P.Line && i / w <= iy1 && i % w >= ix0 - 1 && i % w <= ix1 + 1 && !(fx1 >= 0 && i / w >= fy0))) { crown[i] = true; o[i] = new Color32(0, 0, 0, 0); }
                // the face is the skin just under the crown, inside its width (not the hands)
                int gx0 = w, gy0 = h, gx1 = -1;
                for (int y = iy1 - 2; y <= Math.Min(h - 1, iy1 + 8); y++) for (int x = Math.Max(0, ix0); x <= Math.Min(w - 1, ix1); x++) if (y >= 0 && part[y * w + x] == P.Skin) { gx0 = Math.Min(gx0, x); gx1 = Math.Max(gx1, x); gy0 = Math.Min(gy0, y); }
                bool face = gx1 >= 0;
                float cx = face ? (gx0 + gx1 + 1) / 2f : (ix0 + ix1 + 1) / 2f, hy = face ? gy0 + 0.5f : iy1 - 1.5f;
                float hw = face ? Math.Max(2.5f, Math.Min(4f, (gx1 - gx0 + 1) / 2f + 0.5f)) : 3.5f;
                float span = Math.Max(9f, Math.Min(13f, (iy1 - iy0 + 1) * 0.8f));
                bool[] horn = new bool[src.Length];
                Func<int, bool> free = i => o[i].a == 0 || crown[i];
                // the bone brow: a low dome over the face
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int i = y * w + x; float dx = (x + 0.5f - cx) / (hw + 0.6f), dy = (y + 0.5f - hy) / 3f;
                    bool backFill = !face && crown[i] && y >= hy - 2f && Math.Abs(x + 0.5f - cx) <= hw + 0.6f;
                    if (!backFill && (dy > 0.2f || dx * dx + dy * dy > 1f || !(free(i) || (face && y < hy)))) continue;
                    o[i] = Rgb(Bone[dx < -0.2f && dy < -0.4f ? 5 : dx > 0.45f ? 2 : y % 3 == 0 ? 3 : 4], 255); horn[i] = true;
                }
                // a short central spine on the brow
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int i = y * w + x; if (!free(i) && !horn[i]) continue;
                    if (InTri(x + 0.5f, y + 0.5f, cx - 1.2f, hy - 2f, cx + 1.2f, hy - 2f, cx + 0.3f, hy - 5.5f)) { o[i] = Rgb(x + 0.5f < cx + 0.2f ? Bone[4] : Bone[2], 255); horn[i] = true; }
                }
                // two horns sweeping out and back, ridged, darkening to keratin tips
                foreach (int side in new[] { -1, 1 })
                {
                    float bx = cx + side * (hw - 0.6f), by = hy - 1.2f;
                    float kx = cx + side * (hw + span * 0.75f), ky = hy - span * 0.2f;
                    float tx = cx + side * (hw + span * 0.2f), ty = hy - span;
                    const int N = 56;
                    float[] sx = new float[N + 1], sy = new float[N + 1];
                    for (int k = 0; k <= N; k++) { float t = k / (float)N, u = 1f - t; sx[k] = u * u * bx + 2f * u * t * kx + t * t * tx; sy[k] = u * u * by + 2f * u * t * ky + t * t * ty; }
                    int x0 = (int)Math.Max(0, Math.Min(bx, Math.Min(kx, tx)) - 3), x1 = (int)Math.Min(w - 1, Math.Max(bx, Math.Max(kx, tx)) + 3);
                    int y0 = (int)Math.Max(0, ty - 3), y1 = (int)Math.Min(h - 1, by + 3);
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    {
                        int i = y * w + x; if (!free(i) && !horn[i]) continue;
                        float px = x + 0.5f, py = y + 0.5f; int best = -1; float bd = 1e9f;
                        for (int k = 0; k <= N; k++) { float d = (px - sx[k]) * (px - sx[k]) + (py - sy[k]) * (py - sy[k]); if (d < bd) { bd = d; best = k; } }
                        float tt = best / (float)N, rad = 2.3f * (1f - tt * 0.85f) + 0.2f;
                        if (bd > rad * rad) continue;
                        int kn = Math.Min(N, best + 1), kp = Math.Max(0, best - 1);
                        float vx = sx[kn] - sx[kp], vy = sy[kn] - sy[kp];
                        float side2 = (px - sx[best]) * vy - (py - sy[best]) * vx; // which side of the spine
                        bool lit = side * side2 < 0f;
                        float ring = tt * 7f - (float)Math.Floor(tt * 7f);
                        int tone = lit ? 5 : 3;
                        if (ring < 0.16f && tt < 0.8f) tone -= 2;          // ridges
                        if (tt > 0.86f) tone = lit ? 3 : 2;                // darker tips
                        else if (tt > 0.7f) tone -= 1;
                        o[i] = Rgb(Bone[Math.Max(0, Math.Min(6, tone))], 255); horn[i] = true;
                    }
                }
                // outlined like the game's sprites
                Color32[] w3 = (Color32[])o.Clone();
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int i = y * w + x; if (o[i].a > 0) continue;
                    for (int k = 0; k < 4; k++) { int xx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), yy = y + (k == 2 ? 1 : k == 3 ? -1 : 0); if (xx >= 0 && yy >= 0 && xx < w && yy < h && horn[yy * w + xx]) { w3[i] = Rgb(Outline, 255); break; } }
                }
                o = w3;
            }
            return o;
        }

        static bool Near(float x, float y, float x0, float y0, float x1, float y1, float r)
        {
            float vx = x1 - x0, vy = y1 - y0, l = vx * vx + vy * vy, u = l > 0f ? Math.Max(0f, Math.Min(1f, ((x - x0) * vx + (y - y0) * vy) / l)) : 0f;
            float dx = x - x0 - u * vx, dy = y - y0 - u * vy; return dx * dx + dy * dy <= r * r;
        }
        static bool InTri(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by), d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy), d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
            return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0));
        }
        #endregion
    }
}

namespace WolHybridBosses
{
    // v2.4.79: wears a full-colour design drawn by us (the Council's sheets aren't palette-indexed): every frame from the
    // named sheet is redrawn the first time it shows and swapped in after the animator. Checked on every renderer each
    // frame, so parts that change sheets mid-animation are covered.
    internal class TrueSkin : MonoBehaviour
    {
        internal string SheetName = "IceBoss";
        internal Func<Color32[], int, int, int, Color32[]> Repaint = WyrmLichArt.Repaint;
        internal string Name = "WyrmLich";
        // frames shown as another (v2.4.80: the Wyrm doesn't laugh like Freiya; her laugh frames show her standing one)
        internal Dictionary<string, string> Swap = new Dictionary<string, string> { { "IceBossLaugh", "IceBossIdle" } };
        static readonly Dictionary<string, Sprite> frames = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite> named = new Dictionary<string, Sprite>();
        static Sprite Named(Texture tex, string n)
        {
            string key = tex.GetInstanceID() + "|" + n;
            Sprite s;
            if (named.TryGetValue(key, out s)) return s;
            s = null;
            foreach (Sprite c in Resources.FindObjectsOfTypeAll<Sprite>()) if (c != null && c.texture == tex && c.name == n) { s = c; break; }
            named[key] = s;
            return s;
        }
        static bool warned;

        // v2.4.95: its renderers cached (refreshed every second) instead of searched every frame
        readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
        float nextParts;
        void LateUpdate()
        {
            if (Time.time >= nextParts) { nextParts = Time.time + 1f; parts.Clear(); parts.AddRange(GetComponentsInChildren<SpriteRenderer>()); }
            foreach (SpriteRenderer sr in parts)
            {
                if (sr == null || sr.sprite == null || sr.sprite.texture == null) continue;
                Sprite s = sr.sprite;
                if (s.texture.name != SheetName) continue;
                if (Swap != null) foreach (KeyValuePair<string, string> kv in Swap) if (s.name.StartsWith(kv.Key)) { Sprite alt = Named(s.texture, kv.Value); if (alt != null) s = alt; break; }
                Sprite r = Frame(s);
                if (r != null) sr.sprite = r;
            }
        }

        Sprite Frame(Sprite s)
        {
            string key = Name + "|" + s.GetInstanceID();
            Sprite r;
            if (frames.TryGetValue(key, out r)) return r;
            r = null;
            try
            {
                int sw, sh;
                Color32[] sheet = RobeArt.Sheet(s.texture, out sw, out sh);
                if (sheet != null)
                {
                    Rect tr = s.rect;
                    int x0 = Mathf.RoundToInt(tr.x), y0 = Mathf.RoundToInt(tr.y), w = Mathf.RoundToInt(tr.width), h = Mathf.RoundToInt(tr.height);
                    Color32[] paper = new Color32[w * h]; // top row first, as the art code draws
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) paper[y * w + x] = sheet[(y0 + (h - 1 - y)) * sw + x0 + x];
                    Color32[] o = Repaint(paper, w, h, s.name.GetHashCode());
                    Color32[] px = new Color32[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[(h - 1 - y) * w + x] = o[y * w + x];
                    Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_True_" + s.name };
                    t.SetPixels32(px); t.Apply(false, true);
                    r = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(s.pivot.x / w, s.pivot.y / h), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    r.name = "HB_True_" + s.name;
                }
            }
            catch (Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("TRUE skin " + Name + ": " + ex.Message); } r = null; }
            frames[key] = r;
            return r;
        }
    }
}
