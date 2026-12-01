using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.62: a Revenant's own body turned into a ghost of itself, not a tint over it. The enemy's sheet is palette
    // indexed (each pixel's red channel is a colour slot, the material's _Palette holds the colours), so:
    //   - its palette is remapped onto a spectral ramp (dark teal to ghost white), with a few slots the sheet never uses
    //     taken over for the new parts: a glowing rim, burning eyes, wisps, bone;
    //   - each animation frame is repainted the first time it shows: its dark outline turns into a glowing rim, the dark
    //     slit of its visor or eyes burns green, its legs dissolve downward into ragged wisps (no feet: it floats), and the
    //     giant grows curling bone horns out of its helm.
    // Frames are swapped in after the animator runs (LateUpdate), like RobeWearer does for the wizards' robes.
    // v2.4.69: a skin's look. One ramp maps every colour by brightness (the ghosts), or three do, by material: Metal for
    // the greys (armour, steel), Skin for warm skin tones, Ramp for everything else (cloth). The new parts' colours,
    // and which repaints it gets: Fade (no feet, wisps), Rim (a glowing outline), Ragged (a torn hem), always eyes.
    internal sealed class SkinStyle
    {
        internal string Name; internal int Id;
        internal int[] Ramp, Metal, Skin;
        internal int Eye, RimRgb, Wisp, BoneRgb = 0xE2EADC, BoneDark = 0x8A9A90;
        internal bool Fade, Rim, Ragged;
        internal float Alpha = 1f; // see-through, when the skin keeps its own tint (stage enemies)
        internal Color Outline = new Color(0.42f, 1f, 0.78f, 1f);
    }

    internal static class SkinStyles
    {
        static readonly int[] GhostRamp = { 0x061614, 0x0E2E2C, 0x1A4C46, 0x2A706A, 0x44988A, 0x6CC0A8, 0xA2E2C8, 0xDAFAEC };
        static readonly int[] WraithRamp = { 0x0C0818, 0x1E1436, 0x342458, 0x4E3A7C, 0x6E58A0, 0x9A84C4, 0xC8B8E4, 0xF0E8FF };
        static readonly int[] ShadeRamp = { 0x040208, 0x0A0612, 0x140C20, 0x20142E, 0x2E1E40, 0x463058, 0x6A5080, 0x9A84B0 };
        static readonly int[] Rust = { 0x120E12, 0x241C22, 0x3A2E32, 0x524246, 0x6C5A58, 0x88766E, 0xA89488, 0xC8B8A8 };
        static readonly int[] Cloth = { 0x0C0610, 0x1C0E26, 0x2E1840, 0x44265C, 0x5C3878, 0x7A5298, 0x9C74B8, 0xC0A0D8 };
        static readonly int[] BoneR = { 0x2A2026, 0x443838, 0x625450, 0x82726A, 0xA29482, 0xC2B6A0, 0xDED6C2, 0xF6F2E4 };
        static readonly int[] RotR = { 0x0C1408, 0x18260E, 0x283C16, 0x3C5420, 0x546E2C, 0x72883E, 0x96A65A, 0xBCC880 };

        // a Revenant (yours): the spectral teal ghost
        internal static readonly SkinStyle Ghost = new SkinStyle { Name = "Ghost", Id = 0, Ramp = GhostRamp, Eye = 0xD8FF8A, RimRgb = 0x6EF0C0, Wisp = 0x3A9A86, Fade = true, Rim = true };
        // the Ossuary's dead (v2.4.69)
        internal static readonly SkinStyle Wraith = new SkinStyle { Name = "Wraith", Id = 1, Ramp = WraithRamp, Eye = 0x9CFFC4, RimRgb = 0xB8A0F0, Wisp = 0x5A4888, Fade = true, Rim = true, Alpha = 0.82f, Outline = new Color(0.72f, 0.6f, 1f, 1f) };
        internal static readonly SkinStyle Shade = new SkinStyle { Name = "Shade", Id = 2, Ramp = ShadeRamp, Eye = 0x8CFFB0, RimRgb = 0x6A50A0, Wisp = 0x2A1E40, Fade = true, Rim = true, Alpha = 0.86f, Outline = new Color(0.45f, 0.32f, 0.7f, 1f) };
        internal static readonly SkinStyle GraveKnight = new SkinStyle { Name = "GraveKnight", Id = 3, Ramp = Cloth, Metal = Rust, Skin = BoneR, Eye = 0x8CFFB0, RimRgb = 0x7AE0A6, Wisp = 0x44265C, Ragged = true };
        internal static readonly SkinStyle BoneMage = new SkinStyle { Name = "BoneMage", Id = 4, Ramp = Cloth, Metal = BoneR, Skin = BoneR, Eye = 0x8CFFB0, RimRgb = 0x7AE0A6, Wisp = 0x44265C, Ragged = true };
        internal static readonly SkinStyle Gravecaller = new SkinStyle { Name = "Gravecaller", Id = 5, Ramp = Cloth, Metal = BoneR, Skin = BoneR, Eye = 0xB4FF7A, RimRgb = 0x7AE0A6, Wisp = 0x44265C, Ragged = true };
        internal static readonly SkinStyle Plague = new SkinStyle { Name = "Plague", Id = 6, Ramp = RotR, Eye = 0xE8FF6A, RimRgb = 0x96A65A, Wisp = 0x3C5420 };
    }

    internal class GhostSkin : MonoBehaviour
    {
        internal bool Giant;
        internal SkinStyle Style = SkinStyles.Ghost; // v2.4.69
        internal bool OwnTint; // v2.4.69: a stage enemy (no Revenant tinting it): the skin sets its see-through itself

        const int Glow = 0, Rim = 1, Wisp = 2, Bone = 3, BoneDark = 4, Extra = 5;

        sealed class SheetInfo { internal int Slots; internal int[] Free; internal int FreeCount; internal float[] Lum; }
        static readonly Dictionary<int, SheetInfo> infos = new Dictionary<int, SheetInfo>();       // by sheet texture + palette
        static readonly Dictionary<string, Texture2D> ghostPalettes = new Dictionary<string, Texture2D>(); // by original palette texture + style
        static readonly Dictionary<long, Sprite> frames = new Dictionary<long, Sprite>();          // by source sprite (+ giant)
        static bool warned;

        readonly List<SpriteRenderer> bodies = new List<SpriteRenderer>();
        readonly Dictionary<Material, Texture> originals = new Dictionary<Material, Texture>();
        readonly Dictionary<Material, Texture2D> mine = new Dictionary<Material, Texture2D>();
        internal bool Skinned(SpriteRenderer sr) { return bodies.Contains(sr); }

        void Start()
        {
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
                if (sr != null && RecolorEngine.PaletteSprite(sr) && sr.sprite != null && !sr.name.StartsWith("HB_")) bodies.Add(sr);
            Plugin.Log.LogInfo("NECRO " + Style.Name + " skin on " + name + ": " + bodies.Count + " body part(s)" + (Giant ? " (giant: horns)" : ""));
        }

        void OnDestroy()
        {
            foreach (KeyValuePair<Material, Texture> kv in originals) if (kv.Key != null && kv.Value != null) try { kv.Key.SetTexture("_Palette", kv.Value); } catch (Exception) { }
        }

        void LateUpdate()
        {
            for (int i = 0; i < bodies.Count; i++)
            {
                SpriteRenderer sr = bodies[i];
                if (sr == null) continue;
                try
                {
                    Material m = sr.material;
                    Texture cur = m.GetTexture("_Palette");
                    Texture2D ours;
                    if (cur != null && !(mine.TryGetValue(m, out ours) && ours == cur))
                    {
                        Texture src = originals.ContainsKey(m) ? originals[m] : cur;
                        ours = GhostPalette(src, sr.sprite != null ? sr.sprite.texture : null, Style);
                        if (ours != null) { if (!originals.ContainsKey(m)) originals[m] = cur; m.SetTexture("_Palette", ours); mine[m] = ours; }
                    }
                    if (Giant && m.HasProperty("_OutlineColor")) { m.SetColor("_OutlineColor", Style.Outline); if (m.HasProperty("_OutlineColor2")) m.SetColor("_OutlineColor2", Style.Outline * 0.6f); }
                    if (OwnTint && Style.Alpha < 1f) { Color c0 = sr.color; if (Mathf.Abs(c0.a - Style.Alpha) > 0.01f) sr.color = new Color(c0.r, c0.g, c0.b, Style.Alpha); }
                    Sprite s = sr.sprite;
                    if (s == null || s.name.StartsWith("HB_Ghost")) continue;
                    Sprite r = Frame(s, originals.ContainsKey(m) ? originals[m] : cur);
                    if (r != null) sr.sprite = r;
                }
                catch (Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("NECRO ghost skin: " + ex.Message); } }
            }
        }

        // ---------- the sheet: how many slots, which ones it never uses, how bright each one is ----------
        static SheetInfo Info(Texture sheet, Texture palette)
        {
            if (sheet == null || palette == null) return null;
            int key = sheet.GetInstanceID() * 31 + palette.GetInstanceID();
            SheetInfo si;
            if (infos.TryGetValue(key, out si)) return si;
            si = null;
            try
            {
                int pw, ph, sw, sh;
                Color32[] pal = IntroUI.ReadAll(palette, out pw, out ph);
                Color32[] px = RobeArt.Sheet(sheet, out sw, out sh);
                if (pal != null && px != null && pw >= 4)
                {
                    int slots = Mathf.Max(2, pw / 2);
                    bool[] used = new bool[slots];
                    for (int i = 0; i < px.Length; i++) if (px[i].a > 0) used[Mathf.Min(slots - 1, px[i].r * slots / 256)] = true;
                    float[] lum = new float[slots];
                    for (int s = 0; s < slots; s++)
                    {
                        int x = Mathf.Min(pw - 1, s * pw / slots); float sum = 0f;
                        for (int y = 0; y < ph; y++) { Color32 c = pal[y * pw + x]; sum += (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f; }
                        lum[s] = sum / Mathf.Max(1, ph);
                    }
                    List<int> free = new List<int>();
                    for (int s = slots - 1; s >= 2 && free.Count < Extra; s--) if (!used[s]) free.Add(s);
                    int freeCount = free.Count;
                    // v2.4.63: most sheets use every slot: the parts without a free slot borrow the existing slot whose
                    // ghost colour is closest to what they need (the palette maps by brightness: eyes the brightest, the
                    // rim a bright teal, wisps and dark bone mid-teal, bone near white)
                    float[] want = { 2f, 0.66f, 0.42f, 0.86f, 0.4f };
                    for (int f = freeCount; f < Extra; f++)
                    {
                        int best = -1; float bd = float.MaxValue;
                        for (int s = 1; s < slots; s++)
                        {
                            if (!used[s]) continue;
                            float l = Mathf.Clamp01((lum[s] - 0.06f) * 1.15f), d = want[f] > 1f ? -l : Mathf.Abs(l - want[f]);
                            if (d < bd) { bd = d; best = s; }
                        }
                        free.Add(best >= 0 ? best : slots - 1);
                    }
                    si = new SheetInfo { Slots = slots, Free = free.ToArray(), FreeCount = freeCount, Lum = lum };
                    Plugin.Log.LogInfo("NECRO ghost sheet " + sheet.name + ": " + slots + " slots, " + freeCount + " free for the ghost's parts (the rest borrow existing slots)");
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("NECRO ghost sheet: " + ex.Message); }
            infos[key] = si;
            return si;
        }

        static byte ValueOf(int slot, int slots) { return (byte)Mathf.Min(255, (int)((slot + 0.5f) * 256f / slots)); }
        static Color32 Rgb(int v, byte a) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, a); }

        // ---------- the palette: every row's colours by brightness onto the ghost ramp, the free slots given the new parts ----------
        static int Map(int[] ramp, float l) { return ramp[Mathf.Clamp(Mathf.RoundToInt(l * (ramp.Length - 1)), 0, ramp.Length - 1)]; }

        static Texture2D GhostPalette(Texture src, Texture sheet, SkinStyle st)
        {
            if (src == null) return null;
            Texture2D t;
            string id = src.GetInstanceID() + "|" + st.Name;
            if (ghostPalettes.TryGetValue(id, out t) && t != null) return t;
            int pw, ph;
            Color32[] pal = IntroUI.ReadAll(src, out pw, out ph);
            if (pal == null) return null;
            Color32[] o = new Color32[pal.Length];
            for (int i = 0; i < pal.Length; i++)
            {
                Color32 c = pal[i];
                float l = (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f;
                l = Mathf.Clamp01((l - 0.06f) * 1.15f);
                int[] ramp = st.Ramp;
                if (st.Metal != null || st.Skin != null)
                {
                    // by material: greys are metal, warm mid-saturated tones are skin, the rest cloth
                    float h, sat, v;
                    Color.RGBToHSV(new Color(c.r / 255f, c.g / 255f, c.b / 255f), out h, out sat, out v);
                    if (sat < 0.2f && st.Metal != null) ramp = st.Metal;
                    else if (st.Skin != null && (h < 0.12f || h > 0.95f) && sat < 0.62f && v > 0.42f) ramp = st.Skin;
                }
                o[i] = Rgb(Map(ramp, l), c.a);
            }
            SheetInfo si = Info(sheet, src);
            if (si != null)
            {
                int[] rgb = { st.Eye, st.RimRgb, st.Wisp, st.BoneRgb, st.BoneDark };
                for (int f = 0; f < si.FreeCount && f < rgb.Length; f++)
                {
                    int x0 = si.Free[f] * pw / si.Slots, x1 = Mathf.Max(x0 + 1, (si.Free[f] + 1) * pw / si.Slots);
                    for (int y = 0; y < ph; y++) for (int x = x0; x < x1 && x < pw; x++) o[y * pw + x] = Rgb(rgb[f], (byte)(f == Wisp ? 200 : 255));
                }
            }
            t = new Texture2D(pw, ph, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_GhostPalette" };
            t.SetPixels32(o);
            t.Apply(false, true);
            ghostPalettes[id] = t;
            return t;
        }

        // ---------- a frame repainted ----------
        Sprite Frame(Sprite s, Texture palette)
        {
            long key = ((long)s.GetInstanceID() << 5) | ((long)Style.Id << 1) | (Giant ? 1L : 0L);
            Sprite r;
            if (frames.TryGetValue(key, out r)) return r;
            r = null;
            try
            {
                SheetInfo si = Info(s.texture, palette);
                int sw, sh;
                Color32[] sheet = RobeArt.Sheet(s.texture, out sw, out sh);
                if (si != null && sheet != null)
                {
                    Rect tr = s.rect;
                    int x0 = Mathf.RoundToInt(tr.x), y0 = Mathf.RoundToInt(tr.y), w = Mathf.RoundToInt(tr.width), h = Mathf.RoundToInt(tr.height);
                    Color32[] src = new Color32[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) src[y * w + x] = sheet[(y0 + y) * sw + (x0 + x)];
                    int H;
                    Color32[] px = Repaint(src, w, h, si, Giant, Style, s.GetInstanceID(), out H);
                    Texture2D t = new Texture2D(w, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_Ghost_" + s.name };
                    t.SetPixels32(px);
                    t.Apply(false, true);
                    r = Sprite.Create(t, new Rect(0, 0, w, H), new Vector2(s.pivot.x / w, s.pivot.y / H), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    r.name = "HB_Ghost_" + s.name;
                }
            }
            catch (Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("NECRO ghost frame: " + ex.Message); } r = null; }
            frames[key] = r;
            return r;
        }

        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static float Bayer(int x, int y) { return Bayer4[(y & 3) * 4 + (x & 3)] / 16f; }

        // Rows are bottom first. Pad rows go on top (the horns).
        static Color32[] Repaint(Color32[] src, int w, int h, SheetInfo si, bool giant, SkinStyle st, int seed, out int H)
        {
            int slots = si.Slots;
            Func<int, bool> has = f => si.Free.Length > f;
            Func<int, byte> val = f => ValueOf(si.Free[f], slots);
            Func<Color32, int> slotOf = c => Mathf.Min(slots - 1, c.r * slots / 256);
            bool[] m = new bool[w * h];
            int minY = h, maxY = -1, minX = w, maxX = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x].a > 0) { m[y * w + x] = true; minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); }
            int pad = giant && has(BoneDark) ? 8 : 0;
            H = h + pad;
            Color32[] o = new Color32[w * H];
            Array.Copy(src, o, src.Length);
            if (maxY < 0) return o;
            int tall = maxY - minY + 1;
            Func<int, int, bool> In = (x, y) => x >= 0 && y >= 0 && x < w && y < h && m[y * w + x];
            Func<int, int, bool> edge = (x, y) => !In(x - 1, y) || !In(x + 1, y) || !In(x, y - 1) || !In(x, y + 1);

            // the burning eyes: in the head (the top fifth), the dark pixels inside the figure; when there are many (a dark
            // helm), only the row that has the most (the visor's slit)
            if (has(Glow))
            {
                int headLo = maxY - Math.Max(3, tall / 5);
                Dictionary<int, List<int>> rows = new Dictionary<int, List<int>>();
                for (int y = headLo; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
                {
                    if (!In(x, y) || edge(x, y)) continue;
                    if (si.Lum[slotOf(src[y * w + x])] > 0.24f) continue;
                    List<int> l; if (!rows.TryGetValue(y, out l)) rows[y] = l = new List<int>(); l.Add(x);
                }
                int total = 0; foreach (List<int> l in rows.Values) total += l.Count;
                List<int[]> burn = new List<int[]>();
                if (total > 0 && total <= 8) { foreach (KeyValuePair<int, List<int>> kv in rows) foreach (int x in kv.Value) burn.Add(new[] { x, kv.Key }); }
                else if (total > 0)
                {
                    int best = -1; foreach (KeyValuePair<int, List<int>> kv in rows) if (best < 0 || kv.Value.Count > rows[best].Count) best = kv.Key;
                    List<int> xs = rows[best]; int keep = Math.Min(6, xs.Count), start = (xs.Count - keep) / 2;
                    for (int k = start; k < start + keep; k++) burn.Add(new[] { xs[k], best });
                }
                foreach (int[] b in burn) o[b[1] * w + b[0]] = With(src[b[1] * w + b[0]], val(Glow));
            }

            // the glowing rim: the outer outline's dark pixels (above the wisps)
            int fadeTop = minY + Mathf.RoundToInt(tall * 0.34f);
            if (!st.Fade) fadeTop = minY;
            if (st.Rim && has(Rim))
                for (int y = fadeTop; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
                {
                    if (!In(x, y) || !edge(x, y)) continue;
                    if (si.Lum[slotOf(src[y * w + x])] < 0.3f) o[y * w + x] = With(src[y * w + x], val(Rim));
                }

            // v2.4.69: a torn hem (the stage's grave knights, mages): the figure's bottom rows ripped away column by column
            if (st.Ragged)
                for (int x = minX; x <= maxX; x++)
                {
                    int tear = (int)(((uint)(x * 374761393 + seed * 668265263) >> 13) % 4); // 0..3 rows gone in this column
                    for (int y = minY; y < minY + tear && y <= maxY; y++) if (In(x, y) && Bayer(x, y) < 0.8f) { Color32 c = src[y * w + x]; c.a = 0; o[y * w + x] = c; }
                }

            // no feet: the bottom third dissolves downward into ragged wisps, each column waving
            float span = Math.Max(1, fadeTop - minY);
            for (int y = minY; y < fadeTop; y++) for (int x = minX; x <= maxX; x++)
            {
                if (!In(x, y)) continue;
                float t = (fadeTop - y) / span; // 0 at the top of the fade, 1 at the bottom
                float wave = Mathf.Sin(x * 0.9f + seed * 0.37f) * 0.16f + Mathf.Sin(x * 0.31f + 1.7f) * 0.1f;
                float b = Bayer(x, y);
                if (b < t * 1.2f - 0.28f + wave) { Color32 c = src[y * w + x]; c.a = 0; o[y * w + x] = c; }
                else if (has(Wisp) && (b < t * 1.2f + 0.02f + wave || edge(x, y))) o[y * w + x] = With(src[y * w + x], val(Wisp));
            }

            // the giant's horns: curling bone out of the sides of its helm, up into the pad rows
            if (pad > 0)
            {
                Color32 basis = src[maxY * w + minX]; for (int x = minX; x <= maxX; x++) if (In(x, maxY)) { basis = src[maxY * w + x]; break; }
                int top = maxY, sum = 0, n = 0;
                for (int y = Math.Max(minY, top - 3); y <= top; y++) for (int x = minX; x <= maxX; x++) if (In(x, y)) { sum += x; n++; }
                float cx = n > 0 ? sum / (float)n : (minX + maxX) / 2f;
                int headW = 0; for (int x = minX; x <= maxX; x++) if (In(x, top - 3)) headW++;
                float half = Mathf.Clamp(headW / 2f, 3f, 7f);
                foreach (int side in new[] { -1, 1 })
                {
                    // base on the helm's side, out and up, the tip hooking inward
                    Vector2 a = new Vector2(cx + side * (half - 0.5f), top - 2.5f), b2 = new Vector2(cx + side * (half + 3.2f), top + 2.5f), c2 = new Vector2(cx + side * (half + 2.2f), top + 7.2f);
                    for (int y = top - 4; y < H; y++) for (int x = 0; x < w; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        bool seg1 = Near(px, py, a, b2, 1.6f), seg2 = Near(px, py, b2, c2, 1.05f);
                        if (!seg1 && !seg2) continue;
                        bool lit = side < 0 ? px < (seg1 ? Mathf.Lerp(a.x, b2.x, 0.5f) : b2.x) + 0.2f : py > (seg1 ? (a.y + b2.y) / 2f : (b2.y + c2.y) / 2f);
                        bool tip = seg2 && py > c2.y - 1.5f;
                        int f = tip && has(Glow) ? Glow : lit ? Bone : BoneDark;
                        o[y * w + x] = With(basis, val(f));
                    }
                }
            }
            return o;
        }

        // a pixel with only its slot changed (the sheet's other channels kept as they were)
        static Color32 With(Color32 basis, byte slotValue) { basis.r = slotValue; return basis; }

        static bool Near(float x, float y, Vector2 a, Vector2 b, float r)
        {
            float vx = b.x - a.x, vy = b.y - a.y, l = vx * vx + vy * vy;
            float u = l > 0f ? Mathf.Clamp01(((x - a.x) * vx + (y - a.y) * vy) / l) : 0f;
            float dx = x - a.x - u * vx, dy = y - a.y - u * vy;
            return dx * dx + dy * dy <= r * r;
        }
    }
}
