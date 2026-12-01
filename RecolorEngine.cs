using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v0.6.5: the recolour engine (ROADMAP 6a), the base of arcana infusion, used first on variant enemies' attacks.
    // Vanilla paints each element into its arcana's animated sprite sheets, so an element's look is carried by
    // recolouring the art itself: every pixel's brightness is mapped onto that element's ramp (a gradient map), so
    // shadows, mid-tones and highlights land where the element puts them (brown earth, near-black chaos, white ice...),
    // animation and detail intact. Animated sprites get a recoloured twin of each frame, swapped in right after the
    // Animator sets it (RecolorSprites). Particles, trails, lines and lights are mapped onto the same ramp.
    internal static class ElementRamps
    {
        static Color C(float r, float g, float b) { return new Color(r, g, b); }

        static readonly Dictionary<string, Color[]> ramps = new Dictionary<string, Color[]>
        {
            { "Fire",    new[] { C(0.35f, 0.04f, 0.02f), C(0.85f, 0.22f, 0.04f), C(1f, 0.55f, 0.1f), C(1f, 0.85f, 0.35f), C(1f, 0.98f, 0.85f) } },
            { "Water",   new[] { C(0.03f, 0.08f, 0.3f), C(0.08f, 0.3f, 0.75f), C(0.25f, 0.6f, 1f), C(0.65f, 0.88f, 1f), C(0.92f, 0.98f, 1f) } },
            { "Ice",     new[] { C(0.25f, 0.4f, 0.6f), C(0.5f, 0.72f, 0.9f), C(0.75f, 0.9f, 1f), C(0.95f, 0.98f, 1f), C(1f, 1f, 1f) } },
            { "Earth",   new[] { C(0.18f, 0.1f, 0.04f), C(0.38f, 0.22f, 0.1f), C(0.58f, 0.4f, 0.2f), C(0.78f, 0.62f, 0.38f), C(0.93f, 0.85f, 0.66f) } },
            { "Thunder", new[] { C(0.25f, 0.22f, 0.03f), C(0.6f, 0.52f, 0.05f), C(0.98f, 0.85f, 0.15f), C(1f, 0.96f, 0.55f), C(1f, 1f, 0.92f) } },
            { "Wind",    new[] { C(0.05f, 0.25f, 0.22f), C(0.2f, 0.55f, 0.45f), C(0.5f, 0.85f, 0.7f), C(0.8f, 0.98f, 0.88f), C(0.97f, 1f, 0.97f) } },
            { "Slate",   new[] { C(0.12f, 0.15f, 0.14f), C(0.2f, 0.25f, 0.23f), C(0.32f, 0.38f, 0.35f), C(0.48f, 0.54f, 0.5f), C(0.72f, 0.77f, 0.74f) } }, // v2.4.46: the coffin block when its palette can't be found
            { "Slime",   new[] { C(0.08f, 0.2f, 0.05f), C(0.22f, 0.45f, 0.12f), C(0.42f, 0.7f, 0.22f), C(0.68f, 0.88f, 0.4f), C(0.9f, 0.98f, 0.7f) } }, // v2.4.43: Hive Brood's slimes when the blob's palette is missing
            { "Chaos",   new[] { C(0.08f, 0.02f, 0.14f), C(0.3f, 0.08f, 0.48f), C(0.62f, 0.35f, 0.95f), C(0.85f, 0.72f, 1f) } },
            { "Pure",    new[] { C(0.32f, 0.32f, 0.4f), C(0.6f, 0.6f, 0.7f), C(0.84f, 0.85f, 0.92f), C(0.96f, 0.97f, 1f), C(1f, 1f, 1f) } }, // v1.1.0: the White Alchemist / White Mantle
            { "Radiant", new[] { C(0.55f, 0.38f, 0.12f), C(0.95f, 0.72f, 0.25f), C(1f, 0.93f, 0.65f), C(1f, 1f, 0.96f) } },
            { "Necro",   new[] { C(0.08f, 0.04f, 0.12f), C(0.3f, 0.16f, 0.4f), C(0.6f, 0.45f, 0.66f), C(0.86f, 0.82f, 0.76f), C(1f, 0.98f, 0.92f) } }, // v2.4.60: necromancy (violet-black to bone)
            { "Athanor", new[] { C(0.16f, 0.1f, 0.05f), C(0.42f, 0.27f, 0.1f), C(0.74f, 0.52f, 0.2f), C(0.96f, 0.8f, 0.42f), C(1f, 0.95f, 0.78f) } }, // v2.4.81: the Athanor (brass to gold)
            { "Philosopher", new[] { C(0.22f, 0.15f, 0.08f), C(0.56f, 0.5f, 0.42f), C(0.84f, 0.8f, 0.72f), C(0.97f, 0.94f, 0.86f), C(1f, 0.84f, 0.42f) } }, // v2.4.83: the Philosopher's Golem (marble, gold at its brightest)
            { "Rot",     new[] { C(0.06f, 0.12f, 0.04f), C(0.2f, 0.32f, 0.1f), C(0.42f, 0.58f, 0.18f), C(0.66f, 0.82f, 0.36f), C(0.88f, 0.98f, 0.66f) } },  // v2.4.60: an arcana rotted at Tomix (sickly green)
            { "Rubedo",  new[] { C(0.25f, 0.02f, 0.05f), C(0.62f, 0.06f, 0.1f), C(0.88f, 0.22f, 0.12f), C(1f, 0.62f, 0.2f), C(1f, 0.9f, 0.62f) } }, // v2.2.0: the red stage of the Great Work (crimson to gold)
        };

        // v1.1.13: a dual key "A+B" (a dual signature's look) is a two-tone ramp: A's colours in the shadows and
        // mid-tones, B's in the highlights, blended across the middle. Everything that maps colours accepts it.
        // v2.0.0: "Pure~Fire" is the Pure ramp with a touch of Fire (a Pure arcana after it struck with Fire): mostly white.
        internal const float PureTint = 0.28f;

        internal static bool Has(string key)
        {
            if (key == null) return false;
            int tilde = key.IndexOf('~');
            if (tilde >= 0) return ramps.ContainsKey(key.Substring(0, tilde)) && ramps.ContainsKey(key.Substring(tilde + 1));
            int plus = key.IndexOf('+');
            if (plus < 0) return ramps.ContainsKey(key);
            return ramps.ContainsKey(key.Substring(0, plus)) && ramps.ContainsKey(key.Substring(plus + 1));
        }

        // Brightness 0..1 -> the ramp's colour.
        internal static Color Sample(string key, float t)
        {
            int tilde = key != null ? key.IndexOf('~') : -1;
            if (tilde >= 0) return Color.Lerp(Sample(key.Substring(0, tilde), t), Sample(key.Substring(tilde + 1), t), PureTint);
            int plus = key != null ? key.IndexOf('+') : -1;
            if (plus >= 0)
            {
                Color a = Sample(key.Substring(0, plus), t), b = Sample(key.Substring(plus + 1), t);
                return Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 0.68f, t)));
            }
            Color[] r;
            if (key == null || !ramps.TryGetValue(key, out r)) return new Color(t, t, t);
            t = Mathf.Clamp01(t) * (r.Length - 1);
            int i = Mathf.Min((int)t, r.Length - 2);
            return Color.Lerp(r[i], r[i + 1], t - i);
        }

        // A colour mapped onto the ramp by its brightness (alpha kept). A little contrast stretch keeps detail.
        internal static Color Map(string key, Color c) { return Map(key, c, 1f); }

        // The brightness a colour lands at on a ramp (0 = its darkest colour, 1 = its brightest).
        internal static float Brightness(Color c)
        {
            float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            return Mathf.Clamp01((lum * 0.7f + mx * 0.3f - 0.04f) / 0.92f);
        }

        // v1.1.4: art that is bright overall (lightning: near-white bolts on pale yellow) sat on the pale end of every
        // ramp, so a Fire-infused Shock Assault still read as yellow-white. A sprite's (or atlas') average brightness
        // picks an exposure: brightness^gamma brings that average down to the ramp's middle, where the element's
        // colour is strongest; the very brightest pixels stay its highlight. 1 = unchanged (most art).
        internal static float Exposure(Color32[] px, int x0, int y0, int w, int h, int stride, int step)
        {
            double sum = 0; int n = 0;
            for (int y = 0; y < h; y += step)
                for (int x = 0; x < w; x += step)
                {
                    int i = (y0 + y) * stride + (x0 + x);
                    if (i < 0 || i >= px.Length || px[i].a < 128) continue;
                    sum += Brightness(px[i]); n++;
                }
            if (n == 0) return 1f;
            float mean = (float)(sum / n);
            // v2.3.6: art that is dark overall (a Chaos portal's black void) sat on the darkest end of every ramp, so a
            // Pure Chaos portal stayed black. Below 0.3 the exposure goes under 1: brightened, and lifted off the floor in
            // Map, so black lands a third of the way up the ramp (pale on Pure, orange-red on Fire).
            if (mean < 0.3f) return Mathf.Clamp(Mathf.Log(0.5f) / Mathf.Log(Mathf.Max(mean, 0.02f)), 0.3f, 0.99f);
            if (mean <= 0.55f) return 1f;
            return Mathf.Clamp(Mathf.Log(0.45f) / Mathf.Log(Mathf.Min(mean, 0.97f)), 1f, 3.5f);
        }

        internal const float DarkLift = 0.35f;

        internal static Color Map(string key, Color c, float gamma)
        {
            float t = Brightness(c);
            if (gamma > 1.01f) t = Mathf.Pow(t, gamma);
            else if (gamma < 0.995f) t = Mathf.Lerp(DarkLift, 1f, Mathf.Pow(t, gamma)); // v2.3.6: dark art lifted
            // v1.1.2: lightning art is mostly bright saturated yellow, which landed on the pale end of every ramp (a
            // Fire-infused Shock Assault stayed yellow). Saturated yellows are pulled into the ramp's middle, where its
            // colour is strongest; the ramps that are yellow themselves keep them.
            if (t > 0.5f && key != "Thunder" && key != "Radiant")
            {
                float h, s, v;
                Color.RGBToHSV(c, out h, out s, out v);
                if (s > 0.4f && h > 0.09f && h < 0.21f) t = 0.5f + (t - 0.5f) * Mathf.Lerp(1f, 0.4f, Mathf.InverseLerp(0.4f, 0.75f, s));
            }
            Color o = Sample(key, t);
            o.a = c.a;
            return o;
        }

        internal static Color Mid(string key) { return Sample(key, 0.6f); }

        // v0.9.18: a twin's key may be a dual pair ("Fire+Ice"): the mix of both mids.
        internal static Color MidOf(string key)
        {
            if (key == null) return Color.white;
            int plus = key.IndexOf('+');
            if (plus < 0) return Mid(key);
            return Color.Lerp(Mid(key.Substring(0, plus)), Mid(key.Substring(plus + 1)), 0.5f);
        }

        // Ramp key for a variant (Prism attacks use their cycle element's key instead).
        internal static string ForVariant(StageVariant v)
        {
            switch (v)
            {
                case StageVariant.Chaos: return "Chaos";
                case StageVariant.Radiant: return "Radiant";
                case StageVariant.Pure: return "Pure"; // v2.2.0
                case StageVariant.Necro: return "Necro"; // v2.4.69
                case StageVariant.Athanor: return "Athanor"; // v2.4.81
                default: return null;
            }
        }

        // Ramp key for a game element (Water and Ice are separate looks).
        internal static string ForElement(ElementType e)
        {
            switch (e)
            {
                case ElementType.Fire: return "Fire";
                case ElementType.Water: return "Water";
                case ElementType.Ice: return "Ice";
                case ElementType.Earth: case ElementType.Plant: case ElementType.Poison: return "Earth";
                case ElementType.Lightning: return "Thunder";
                case ElementType.Air: return "Wind";
                case ElementType.Chaos: return "Chaos";
                default: return null;
            }
        }
    }

    internal static class RecolorEngine
    {
        // Recoloured twin of each (sprite, ramp), and the sprites we made (so a twin is never recoloured again).
        static readonly Dictionary<string, Sprite> twins = new Dictionary<string, Sprite>();
        static readonly HashSet<int> made = new HashSet<int>();
        static readonly HashSet<int> failed = new HashSet<int>();

        // The source atlas's pixels, read once (GPU blit + ReadPixels: sprite textures aren't readable). Only the last
        // couple are kept, they can be big.
        static readonly List<KeyValuePair<int, Color32[]>> atlasCache = new List<KeyValuePair<int, Color32[]>>();
        static int loggedTwins;

        static Color32[] AtlasPixels(Texture2D tex)
        {
            int id = tex.GetInstanceID();
            foreach (KeyValuePair<int, Color32[]> kv in atlasCache) if (kv.Key == id) return kv.Value;
            int w = tex.width, h = tex.height;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            Graphics.Blit(tex, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Color32[] px = t.GetPixels32();
            UnityEngine.Object.Destroy(t);
            atlasCache.Add(new KeyValuePair<int, Color32[]>(id, px));
            if (atlasCache.Count > 2) atlasCache.RemoveAt(0);
            return px;
        }

        // v1.1.4: icons (small) use their own exposure; animation frames use their sheet's, so a bright effect's frames
        // all shift the same way (per-frame exposure would make the brightness flicker).
        static readonly Dictionary<int, float> sheetExposure = new Dictionary<int, float>();
        static float SpriteExposure(Texture2D tex, Color32[] atlas, int x0, int y0, int rw, int rh)
        {
            if (rw * rh <= 32 * 32) return ElementRamps.Exposure(atlas, x0, y0, rw, rh, tex.width, 1);
            float g;
            if (!sheetExposure.TryGetValue(tex.GetInstanceID(), out g)) { g = ElementRamps.Exposure(atlas, 0, 0, tex.width, tex.height, tex.width, 4); sheetExposure[tex.GetInstanceID()] = g; }
            return g;
        }

        internal static bool IsTwin(Sprite s) { return s != null && made.Contains(s.GetInstanceID()); }

        // The ramp a twin was made with (null if it isn't one of ours).
        internal static string KeyOf(Sprite s)
        {
            if (!IsTwin(s)) return null;
            string n = s.name;
            int open = n.LastIndexOf(" ("), close = n.LastIndexOf(')');
            return open >= 0 && close > open ? n.Substring(open + 2, close - open - 2) : null;
        }

        // The recoloured twin of a sprite (null if it can't be made: tightly packed, unreadable...).
        internal static Sprite Twin(Sprite src, string key)
        {
            if (src == null || !ElementRamps.Has(key)) return null;
            int sid = src.GetInstanceID();
            if (made.Contains(sid)) return src;
            if (failed.Contains(sid)) return null;
            string k = sid + "|" + key;
            Sprite tw;
            if (twins.TryGetValue(k, out tw)) return tw;
            // v0.7.1: tightly packed atlas sprites (most effect animations) have no textureRect: twin them from a
            // recoloured copy of the whole atlas with the sprite's own mesh (OverrideGeometry).
            bool tight = false;
            try { Rect probe = src.textureRect; } catch (Exception) { tight = true; }
            if (tight)
            {
                tw = TightTwin(src, key);
                if (tw == null) { failed.Add(sid); return null; }
                made.Add(tw.GetInstanceID());
                twins[k] = tw;
                if (loggedTwins++ < 8) Plugin.Log.LogInfo("RECOLOR twin (tight) " + tw.name);
                return tw;
            }
            try
            {
                Texture2D tex = src.texture;
                if (tex == null) { failed.Add(sid); return null; }
                Rect r = src.textureRect;
                int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y), rw = Mathf.RoundToInt(r.width), rh = Mathf.RoundToInt(r.height);
                if (rw <= 0 || rh <= 0) { failed.Add(sid); return null; }
                Color32[] atlas = AtlasPixels(tex);
                Color32[] px = new Color32[rw * rh];
                Dictionary<int, Color32> map = new Dictionary<int, Color32>();
                float gamma = SpriteExposure(tex, atlas, x0, y0, rw, rh); // v1.1.4: bright art (lightning)
                for (int y = 0; y < rh; y++)
                    for (int x = 0; x < rw; x++)
                    {
                        int ai = (y0 + y) * tex.width + (x0 + x);
                        if (ai < 0 || ai >= atlas.Length) continue;
                        Color32 c = atlas[ai];
                        if (c.a == 0) { px[y * rw + x] = c; continue; }
                        int ck = (c.r << 24) | (c.g << 16) | (c.b << 8) | c.a;
                        Color32 o;
                        if (!map.TryGetValue(ck, out o)) { o = ElementRamps.Map(key, c, gamma); map[ck] = o; }
                        px[y * rw + x] = o;
                    }
                Texture2D outTex = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
                outTex.SetPixels32(px);
                outTex.filterMode = tex.filterMode;
                outTex.wrapMode = TextureWrapMode.Clamp;
                outTex.Apply(false);
                outTex.name = src.name + " (" + key + ")";
                Vector2 pivotPx = src.pivot - src.textureRectOffset;
                Vector2 pivot = new Vector2(pivotPx.x / rw, pivotPx.y / rh);
                tw = Sprite.Create(outTex, new Rect(0, 0, rw, rh), pivot, src.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                tw.name = src.name + " (" + key + ")";
                made.Add(tw.GetInstanceID());
                twins[k] = tw;
                if (loggedTwins++ < 5) Plugin.Log.LogInfo("RECOLOR twin " + tw.name + " " + rw + "x" + rh);
                return tw;
            }
            catch (Exception)
            {
                failed.Add(sid);
                return null;
            }
        }

        // v0.9.18: a dual version's icon / card art: the first element's ramp on one side, the second's on the other,
        // blended diagonally across the middle (bottom-left -> top-right), so both read at a glance. Rect sprites
        // (icons and card art are); tightly packed ones fall back to the first element's twin. Cached per
        // (sprite, pair); the twin's name carries "A+B" (KeyOf).
        internal static Sprite DualTwin(Sprite src, string keyA, string keyB)
        {
            if (src == null || !ElementRamps.Has(keyA) || !ElementRamps.Has(keyB)) return null;
            int sid = src.GetInstanceID();
            if (made.Contains(sid)) return src;
            string pair = keyA + "+" + keyB;
            string k = sid + "|" + pair;
            Sprite tw;
            if (twins.TryGetValue(k, out tw)) return tw;
            try
            {
                Rect probe = src.textureRect;
            }
            catch (Exception) { return Twin(src, keyA); }
            try
            {
                Texture2D tex = src.texture;
                if (tex == null) return null;
                Rect r = src.textureRect;
                int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y), rw = Mathf.RoundToInt(r.width), rh = Mathf.RoundToInt(r.height);
                if (rw <= 0 || rh <= 0) return null;
                Color32[] atlas = AtlasPixels(tex);
                Color32[] px = new Color32[rw * rh];
                float gamma = SpriteExposure(tex, atlas, x0, y0, rw, rh); // v1.1.4
                for (int y = 0; y < rh; y++)
                    for (int x = 0; x < rw; x++)
                    {
                        int ai = (y0 + y) * tex.width + (x0 + x);
                        if (ai < 0 || ai >= atlas.Length) continue;
                        Color32 c = atlas[ai];
                        if (c.a == 0) { px[y * rw + x] = c; continue; }
                        float t = ((float)x / Mathf.Max(1, rw - 1) + (float)y / Mathf.Max(1, rh - 1)) * 0.5f;
                        float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.6f, t));
                        Color o = Color.Lerp(ElementRamps.Map(keyA, c, gamma), ElementRamps.Map(keyB, c, gamma), blend);
                        o.a = c.a / 255f;
                        px[y * rw + x] = o;
                    }
                Texture2D outTex = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
                outTex.SetPixels32(px);
                outTex.filterMode = tex.filterMode;
                outTex.wrapMode = TextureWrapMode.Clamp;
                outTex.Apply(false);
                outTex.name = src.name + " (" + pair + ")";
                Vector2 pivotPx = src.pivot - src.textureRectOffset;
                tw = Sprite.Create(outTex, new Rect(0, 0, rw, rh), new Vector2(pivotPx.x / rw, pivotPx.y / rh), src.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                tw.name = src.name + " (" + pair + ")";
                made.Add(tw.GetInstanceID());
                twins[k] = tw;
                return tw;
            }
            catch (Exception) { return Twin(src, keyA); }
        }

        // A whole atlas recoloured onto a ramp, cached per (atlas, ramp).
        static readonly Dictionary<string, Texture2D> atlasTwins = new Dictionary<string, Texture2D>();

        internal static Texture2D AtlasTwin(Texture2D tex, string key)
        {
            if (tex == null || !ElementRamps.Has(key)) return null;
            string k = tex.GetInstanceID() + "|" + key;
            Texture2D t;
            if (atlasTwins.TryGetValue(k, out t) && t != null) return t;
            Color32[] src = AtlasPixels(tex);
            Color32[] px = new Color32[src.Length];
            Dictionary<int, Color32> map = new Dictionary<int, Color32>();
            float gamma = ElementRamps.Exposure(src, 0, 0, tex.width, tex.height, tex.width, 4); // v1.1.4
            for (int i = 0; i < src.Length; i++)
            {
                Color32 c = src[i];
                if (c.a == 0) { px[i] = c; continue; }
                int ck = (c.r << 24) | (c.g << 16) | (c.b << 8) | c.a;
                Color32 o;
                if (!map.TryGetValue(ck, out o)) { o = ElementRamps.Map(key, c, gamma); map[ck] = o; }
                px[i] = o;
            }
            t = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            t.SetPixels32(px);
            t.filterMode = tex.filterMode;
            t.wrapMode = TextureWrapMode.Clamp;
            t.Apply(false);
            t.name = tex.name + " (" + key + ")";
            atlasTwins[k] = t;
            Plugin.Log.LogInfo("RECOLOR atlas " + tex.name + " " + tex.width + "x" + tex.height + " -> " + key);
            return t;
        }

        // Tightly packed sprite: a sprite on the recoloured atlas covering the original's UV box, with the original
        // mesh (vertices moved into that box's pixel space), and the same pivot and pixels-per-unit.
        static Sprite TightTwin(Sprite src, string key)
        {
            try
            {
                Texture2D tex = src.texture;
                if (tex == null) return null;
                Vector2[] uv = src.uv, verts = src.vertices;
                ushort[] tris = src.triangles;
                if (uv == null || verts == null || uv.Length == 0 || uv.Length != verts.Length) return null;
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (Vector2 u in uv) { minX = Mathf.Min(minX, u.x); minY = Mathf.Min(minY, u.y); maxX = Mathf.Max(maxX, u.x); maxY = Mathf.Max(maxY, u.y); }
                Rect box = new Rect(Mathf.Floor(minX * tex.width), Mathf.Floor(minY * tex.height), 0f, 0f);
                box.width = Mathf.Max(1f, Mathf.Ceil(maxX * tex.width) - box.x);
                box.height = Mathf.Max(1f, Mathf.Ceil(maxY * tex.height) - box.y);
                float ppu = src.pixelsPerUnit;
                // Each vertex in the box's pixel space; the pivot from vertex 0 (local units = (pixel - pivot) / ppu).
                Vector2[] px = new Vector2[uv.Length];
                for (int i = 0; i < uv.Length; i++)
                    px[i] = new Vector2(Mathf.Clamp(uv[i].x * tex.width - box.x, 0f, box.width), Mathf.Clamp(uv[i].y * tex.height - box.y, 0f, box.height));
                Vector2 pivotPx = px[0] - verts[0] * ppu;
                Vector2 pivot = new Vector2(pivotPx.x / box.width, pivotPx.y / box.height);
                Sprite tw = Sprite.Create(AtlasTwin(tex, key), box, pivot, ppu, 0, SpriteMeshType.Tight);
                tw.OverrideGeometry(px, tris);
                tw.name = src.name + " (" + key + ")";
                return tw;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("RECOLOR tight twin failed for " + src.name + ": " + ex.Message);
                return null;
            }
        }

        // v0.8.1: a palette texture (the game's palette shader: one row of colours per palette) recoloured onto a
        // ramp, for bodies (Council members). Saturated colours (robes, magic) take the ramp almost fully, greys and
        // skin only partly, so faces and metal stay readable. Cached per (palette, ramp).
        static readonly Dictionary<string, Texture2D> paletteTwins = new Dictionary<string, Texture2D>();

        internal static Texture2D PaletteTwin(Texture src, string key)
        {
            if (src == null || !ElementRamps.Has(key)) return null;
            string k = src.GetInstanceID() + "|" + key;
            Texture2D t;
            if (paletteTwins.TryGetValue(k, out t) && t != null) return t;
            try
            {
                int w = src.width, h = src.height;
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                Graphics.Blit(src, rt);
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Color32[] px = t.GetPixels32();
                for (int i = 0; i < px.Length; i++)
                {
                    Color c = px[i];
                    if (c.a <= 0f) continue;
                    float hh, s, v;
                    Color.RGBToHSV(c, out hh, out s, out v);
                    float strength = 0.25f + 0.7f * Mathf.Clamp01(s * 1.6f);
                    Color o = Color.Lerp(c, ElementRamps.Map(key, c), strength);
                    o.a = c.a;
                    px[i] = o;
                }
                t.SetPixels32(px);
                t.filterMode = FilterMode.Point;
                t.wrapMode = TextureWrapMode.Clamp;
                t.Apply(false);
                t.name = src.name + " (" + key + ")";
                paletteTwins[k] = t;
                return t;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("RECOLOR palette failed for " + src.name + ": " + ex.Message); return null; }
        }

        // A whole body (a Council member) on a ramp: palette-shader sprites get a recoloured palette, others are
        // twinned frame by frame. Restorable.
        static readonly Dictionary<Material, Texture> origPalettes = new Dictionary<Material, Texture>();

        // restorable = false (v0.9.9, elemental giants / coffins / cyclops): kept for the enemy's life, not undone by
        // RestoreBodies when a Council fight ends (the materials are the enemy's own instances anyway).
        internal static int RecolorBody(Component body, string key, bool restorable = true)
        {
            if (body == null || !ElementRamps.Has(key)) return 0;
            int n = 0;
            bool needTwins = false;
            foreach (SpriteRenderer sr in body.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null) continue;
                if (PaletteSprite(sr))
                {
                    Material m = sr.material; // instance: this body only
                    Texture pal = m.GetTexture("_Palette");
                    Texture2D twin = PaletteTwin(pal, key);
                    if (twin == null) continue;
                    if (restorable && !origPalettes.ContainsKey(m)) origPalettes[m] = pal;
                    m.SetTexture("_Palette", twin);
                    n++;
                }
                else needTwins = true;
            }
            if (needTwins) { RecolorSprites rs = RecolorSprites.Attach(body.gameObject, key, null); if (rs != null) { rs.AllowBodies = true; n++; } }
            return n;
        }

        internal static void RestoreBodies()
        {
            foreach (KeyValuePair<Material, Texture> kv in origPalettes) if (kv.Key != null) kv.Key.SetTexture("_Palette", kv.Value);
            origPalettes.Clear();
        }

        // Sprites drawn by the game's palette shader carry colour indices, not colours: never recolour those.
        internal static bool PaletteSprite(SpriteRenderer sr)
        {
            Material m = sr != null ? sr.sharedMaterial : null;
            return m != null && m.HasProperty("_Palette");
        }

        // A particle colour setting mapped onto the ramp (constant, two colours, gradient, two gradients).
        internal static ParticleSystem.MinMaxGradient Map(ParticleSystem.MinMaxGradient g, string key)
        {
            switch (g.mode)
            {
                case ParticleSystemGradientMode.TwoColors:
                    return new ParticleSystem.MinMaxGradient(ElementRamps.Map(key, g.colorMin), ElementRamps.Map(key, g.colorMax));
                case ParticleSystemGradientMode.Gradient:
                    return new ParticleSystem.MinMaxGradient(Map(g.gradient, key));
                case ParticleSystemGradientMode.TwoGradients:
                    return new ParticleSystem.MinMaxGradient(Map(g.gradientMin, key), Map(g.gradientMax, key));
                default:
                    return new ParticleSystem.MinMaxGradient(ElementRamps.Map(key, g.color));
            }
        }

        static Gradient Map(Gradient src, string key)
        {
            if (src == null) return null;
            Gradient g = new Gradient();
            GradientColorKey[] ck = src.colorKeys;
            for (int i = 0; i < ck.Length; i++) ck[i].color = ElementRamps.Map(key, ck[i].color);
            g.SetKeys(ck, src.alphaKeys);
            return g;
        }
    }

    // On an attack's visual: swaps every frame the Animator sets for its recoloured twin (after the animation, in
    // LateUpdate). Sprites that can't be twinned are tinted toward the ramp instead. Removes itself (restoring) when
    // the attack is set up again for something else (pooled objects) or when the run's tints are restored.
    internal class RecolorSprites : MonoBehaviour
    {
        public string Key;
        public Attack Source;
        public bool AllowBodies; // v0.8.1: recolouring a body itself (a Council member without a palette shader)
        AttackInfo info;
        readonly Dictionary<SpriteRenderer, Sprite> lastSet = new Dictionary<SpriteRenderer, Sprite>();
        readonly Dictionary<SpriteRenderer, Color> tinted = new Dictionary<SpriteRenderer, Color>();
        readonly Dictionary<SpriteRenderer, Sprite> original = new Dictionary<SpriteRenderer, Sprite>();
        static readonly List<RecolorSprites> live = new List<RecolorSprites>();

        internal static RecolorSprites Attach(GameObject root, string key, Attack source)
        {
            if (root == null || !ElementRamps.Has(key)) return null;
            RecolorSprites rs = root.GetComponent<RecolorSprites>();
            if (rs != null && rs.Key != key) { rs.Restore(); Destroy(rs); rs = null; }
            if (rs == null) rs = root.AddComponent<RecolorSprites>();
            rs.Key = key;
            rs.Source = source;
            rs.info = source != null ? source.atkInfo : null;
            rs.Apply();
            return rs;
        }

        internal static void RestoreAll()
        {
            foreach (RecolorSprites rs in live.ToArray()) if (rs != null) { rs.Restore(); Destroy(rs); }
            live.Clear();
        }

        void OnEnable() { if (!live.Contains(this)) live.Add(this); }
        void OnDestroy() { live.Remove(this); }

        void LateUpdate()
        {
            // Pooled: set up again for another owner / cast -> not ours any more.
            if (Source != null && Source.atkInfo != info) { Restore(); Destroy(this); return; }
            Apply();
        }

        void Apply()
        {
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                // v0.7.1: only bodies *inside* this visual are skipped (an effect parented to the player is still an
                // effect: checking every parent up the scene skipped all of those).
                if (sr == null || sr.sprite == null || (!AllowBodies && BodyWithin(sr.transform))) continue;
                Sprite cur = sr.sprite;
                Sprite done;
                if (lastSet.TryGetValue(sr, out done) && done == cur) continue; // our twin still on
                if (RecolorEngine.PaletteSprite(sr) || RecolorEngine.IsTwin(cur)) { lastSet[sr] = cur; continue; }
                Sprite twin = RecolorEngine.Twin(cur, Key);
                if (twin != null) { original[sr] = cur; sr.sprite = twin; lastSet[sr] = twin; }
                else if (!tinted.ContainsKey(sr))
                {
                    tinted[sr] = sr.color;
                    Color m = ElementRamps.Mid(Key);
                    sr.color = new Color(sr.color.r * m.r, sr.color.g * m.g, sr.color.b * m.b, sr.color.a);
                    lastSet[sr] = cur;
                }
                else lastSet[sr] = cur;
            }
        }

        bool BodyWithin(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                if (t.GetComponent<Entity>() != null) return true;
                if (t == transform) return false;
            }
            return false;
        }

        internal void Restore()
        {
            foreach (KeyValuePair<SpriteRenderer, Color> kv in tinted) if (kv.Key != null) kv.Key.color = kv.Value;
            // Static sprites get their original back (animated ones get the Animator's next frame anyway).
            foreach (KeyValuePair<SpriteRenderer, Sprite> kv in original)
                if (kv.Key != null && RecolorEngine.IsTwin(kv.Key.sprite)) kv.Key.sprite = kv.Value;
            tinted.Clear();
            original.Clear();
            lastSet.Clear();
        }
    }
}
