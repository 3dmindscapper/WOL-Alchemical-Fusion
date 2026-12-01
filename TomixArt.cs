using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.51: Tomix's own look, repainted from Tomi's frames at runtime (the game's "SpellBook" sheet; no art shipped):
    //   - his cover split between two elements along a wavy seam, a bright blended line where they meet (the mix), the
    //     pair changing every few seconds;
    //   - a gold emblem and gold-leaf trim, rainbow page edges (one element per page), warm scorched parchment, his
    //     ribbon striped in the pair's colours, a deep plum outline;
    //   - around him (TomixLook) two element orbs orbit the book; when the pair changes they spiral in and fuse in a
    //     flash, a little transmutation circle under him, and the next pair comes out.
    internal static class TomixArt
    {
        #region pure (no Unity objects: tools/tomix_preview.ps1 renders these from the extracted SpellBook sheet)
        internal const int Fire = 0, Water = 1, Earth = 2, Air = 3, Lightning = 4, Chaos = 5;
        // the game's icon ramps (AlchemyIconArt), darkest to brightest; Air minted (its grey ramp read as dull paper)
        internal static readonly int[][] Ramps =
        {
            new[] { 0x753434, 0xDC6007, 0xFA9F00, 0xFADA00, 0xFDF584 },
            new[] { 0x2E5A70, 0x4B839C, 0x7DB4CB, 0xACD9EA, 0xE2F1F8 },
            new[] { 0x4F392E, 0x7C4E37, 0x96644A, 0xB4844F, 0xD3A56A },
            new[] { 0x5E6E6A, 0x8FB4A8, 0xB8DCCC, 0xDEF4EA, 0xFFFFFF },
            new[] { 0x916E16, 0xD8A825, 0xFFE44E, 0xFFF8B3, 0xFFFFFF },
            new[] { 0x46214F, 0x6B3179, 0x9243A5, 0xB566C7, 0xCB8BD7 },
        };
        internal static readonly int[][] Pairs = { new[] { Fire, Water }, new[] { Earth, Air }, new[] { Lightning, Chaos }, new[] { Fire, Earth }, new[] { Water, Lightning }, new[] { Air, Chaos } };
        static readonly int[] PageEdge = { Fire, Lightning, Earth, Air, Water, Chaos };

        const int Clear = 0, Outline = 1, Cover = 2, Emblem = 3, Page = 4, Ribbon = 5, Trim = 6;

        static int Lum(Color32 c) { return (30 * c.r + 59 * c.g + 11 * c.b) / 100; }

        // Tomi's colours by what they paint: teal cover, silver emblem, olive pages, plum ribbon, brown-gold metal.
        static int ClassOf(Color32 c)
        {
            if (c.a < 8) return Clear;
            int r = c.r, g = c.g, b = c.b, L = Lum(c);
            if (L < 49) return Outline;
            if (r > g + 25 && b > g) return Ribbon;
            if (r - b > 60 && r >= g && g >= b) return Trim;
            if (Math.Abs(r - g) < 16 && Math.Abs(g - b) < 14 && r > 110) return Emblem;
            if (b >= r + 10 && g >= r + 10) return Cover;
            return Page;
        }

        static Color32 Rgb(int v, byte a) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, a); }
        static int Mix(int x, int y) { return ((((x >> 16) & 255) + ((y >> 16) & 255)) / 2 << 16) | ((((x >> 8) & 255) + ((y >> 8) & 255)) / 2 << 8) | (((x & 255) + (y & 255)) / 2); }

        // A frame (w x h, bottom row first) in Tomix's colours for this pair of elements.
        internal static Color32[] Paint(Color32[] src, int w, int h, int pair)
        {
            int[] cls = new int[src.Length];
            long sx = 0, sy = 0; int n = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int k = ClassOf(src[y * w + x]);
                    cls[y * w + x] = k;
                    if (k == Cover) { sx += x; sy += y; n++; }
                }
            float cx = n > 0 ? sx / (float)n : w / 2f, cy = n > 0 ? sy / (float)n : h / 2f;
            int[] A = Ramps[Pairs[pair][0]], B = Ramps[Pairs[pair][1]];
            Color32[] o = new Color32[src.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    Color32 c = src[i];
                    int L = Lum(c), v;
                    switch (cls[i])
                    {
                        case Clear: o[i] = c; continue;
                        case Outline: v = 0x26141E; break;
                        case Cover:
                            {
                                // a dark book (Tomi's cover is dark too): his shades one step down each ramp, the seam
                                // where the two meet two steps up, glowing
                                int tone = L < 66 ? 0 : L < 85 ? 1 : 2;
                                float side = (x - cx) * 0.8f + (y - cy) + 1.4f * (float)Math.Sin(y * 0.7 + x * 0.3);
                                v = Math.Abs(side) < 0.9f ? Mix(A[tone + 2], B[tone + 2]) : side < 0f ? A[tone] : B[tone];
                                break;
                            }
                        case Emblem: v = L > 150 ? 0xFFFFFF : 0xFFF0C4; break; // pale white-gold: reads on every pair
                        case Ribbon: v = ((y / 2) % 2 == 0 ? A : B)[L > 60 ? 2 : 1]; break;
                        case Trim: v = L > 70 ? 0xF0BE48 : 0xB07C28; break;
                        default: // the pages: rainbow edges, warm scorched parchment
                            if (L >= 140) v = Ramps[PageEdge[(y / 2) % PageEdge.Length]][3];
                            else if (L >= 95) v = (x * 7 + y * 13) % 29 == 0 ? 0x7A5634 : 0xCDAE76;
                            else if (L >= 75) v = 0x9C7A4A;
                            else if (L >= 55) v = 0x5E4028;
                            else v = 0x3A2416;
                            break;
                    }
                    o[i] = Rgb(v, c.a);
                }
            return o;
        }

        // A 5x5 orb of an element (rows top first), lit from the top left.
        internal static Color32[] OrbPixels(int el)
        {
            string[] rows = { ".343.", "34443", "34432", "23321", ".221." };
            int[] ramp = Ramps[el];
            Color32[] px = new Color32[25];
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 5; x++)
                {
                    char ch = rows[4 - y][x];
                    px[y * 5 + x] = ch == '.' ? new Color32(0, 0, 0, 0) : Rgb(ramp[ch - '0'], 255);
                }
            return px;
        }
        #endregion

        internal static ElementType ElementOf(int el)
        {
            switch (el)
            {
                case Fire: return ElementType.Fire;
                case Water: return ElementType.Water;
                case Earth: return ElementType.Earth;
                case Air: return ElementType.Air;
                case Lightning: return ElementType.Lightning;
                default: return ElementType.Chaos;
            }
        }

        static readonly Dictionary<int, Sprite> orbs = new Dictionary<int, Sprite>();
        internal static Sprite Orb(int el)
        {
            Sprite s;
            if (orbs.TryGetValue(el, out s) && s != null) return s;
            Texture2D t = new Texture2D(5, 5, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_TomixOrb" };
            t.SetPixels32(OrbPixels(el));
            t.Apply(false, true);
            s = Sprite.Create(t, new Rect(0, 0, 5, 5), new Vector2(0.5f, 0.5f), AlchemyArt.PPU);
            s.name = "HB_TomixOrb" + el;
            orbs[el] = s;
            return s;
        }
    }

    // On Tomix: his repainted frames swapped in after the animator runs, and the two orbiting elements.
    internal class TomixLook : MonoBehaviour
    {
        const float PairSeconds = 2.6f, MergeSeconds = 0.55f, GrowSeconds = 0.4f;
        readonly Dictionary<long, Sprite> made = new Dictionary<long, Sprite>();
        readonly Dictionary<int, Sprite> source = new Dictionary<int, Sprite>(); // a made sprite -> Tomi's frame
        SpriteRenderer book, orbA, orbB;
        int shownPair = -1;
        float nextFind;
        bool warned, logged;

        static int PairNow { get { return (int)(Time.time / PairSeconds) % TomixArt.Pairs.Length; } }
        static bool IsSheet(Sprite s) { return s != null && s.texture != null && s.texture.name.IndexOf("SpellBook", StringComparison.OrdinalIgnoreCase) >= 0 && s.texture.name.IndexOf("UI", StringComparison.Ordinal) < 0; }

        void LateUpdate()
        {
            if (book == null && Time.time >= nextFind) { nextFind = Time.time + 1f; book = FindBook(); }
            if (book != null) Swap(book);
            Orbit();
        }

        int misses;
        SpriteRenderer FindBook()
        {
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
                if (sr != null && sr != orbA && sr != orbB && (IsSheet(sr.sprite) || (sr.sprite != null && sr.sprite.name.StartsWith("HB_Tomix_"))))
                {
                    if (!logged) { logged = true; Plugin.Log.LogInfo("TOMIX look on " + sr.name + " (" + sr.sprite.texture.name + ")"); }
                    return sr;
                }
            if (++misses == 5) // say what he's drawn with, so a different sheet name can be matched
            {
                List<string> seen = new List<string>();
                foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
                    if (sr != null && sr.sprite != null) seen.Add(sr.name + ":" + (sr.sprite.texture != null ? sr.sprite.texture.name : "?"));
                Plugin.Log.LogWarning("TOMIX look: Tomi's SpellBook sheet not found on him (" + string.Join(", ", seen.ToArray()) + ")");
            }
            return null;
        }

        void Swap(SpriteRenderer sr)
        {
            Sprite s = sr.sprite;
            if (s == null) return;
            Sprite orig = s;
            if (s.name.StartsWith("HB_Tomix_")) { if (!source.TryGetValue(s.GetInstanceID(), out orig)) return; }
            else if (!IsSheet(s)) return;
            Sprite r = Frame(orig, PairNow);
            if (r != null && r != s) sr.sprite = r;
        }

        Sprite Frame(Sprite s, int pair)
        {
            long key = (long)s.GetInstanceID() * 8 + pair;
            Sprite r;
            if (made.TryGetValue(key, out r)) return r;
            r = null;
            try
            {
                int sw, sh;
                Color32[] sheet = RobeArt.Sheet(s.texture, out sw, out sh);
                if (sheet != null)
                {
                    Rect tr = s.rect;
                    int x0 = Mathf.RoundToInt(tr.x), y0 = Mathf.RoundToInt(tr.y), w = Mathf.RoundToInt(tr.width), h = Mathf.RoundToInt(tr.height);
                    Color32[] src = new Color32[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) src[y * w + x] = sheet[(y0 + y) * sw + (x0 + x)];
                    Color32[] px = TomixArt.Paint(src, w, h, pair);
                    Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_Tomix_" + s.name };
                    t.SetPixels32(px);
                    t.Apply(false, true);
                    r = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(s.pivot.x / w, s.pivot.y / h), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    r.name = "HB_Tomix_" + s.name;
                    source[r.GetInstanceID()] = s;
                }
            }
            catch (Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("TOMIX frame: " + ex.Message); } r = null; }
            made[key] = r;
            return r;
        }

        // ---------- the orbiting elements ----------

        Vector3 Center { get { return book != null ? book.bounds.center : transform.position + new Vector3(0f, 0.9f, 0f); } }

        SpriteRenderer MakeOrb(string n)
        {
            SpriteRenderer o = new GameObject("HB_TomixOrb" + n).AddComponent<SpriteRenderer>();
            o.transform.SetParent(transform, true);
            return o;
        }

        void Orbit()
        {
            Player p = Elites.Player0;
            bool near = p != null && Vector2.Distance(p.transform.position, transform.position) < 16f;
            if (!near) { if (orbA != null) orbA.enabled = false; if (orbB != null) orbB.enabled = false; return; }
            if (orbA == null) orbA = MakeOrb("A");
            if (orbB == null) orbB = MakeOrb("B");
            int pair = PairNow;
            if (pair != shownPair)
            {
                if (shownPair >= 0) Fuse(shownPair, pair);
                shownPair = pair;
                orbA.sprite = TomixArt.Orb(TomixArt.Pairs[pair][0]);
                orbB.sprite = TomixArt.Orb(TomixArt.Pairs[pair][1]);
            }
            float phase = Time.time % PairSeconds;
            float radius = 0.95f * Mathf.Min(Mathf.Clamp01(phase / GrowSeconds), Mathf.Clamp01((PairSeconds - phase) / MergeSeconds));
            float a = Time.time * 3.2f;
            Place(orbA, a, radius, TomixArt.Pairs[pair][0]);
            Place(orbB, a + Mathf.PI, radius, TomixArt.Pairs[pair][1]);
        }

        void Place(SpriteRenderer o, float a, float r, int el)
        {
            o.enabled = r > 0.05f;
            if (!o.enabled) return;
            Vector2 at = (Vector2)Center + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.42f);
            o.transform.position = AlchemyArt.SnapTo(at);
            if (book != null) { o.sortingLayerID = book.sortingLayerID; o.sortingOrder = book.sortingOrder + (Mathf.Sin(a) < 0f ? 1 : -1); } // lower on screen = in front of the book
            if (UnityEngine.Random.value < 0.12f) AlchemyArt.Motes(at, 1, AlchemyArt.Of(TomixArt.ElementOf(el)), 0.02f, 0.3f);
        }

        // The two elements meet in the middle: a flash of both, arcs, a little array under him, the next pair's burst.
        void Fuse(int oldPair, int newPair)
        {
            try
            {
                Vector2 c = Center;
                AlchemyPalette a = AlchemyArt.Of(TomixArt.ElementOf(TomixArt.Pairs[oldPair][0])), b = AlchemyArt.Of(TomixArt.ElementOf(TomixArt.Pairs[oldPair][1]));
                AlchemyArt.Motes(c, 5, a, 0.15f, 1.2f);
                AlchemyArt.Motes(c, 5, b, 0.15f, 1.2f);
                AlchemyArt.Bolt(c, UnityEngine.Random.Range(0f, 360f), 1, a, false);
                AlchemyArt.Bolt(c, UnityEngine.Random.Range(0f, 360f), 1, b, false);
                AlchemyArt.Circle(AlchemyArt.Design.Node, transform.position, 0.6f, 0.9f, AlchemyArt.Main, null, null, 2f, AlchemyArt.GMercury);
                HitFlair.Spawn((Vector3)c, TomixArt.ElementOf(TomixArt.Pairs[newPair][0]), book);
            }
            catch (Exception) { }
        }

        void OnDestroy()
        {
            if (book != null && book.sprite != null && book.sprite.name.StartsWith("HB_Tomix_"))
            {
                Sprite back;
                if (source.TryGetValue(book.sprite.GetInstanceID(), out back) && back != null) book.sprite = back;
            }
        }
    }
}
