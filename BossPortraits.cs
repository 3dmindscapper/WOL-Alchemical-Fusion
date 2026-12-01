using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.84: the loading board's pictures for the custom bosses and the school squares.
    // v2.4.89: the user's note: "put their portrait on a colour-matching background and mask it so it doesn't break out of
    // the circle". Every portrait is now a medallion the size of the board's own portrait: a disc in the boss's colours,
    // its head and shoulders (drawn from its idle frame, in its design) scaled to fill it, everything clipped to the circle,
    // a rim round it. The shifted Council's Masters get theirs too, in their shift (ShiftedCouncilArt).
    internal static class BossPortraits
    {
        static readonly Dictionary<string, Sprite> made = new Dictionary<string, Sprite>();
        static readonly HashSet<string> failed = new HashSet<string>();

        // ---------- the bosses ----------
        internal static Sprite Wyrm(Sprite like) { return Medallion(like, "Wyrm", () => Bust(Frame("IceBoss", CouncilPrefab("IceBoss"), "IceBossIdle"), WyrmLichArt.Repaint, 0.52f), 0x16302A, 0x7AE0A6); }
        internal static Sprite Golem(Sprite like) { return Medallion(like, "Golem", () => Bust(Frame("SuperGolem", EnemyPrefab("SuperMovingStatue"), "SuperGolemIdle"), PhilosopherGolemArt.Repaint, 0.58f), 0x5A3E16, 0xFFDC7E); }
        internal static Sprite Herald(Sprite like) { return Medallion(like, "Herald", () => Bust(Frame("Summoner", EnemyPrefab("Summoner"), "SummonerIdleDown"), HeraldPaint, 0.66f), 0x241838, 0xFF6AD0); }

        // v2.4.91: the Dawn Seraph (the Lancer's palette frame through SeraphArt) and the Prism Eye (the Cyclops through PrismEyeArt)
        internal static Sprite Seraph(Sprite like) { return Medallion(like, "Seraph", () => Bust(Frame("Lancer", EnemyPrefab("Lancer"), "LancerIdleDown"), SlotPaint(SeraphArt.Colours(), SeraphArt.Slots, SeraphArt.Background, SeraphArt.Edit), 0.62f), 0x5A7AB0, 0xFFDC7E); }
        internal static Sprite PrismEye(Sprite like) { return Medallion(like, "PrismEye", () => Bust(Frame("Cyclops", EnemyPrefab("Cyclops"), "CyclopsIdle0"), PrismEyeArt.Repaint, 0.5f), 0x1C1C40, 0xFFFFFF); }

        // v2.4.92: any of our bosses, in a shift or not: a medallion (the board) or a plain bust (the dialog box).
        internal static Sprite Boss(CouncilSpecial k, string theme, Sprite like, bool medallion)
        {
            Func<BustPx> bust = null; int bg = 0, rim = 0; string key = k.ToString();
            Func<Func<Color32[], int, int, int, Color32[]>, Func<Color32[], int, int, int, Color32[]>> shift = fn => theme == null ? fn : (src, w, h, seed) => ShiftedCouncilArt.Draw(fn(src, w, h, seed), w, h, seed, "Generic", theme);
            switch (k)
            {
                case CouncilSpecial.BoneWyrm: bust = () => Bust(Frame("IceBoss", CouncilPrefab("IceBoss"), "IceBossIdle"), shift(WyrmLichArt.Repaint), 0.52f); bg = 0x16302A; rim = 0x7AE0A6; break;
                case CouncilSpecial.Golem: bust = () => Bust(Frame("SuperGolem", EnemyPrefab("SuperMovingStatue"), "SuperGolemIdle"), shift(PhilosopherGolemArt.Repaint), 0.58f); bg = 0x5A3E16; rim = 0xFFDC7E; break;
                case CouncilSpecial.Herald: bust = () => Bust(Frame("Summoner", EnemyPrefab("Summoner"), "SummonerIdleDown"), SlotPaint(ShiftedCouncilArt.ShiftColours(HeraldArt.Colours(), theme), HeraldArt.Slots, HeraldArt.Background, HeraldArt.Edit), 0.66f); bg = 0x241838; rim = 0xFF6AD0; break;
                case CouncilSpecial.Seraph: bust = () => Bust(Frame("Lancer", EnemyPrefab("Lancer"), "LancerIdleDown"), SlotPaint(ShiftedCouncilArt.ShiftColours(SeraphArt.Colours(), theme), SeraphArt.Slots, SeraphArt.Background, SeraphArt.Edit), 0.62f); bg = 0x5A7AB0; rim = 0xFFDC7E; break;
                case CouncilSpecial.PrismEye: bust = () => Bust(Frame("Cyclops", EnemyPrefab("Cyclops"), "CyclopsIdle0"), shift(PrismEyeArt.Repaint), 0.5f); bg = 0x1C1C40; rim = 0xFFFFFF; break;
                default: return null;
            }
            if (theme != null) { ShiftedCouncilArt.DiscColours(theme, out bg, out rim); key += "_" + theme; }
            return medallion ? Medallion(like, key, bust, bg, rim) : Plain(key, bust);
        }

        // The bust alone on a clear square (the dialog box's portrait keeps its own frame and background).
        static Sprite Plain(string key, Func<BustPx> bust)
        {
            string k = "Plain_" + key; Sprite s;
            if (made.TryGetValue(k, out s) && s != null) return s;
            if (failed.Contains(k)) return null;
            try
            {
                BustPx b = bust(); if (b == null) { failed.Add(k); return null; }
                int sc = Mathf.Max(1, Mathf.Min(64 / Mathf.Max(1, b.W), 72 / Mathf.Max(1, b.H)));
                int W = b.W * sc + 4, H = b.H * sc + 2;
                Color32[] px = new Color32[W * H];
                for (int y = 0; y < b.H * sc; y++) for (int x = 0; x < b.W * sc; x++)
                {
                    Color32 p = b.Px[(y / sc) * b.W + x / sc]; if (p.a == 0) continue;
                    px[(H - 1 - y) * W + x + 2] = p;
                }
                Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_Bust_" + key };
                t.SetPixels32(px); t.Apply(false, true);
                s = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 16f);
                made[k] = s; return s;
            }
            catch (Exception ex) { failed.Add(k); Plugin.Log.LogWarning("PORTRAIT bust " + key + ": " + ex.Message); return null; }
        }

        // A palette-indexed design to colours (slot from red, the design's colours; unset slots a neutral grey).
        static Func<Color32[], int, int, int, Color32[]> SlotPaint(int[] col, int slots, int bg, Func<int[], int, int, int, int[]> edit)
        {
            return (src, w, h, seed) =>
            {
                int[] sl = new int[src.Length];
                for (int i = 0; i < src.Length; i++) { int s = Mathf.Min(slots - 1, src[i].r * slots / 256); sl[i] = src[i].a == 0 || s == bg ? -1 : s; }
                int[] o = edit(sl, w, h, seed);
                Color32[] px = new Color32[src.Length];
                for (int i = 0; i < src.Length; i++) { if (o[i] < 0) continue; int c = col[o[i]] >= 0 ? col[o[i]] : 0x808080; px[i] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); }
                return px;
            };
        }

        // A shifted Master: its idle frame drawn in its shift, on a disc of the shift's colours.
        internal static Sprite Shifted(Sprite like, string member, string theme)
        {
            string sheet = ShiftedCouncilArt.SheetOf(member);
            if (sheet == null || theme == null) return null;
            int bg, rim; ShiftedCouncilArt.DiscColours(theme, out bg, out rim);
            string m = member, th = theme;
            string[] idle = { member + "Idle", member + "IdleDown", member + "Idle0", member + "Stand", member + "Ready" };
            float top = member == "IceBoss" || member == "EarthBoss" ? 0.52f : 0.6f;
            return Medallion(like, "Shift_" + member + "_" + theme, () => Bust(Frame(sheet, CouncilPrefab(member), idle), (s, w, h, seed) => ShiftedCouncilArt.Draw(s, w, h, seed, m, th), top), bg, rim);
        }

        // the board's squares for the school tiers: necromancy's skull, alchemy's sigil
        internal static Sprite SquareIcon(StageVariant v)
        {
            try
            {
                if (v == StageVariant.Necro)
                {
                    Sprite s = NecroElement.Value.HasValue ? AlchemyBook.PageIcon(NecroElement.Value.Value) : null;
                    if (s == null) { Sprite[] sk = NecroArt.SkullMarks(); s = sk != null && sk.Length > 0 ? sk[0] : null; }
                    return s;
                }
                if (v == StageVariant.Athanor) return AlchemyBook.PageIcon();
            }
            catch (Exception) { }
            return null;
        }

        // ---------- sources ----------
        static GameObject CouncilPrefab(string id) { try { return ChaosBundle.Get(CouncilSpecials.PrefabPath(id)); } catch (Exception) { return null; } }
        static GameObject EnemyPrefab(string key)
        {
            try
            {
                IDictionary paths = Traverse.Create(typeof(Enemy)).Field("enemyPrefabPaths").GetValue() as IDictionary;
                if (paths == null) paths = Traverse.Create(typeof(Enemy)).Property("enemyPrefabPaths").GetValue() as IDictionary;
                if (paths != null) foreach (DictionaryEntry kv in paths) if (kv.Key != null && kv.Key.ToString() == key) return ChaosBundle.Get(kv.Value.ToString());
            }
            catch (Exception) { }
            return null;
        }

        // A named frame of a sheet (the prefab loaded first, so its sheet's sprites are), else the prefab's biggest sprite on it.
        static Sprite Frame(string sheet, GameObject prefab, params string[] names)
        {
            Texture tex = null; Sprite biggest = null; float area = 0f;
            if (prefab != null)
                foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                    if (sr != null && sr.sprite != null && sr.sprite.texture != null && sr.sprite.texture.name == sheet)
                    {
                        tex = sr.sprite.texture;
                        float a = sr.sprite.rect.width * sr.sprite.rect.height; if (a > area) { area = a; biggest = sr.sprite; }
                    }
            Sprite[] all = Resources.FindObjectsOfTypeAll<Sprite>();
            foreach (string n in names)
                foreach (Sprite s in all)
                    if (s != null && s.texture != null && s.texture.name == sheet && (tex == null || s.texture == tex) && s.name == n) return s;
            return biggest;
        }

        static Color32[] HeraldPaint(Color32[] src, int w, int h, int seed)
        {
            int[] col = HeraldArt.Colours();
            int[] slots = new int[src.Length];
            for (int i = 0; i < src.Length; i++) { int sl = Mathf.Min(HeraldArt.Slots - 1, src[i].r * HeraldArt.Slots / 256); slots[i] = src[i].a == 0 || sl == HeraldArt.Background ? HeraldArt.Clear : sl; }
            int[] o = HeraldArt.Edit(slots, w, h, seed);
            Color32[] px = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                if (o[i] == HeraldArt.Clear) continue;
                int c = col[o[i]] >= 0 ? col[o[i]] : 0x3C2A5E;
                px[i] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
            }
            return px;
        }

        // The frame redrawn, its top (head and shoulders) cut out: paper rows (y down). w / h out.
        sealed class BustPx { internal Color32[] Px; internal int W, H; }
        static BustPx Bust(Sprite s, Func<Color32[], int, int, int, Color32[]> repaint, float topFrac)
        {
            if (s == null) return null;
            int sw, sh;
            Color32[] sheet = RobeArt.Sheet(s.texture, out sw, out sh);
            if (sheet == null) return null;
            Rect tr = s.rect;
            int x0 = Mathf.RoundToInt(tr.x), y0 = Mathf.RoundToInt(tr.y), w = Mathf.RoundToInt(tr.width), h = Mathf.RoundToInt(tr.height);
            Color32[] paper = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) paper[y * w + x] = sheet[(y0 + (h - 1 - y)) * sw + x0 + x];
            Color32[] o = repaint(paper, w, h, s.name.GetHashCode());
            int top = h, bottom = -1, minX = w, maxX = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (o[y * w + x].a > 0) { top = Math.Min(top, y); bottom = Math.Max(bottom, y); }
            if (bottom < 0) return null;
            int cutH = Mathf.Max(8, Mathf.RoundToInt((bottom - top + 1) * topFrac));
            for (int y = top; y < top + cutH && y < h; y++) for (int x = 0; x < w; x++) if (o[y * w + x].a > 0) { minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); }
            int bw = maxX - minX + 1;
            BustPx b = new BustPx { W = bw, H = cutH, Px = new Color32[bw * cutH] };
            for (int y = 0; y < cutH; y++) for (int x = 0; x < bw; x++) { int sy = top + y; if (sy < h) b.Px[y * bw + x] = o[sy * w + minX + x]; }
            return b;
        }

        // ---------- the medallion ----------
        static Sprite Medallion(Sprite like, string key, Func<BustPx> bust, int bg, int rim)
        {
            int W = like != null ? Mathf.Max(16, Mathf.RoundToInt(like.rect.width)) : 64, H = like != null ? Mathf.Max(16, Mathf.RoundToInt(like.rect.height)) : 64;
            string k = key + "|" + W + "x" + H;
            Sprite s;
            if (made.TryGetValue(k, out s) && s != null) return s;
            if (failed.Contains(k)) return null;
            try
            {
                BustPx b = bust();
                if (b == null) { failed.Add(k); return null; }
                Color32[] px = new Color32[W * H]; // bottom-up rows
                float cx = W / 2f, cy = H / 2f, R = Mathf.Min(W, H) / 2f - 1f;
                Color32 bgc = C(bg), bgd = C(Darken(bg, 0.6f)), rimc = C(rim), rimd = C(Darken(rim, 0.55f));
                // the bust scaled to fill the disc: its width to ~1.5 R, its top near the disc's top, its bottom off the bottom edge
                float scale = Mathf.Max(1f, Mathf.Min(1.55f * R / b.W, 1.7f * R / b.H));
                int sc = Mathf.Max(1, Mathf.FloorToInt(scale)); // whole pixels, as the game's art
                int bw = b.W * sc, bh = b.H * sc;
                int ox = Mathf.RoundToInt(cx - bw / 2f), oyTop = Mathf.RoundToInt(cy + R - 2f - R * 0.12f); // paper-top of the bust, in bottom-up y
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > R + 0.5f) continue;                                         // outside the circle: clear
                    Color32 c = (d > R - 1.2f) ? rimc : (d > R - 2.4f ? rimd : Color32.Lerp(bgc, bgd, Mathf.Clamp01(-dy / R * 0.5f + 0.5f)));
                    if (d <= R - 2.4f)
                    {
                        int bx = (x - ox) / sc, byp = (oyTop - y) / sc; // paper row of the bust
                        if (x >= ox && bx < b.W && oyTop - y >= 0 && byp < b.H)
                        {
                            Color32 p = b.Px[byp * b.W + bx];
                            if (p.a > 0) c = p.a >= 250 ? p : Color32.Lerp(c, new Color32(p.r, p.g, p.b, 255), p.a / 255f);
                        }
                    }
                    c.a = 255;
                    px[y * W + x] = c;
                }
                Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_Portrait_" + key };
                t.SetPixels32(px); t.Apply(false, true);
                Vector2 pivot = like != null ? new Vector2(like.pivot.x / like.rect.width, like.pivot.y / like.rect.height) : new Vector2(0.5f, 0.5f);
                s = Sprite.Create(t, new Rect(0, 0, W, H), pivot, like != null ? like.pixelsPerUnit : 100f);
                s.name = "HB_Portrait_" + key;
                made[k] = s;
                Plugin.Log.LogInfo("PORTRAIT " + key + " drawn (" + W + "x" + H + ", bust x" + sc + ")");
                return s;
            }
            catch (Exception ex) { failed.Add(k); Plugin.Log.LogWarning("PORTRAIT " + key + ": " + ex.Message); return null; }
        }

        static Color32 C(int v) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255); }
        static int Darken(int v, float k) { return ((int)(((v >> 16) & 255) * k) << 16) | ((int)(((v >> 8) & 255) * k) << 8) | (int)((v & 255) * k); }
    }
}
