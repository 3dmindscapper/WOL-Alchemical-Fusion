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

        static bool Same(Color32 a, Color32 b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 18; }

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
