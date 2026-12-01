using System;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.3: a Council ghost arcana's icon, drawn in code: an arcana icon of the Master's element (recoloured onto its
    // ramp, darkened) with the Master's own body sprite shrunk over it, pale like a ghost. Palette-shaded body sprites
    // are looked up in their palette (red channel = column, row = the material's palette index), as IntroUI.RobeIcon.
    internal static class AlchemicalIcons
    {
        internal static Sprite Ghost(Sprite basis, string ramp, string master)
        {
            try
            {
                Sprite bg = RecolorEngine.Twin(basis, ramp) ?? basis;
                Color32[] bgPx; int bw, bh; Rect br;
                if (!Pixels(bg, out bgPx, out bw, out bh, out br)) return bg;
                int w = Mathf.RoundToInt(br.width), h = Mathf.RoundToInt(br.height);
                Color32[] outPx = new Color32[w * h];
                int bx0 = Mathf.RoundToInt(br.x), by0 = Mathf.RoundToInt(br.y);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = bgPx[(by0 + y) * bw + (bx0 + x)];
                        outPx[y * w + x] = new Color32((byte)(c.r * 0.55f), (byte)(c.g * 0.55f), (byte)(c.b * 0.55f), c.a);
                    }
                // v2.4.7: the Master's dialogue portrait (plain colours) over the card; its body sprite only as a fallback.
                Sprite portrait = CouncilArt.Portrait(master);
                System.Collections.Generic.KeyValuePair<Sprite, Material> look = portrait != null ? new System.Collections.Generic.KeyValuePair<Sprite, Material>(portrait, null) : CouncilGhost.Look(master);
                if (look.Key != null)
                {
                    Color32[] sp; int sw, sh; Rect sr;
                    if (Pixels(look.Key, out sp, out sw, out sh, out sr))
                    {
                        Color32[] pal = null; int pw = 0, ph = 0, count = 1, row = 0;
                        Material m = look.Value;
                        if (m != null && m.HasProperty("_Palette") && m.GetTexture("_Palette") != null)
                        {
                            pal = IntroUI.ReadAll(m.GetTexture("_Palette"), out pw, out ph);
                            count = m.HasProperty("_PaletteCount") ? Mathf.Max(1, Mathf.RoundToInt(m.GetFloat("_PaletteCount"))) : 1;
                            row = m.HasProperty("_PaletteIndex") ? Mathf.Clamp(Mathf.RoundToInt(m.GetFloat("_PaletteIndex")), 0, count - 1) : 0;
                        }
                        int py = pal != null ? Mathf.Clamp(Mathf.FloorToInt((row + 0.5f) * ph / count), 0, ph - 1) : 0;
                        float scale = Mathf.Min(w * (portrait != null ? 1f : 0.9f) / sr.width, h * (portrait != null ? 1f : 0.9f) / sr.height);
                        int dw = Mathf.Max(1, Mathf.RoundToInt(sr.width * scale)), dh = Mathf.Max(1, Mathf.RoundToInt(sr.height * scale));
                        int ox = (w - dw) / 2, oy = (h - dh) / 2;
                        for (int y = 0; y < dh; y++)
                            for (int x = 0; x < dw; x++)
                            {
                                int sx = Mathf.RoundToInt(sr.x) + Mathf.Min(Mathf.RoundToInt(sr.width) - 1, (int)(x / scale));
                                int sy = Mathf.RoundToInt(sr.y) + Mathf.Min(Mathf.RoundToInt(sr.height) - 1, (int)(y / scale));
                                Color32 c = sp[sy * sw + sx];
                                if (c.a < 40) continue;
                                if (pal != null) { Color32 pc = pal[py * pw + Mathf.Clamp(c.r * pw / 256, 0, pw - 1)]; pc.a = c.a; c = pc; }
                                Color ghost = Color.Lerp(c, new Color(0.85f, 0.95f, 1f), portrait != null ? 0.12f : 0.3f);
                                int i = (oy + y) * w + (ox + x);
                                if (i < 0 || i >= outPx.Length) continue;
                                outPx[i] = Color32.Lerp(outPx[i], (Color32)new Color(ghost.r, ghost.g, ghost.b, 1f), 0.85f);
                            }
                    }
                }
                Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(outPx);
                t.Apply(false);
                Sprite s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), basis.pixelsPerUnit);
                s.name = "HB_GhostIcon_" + master;
                return s;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ICON ghost " + master + " failed: " + ex.Message); return null; }
        }

        // v2.4.8: any sprite over a darkened card of the given ramp; the sprite's background (its corner colour) is left
        // out, so a wizard pose sits on the card without its box.
        internal static Sprite Overlay(Sprite basis, string ramp, Sprite fg, string name)
        {
            try
            {
                Sprite bg = RecolorEngine.Twin(basis, ramp) ?? basis;
                Color32[] bgPx; int bw, bh; Rect br;
                if (!Pixels(bg, out bgPx, out bw, out bh, out br)) return null;
                int w = Mathf.RoundToInt(br.width), h = Mathf.RoundToInt(br.height);
                Color32[] outPx = new Color32[w * h];
                int bx0 = Mathf.RoundToInt(br.x), by0 = Mathf.RoundToInt(br.y);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = bgPx[(by0 + y) * bw + (bx0 + x)];
                        outPx[y * w + x] = new Color32((byte)(c.r * 0.5f), (byte)(c.g * 0.5f), (byte)(c.b * 0.5f), c.a);
                    }
                Color32[] sp; int sw, sh; Rect sr;
                if (fg != null && Pixels(fg, out sp, out sw, out sh, out sr))
                {
                    int sx0 = Mathf.RoundToInt(sr.x), sy0 = Mathf.RoundToInt(sr.y), sww = Mathf.RoundToInt(sr.width), shh = Mathf.RoundToInt(sr.height);
                    Color32 corner = sp[sy0 * sw + sx0];
                    // Crop to the pose itself (pixels unlike the corner), then fit it to the card.
                    int minX = sww, minY = shh, maxX = -1, maxY = -1;
                    for (int y = 0; y < shh; y++)
                        for (int x = 0; x < sww; x++)
                        {
                            Color32 c = sp[(sy0 + y) * sw + (sx0 + x)];
                            if (c.a < 40 || Same(c, corner)) continue;
                            if (x < minX) minX = x; if (y < minY) minY = y; if (x > maxX) maxX = x; if (y > maxY) maxY = y;
                        }
                    if (maxX >= minX && maxY >= minY)
                    {
                        int cw = maxX - minX + 1, ch = maxY - minY + 1;
                        float scale = Mathf.Min(w * 0.95f / cw, h * 0.95f / ch);
                        int dw = Mathf.Max(1, Mathf.RoundToInt(cw * scale)), dh = Mathf.Max(1, Mathf.RoundToInt(ch * scale));
                        int ox = (w - dw) / 2, oy = (h - dh) / 2;
                        for (int y = 0; y < dh; y++)
                            for (int x = 0; x < dw; x++)
                            {
                                Color32 c = sp[(sy0 + minY + Mathf.Min(ch - 1, (int)(y / scale))) * sw + (sx0 + minX + Mathf.Min(cw - 1, (int)(x / scale)))];
                                if (c.a < 40 || Same(c, corner)) continue;
                                int i = (oy + y) * w + (ox + x);
                                if (i >= 0 && i < outPx.Length) { c.a = 255; outPx[i] = c; }
                            }
                    }
                }
                Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(outPx);
                t.Apply(false);
                Sprite s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), basis.pixelsPerUnit);
                s.name = "HB_Icon_" + name;
                return s;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ICON overlay " + name + " failed: " + ex.Message); return null; }
        }

        // v2.4.38: a game sprite (in its own palette: palette-shaded sprites store a column in red, looked up at the given
        // row, or the material's own) on a darkened card of the ramp, once or several side by side (Wall Wave's pillars).
        internal static Sprite OnCard(Sprite basis, string ramp, Sprite fg, Material mat, int paletteRow, int copies, string name)
        {
            try
            {
                Sprite bg = ramp != null ? (RecolorEngine.Twin(basis, ramp) ?? basis) : basis;
                Color32[] bgPx; int bw, bh; Rect br;
                if (!Pixels(bg, out bgPx, out bw, out bh, out br)) return null;
                int w = Mathf.RoundToInt(br.width), h = Mathf.RoundToInt(br.height);
                Color32[] outPx = new Color32[w * h];
                int bx0 = Mathf.RoundToInt(br.x), by0 = Mathf.RoundToInt(br.y);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = bgPx[(by0 + y) * bw + (bx0 + x)];
                        outPx[y * w + x] = new Color32((byte)(c.r * 0.45f), (byte)(c.g * 0.45f), (byte)(c.b * 0.45f), c.a);
                    }
                Color32[] sp; int sw, sh; Rect sr;
                if (fg != null && Pixels(fg, out sp, out sw, out sh, out sr))
                {
                    Color32[] pal = null; int pw = 0, ph = 0, count = 1, row = 0;
                    if (mat != null && mat.HasProperty("_Palette") && mat.GetTexture("_Palette") != null)
                    {
                        pal = IntroUI.ReadAll(mat.GetTexture("_Palette"), out pw, out ph);
                        count = mat.HasProperty("_PaletteCount") ? Mathf.Max(1, Mathf.RoundToInt(mat.GetFloat("_PaletteCount"))) : 1;
                        row = paletteRow >= 0 ? paletteRow : (mat.HasProperty("_PaletteIndex") ? Mathf.RoundToInt(mat.GetFloat("_PaletteIndex")) : 0);
                        row = Mathf.Clamp(row, 0, count - 1);
                    }
                    int py = pal != null ? Mathf.Clamp(Mathf.FloorToInt((row + 0.5f) * ph / count), 0, ph - 1) : 0;
                    int n = Mathf.Max(1, copies);
                    float slotW = w * 0.9f / (n * 0.75f + 0.25f);
                    float scale = Mathf.Min(slotW / sr.width, h * 0.8f / sr.height);
                    int dw = Mathf.Max(1, Mathf.RoundToInt(sr.width * scale)), dh = Mathf.Max(1, Mathf.RoundToInt(sr.height * scale));
                    float span = dw + (n - 1) * dw * 0.75f;
                    for (int k = 0; k < n; k++)
                    {
                        int ox = Mathf.RoundToInt((w - span) / 2f + k * dw * 0.75f), oy = (h - dh) / 2;
                        for (int y = 0; y < dh; y++)
                            for (int x = 0; x < dw; x++)
                            {
                                int sx = Mathf.RoundToInt(sr.x) + Mathf.Min(Mathf.RoundToInt(sr.width) - 1, (int)(x / scale));
                                int sy = Mathf.RoundToInt(sr.y) + Mathf.Min(Mathf.RoundToInt(sr.height) - 1, (int)(y / scale));
                                Color32 c = sp[sy * sw + sx];
                                if (c.a < 40) continue;
                                if (pal != null) { Color32 pc = pal[py * pw + Mathf.Clamp(c.r * pw / 256, 0, pw - 1)]; pc.a = c.a; c = pc; }
                                int i = (oy + y) * w + (ox + x);
                                if (i >= 0 && i < outPx.Length && ox + x >= 0 && ox + x < w) { c.a = 255; outPx[i] = c; }
                            }
                    }
                }
                Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(outPx);
                t.Apply(false);
                Sprite s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), basis.pixelsPerUnit);
                s.name = "HB_Icon_" + name;
                return s;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ICON card " + name + " failed: " + ex.Message); return null; }
        }

        static bool Same(Color32 a, Color32 b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 18; }

        // v2.4.43: a palette-shaded game sprite in its real colours, as a plain sprite (same size, pivot and scale), so it
        // can be drawn without the game's palette shader (a copied palette material drew Hive Brood's slimes white).
        // No palette on the material: the shades go onto the ramp instead.
        static readonly System.Collections.Generic.Dictionary<string, Sprite> decoded = new System.Collections.Generic.Dictionary<string, Sprite>();
        // v2.4.45: the palette's own alpha is kept (the blob's glossy highlights are translucent white: forced opaque they
        // made white balls); a palette can be loaded by path when the material has none (the coffin block's is set at
        // runtime); square pads it for an icon (the UI stretches a tall sprite).
        internal static Sprite Decode(Sprite fg, Material mat, int paletteRow, string ramp, string name, string palettePath = null, bool square = false)
        {
            if (fg == null) return null;
            string key = name + "/" + paletteRow + "/" + ramp + "/" + square;
            Sprite done;
            if (decoded.TryGetValue(key, out done) && done != null) return done;
            try
            {
                Color32[] sp; int sw, sh; Rect sr;
                if (!Pixels(fg, out sp, out sw, out sh, out sr)) return null;
                Color32[] pal = null; int pw = 0, ph = 0, count = 1, row = 0;
                // v2.4.46: the palette named by path first (the blob prefab's material holds another one: its row 0 is clear)
                Texture palTex = palettePath != null ? FindTexture(palettePath) : null;
                bool fromPath = palTex != null;
                if (palTex == null && mat != null && mat.HasProperty("_Palette")) palTex = mat.GetTexture("_Palette");
                if (palTex != null)
                {
                    pal = IntroUI.ReadAll(palTex, out pw, out ph);
                    count = !fromPath && mat != null && mat.HasProperty("_PaletteCount") ? Mathf.Max(1, Mathf.RoundToInt(mat.GetFloat("_PaletteCount"))) : ph;
                    row = paletteRow >= 0 ? paletteRow : (mat != null && mat.HasProperty("_PaletteIndex") ? Mathf.RoundToInt(mat.GetFloat("_PaletteIndex")) : 0);
                    row = Mathf.Clamp(row, 0, count - 1);
                }
                int py = pal != null ? Mathf.Clamp(Mathf.FloorToInt((row + 0.5f) * ph / count), 0, ph - 1) : 0;
                int w = Mathf.RoundToInt(sr.width), h = Mathf.RoundToInt(sr.height), x0 = Mathf.RoundToInt(sr.x), y0 = Mathf.RoundToInt(sr.y);
                Color32[] outPx = new Color32[w * h];
                int solid = 0, shown = 0;
                for (int pass = 0; pass < 2; pass++)
                {
                    solid = shown = 0;
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            Color32 c = sp[(y0 + y) * sw + (x0 + x)];
                            outPx[y * w + x] = default(Color32);
                            if (c.a < 40 || (c.r == 255 && c.g == 0 && c.b == 0)) continue; // clear, or the palette sheets' red background
                            solid++;
                            byte a = c.a;
                            if (pal != null && pass == 0) { Color32 pc = pal[py * pw + Mathf.Clamp(c.r * pw / 256, 0, pw - 1)]; c = pc; c.a = (byte)(pc.a * a / 255); }
                            else { if (ramp != null && ElementRamps.Has(ramp)) c = (Color32)ElementRamps.Sample(ramp, c.r / 255f); c.a = 255; }
                            if (c.a < 8) continue;
                            shown++;
                            outPx[y * w + x] = c;
                        }
                    // a palette that leaves most of it invisible is the wrong one: the ramp instead
                    if (pal == null || shown >= solid * 0.4f) break;
                }
                Plugin.Log.LogInfo("ICON decode " + name + ": " + w + "x" + h + ", palette " + (palTex != null ? palTex.name + " " + pw + "x" + ph + " row " + row + "/" + count : "none") + ", " + shown + "/" + solid + " shown");
                Vector2 pivot = new Vector2(fg.pivot.x / Mathf.Max(1f, fg.rect.width), fg.pivot.y / Mathf.Max(1f, fg.rect.height));
                if (square && w != h)
                {
                    int side = Mathf.Max(w, h), ox = (side - w) / 2, oy = (side - h) / 2;
                    Color32[] sq = new Color32[side * side];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sq[(oy + y) * side + ox + x] = outPx[y * w + x];
                    outPx = sq; w = h = side; pivot = new Vector2(0.5f, 0.5f);
                }
                Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(outPx);
                t.Apply(false, true);
                done = Sprite.Create(t, new Rect(0, 0, w, h), pivot, fg.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                done.name = "HB_Plain_" + name;
                decoded[key] = done;
                return done;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ICON decode " + name + ": " + ex.Message); return null; }
        }

        // A texture by bundle path, else by name among those already loaded.
        static readonly System.Collections.Generic.Dictionary<string, Texture> found = new System.Collections.Generic.Dictionary<string, Texture>();
        static Texture FindTexture(string path)
        {
            Texture t;
            if (found.TryGetValue(path, out t) && t != null) return t;
            t = null;
            try { t = ChaosBundle.Get<Texture2D>(path); } catch (Exception) { t = null; }
            if (t == null)
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                try { foreach (Texture2D x in Resources.FindObjectsOfTypeAll<Texture2D>()) if (x != null && string.Equals(x.name, name, StringComparison.OrdinalIgnoreCase)) { t = x; break; } } catch (Exception) { }
            }
            if (t != null) found[path] = t;
            return t;
        }

        static bool Pixels(Sprite s, out Color32[] px, out int w, out int h, out Rect r)
        {
            px = null; w = h = 0; r = default(Rect);
            if (s == null || s.texture == null) return false;
            try { r = s.textureRect; } catch (Exception) { r = s.rect; }
            px = IntroUI.ReadAll(s.texture, out w, out h);
            return px != null;
        }
    }
}
