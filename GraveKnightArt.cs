using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.72: the Grave Knight, the Ossuary's first enemy drawn by us (EXPANSION_PLAN.md section 4). It's drawn on the
    // Knight's own pose data: every frame of the Knight's sheet, part by part (the sheet is palette-indexed and each colour
    // slot is one body part, mapped from the Alt+D dump), redrawn in new materials with new details, so it moves, swings
    // and gets hit exactly like the Knight (the game's animator, hitboxes and hit-flash shader all still work):
    //   head       the black visor opens into a bone skull: hollow sockets burning green, a nose hole, teeth; bone horns
    //   armour     blackened iron, pitted with rust
    //   pauldrons  bone plates, cracked; skeletal hands
    //   tabard     tattered violet: its hem torn away column by column, holes eaten through; tarnished verdigris trim
    //   sword      dark iron, notched, its edge glowing green; a bone hilt
    internal static class GraveKnightArt
    {
        #region pure (no Unity objects: tools/graveknight_preview.ps1 renders every frame)
        internal const int Slots = 49, Clear = -1;

        // the Knight's slots by part (from the dump: Knight sheet, 98-wide palette, 2 px per slot)
        internal static readonly int[] Horns = { 2, 3, 4, 5 }, VisorRim = { 6, 7, 8 }, Hilt = { 10 }, Blade = { 11, 12 }, ArmourDark = { 13, 14, 15, 16 },
            Armour = { 17, 18, 19 }, Pauldrons = { 20, 21, 22, 23, 24, 25 }, Belt = { 29, 30, 31, 32 }, Trim = { 33, 34 }, Tabard = { 35, 36, 37 },
            Greaves = { 38, 39, 40, 41, 42, 43 }, Hands = { 44, 45, 46, 47 };
        internal const int Outline = 1, Rust = 9, Glow = 16, Background = 48;

        // the new colour of every slot (0xRRGGBB; -1 keeps the game's)
        internal static int[] Colours()
        {
            int[] c = new int[Slots];
            for (int i = 0; i < Slots; i++) c[i] = -1;
            c[1] = 0x0A0610;                                                          // outline: a violet-black
            c[2] = 0x6E6058; c[3] = 0x9A8C80; c[4] = 0xC2B6A4; c[5] = 0xE6DCCB;        // horns: bone
            c[6] = 0x3A3236; c[7] = 0x3A3236; c[8] = 0x6A5C5A;                         // the visor's rim: dark iron
            c[9] = 0x7A3F22;                                                          // rust (a slot the Knight never shows)
            c[10] = 0xB8AB98;                                                         // the hilt: bone
            c[11] = 0x5C5866; c[12] = 0x8EE8B8;                                       // the blade: dark iron, a glowing edge
            c[13] = 0x342C34; c[14] = 0x2C2630; c[15] = 0x443A42; c[16] = 0xB4FFCC;   // dark armour; 16 = the eyes' green fire
            c[17] = 0x585060; c[18] = 0x7A6E7C; c[19] = 0xA2969E;                     // the plate: blackened iron, cold
            c[20] = 0x54464A; c[21] = 0x3A2E32; c[22] = 0x80726E; c[23] = 0xAEA296; c[24] = 0xD2C8B8; c[25] = 0xEEE8DA; // pauldrons: bone
            c[26] = 0x140E14; c[27] = 0x140E14; c[28] = 0x140E14;
            c[29] = 0x3A2620; c[30] = 0x4E3428; c[31] = 0x6A6066; c[32] = 0x8A8088;   // belt: dark leather, an iron buckle
            c[33] = 0x2E4A40; c[34] = 0x4E705E;                                       // trim: tarnished verdigris
            c[35] = 0x1E1028; c[36] = 0x2E1A40; c[37] = 0x432A5A;                     // tabard: violet
            c[38] = 0x1E1A22; c[39] = 0x524858; c[40] = 0x342E3A; c[41] = 0x585060; c[42] = 0x7A6E7C; c[43] = 0xA2969E; // greaves: dark iron
            c[44] = 0x54464A; c[45] = 0x9A8C80; c[46] = 0xC2B6A4; c[47] = 0xE6DCCB;   // hands: bone
            return c;
        }

        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static bool In(int[] a, int v) { return Array.IndexOf(a, v) >= 0; }

        // A frame redrawn: s = the slot of each pixel (paper coordinates: y DOWN), Clear where it's see-through.
        internal static int[] Edit(int[] src, int w, int h, int seed)
        {
            int[] s = (int[])src.Clone();
            Func<int, int, int> at = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? s[y * w + x] : Clear;
            Func<int, int, int> orig = (x, y) => x >= 0 && y >= 0 && x < w && y < h ? src[y * w + x] : Clear;
            for (int i = 0; i < s.Length; i++) if (s[i] == Glow) s[i] = 15; // free the glow slot

            // ---- the head: the black visor inside the visor's rim becomes a skull ----
            int rx0 = w, ry0 = h, rx1 = -1, ry1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (In(VisorRim, src[y * w + x])) { rx0 = Math.Min(rx0, x); ry0 = Math.Min(ry0, y); rx1 = Math.Max(rx1, x); ry1 = Math.Max(ry1, y); }
            if (rx1 >= 0)
            {
                // the face: outline-black pixels inside the rim's box (grown by one), not on the figure's edge
                List<int> face = new List<int>();
                int fx0 = w, fy0 = h, fx1 = -1, fy1 = -1;
                for (int y = ry0; y <= ry1 + 2; y++) for (int x = rx0 - 1; x <= rx1 + 1; x++)
                {
                    if (orig(x, y) != Outline) continue;
                    if (orig(x - 1, y) == Clear || orig(x + 1, y) == Clear || orig(x, y - 1) == Clear || orig(x, y + 1) == Clear) continue;
                    face.Add(y * w + x); fx0 = Math.Min(fx0, x); fy0 = Math.Min(fy0, y); fx1 = Math.Max(fx1, x); fy1 = Math.Max(fy1, y);
                }
                if (face.Count >= 4)
                {
                    int fw = fx1 - fx0 + 1, fh = fy1 - fy0 + 1;
                    foreach (int i in face)
                    {
                        int x = i % w, y = i / w;
                        s[i] = y == fy0 ? 24 : x == fx0 ? 23 : y == fy1 ? 22 : 23; // bone, lit from the top left
                    }
                    // the sockets: one each side of the middle, burning green; a dark ring round each
                    int ey = fy0 + (fh >= 4 ? 1 : 0);
                    int ex0 = fx0 + Math.Max(0, fw / 4), ex1 = fx1 - Math.Max(0, fw / 4);
                    if (ex1 - ex0 < 2) { ex0 = fx0; ex1 = fx1; }
                    foreach (int ex in new[] { ex0, ex1 })
                    {
                        if (at(ex, ey) == Clear) continue;
                        s[ey * w + ex] = Glow;
                        if (at(ex, ey + 1) != Clear && fh >= 4) s[(ey + 1) * w + ex] = 21;
                    }
                    // the nose and the teeth
                    int nx = (fx0 + fx1) / 2;
                    if (fh >= 4 && at(nx, ey + 1) != Clear) s[(ey + 1) * w + nx] = 21;
                    if (fh >= 3) for (int x = fx0; x <= fx1; x++) if (at(x, fy1) != Clear) s[fy1 * w + x] = (x - fx0) % 2 == 0 ? 25 : 21;
                }
            }

            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x, v = s[i];
                if (v == Clear) continue;
                uint hsh = Hash(x, y, seed);
                // ---- rust pitting the plate ----
                if (In(Armour, v) || v == 41 || v == 42)
                {
                    // rust in patches (2x2 blocks pick it, a few pixels of each go), not speckle
                    uint blk = Hash(x / 3, y / 3, seed / 5 + 11);
                    if (blk % 6 == 0 && hsh % 3 != 0) s[i] = Rust;
                    else if (hsh % 31 == 0) s[i] = 13;
                }
                // ---- cracks in the bone pauldrons ----
                else if (In(Pauldrons, v) && v >= 22 && hsh % 11 == 0) s[i] = 21;
                // ---- holes eaten through the tabard ----
                else if (In(Tabard, v) && hsh % 17 == 0) s[i] = 35;
            }

            // ---- the tabard's hem, torn away column by column ----
            for (int x = 0; x < w; x++)
            {
                int low = -1;
                for (int y = h - 1; y >= 0; y--) { int v = orig(x, y); if (In(Tabard, v) || In(Trim, v)) { low = y; break; } }
                if (low < 0) continue;
                int tear = (int)(Hash(x, 7, seed / 7) % 4); // 0..3 rows gone
                for (int y = low; y > low - tear && y >= 0; y--) { int v = s[y * w + x]; if (In(Tabard, v) || In(Trim, v)) s[y * w + x] = Clear; }
                if (tear > 0 && low - tear >= 0 && In(Tabard, s[(low - tear) * w + x])) s[(low - tear) * w + x] = 35; // a dark frayed edge
            }

            // ---- notches bitten out of the blade's edge ----
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int v = orig(x, y);
                if (!In(Blade, v)) continue;
                bool edge = orig(x - 1, y) == Clear || orig(x + 1, y) == Clear || orig(x, y - 1) == Clear || orig(x, y + 1) == Clear;
                if (edge && Hash(x, y, seed + 3) % 7 == 0) s[y * w + x] = Clear;
            }
            return s;
        }
        #endregion

        internal static bool IsKnightSheet(Texture t) { return t != null && t.name == "Knight"; }
    }

    // v2.4.72: wears an enemy design drawn by us on its own frames (the Grave Knight now): its palette rows replaced by
    // the design's colours, each frame redrawn part by part the first time it's shown, swapped in after the animator.
    internal class DrawnSkin : MonoBehaviour
    {
        internal Func<Texture, bool> Sheet = GraveKnightArt.IsKnightSheet;
        internal Func<int[]> Colours = GraveKnightArt.Colours;
        internal Func<int[], int, int, int, int[]> Edit = GraveKnightArt.Edit;
        internal Func<int[]> Alphas; // v2.4.74: a design may set the palette's alpha per slot (see-through parts)
        internal bool PaletteOnly;                  // v2.4.94: only the palette changes (a giant on its stage's theme): no frames redrawn
        internal Func<Color32, Color32> PaletteMap; // v2.4.94: every palette colour the design leaves (-1) through this
        internal Color? Outline;     // v2.4.76: a mini-boss outline of its own (the giants')
        internal int Slots = GraveKnightArt.Slots, Background = GraveKnightArt.Background;
        internal string Name = "GraveKnight";

        // v2.4.73: the Bone Mage on the Mage's sheet
        // v2.4.74: the Wraith Archer on the Archer's sheet (body, pull arms and bow pieces)
        internal static void WearWraithArcher(DrawnSkin d) { d.Sheet = WraithArcherArt.IsArcherSheet; d.Colours = WraithArcherArt.Colours; d.Alphas = WraithArcherArt.Alphas; d.Edit = WraithArcherArt.Edit; d.Slots = WraithArcherArt.Slots; d.Background = WraithArcherArt.Background; d.Name = "WraithArcher"; }

        // v2.4.75: the rest of the cast (OssuaryCastArt.cs)
        static void Wear(DrawnSkin d, string name, Func<Texture, bool> sheet, Func<int[]> colours, Func<int[]> alphas, Func<int[], int, int, int, int[]> edit, int slots, int bg)
        { d.Name = name; d.Sheet = sheet; d.Colours = colours; d.Alphas = alphas; d.Edit = edit; d.Slots = slots; d.Background = bg; }
        internal static void WearShade(DrawnSkin d) { Wear(d, "Shade", ShadeArt.IsSheet, ShadeArt.Colours, ShadeArt.Alphas, ShadeArt.Edit, ShadeArt.Slots, ShadeArt.Background); }
        internal static void WearGravecaller(DrawnSkin d) { Wear(d, "Gravecaller", GravecallerArt.IsSheet, GravecallerArt.Colours, GravecallerArt.Alphas, GravecallerArt.Edit, GravecallerArt.Slots, GravecallerArt.Background); }
        internal static void WearPlagueGhoul(DrawnSkin d) { Wear(d, "PlagueGhoul", PlagueGhoulArt.IsSheet, PlagueGhoulArt.Colours, PlagueGhoulArt.Alphas, PlagueGhoulArt.Edit, PlagueGhoulArt.Slots, PlagueGhoulArt.Background); }

        internal static void WearBoneColossus(DrawnSkin d) { Wear(d, "BoneColossus", GraveKnightArt.IsKnightSheet, BoneColossusArt.Colours, BoneColossusArt.Alphas, BoneColossusArt.Edit, BoneColossusArt.Slots, BoneColossusArt.Background); d.Outline = new Color(0.55f, 1f, 0.75f, 1f); } // v2.4.76: a soul-fire outline

        // v2.4.82: the Athanor's cast (AthanorCastArt.cs)
        internal static void WearAlembicKnight(DrawnSkin d) { Wear(d, "AlembicKnight", AlembicKnightArt.IsSheet, AlembicKnightArt.Colours, AlembicKnightArt.Alphas, AlembicKnightArt.Edit, AlembicKnightArt.Slots, AlembicKnightArt.Background); }
        internal static void WearAdept(DrawnSkin d) { Wear(d, "Adept", AdeptArt.IsSheet, AdeptArt.Colours, AdeptArt.Alphas, AdeptArt.Edit, AdeptArt.Slots, AdeptArt.Background); }
        internal static void WearQuicksilverArcher(DrawnSkin d) { Wear(d, "QuicksilverArcher", QuicksilverArcherArt.IsSheet, QuicksilverArcherArt.Colours, QuicksilverArcherArt.Alphas, QuicksilverArcherArt.Edit, QuicksilverArcherArt.Slots, QuicksilverArcherArt.Background); }
        internal static void WearGildedThief(DrawnSkin d) { Wear(d, "GildedThief", GildedThiefArt.IsSheet, GildedThiefArt.Colours, GildedThiefArt.Alphas, GildedThiefArt.Edit, GildedThiefArt.Slots, GildedThiefArt.Background); }
        internal static void WearHomunculusBreeder(DrawnSkin d) { Wear(d, "HomunculusBreeder", HomunculusBreederArt.IsSheet, HomunculusBreederArt.Colours, HomunculusBreederArt.Alphas, HomunculusBreederArt.Edit, HomunculusBreederArt.Slots, HomunculusBreederArt.Background); }
        internal static void WearLeadenGhoul(DrawnSkin d) { Wear(d, "LeadenGhoul", LeadenGhoulArt.IsSheet, LeadenGhoulArt.Colours, LeadenGhoulArt.Alphas, LeadenGhoulArt.Edit, LeadenGhoulArt.Slots, LeadenGhoulArt.Background); }

        internal static void WearAthanorColossus(DrawnSkin d) { Wear(d, "AthanorColossus", AthanorColossusArt.IsSheet, AthanorColossusArt.Colours, AthanorColossusArt.Alphas, AthanorColossusArt.Edit, AthanorColossusArt.Slots, AthanorColossusArt.Background); d.Outline = new Color(1f, 0.6f, 0.2f, 1f); } // v2.4.83: a furnace-glow outline

        // v2.4.86: the Chaos stage's cast (ChaosCastArt.cs)
        internal static void WearVoidKnight(DrawnSkin d) { Wear(d, "VoidKnight", VoidKnightArt.IsSheet, VoidKnightArt.Colours, VoidKnightArt.Alphas, VoidKnightArt.Edit, VoidKnightArt.Slots, VoidKnightArt.Background); }
        internal static void WearChaosMagus(DrawnSkin d) { Wear(d, "ChaosMagus", ChaosMagusArt.IsSheet, ChaosMagusArt.Colours, ChaosMagusArt.Alphas, ChaosMagusArt.Edit, ChaosMagusArt.Slots, ChaosMagusArt.Background); }
        internal static void WearRiftArcher(DrawnSkin d) { Wear(d, "RiftArcher", RiftArcherArt.IsSheet, RiftArcherArt.Colours, RiftArcherArt.Alphas, RiftArcherArt.Edit, RiftArcherArt.Slots, RiftArcherArt.Background); }
        internal static void WearRiftStalker(DrawnSkin d) { Wear(d, "RiftStalker", RiftStalkerArt.IsSheet, RiftStalkerArt.Colours, RiftStalkerArt.Alphas, RiftStalkerArt.Edit, RiftStalkerArt.Slots, RiftStalkerArt.Background); }
        internal static void WearChaosCultist(DrawnSkin d) { Wear(d, "ChaosCultist", ChaosCultistArt.IsSheet, ChaosCultistArt.Colours, ChaosCultistArt.Alphas, ChaosCultistArt.Edit, ChaosCultistArt.Slots, ChaosCultistArt.Background); }
        internal static void WearVoidGhoul(DrawnSkin d) { Wear(d, "VoidGhoul", VoidGhoulArt.IsSheet, VoidGhoulArt.Colours, VoidGhoulArt.Alphas, VoidGhoulArt.Edit, VoidGhoulArt.Slots, VoidGhoulArt.Background); }

        internal static void WearVoidColossus(DrawnSkin d) { Wear(d, "VoidColossus", VoidColossusArt.IsSheet, VoidColossusArt.Colours, VoidColossusArt.Alphas, VoidColossusArt.Edit, VoidColossusArt.Slots, VoidColossusArt.Background); d.Outline = new Color(0.75f, 0.45f, 1f, 1f); } // v2.4.87
        internal static void WearHerald(DrawnSkin d) { Wear(d, "Herald", HeraldArt.IsSheet, HeraldArt.Colours, HeraldArt.Alphas, HeraldArt.Edit, HeraldArt.Slots, HeraldArt.Background); d.Outline = new Color(1f, 0.42f, 0.82f, 1f); } // v2.4.87

        // v2.4.90: the Radiance and Prism casts (ThemedCastArt.cs), by sheet and theme
        internal static Action<DrawnSkin> ThemedDesign(GameObject g, string theme)
        {
            foreach (SpriteRenderer sr in g.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null || sr.sprite == null || sr.sprite.texture == null) continue;
                string sheet = sr.sprite.texture.name;
                if (ThemedCast.Parts(sheet) == null) continue;
                string th = theme, sh = sheet;
                return d =>
                {
                    d.Name = th + sh; d.Sheet = t => t != null && t.name == sh;
                    d.Colours = () => ThemedCast.Colours(sh, th); d.Alphas = null;
                    d.Edit = (s, w, h, seed) => ThemedCast.Edit(sh, th, s, w, h, seed);
                    d.Slots = ThemedCast.SlotsOf(sh); d.Background = ThemedCast.BackgroundOf(sh);
                };
            }
            return null;
        }

        internal static void WearSeraph(DrawnSkin d) { Wear(d, "Seraph", SeraphArt.IsSheet, SeraphArt.Colours, SeraphArt.Alphas, SeraphArt.Edit, SeraphArt.Slots, SeraphArt.Background); d.Outline = new Color(1f, 0.86f, 0.45f, 1f); } // v2.4.91

        internal static Action<DrawnSkin> ChaosDesign(GameObject g)
        {
            foreach (SpriteRenderer sr in g.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null || sr.sprite == null || sr.sprite.texture == null) continue;
                switch (sr.sprite.texture.name)
                {
                    case "Knight": return WearVoidKnight;
                    case "Mage": return WearChaosMagus;
                    case "Archer": return WearRiftArcher;
                    case "Rogue": return WearRiftStalker;
                    case "Summoner": return WearChaosCultist;
                    case "Ghoul": return WearVoidGhoul;
                }
            }
            return null;
        }

        // The Athanor's design for an enemy, by the sheet it wears (null when none is drawn for it).
        internal static Action<DrawnSkin> AthanorDesign(GameObject g)
        {
            foreach (SpriteRenderer sr in g.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null || sr.sprite == null || sr.sprite.texture == null) continue;
                switch (sr.sprite.texture.name)
                {
                    case "Knight": return WearAlembicKnight;
                    case "Mage": return WearAdept;
                    case "Archer": return WearQuicksilverArcher;
                    case "Rogue": return WearGildedThief;
                    case "Summoner": return WearHomunculusBreeder;
                    case "Ghoul": return WearLeadenGhoul;
                }
            }
            return null;
        }

        internal static void WearBoneMage(DrawnSkin d) { d.Sheet = BoneMageArt.IsMageSheet; d.Colours = BoneMageArt.Colours; d.Edit = BoneMageArt.Edit; d.Slots = BoneMageArt.Slots; d.Background = BoneMageArt.Background; d.Name = "BoneMage"; }

        static readonly Dictionary<string, Texture2D> palettes = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> frames = new Dictionary<string, Sprite>();
        static bool warned;
        readonly List<SpriteRenderer> bodies = new List<SpriteRenderer>();
        readonly Dictionary<Material, Texture> originals = new Dictionary<Material, Texture>();

        void Start()
        {
            // v2.4.92: on a shifted school stage, its enemies' designs take the shift's colours (bosses wear theirs already)
            if (ChaosStages.Planned && GetComponent<BossEventEnemy>() == null && !Name.Contains("_")) { string sh = SchoolShift.Current; if (sh != null) SchoolShift.Wear(this, sh); }
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
                if (sr != null && RecolorEngine.PaletteSprite(sr) && sr.sprite != null && Sheet(sr.sprite.texture)) bodies.Add(sr);
            Plugin.Log.LogInfo("DRAWN " + Name + " on " + name + ": " + bodies.Count + " body part(s)");
        }

        void OnDestroy() { foreach (KeyValuePair<Material, Texture> kv in originals) if (kv.Key != null && kv.Value != null) try { kv.Key.SetTexture("_Palette", kv.Value); } catch (Exception) { } }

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
                    Texture src = originals.ContainsKey(m) ? originals[m] : cur;
                    Texture2D mine = Palette(src);
                    if (mine != null && cur != mine) { if (!originals.ContainsKey(m)) originals[m] = cur; m.SetTexture("_Palette", mine); }
                    if (Outline.HasValue && m.HasProperty("_OutlineColor")) { m.SetColor("_OutlineColor", Outline.Value); if (m.HasProperty("_OutlineColor2")) m.SetColor("_OutlineColor2", Outline.Value * 0.6f); }
                    if (PaletteOnly) continue;
                    Sprite s = sr.sprite;
                    if (s == null || s.name.StartsWith("HB_Drawn")) continue;
                    Sprite r = Frame(s);
                    if (r != null) sr.sprite = r;
                }
                catch (Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("DRAWN " + Name + ": " + ex.Message); } }
            }
        }

        Texture2D Palette(Texture src)
        {
            if (src == null) return null;
            string key = Name + "|" + src.GetInstanceID();
            Texture2D t;
            if (palettes.TryGetValue(key, out t) && t != null) return t;
            int pw, ph;
            Color32[] pal = IntroUI.ReadAll(src, out pw, out ph);
            if (pal == null) return null;
            int[] col = Colours(), alp = Alphas != null ? Alphas() : null;
            for (int y = 0; y < ph; y++) for (int x = 0; x < pw; x++)
            {
                int s = Mathf.Min(Slots - 1, x * Slots / pw), c = col[s];
                Color32 o = pal[y * pw + x];
                if (c >= 0) o = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, o.a);
                else if (PaletteMap != null) o = PaletteMap(o);
                if (alp != null && alp[s] >= 0) o.a = (byte)alp[s];
                pal[y * pw + x] = o;
            }
            t = new Texture2D(pw, ph, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_DrawnPalette_" + Name };
            t.SetPixels32(pal); t.Apply(false, true);
            palettes[key] = t;
            return t;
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
                    // to slots, paper coordinates (y down)
                    int[] slots = new int[w * h]; Color32[] basis = new Color32[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        Color32 c = sheet[(y0 + (h - 1 - y)) * sw + x0 + x];
                        basis[y * w + x] = c;
                        int sl = Mathf.Min(Slots - 1, c.r * Slots / 256);
                        slots[y * w + x] = c.a == 0 || sl == Background ? GraveKnightArt.Clear : sl; // the background slot is see-through
                    }
                    int[] o = Edit(slots, w, h, s.name.GetHashCode());
                    Color32[] px = new Color32[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x, j = (h - 1 - y) * w + x;
                        Color32 b = basis[i];
                        if (o[i] == GraveKnightArt.Clear) { b.r = (byte)Mathf.Min(255, (int)((Background + 0.5f) * 256f / Slots)); px[j] = b; continue; } // see-through: the background slot
                        if (b.a == 0) b.a = 255;
                        b.r = (byte)Mathf.Min(255, (int)((o[i] + 0.5f) * 256f / Slots));
                        px[j] = b;
                    }
                    Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_Drawn_" + s.name };
                    t.SetPixels32(px); t.Apply(false, true);
                    r = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(s.pivot.x / w, s.pivot.y / h), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    r.name = "HB_Drawn_" + s.name;
                }
            }
            catch (Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("DRAWN " + Name + " frame: " + ex.Message); } r = null; }
            frames[key] = r;
            return r;
        }
    }
}
