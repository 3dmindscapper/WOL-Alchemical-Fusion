using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace WolHybridBosses
{
    // Chaos stages: Chaos versions of the normal stages.
    //   - Look: purple-tinted tiles (the tileset atlas recoloured into a cloned material, code only), decorations and lights.
    //   - Rules: enemies cast Chaos-element player arcana; the stage's rival arena (if any) features a Chaos rival.
    //   - Rewards: more gold and more item drops while on the stage.
    //   - Shown: "Chaos <stage>" title, and Chaos stages are marked on the loading-screen board.
    // Which stages are Chaos is derived from the run seed + tier + stage (ChaosRun), so the board and the stage agree.
    // Shift+F11 toggles Chaos on the current stage for testing.
    // How a variant recolours the tileset (v0.6.0): every colour pulled to TargetHue keeping HueSpread of its own
    // variation (Chaos violet, Radiant gold), or spread around the hue wheel by brightness (Prism, Rainbow).
    // (The old relative hue shift turned grass red instead of purple.)
    internal class ChaosVariant
    {
        public string Name;
        public float TargetHue = -1f, HueSpread = 0.1f, Saturation = 1f, SatFloor, Value = 1f, ValueLift;
        public bool Rainbow;
        public string RampKey; // v2.1.0: an Infused stage's two-tone ramp ("Fire+Water"): tiles mapped onto it by brightness
        public Color SpriteTint, LightTint;

        public ChaosVariant(string name, Color sprite, Color light)
        {
            Name = name; SpriteTint = sprite; LightTint = light;
        }
    }

    internal static class ChaosRun
    {
        static readonly Color Purple = new Color(0.62f, 0.32f, 1f);
        internal static Color Color { get { return Purple; } }

        // tier, stage = the regular stage's 0-based index within its tier (0 or 1: the game has stagesPerTier = 2 regular
        // stages, then the boss floor, which is its own scene and never Chaos). During a stage GameController.stageCount
        // is 1-based (LoadLevel adds 1 as the tier scene loads), so the stage itself is stageCount - 1.
        // (Before v0.5.3 the boss-floor guard used "stage >= stagesPerTier - 1", which rejected every in-game stage.)
        // 0.5.15: GameController.stagesPerTier is 1, not 2. The game goes to the boss once stageCount > stagesPerTier,
        // so a tier has stagesPerTier + 1 regular stages (stageCount 1 and 2). Treating it as the count made the board
        // give every square its own tier (marks on the wrong squares) and the 2nd stage of a tier could never be Chaos.
        internal static int RegularStages { get { return Mathf.Max(1, GameController.stagesPerTier + 1); } }

        internal static bool IsChaos(int tier, int stage)
        {
            float chance = Plugin.ChaosStageChance.Value * GameModes.HardScale * (PactModifiers.ChaosTide ? 2f : 1f); // v2.4.1: Hard Work (v2.4.3: Pact, Chaos Tide)
            if (chance <= 0f || stage < 0 || tier < 0) return false;
            if (stage >= RegularStages) return false;
            unchecked
            {
                int h = FinalRun.Seed;
                h = h * 31 + tier * 7919;
                h = h * 31 + stage * 104729;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0x7fffffff) % 10000 < chance * 10000f;
            }
        }

        // v0.6.0: which variant a variant stage is (Chaos / Radiant / Prism), from a second hash of the same seed, so
        // the board, the stage, its rival and the tier's Council always agree. (IsChaos above = "is a variant stage".)
        internal static StageVariant VariantOf(int tier, int stage)
        {
            if (IsOssuary(tier, stage)) return StageVariant.Necro; // v2.4.71: the run's one Ossuary, if it rolled one
            if (AthanorStage.IsAthanor(tier, stage)) return StageVariant.Athanor; // v2.4.81: the run's one Athanor (a Fire, Frost, Wind or Thunder stage)
            if (stage >= 0 && stage < RegularStages && RunTiers.KindOf(tier) == RunTiers.Kind.Chaos) return StageVariant.Chaos; // v2.4.86: the Chaos tier, a stage of its own
            if (stage >= 0 && stage < RegularStages && RunTiers.KindOf(tier) == RunTiers.Kind.Radiance) return StageVariant.Radiant; // v2.4.90
            if (stage >= 0 && stage < RegularStages && RunTiers.KindOf(tier) == RunTiers.Kind.Prism) return StageVariant.Prism;     // v2.4.90
            if (!IsChaos(tier, stage)) return StageVariant.None;
            unchecked
            {
                int h = FinalRun.Seed ^ 0x2f6b9a1;
                h = h * 37 + tier * 6151;
                h = h * 37 + stage * 92821;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return Variants.Split(((h & 0x7fffffff) % 10000) / 10000f, true);
            }
        }

        // v2.4.71: the Ossuary replaces one stage of a run, at OssuaryChance per run.
        // v2.4.84 (the user's call): it replaces a whole element: the run's Earth tier, both its stages and its Council
        // (the Bone Wyrm Magus in a crypt-drawn arena), at OssuaryChance per run.
        internal static bool IsOssuary(int tier, int stage)
        {
            if (!NecroStage.Rolls || tier < 0 || tier > 2 || stage < 0 || stage >= RegularStages) return false;
            unchecked
            {
                int h = FinalRun.Seed ^ 0x51a7c0de;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return RunTiers.KindOf(tier) == RunTiers.Kind.Necromancy; // v2.4.85: a tier of its own in the run's pick (RunTiers)
            }
        }

        // A tier's Council takes the variant of its first variant stage (None when its stages were all normal).
        internal static StageVariant TierVariant(int tier)
        {
            for (int s = 0; s < RegularStages; s++)
            {
                StageVariant v = VariantOf(tier, s);
                if (v == StageVariant.Necro || v == StageVariant.Athanor) continue; // v2.4.69: no shifted Council for the stages of their own (their own bosses)
                if (v != StageVariant.None) return v;
            }
            return StageVariant.None;
        }

        internal static StageVariant CurrentStageVariant()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name ?? "";
            if (scene == "Hub" || scene == "Tutorial" || scene.Contains("PvP") || scene.Contains("BossLevel")) return StageVariant.None;
            if (Level.isBossRushMode) return StageVariant.None;
            if (UnityEngine.Object.FindObjectOfType<BossRoomEventHandler>() != null) return StageVariant.None;
            FinalRun.Tick();
            return VariantOf(GameController.tierCount, GameController.stageCount - 1);
        }
    }

    internal static class ChaosStages
    {
        // Decided when the stage is generated (before the rival portal is set up), and only valid for that stage (so
        // the Hub or a boss room after a variant stage isn't one). v0.6.0: which variant too.
        static bool planned;
        static string plannedKey;
        static StageVariant plannedVariant = StageVariant.Chaos;
        internal static bool Planned { get { return planned && plannedKey == StageKey(); } }
        internal static StageVariant PlannedVariant { get { return Planned ? plannedVariant : StageVariant.None; } }
        internal static VariantInfo PlannedInfo { get { return Variants.Info(plannedVariant); } }
        static StageVariant activeVariant = StageVariant.None;
        internal static StageVariant ActiveVariant { get { return Active != null ? activeVariant : StageVariant.None; } }
        internal static bool WasPlanned { get { return planned; } }
        internal static string PlannedKey { get { return plannedKey; } }
        internal static ChaosVariant Active { get; private set; }

        internal static string StageKey() { return Level.tileSetName + "|" + GameController.tierCount + "|" + GameController.stageCount; }

        static readonly Dictionary<Renderer, Material[]> origMaterials = new Dictionary<Renderer, Material[]>();
        static readonly Dictionary<SpriteRenderer, Color> origSpriteColors = new Dictionary<SpriteRenderer, Color>();
        static readonly Dictionary<SpriteRenderer, Sprite> origDecorSprites = new Dictionary<SpriteRenderer, Sprite>(); // v2.3.4
        static readonly Dictionary<Light, Color> origLights = new Dictionary<Light, Color>();
        static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();
        static bool rewardMods;

        internal static void PlanCurrentStage()
        {
            StageVariant v = ChaosRun.CurrentStageVariant();
            planned = v != StageVariant.None;
            if (planned) plannedVariant = v;
            plannedKey = StageKey();
            if (planned) Plugin.Log.LogInfo("CHAOS stage planned: " + v + ", tier " + GameController.tierCount + " stage " + GameController.stageCount + " (" + Level.tileSetName + ")");
        }

        // Shift+F11 test key: cycles this stage through normal -> Chaos -> Radiant -> Prism (the last two with Arcanos).
        internal static void ToggleOnCurrentStage()
        {
            StageVariant next;
            if (Active == null) next = StageVariant.Chaos;
            else if (activeVariant == StageVariant.Chaos) next = StageVariant.Necro; // v2.4.69
            else if (activeVariant == StageVariant.Necro && ArcanosBridge.Present) next = StageVariant.Radiant;
            else if (activeVariant == StageVariant.Radiant) next = StageVariant.Prism;
            else if (activeVariant != StageVariant.Infused && activeVariant != StageVariant.Pure) next = StageVariant.Infused; // v2.1.0
            else if (activeVariant == StageVariant.Infused) next = StageVariant.Pure; // v2.2.0
            else next = StageVariant.None;
            Revert();
            if (next == StageVariant.None) { planned = false; Plugin.Log.LogInfo("CHAOS stage: off (test)"); return; }
            planned = true; plannedKey = StageKey(); plannedVariant = next;
            Apply();
        }

        // v2.4.69: test key: this stage as the given variant (Alt+G: the Ossuary)
        internal static void ForceHere(StageVariant v)
        {
            Revert();
            planned = true; plannedKey = StageKey(); plannedVariant = v;
            Apply();
        }

        // visualOnly: tiles, decorations and lights only (the Corrupted Council's room): no reward bonus, no enemies armed.
        internal static void Apply(bool visualOnly = false, StageVariant which = StageVariant.None, ChaosVariant tilesOverride = null)
        {
            Revert();
            if (which == StageVariant.None) which = plannedVariant;
            ChaosVariant v = tilesOverride ?? Variants.Info(which).Tiles; // v0.8.0: an infused Council room passes its element's tiles
            activeVariant = which;
            Active = v;
            float t0 = Time.realtimeSinceStartup;
            int meshes = 0, sprites = 0, lights = 0;

            // Hand-built boss floors may not keep their tiles under "Meshes": there (visualOnly) any non-body mesh counts.
            bool anyStageMesh = false;
            foreach (MeshRenderer mr in UnityEngine.Object.FindObjectsOfType<MeshRenderer>()) if (IsStageMesh(mr)) { anyStageMesh = true; break; }
            List<string> skippedMeshes = new List<string>(); // v2.3.4: textured meshes left out (diagnostic, for missed tiles)
            foreach (MeshRenderer mr in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
            {
                if (anyStageMesh ? !IsStageMesh(mr) : (!visualOnly || mr.GetComponentInParent<Entity>() != null || mr.GetComponentInParent<Canvas>() != null))
                {
                    if (skippedMeshes.Count < 8 && mr != null && mr.sharedMaterial != null && mr.sharedMaterial.mainTexture != null && mr.GetComponentInParent<Entity>() == null && mr.GetComponentInParent<Canvas>() == null)
                        skippedMeshes.Add(mr.name + "(" + (mr.transform.parent != null ? mr.transform.parent.name : "-") + ")");
                    continue;
                }
                Material[] mats = mr.sharedMaterials;
                Material[] swapped = new Material[mats.Length];
                bool any = false;
                for (int k = 0; k < mats.Length; k++) { swapped[k] = Recolored(mats[k], v); any |= swapped[k] != mats[k]; }
                if (!any) continue;
                origMaterials[mr] = mats;
                mr.sharedMaterials = swapped;
                meshes++;
            }

            // Generated stages keep their decorations under Level.levelContainer; hand-built boss floors don't have one,
            // so there every scene sprite that isn't a body or UI counts as decoration.
            Transform level = Level.levelContainer;
            IEnumerable<SpriteRenderer> decor = level != null
                ? (IEnumerable<SpriteRenderer>)level.GetComponentsInChildren<SpriteRenderer>(true)
                : (IEnumerable<SpriteRenderer>)UnityEngine.Object.FindObjectsOfType<SpriteRenderer>();
            foreach (SpriteRenderer sr in decor)
                {
                    // v1.1.3: NPCs (merchants, Tomi), their wares, chests and portals keep their colours too (ArenaTint.Skip).
                    if (sr == null || ArenaTint.Skip(sr)) continue;
                    // v2.4.95: the special stages' own props, drawn in place of the host's (shape, place and pivot kept)
                    Sprite prop = StageProps.For(which, sr);
                    if (prop != null) { origDecorSprites[sr] = sr.sprite; sr.sprite = prop; sprites++; continue; }
                    // v2.3.4: Infused / Pure stages: decorations onto the stage's ramp too (a light multiply left them
                    // looking uncoloured next to the recoloured floor). Palette-shaded or untwinnable ones keep the tint.
                    if (v.RampKey != null && sr.sprite != null && !RecolorEngine.PaletteSprite(sr))
                    {
                        Sprite twin = RecolorEngine.Twin(sr.sprite, v.RampKey);
                        if (twin != null) { origDecorSprites[sr] = sr.sprite; sr.sprite = twin; sprites++; continue; }
                    }
                    origSpriteColors[sr] = sr.color;
                    sr.color = new Color(sr.color.r * v.SpriteTint.r, sr.color.g * v.SpriteTint.g, sr.color.b * v.SpriteTint.b, sr.color.a);
                    sprites++;
                }

            if (!visualOnly) hazards = StageHazards.Begin(which); // v2.4.95
            foreach (Light l in UnityEngine.Object.FindObjectsOfType<Light>())
            {
                // v1.1.3: lights carried by the player, enemies and NPCs (the player's own glow) keep their colour, so
                // wizards and merchants aren't washed in the variant's colour; the stage's own lights still take it.
                if (l == null || ArenaTint.Skip(l)) continue;
                origLights[l] = l.color;
                l.color = Color.Lerp(l.color, v.LightTint, 0.6f);
                lights++;
            }

            int armed = 0;
            if (!visualOnly)
            {
                AddRewards(which);
                armed = ChaosEnemies.ArmAll();
                if (which == StageVariant.Pure) PureStages.AnnounceStage(); // v2.2.0
                if (which == StageVariant.Infused) // v2.1.0: what this stage is
                {
                    InfusedStages.Pair pair = InfusedStages.Current;
                    BountyBoard.Announce("Infused stage  ·  " + pair.Names, "Two elements merged: enemies use both, attack by attack  ·  more gold, and drops lean toward " + pair.Names + " versions", 2f, 6f);
                }
            }

            if (skippedMeshes.Count > 0) Plugin.Log.LogInfo("CHAOS stage: textured meshes outside the stage's tiles, left as they are: " + string.Join(", ", skippedMeshes.ToArray()));
            Plugin.Log.LogInfo("CHAOS stage on (" + which + ") " + Level.tileSetName + ": " + meshes + " tile meshes, " + sprites + " decorations, " + lights + " lights, "
                + armed + " enemies turned " + which + ", " + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " ms");
        }

        static StageHazards hazards; // v2.4.95: the stage's hazard, while it's on

        internal static void Revert()
        {
            if (hazards != null) { UnityEngine.Object.Destroy(hazards.gameObject); hazards = null; }
            foreach (KeyValuePair<Renderer, Material[]> kv in origMaterials) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
            foreach (KeyValuePair<SpriteRenderer, Color> kv in origSpriteColors) if (kv.Key != null) kv.Key.color = kv.Value;
            foreach (KeyValuePair<SpriteRenderer, Sprite> kv in origDecorSprites) if (kv.Key != null) kv.Key.sprite = kv.Value;
            origDecorSprites.Clear();
            foreach (KeyValuePair<Light, Color> kv in origLights) if (kv.Key != null) kv.Key.color = kv.Value;
            origMaterials.Clear(); origSpriteColors.Clear(); origLights.Clear();
            if (CouncilCorruption.CurrentBoss == null) { try { CouncilCorruption.RestoreTints(); CouncilCorruption.ClearTinted(); } catch (Exception) { } }
            RemoveRewards();
            Active = null;
            activeVariant = StageVariant.None;
        }

        // ---------- rewards: more gold and item drops while on a Chaos stage ----------

        // Per variant (v0.6.0): Chaos more gold and item drops; Radiant a bit more gold, and its enemies may leave a
        // health pickup (VariantMark); Prism more item drops and more Chaos gems.
        static void AddRewards(StageVariant which)
        {
            if (rewardMods) return;
            rewardMods = true;
            float m = Plugin.ChaosStageRewards.Value;
            float gold = which == StageVariant.Prism ? 1f : which == StageVariant.Radiant ? 1f + (m - 1f) * 0.5f : m;
            float drops = which == StageVariant.Radiant ? 1f : m;
            float plat = which == StageVariant.Prism ? m : 1f;
            try
            {
                if (gold != 1f) LootManager.globalGoldModifier.AddMod(new NumVarStatMod("HB_ChaosGold", gold, 10, VarStatModType.Multiplicative, false));
                if (drops != 1f) LootManager.itemDropModifier.AddMod(new NumVarStatMod("HB_ChaosDrops", drops, 10, VarStatModType.Multiplicative, false));
                if (plat != 1f) LootManager.globalPlatModifier.AddMod(new NumVarStatMod("HB_ChaosPlat", plat, 10, VarStatModType.Multiplicative, false));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("CHAOS rewards failed: " + ex.Message); }
        }

        static void RemoveRewards()
        {
            if (!rewardMods) return;
            rewardMods = false;
            try
            {
                LootManager.globalGoldModifier.RemoveMod("HB_ChaosGold");
                LootManager.itemDropModifier.RemoveMod("HB_ChaosDrops");
                LootManager.globalPlatModifier.RemoveMod("HB_ChaosPlat");
            }
            catch (Exception) { }
        }

        // ---------- tile recolour ----------

        static bool IsStageMesh(MeshRenderer mr)
        {
            for (Transform t = mr.transform; t != null; t = t.parent) if (t.name == "Meshes") return true;
            return false;
        }

        static Material Recolored(Material m, ChaosVariant v)
        {
            if (m == null || m.mainTexture == null) return m;
            string key = m.GetInstanceID() + "|" + v.Name;
            Material cached;
            if (materialCache.TryGetValue(key, out cached) && cached != null) return cached;
            Texture2D tex = RecolorTexture(m.mainTexture, v);
            if (tex == null) return m;
            Material copy = new Material(m) { name = m.name + " (Chaos)", mainTexture = tex };
            materialCache[key] = copy;
            return copy;
        }

        static Texture2D RecolorTexture(Texture src, ChaosVariant v)
        {
            string schoolShift = (v.Name == "Necro" || v.Name == "Athanor" || v.Name == "Chaos" || v.Name == "Radiant" || v.Name == "Prism") ? SchoolShift.Current : null; // v2.4.92
            string key = src.GetInstanceID() + "|" + v.Name + "|" + schoolShift;
            Texture2D done;
            if (textureCache.TryGetValue(key, out done) && done != null) return done;
            try
            {
                int w = src.width, h = src.height;
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                Graphics.Blit(src, rt);
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);

                Color32[] px = t.GetPixels32();
                // v2.4.71: the Ossuary: its own crypt tiles on every tile cell (painted from the original's shapes); the
                // rest of the atlas (props) takes the ramp below until our props replace them
                Color32[] crypt = null; List<OssuaryArt.Cell> cells = null;
                if (v.Name == "Necro")
                {
                    cells = OssuaryArt.CellsFor(src, w, h);
                    if (cells != null) { crypt = (Color32[])px.Clone(); OssuaryArt.Repaint(crypt, w, h, cells); }
                }
                // v2.4.86: the Chaos stage (and the Corrupted Council's room): obsidian, rifts, crystals on every tile cell
                Color32[] rift = null; List<ChaosArt.Cell> riftCells = null;
                if (v.Name == "Chaos")
                {
                    riftCells = ChaosArt.CellsFor(src, w, h);
                    if (riftCells != null) { rift = (Color32[])px.Clone(); ChaosArt.Repaint(rift, w, h, riftCells); }
                }
                // v2.4.90: the Radiance and Prism stages: their own tiles on every cell
                Color32[] themed = null; List<int[]> themedCells = null;
                if (v.Name == "Radiant")
                {
                    List<RadiantArt.Cell> rc = RadiantArt.CellsFor(src, w, h);
                    if (rc != null) { themed = (Color32[])px.Clone(); RadiantArt.Repaint(themed, w, h, rc); themedCells = rc.ConvertAll(c => new[] { c.X, c.Y, c.Role == RadiantArt.Role.None ? 0 : 1 }); }
                }
                else if (v.Name == "Prism")
                {
                    List<PrismArt.Cell> pc = PrismArt.CellsFor(src, w, h);
                    if (pc != null) { themed = (Color32[])px.Clone(); PrismArt.Repaint(themed, w, h, pc); themedCells = pc.ConvertAll(c => new[] { c.X, c.Y, c.Role == PrismArt.Role.None ? 0 : 1 }); }
                }
                // v2.4.81: the Athanor: its marble and brass on every tile cell
                Color32[] lab = null; List<AthanorArt.Cell> labCells = null;
                if (v.Name == "Athanor")
                {
                    labCells = AthanorArt.CellsFor(src, w, h);
                    if (labCells != null) { lab = (Color32[])px.Clone(); AthanorArt.Repaint(lab, w, h, labCells); }
                }
                Dictionary<int, Color32> map = new Dictionary<int, Color32>();
                for (int i = 0; i < px.Length; i++)
                {
                    Color32 c = px[i];
                    if (c.a == 0) continue;
                    int k = (c.r << 24) | (c.g << 16) | (c.b << 8) | c.a;
                    Color32 r;
                    if (!map.TryGetValue(k, out r)) { r = Shift(c, v); map[k] = r; }
                    px[i] = r;
                }
                if (crypt != null)
                {
                    foreach (OssuaryArt.Cell c in cells)
                        if (c.Role != OssuaryArt.Role.None)
                            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { int i = (h - 1 - (c.Y + y)) * w + c.X + x; px[i] = crypt[i]; }
                    Plugin.Log.LogInfo("OSSUARY tiles: " + cells.Count + " cells of " + src.name + " drawn as the crypt");
                }
                if (themed != null)
                {
                    foreach (int[] c in themedCells)
                        if (c[2] == 1)
                            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { int i = (h - 1 - (c[1] + y)) * w + c[0] + x; px[i] = themed[i]; }
                    Plugin.Log.LogInfo(v.Name.ToUpper() + " tiles: " + themedCells.Count + " cells of " + src.name + " drawn");
                }
                if (rift != null)
                {
                    foreach (ChaosArt.Cell c in riftCells)
                        if (c.Role != ChaosArt.Role.None)
                            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { int i = (h - 1 - (c.Y + y)) * w + c.X + x; px[i] = rift[i]; }
                    Plugin.Log.LogInfo("CHAOS tiles: " + riftCells.Count + " cells of " + src.name + " drawn as obsidian and rifts");
                }
                if (lab != null)
                {
                    foreach (AthanorArt.Cell c in labCells)
                        if (c.Role != AthanorArt.Role.None)
                            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { int i = (h - 1 - (c.Y + y)) * w + c.X + x; px[i] = lab[i]; }
                    Plugin.Log.LogInfo("ATHANOR tiles: " + labCells.Count + " cells of " + src.name + " drawn as marble and brass");
                }
                if (schoolShift != null) { SchoolShift.ShiftPixels(px, schoolShift); Plugin.Log.LogInfo("STAGE shifted: " + v.Name + " in " + schoolShift); } // v2.4.92: a shifted school stage
                t.SetPixels32(px);
                t.filterMode = src.filterMode;
                t.wrapMode = src.wrapMode;
                t.Apply(false);
                t.name = src.name + " (Chaos)";
                textureCache[key] = t;
                return t;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("CHAOS could not recolour " + src.name + ": " + ex.Message);
                return null;
            }
        }

        static Color32 Shift(Color32 c, ChaosVariant v)
        {
            if (v.RampKey != null)
            {
                // v2.1.0: Infused stages: the tile's brightness onto the pair's two-tone ramp, a little of the original kept.
                Color src = c;
                Color m = Color.Lerp(src, ElementRamps.Map(v.RampKey, src), 0.82f);
                return new Color32((byte)(m.r * 255f), (byte)(m.g * 255f), (byte)(m.b * 255f), c.a);
            }
            float h, s, val;
            Color.RGBToHSV(c, out h, out s, out val);
            if (v.Rainbow) h = Mathf.Repeat(h * 0.3f + val * 1.7f, 1f);
            else if (v.TargetHue >= 0f) h = Mathf.Repeat(v.TargetHue + (h - 0.5f) * v.HueSpread, 1f);
            s = Mathf.Clamp01(s * v.Saturation + v.SatFloor);
            val = Mathf.Clamp01(val * v.Value + v.ValueLift);
            Color o = Color.HSVToRGB(h, s, val);
            return new Color32((byte)(o.r * 255f), (byte)(o.g * 255f), (byte)(o.b * 255f), c.a);
        }
    }

    // On a Chaos stage only giants cast Chaos arcana (regular enemies keep their normal kit). Giants normally become
    // Chaos giants through ElementalGiants (ChaosGiants.Apply); this catches giants spawned once the stage is active
    // or when elemental giants are turned off.
    internal static class ChaosEnemies
    {
        internal static int ArmAll()
        {
            int n = 0;
            foreach (Enemy e in UnityEngine.Object.FindObjectsOfType<Enemy>()) if (Arm(e)) n++;
            return n;
        }

        internal static bool Arm(Enemy e)
        {
            if (e == null || e.GetComponent<ChaosArmed>() != null) return false;
            if (e is MiniBoss) { ChaosGiants.Apply(e); return true; }
            if (CurrentVariant() == StageVariant.Necro) return NecroStage.Arm(e); // v2.4.69: the Ossuary's dead
            if (CurrentVariant() == StageVariant.Athanor) return AthanorStage.Arm(e); // v2.4.81: the Work's servants
            return ArmRegular(e);
        }

        // The enemy types that have elemental versions on the other stages (and so a Chaos one here): Knight, Rogue
        // (thief), Archer, Mage (wizard), Summoner, Lancer, including their elemental subclasses. Like elemental stages,
        // where not every one of them is elemental, each rolls ChaosStages.EnemyChance: 1 Chaos arcana + purple row.
        // v0.9.8: Coffin Knights and Cyclops have elemental versions too now (ElementalNeutrals).
        static readonly HashSet<string> ChaosTypes = new HashSet<string> { "Knight", "Rogue", "Archer", "Mage", "Summoner", "Lancer", "Coffin", "Cyclops" };

        internal static bool IsChaosType(Enemy e)
        {
            if (e == null || e is MiniBoss || Rivals.IsRival(e)) return false;
            if (GiantCyclops.IsGiant(e)) return false; // v0.9.15: a Chaos giant through its own setup, not a Chaos regular
            for (Type t = e.GetType(); t != null && t != typeof(Enemy); t = t.BaseType)
                if (ChaosTypes.Contains(t.Name)) return true;
            return false;
        }

        internal static bool ArmRegular(Enemy e)
        {
            if (CurrentVariant() == StageVariant.Necro) return NecroStage.Arm(e); // v2.4.69
            if (CurrentVariant() == StageVariant.Athanor) return AthanorStage.Arm(e); // v2.4.81
            // v2.4.86: the Chaos tier's cast drawn by us (the beasts too: they take the look, no arcana)
            StageVariant cvNow = CurrentVariant();
            if ((cvNow == StageVariant.Chaos || cvNow == StageVariant.Radiant || cvNow == StageVariant.Prism) && !IsChaosType(e) && e.GetComponent<ChaosArmed>() == null && !(e is MiniBoss) && !Rivals.IsRival(e) && !(e is Boss) && e.GetComponent<BossEventEnemy>() == null)
            {
                Action<DrawnSkin> look = cvNow == StageVariant.Chaos ? DrawnSkin.ChaosDesign(e.gameObject) : DrawnSkin.ThemedDesign(e.gameObject, cvNow == StageVariant.Radiant ? "Radiance" : "Prism");
                if (look == null)
                {
                    // v2.4.95: the beasts without a design of their own (blobs, Cyclops, the large ghoul) on the stage's theme
                    if (!GiantSkins.Dress(e, GiantSkins.ThemeOfVariant(cvNow))) return false;
                    e.gameObject.AddComponent<ChaosArmed>(); VariantMark.Set(e, cvNow); return true;
                }
                e.gameObject.AddComponent<ChaosArmed>();
                VariantMark.Set(e, cvNow);
                look(e.gameObject.AddComponent<DrawnSkin>());
                return true;
            }
            if (!IsChaosType(e) || e.fsm == null || e.GetComponent<ChaosArmed>() != null) return false;
            // 0.5.14: every humanoid with elemental versions turns Chaos (the 50% roll left half the stage's elemental
            // knights / lancers as they were). Their own attacks become Chaos via ChaosStageAttackPatch.
            e.gameObject.AddComponent<ChaosArmed>();
            // v0.6.0: the stage's variant. Chaos: their purple palette row; Radiant: pale gold tint; Prism: cycling hues.
            StageVariant v = ChaosStages.ActiveVariant != StageVariant.None ? ChaosStages.ActiveVariant : ChaosStages.PlannedVariant;
            if (v == StageVariant.None) v = StageVariant.Chaos;
            VariantMark.Set(e, v);
            Action<DrawnSkin> drawn = v == StageVariant.Chaos ? DrawnSkin.ChaosDesign(e.gameObject) : v == StageVariant.Radiant ? DrawnSkin.ThemedDesign(e.gameObject, "Radiance") : v == StageVariant.Prism ? DrawnSkin.ThemedDesign(e.gameObject, "Prism") : null; // v2.4.86: the Chaos cast drawn by us (v2.4.90: Radiance, Prism)
            if (drawn != null) drawn(e.gameObject.AddComponent<DrawnSkin>());
            else if ((v == StageVariant.Chaos || v == StageVariant.Radiant || v == StageVariant.Prism) && GiantSkins.Dress(e, GiantSkins.ThemeOfVariant(v))) drawn = d => { }; // v2.4.95: Lancers, Coffin Knights, Cyclops on the stage's theme
            else if (v == StageVariant.Chaos)
            {
                if (ChaosGiants.EngineLook(e)) { ElementalGiants.RecolorOrTint(e, "Chaos", ChaosRun.Color); ElementalNeutrals.TintLaser(e as Cyclops, "Chaos"); } // v1.1.4: body and beam
                else
                {
                    int idx = Plugin.ChaosGiantPalette.Value >= 0 ? Plugin.ChaosGiantPalette.Value : ChaosGiants.PurpleRow(e);
                    if (idx >= 0) ElementalGiants.SetPaletteIndexAll(e, idx);
                    else ElementalGiants.RecolorOrTint(e, "Chaos", ChaosRun.Color); // was a flat tint
                }
            }
            else if (drawn == null) Variants.TintBody(e, v);
            List<ArcanaDef> pool = Variants.CastPool(v);
            if (pool.Count > 0) EnemyArcana.Give(e, Rivals.PickVaried(pool, 1, false), 1.6f); // slower than a giant's
            return true;
        }

        internal static List<ArcanaDef> Pool() { return Variants.CastPool(StageVariant.Chaos); }
        internal static StageVariant CurrentVariant() { return ChaosStages.ActiveVariant != StageVariant.None ? ChaosStages.ActiveVariant : ChaosStages.PlannedVariant; }
    }

    // Chaos giants: Chaos element, the giant's own purple palette row (found by reading its palette texture), or a
    // purple tint when its sheet has none (e.g. the Coffin), and 2 Chaos arcana. No borrowed elemental skills.
    internal static class ChaosGiants
    {
        internal static void Apply(Enemy e)
        {
            if (e == null || e.GetComponent<ChaosArmed>() != null) return;
            e.gameObject.AddComponent<ChaosArmed>();
            // v0.6.0: a Radiant / Prism giant on those stages (tint / cycling hues, 2 arcana of that element).
            StageVariant v = ChaosStages.ActiveVariant != StageVariant.None ? ChaosStages.ActiveVariant : ChaosStages.PlannedVariant;
            if (v == StageVariant.None) v = StageVariant.Chaos;
            if (v == StageVariant.Necro) { NecroStage.ArmGiant(e); return; } // v2.4.69: a Revenant Colossus
            if (v == StageVariant.Athanor) { AthanorStage.ArmGiant(e); return; } // v2.4.81
            VariantInfo vi = Variants.Info(v);
            VariantMark.Set(e, v);
            // v0.6.1: only Chaos changes the body's element. Arcanos' Radiant / Prism element values are huge numbers
            // (e.g. -1896111776) the game's damage lookup can't handle: a Prism Coffin took no damage at all.
            if (v == StageVariant.Chaos) e.element = ElementType.Chaos;
            if (v == StageVariant.Infused) e.element = InfusedStages.Current.ElA; // v2.1.0

            int idx = -1;
            // v2.4.87: the Chaos tier's giants drawn by us: the Super Knight is the Void Colossus, the others wear the cast
            bool drawnGiant = false;
            if (v == StageVariant.Chaos)
            {
                bool knight = false;
                foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true)) if (sr != null && sr.sprite != null && sr.sprite.texture != null && sr.sprite.texture.name == "Knight") { knight = true; break; }
                Action<DrawnSkin> look = knight ? DrawnSkin.WearVoidColossus : DrawnSkin.ChaosDesign(e.gameObject);
                if (look != null) { DrawnSkin d = e.gameObject.AddComponent<DrawnSkin>(); look(d); if (!d.Outline.HasValue) d.Outline = new Color(0.75f, 0.45f, 1f, 1f); drawnGiant = true; }
            }
            if ((v == StageVariant.Radiant || v == StageVariant.Prism) && !drawnGiant)
            {
                Action<DrawnSkin> look = DrawnSkin.ThemedDesign(e.gameObject, v == StageVariant.Radiant ? "Radiance" : "Prism"); // v2.4.91: their giants, the cast grown
                if (look != null) { DrawnSkin d = e.gameObject.AddComponent<DrawnSkin>(); look(d); d.Outline = v == StageVariant.Radiant ? new Color(1f, 0.86f, 0.45f, 1f) : new Color(0.85f, 0.9f, 1f, 1f); drawnGiant = true; }
            }
            if (v == StageVariant.Chaos && !drawnGiant && GiantSkins.Dress(e, "Chaos")) drawnGiant = true; // v2.4.94: other sheets on the Chaos theme
            if (v == StageVariant.Chaos && !drawnGiant)
            {
                idx = EngineLook(e) ? -1 : Plugin.ChaosGiantPalette.Value >= 0 ? Plugin.ChaosGiantPalette.Value : PurpleRow(e);
                if (idx >= 0) ElementalGiants.SetPaletteIndexAll(e, idx);
                else { ElementalGiants.RecolorOrTint(e, "Chaos", ChaosRun.Color); ElementalNeutrals.TintLaser(e as Cyclops, "Chaos"); idx = -1; } // v0.9.9: recolour engine first; v1.1.4: the Cyclops beam too
            }
            else if (!drawnGiant && !GiantSkins.Dress(e, GiantSkins.ThemeOfVariant(v))) Variants.TintBody(e, v); // v2.4.91 / v2.4.94: drawn on the stage's theme, else tinted

            int arcana = 0;
            List<ArcanaDef> pool = Variants.CastPool(v);
            if (v == StageVariant.Infused) arcana = EnemyArcana.Give(e, InfusedStages.GiantPicks()); // v2.1.0: one of each element
            else if (pool.Count > 0) arcana = EnemyArcana.Give(e, Rivals.PickVaried(pool, 2, false));
            if (Plugin.GiantIntros.Value) GiantIntro.Attach(e, vi.Prefix, "");
            Plugin.Log.LogInfo("GIANT " + e.GetType().Name + " -> " + v + " giant, palette " + (idx < 0 ? "tint" : idx.ToString()) + ", arcana " + arcana);
        }

        // v1.1.4: sheets with no real Chaos row (the Cyclops, the Giant Cyclops, Coffin Knights, the Super Coffin) take
        // the recolour engine's Chaos ramp, as their elemental versions do; the "most purple" row found there was only
        // faintly purple. Humanoids keep the game's own Chaos row.
        internal static bool EngineLook(Enemy e)
        {
            return e != null && (ElementalGiants.NoElementPalettes(e) || e is Cyclops || e is Coffin);
        }

        // Palette texture per material: which row is purple, cached by texture.
        static readonly Dictionary<int, int> purpleByTexture = new Dictionary<int, int>();

        // Reads the giant's palette texture (_Palette, one row per _PaletteIndex), works out the row order from rows
        // whose colour is known (Water bluish, Fire reddish), and returns the most purple row, or -1 if none is purple.
        internal static int PurpleRow(Enemy e)
        {
            SpriteRenderer sr = e.spriteRenderer;
            Material m = sr != null ? sr.sharedMaterial : null;
            if (m == null || !m.HasProperty("_Palette") || !m.HasProperty("_PaletteCount")) return -1;
            Texture pal = m.GetTexture("_Palette");
            if (pal == null) return -1;
            int cached;
            if (purpleByTexture.TryGetValue(pal.GetInstanceID(), out cached)) return cached;

            int result = -1;
            try
            {
                int count = Mathf.RoundToInt(m.GetFloat("_PaletteCount"));
                Color32[] px; int w, h;
                Read(pal, out px, out w, out h);
                bool rowsAlongY = h == count, colsAlongX = w == count && !rowsAlongY;
                if (!rowsAlongY && !colsAlongX) { purpleByTexture[pal.GetInstanceID()] = -1; return -1; }

                // Average hue/saturation per row (raw texture order).
                float[] hue = new float[count], sat = new float[count];
                for (int r = 0; r < count; r++) RowStats(px, w, h, r, rowsAlongY, out hue[r], out sat[r]);

                // Map palette index -> raw row: try both orders, keep the one where Water is bluish and Fire reddish.
                IDictionary table = e.elementToPalette as IDictionary;
                int water = table != null && table.Contains(ElementType.Water) ? (int)table[ElementType.Water] : 4;
                int fire = table != null && table.Contains(ElementType.Fire) ? (int)table[ElementType.Fire] : 5;
                bool flipped = Score(hue, sat, count, water, fire, true) > Score(hue, sat, count, water, fire, false);

                float best = 0f;
                HashSet<int> elemental = new HashSet<int>();
                if (table != null) foreach (object v in table.Values) elemental.Add((int)v);
                for (int i = 0; i < count; i++)
                {
                    if (elemental.Contains(i)) continue; // keep element rows for elements
                    int raw = flipped ? count - 1 - i : i;
                    float p = Purpleness(hue[raw], sat[raw]);
                    if (p > best) { best = p; result = i; }
                }
                if (best < 0.25f) result = -1;
                Plugin.Log.LogInfo("CHAOS palette for " + e.GetType().Name + ": " + (result < 0 ? "no purple row, tint instead" : "row " + result)
                    + " (" + w + "x" + h + ", " + (flipped ? "flipped" : "direct") + " order, score " + best.ToString("0.00") + ")");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("CHAOS palette read failed: " + ex.Message); result = -1; }
            purpleByTexture[pal.GetInstanceID()] = result;
            return result;
        }

        static void Read(Texture src, out Color32[] px, out int w, out int h)
        {
            w = src.width; h = src.height;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            Graphics.Blit(src, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            px = t.GetPixels32();
            UnityEngine.Object.Destroy(t);
        }

        // Circular mean hue (weighted by saturation) and mean saturation of one palette row.
        static void RowStats(Color32[] px, int w, int h, int row, bool alongY, out float hue, out float sat)
        {
            float x = 0f, y = 0f, s = 0f; int n = 0;
            int len = alongY ? w : h;
            for (int k = 0; k < len; k++)
            {
                Color32 c = alongY ? px[row * w + k] : px[k * w + row];
                if (c.a == 0) continue;
                float hh, ss, vv;
                Color.RGBToHSV(c, out hh, out ss, out vv);
                if (vv < 0.15f) continue;
                x += Mathf.Cos(hh * 2f * Mathf.PI) * ss; y += Mathf.Sin(hh * 2f * Mathf.PI) * ss; s += ss; n++;
            }
            hue = Mathf.Repeat(Mathf.Atan2(y, x) / (2f * Mathf.PI), 1f);
            sat = n > 0 ? s / n : 0f;
        }

        static float HueDistance(float a, float b) { float d = Mathf.Abs(a - b); return Mathf.Min(d, 1f - d); }

        static float Purpleness(float hue, float sat)
        {
            float d = HueDistance(hue, 0.78f); // violet/purple
            return Mathf.Clamp01(1f - d / 0.12f) * Mathf.Clamp01(sat / 0.35f);
        }

        // How well an order fits: Water row near blue (0.58), Fire row near red/orange (0.03).
        static float Score(float[] hue, float[] sat, int count, int water, int fire, bool flipped)
        {
            int rw = flipped ? count - 1 - water : water, rf = flipped ? count - 1 - fire : fire;
            if (rw < 0 || rw >= count || rf < 0 || rf >= count) return 0f;
            return (1f - HueDistance(hue[rw], 0.58f)) + (1f - HueDistance(hue[rf], 0.03f));
        }
    }

    internal class ChaosArmed : MonoBehaviour { }


    // Giants become Chaos giants through the giant Start hook (GiantStartPatch -> ElementalGiants.TryMakeElemental),
    // after MiniBoss.Start has set its gray palette. Regular Chaos-type enemies are armed one frame after their
    // Start (Enemy.Start runs InitElement, and some subclasses set palettes after it), so the purple row sticks.
    [HarmonyPatch(typeof(Enemy), "Start")]
    static class ChaosRegularEnemyPatch
    {
        static void Postfix(Enemy __instance)
        {
            if (!ChaosStages.Planned || !(ChaosEnemies.IsChaosType(__instance) || NecroStage.OnStage || AthanorStage.OnStage || ChaosStages.PlannedVariant == StageVariant.Chaos || ChaosStages.PlannedVariant == StageVariant.Radiant || ChaosStages.PlannedVariant == StageVariant.Prism)) return; // v2.4.69: on the Ossuary, every kind of enemy
            try { __instance.StartCoroutine(NextFrame(__instance)); } catch (Exception) { }
        }

        static System.Collections.IEnumerator NextFrame(Enemy e)
        {
            yield return null;
            if (e != null && ChaosStages.Planned) ChaosEnemies.ArmRegular(e);
        }
    }

    // "Chaos <stage>" title on Chaos stages.
    [HarmonyPatch(typeof(GameController), "get_StageTitle")]
    static class ChaosStageTitlePatch
    {
        static void Postfix(ref string __result)
        {
            if (!ChaosStages.Planned || string.IsNullOrEmpty(__result)) return;
            string sh = SchoolShift.Current; string adj = sh != null ? SchoolShift.Adjective(sh) + " " : ""; // v2.4.92: a shifted school stage says so
            if (ChaosStages.PlannedVariant == StageVariant.Necro) { __result = "The " + adj + "Ossuary"; return; } // v2.4.71: a stage of its own
            if (ChaosStages.PlannedVariant == StageVariant.Athanor) { __result = "The " + adj + "Athanor"; return; } // v2.4.81
            if (sh != null && (ChaosStages.PlannedVariant == StageVariant.Chaos || ChaosStages.PlannedVariant == StageVariant.Radiant || ChaosStages.PlannedVariant == StageVariant.Prism)) { __result = adj + ChaosStages.PlannedInfo.StageTitle + " " + __result; return; }
            string title = ChaosStages.PlannedInfo.StageTitle + " ";
            if (!__result.StartsWith(title)) __result = title + __result;
        }
    }

    // Loading-screen board: a Chaos stage's square turns dark purple with the Chaos symbol (the one on Sura's final
    // circle) in place of its element icon; a corrupted Council member's portrait is tinted purple. The board recolours
    // squares it has reached after Enable, so BoardMarks re-applies the marks every frame while the board shows.
    [HarmonyPatch(typeof(GameProgressBoard), "Enable")]
    static class ChaosBoardPatch
    {
        // 0.5.11: much darker (almost black purple) so it can't be mistaken for the Air tier's own lavender squares.
        static readonly Color SquareColor = new Color(0.17f, 0.06f, 0.26f), IconColor = new Color(0.8f, 0.55f, 1f);
        static bool loggedSquare;

        [HarmonyPriority(Priority.First)] // clears the marks, so it runs before the champion portrait patch adds its own
        static void Postfix(GameProgressBoard __instance)
        {
            try
            {
                BoardMarks marks = __instance.GetComponent<BoardMarks>() ?? __instance.gameObject.AddComponent<BoardMarks>();
                marks.Clear();
                FinalRun.Tick();
                if (Level.isBossRushMode) return;
                Traverse tr = Traverse.Create(__instance);
                RectTransform[] stages = tr.Field("stagesInOrder").GetValue() as RectTransform[];
                RectTransform[] bosses = tr.Field("bossesInOrder").GetValue() as RectTransform[];
                RectTransform finalCircle = tr.Field("finalBossCircle").GetValue() as RectTransform;
                RectTransform startCircle = tr.Field("startCircle").GetValue() as RectTransform;
                Image[] dimmers = tr.Field("dimmersInOrder").GetValue() as Image[];
                if (stages == null) return;
                // Regular squares per tier: the board's own count (curMaxStagesPerTier counts the boss too), which must
                // match ChaosRun.RegularStages; logged if they ever disagree.
                int boardPer = tr.Field("curMaxStagesPerTier").GetValue<int>() - 1;
                int regular = ChaosRun.RegularStages;
                if (boardPer > 0 && boardPer != regular) { Plugin.Log.LogWarning("CHAOS board has " + boardPer + " squares per tier, stages say " + regular + "; using the board's"); regular = boardPer; }
                HashSet<Image> skip = new HashSet<Image>(dimmers ?? new Image[0]);
                // stagesInOrder starts with the Start circle (logged layout) and may hold boss circles: skip all of them.
                HashSet<RectTransform> bossSet = new HashSet<RectTransform>(bosses ?? new RectTransform[0]);
                if (finalCircle != null) bossSet.Add(finalCircle);
                if (startCircle != null) bossSet.Add(startCircle);
                Sprite chaosIcon = null;
                if (finalCircle != null)
                {
                    Transform ci = finalCircle.Find("ChaosIcon");
                    Image cimg = ci != null ? ci.GetComponent<Image>() : null;
                    if (cimg != null) chaosIcon = cimg.sprite;
                }
                // v2.1.0: each element's own icon, from its (possibly hidden) square on this board, for Infused squares.
                Dictionary<string, Sprite> elementIcons = new Dictionary<string, Sprite>();
                foreach (KeyValuePair<string, string> kv in new Dictionary<string, string> { { "Flame", "fireLevel0" }, { "Frost", "iceLevel0" }, { "Earth", "earthLevel0" }, { "Wind", "airLevel0" }, { "Thunder", "lightningLevel0" } })
                {
                    RectTransform sq = tr.Field(kv.Value).GetValue() as RectTransform;
                    if (sq == null) continue;
                    foreach (Image img in sq.GetComponentsInChildren<Image>(true))
                        if (img.transform != sq && !skip.Contains(img) && img.sprite != null) { elementIcons[kv.Key] = img.sprite; break; }
                }
                int chaosMarked = 0, councilMarked = 0, k = 0;
                // Regular stage squares in order (boss circles skipped, in case the list holds them): k-th square =
                // tier k / regular, stage k % regular, the same numbering the stage itself uses.
                foreach (RectTransform s in stages)
                {
                    if (s == null || bossSet.Contains(s)) continue;
                    int tier = k / regular, stage = k % regular;
                    k++;
                    if (!loggedSquare) { loggedSquare = true; LogLayout(s, skip); }
                    StageVariant sv = ChaosRun.VariantOf(tier, stage);
                    if (sv == StageVariant.None) continue;
                    if (sv == StageVariant.Pure)
                    {
                        // v2.2.0: a white square with the Chaos symbol mirrored, in white.
                        foreach (Image img in s.GetComponentsInChildren<Image>(true))
                        {
                            if (skip.Contains(img)) continue;
                            if (img.transform == s) marks.Add(img, PureStages.Info.BoardSquare, null);
                            else { marks.Add(img, Color.white, chaosIcon); marks.Mirror(img); }
                        }
                        chaosMarked++;
                        continue;
                    }
                    if (sv == StageVariant.Infused)
                    {
                        // v2.1.0: a two-tone square with both elements' icons side by side.
                        InfusedStages.Pair pair = InfusedStages.PairFor(tier, stage);
                        VariantInfo ivi = InfusedStages.InfoFor(pair);
                        Sprite ia, ib;
                        elementIcons.TryGetValue(pair.A, out ia); elementIcons.TryGetValue(pair.B, out ib);
                        Image iconImg = null;
                        foreach (Image img in s.GetComponentsInChildren<Image>(true))
                        {
                            if (skip.Contains(img)) continue;
                            if (img.transform == s) marks.Add(img, ivi.BoardSquare, null);
                            else if (iconImg == null) iconImg = img;
                        }
                        if (iconImg != null)
                        {
                            marks.Add(iconImg, ElementalGiants.ElementColor(pair.A) * 0.4f + Color.white * 0.6f, ia);
                            marks.Pair(iconImg, ib, ElementalGiants.ElementColor(pair.B) * 0.4f + Color.white * 0.6f);
                        }
                        chaosMarked++;
                        continue;
                    }
                    // v0.6.0: the variant's square colour and icon (Chaos symbol; Arcanos' Radiant / Prism icons).
                    VariantInfo vi = Variants.Info(sv);
                    Sprite icon = sv == StageVariant.Chaos ? chaosIcon : (ArcanosBridge.Icon(sv) ?? chaosIcon);
                    if (sv == StageVariant.Necro || sv == StageVariant.Athanor) icon = BossPortraits.SquareIcon(sv) ?? chaosIcon; // v2.4.84: necromancy's skull / alchemy's sigil
                    foreach (Image img in s.GetComponentsInChildren<Image>(true))
                    {
                        if (skip.Contains(img)) continue;
                        if (img.transform == s) marks.Add(img, sv == StageVariant.Chaos ? SquareColor : vi.BoardSquare, null); // the square
                        else marks.Add(img, sv == StageVariant.Chaos ? IconColor : vi.BoardIcon, icon);                       // its element icon
                    }
                    chaosMarked++;
                }
                // Council portraits of tiers whose member is corrupted. 0.5.12: only the portrait image itself (tinting
                // every image in the circle turned the whole Air tier lavender, squares included), and tiers counted
                // over the real Council circles in board order (no start / final / empty entries), like the squares.
                if (bosses != null)
                {
                    HashSet<Image> squareImages = new HashSet<Image>();
                    foreach (RectTransform s in stages)
                        if (s != null && !bossSet.Contains(s)) foreach (Image img in s.GetComponentsInChildren<Image>(true)) squareImages.Add(img);
                    int t = 0;
                    List<string> plan = new List<string>();
                    foreach (RectTransform circle in bosses)
                    {
                        if (circle == null || circle == finalCircle || circle == startCircle) continue;
                        // v2.4.84: a replaced element's Council is its boss: the Bone Wyrm Magus / the Philosopher's Golem
                        // v2.4.89: each a medallion the size of the board's own portrait (a disc in its colours, its bust, clipped round)
                        int bossKind = BoneWyrmFight.TierHasOssuary(t) ? 1 : GolemFight.TierHasAthanor(t) ? 2 : HeraldFight.TierIsChaos(t) ? 3 : SeraphFight.TierIsRadiance(t) ? 4 : PrismEyeFight.TierIsPrism(t) ? 5 : 0;
                        if (bossKind != 0)
                        {
                            foreach (Image img in circle.GetComponentsInChildren<Image>(true))
                                if (!skip.Contains(img) && img.name.Contains("Portrait"))
                                {
                                    CouncilSpecial bk = bossKind == 1 ? CouncilSpecial.BoneWyrm : bossKind == 2 ? CouncilSpecial.Golem : bossKind == 3 ? CouncilSpecial.Herald : bossKind == 4 ? CouncilSpecial.Seraph : CouncilSpecial.PrismEye;
                                    Sprite face = BossPortraits.Boss(bk, SchoolShift.For(t), img.sprite, true); // v2.4.92: in its tier's shift
                                    if (face != null) marks.Add(img, Color.white, face);
                                }
                            plan.Add(circle.name + "=" + (BoneWyrmFight.TierHasOssuary(t) ? "BoneWyrm" : GolemFight.TierHasAthanor(t) ? "Golem" : "Herald"));
                            t++;
                            continue;
                        }
                        StageVariant cv = CouncilCorruption.CouncilVariant(t);
                        ElementType? infusedEl = cv == StageVariant.None ? CouncilCorruption.CouncilInfusion(t, circle.name) : null; // v0.8.0
                        bool corrupted = cv != StageVariant.None || infusedEl.HasValue;
                        plan.Add(circle.name + "=" + (cv != StageVariant.None ? cv.ToString() : infusedEl.HasValue ? Infusion.Name(infusedEl.Value) + "-infused" : "-"));
                        t++;
                        if (!corrupted) continue;
                        List<Image> portraits = new List<Image>();
                        foreach (Image img in circle.GetComponentsInChildren<Image>(true))
                            if (!skip.Contains(img) && !squareImages.Contains(img) && img.name.Contains("Portrait")) portraits.Add(img);
                        if (portraits.Count == 0)
                            foreach (Image img in circle.GetComponentsInChildren<Image>(true))
                                if (!skip.Contains(img) && !squareImages.Contains(img) && img.transform != circle && !img.name.Contains("Dimmer") && !img.name.Contains("Circle"))
                                    portraits.Add(img);
                        Color markColor = infusedEl.HasValue ? Infusion.ColorOf(infusedEl.Value) : Variants.Info(cv).Color;
                        // v1.1.1: the portrait recoloured onto the element's / variant's ramp (as the member's body is in the
                        // fight), instead of a 60% colour blend that greyed it out; the blend stays as the fallback (Prism).
                        string ramp = infusedEl.HasValue ? ElementRamps.ForElement(infusedEl.Value) : ElementRamps.ForVariant(cv);
                        // v2.4.89: the shifted Master's own medallion (drawn in its shift); the ramp twin stays the fallback
                        string member = null;
                        foreach (string id in CouncilSpecials.Members) if (circle.name.StartsWith(id) || circle.name.Contains(id)) { member = id; break; }
                        if (member == null) foreach (string id in CouncilSpecials.Members) if (circle.name.Contains(id.Replace("Boss", ""))) { member = id; break; }
                        string shiftTheme = infusedEl.HasValue ? ShiftedCouncilArt.ThemeOf(infusedEl.Value) : ShiftedCouncilArt.ThemeOf(cv);
                        foreach (Image img in portraits)
                        {
                            Sprite shifted = member != null && shiftTheme != null && img.name.Contains("Portrait") ? BossPortraits.Shifted(img.sprite, member, shiftTheme) : null;
                            if (shifted != null) { marks.Add(img, Color.white, shifted); continue; }
                            Sprite twin = ramp != null && img.sprite != null ? RecolorEngine.Twin(img.sprite, ramp) : null;
                            if (twin != null) marks.Add(img, img.color, twin);
                            else marks.Add(img, Color.Lerp(img.color, markColor, 0.6f), null);
                        }
                        plan[plan.Count - 1] += "(" + string.Join("/", portraits.ConvertAll(i => i.name).ToArray()) + ")";
                        councilMarked++;
                    }
                    List<string> squaresPlan = new List<string>();
                    for (int q = 0; q < k; q++)
                    {
                        StageVariant qv = ChaosRun.VariantOf(q / regular, q % regular);
                        squaresPlan.Add(qv == StageVariant.None ? "." : qv == StageVariant.Chaos ? "C" : qv == StageVariant.Radiant ? "R" : qv == StageVariant.Infused ? "I" : qv == StageVariant.Pure ? "W" : "P");
                    }
                    Plugin.Log.LogInfo("CHAOS board plan: squares " + string.Join("", squaresPlan.ToArray()) + " | council " + string.Join(", ", plan.ToArray()));
                }
                if (chaosMarked + councilMarked > 0)
                    Plugin.Log.LogInfo("CHAOS board: " + chaosMarked + " chaos stage(s), " + councilMarked + " corrupted Council member(s) this run");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("CHAOS board marker failed: " + ex.Message); }
        }

        static void LogLayout(RectTransform s, HashSet<Image> skip)
        {
            List<string> parts = new List<string>();
            foreach (Image img in s.GetComponentsInChildren<Image>(true))
                parts.Add(img.name + "[" + (img.sprite != null ? img.sprite.name : "-") + (skip.Contains(img) ? " dimmer" : "") + (img.transform == s ? " root" : "") + "]");
            Plugin.Log.LogInfo("CHAOS board square layout: " + string.Join(", ", parts.ToArray()));
        }
    }

    // Keeps the board's Chaos marks in place (the board recolours reached squares after Enable); restores the
    // originals when the marks are cleared for the next Enable.
    internal class BoardMarks : MonoBehaviour
    {
        sealed class Mark { public Image Img; public Color Color, OrigColor; public Sprite Sprite, OrigSprite; public bool Show, OrigEnabled; }
        readonly List<Mark> marks = new List<Mark>();

        // show: keep the image enabled too (Sura's portrait on champion runs).
        internal void Add(Image img, Color c, Sprite s, bool show = false)
        {
            if (img == null) return;
            marks.RemoveAll(m => m.Img == img && !m.Show && show); // a "show" mark wins over a plain one
            if (marks.Exists(m => m.Img == img)) return;
            marks.Add(new Mark { Img = img, Color = c, OrigColor = img.color, Sprite = s, OrigSprite = img.sprite, Show = show, OrigEnabled = img.enabled });
            Apply();
        }

        internal void Clear()
        {
            foreach (Mark m in marks) if (m.Img != null) { m.Img.color = m.OrigColor; m.Img.sprite = m.OrigSprite; if (m.Show) m.Img.enabled = m.OrigEnabled; }
            marks.Clear();
            foreach (KeyValuePair<RectTransform, Vector2> kv in moved) if (kv.Key != null) kv.Key.anchoredPosition = kv.Value;
            moved.Clear();
            foreach (GameObject go in extras) if (go != null) Destroy(go);
            extras.Clear();
            foreach (KeyValuePair<RectTransform, Vector3> kv in flipped) if (kv.Key != null) kv.Key.localScale = kv.Value;
            flipped.Clear();
        }

        // v2.1.0: an Infused square's second icon: a copy of its icon beside it (both shifted apart), removed on Clear.
        readonly Dictionary<RectTransform, Vector2> moved = new Dictionary<RectTransform, Vector2>();
        readonly List<GameObject> extras = new List<GameObject>();

        // v2.2.0: a Pure square's icon, flipped (restored on Clear).
        readonly Dictionary<RectTransform, Vector3> flipped = new Dictionary<RectTransform, Vector3>();
        internal void Mirror(Image icon)
        {
            if (icon == null) return;
            RectTransform rt = icon.rectTransform;
            if (flipped.ContainsKey(rt)) return;
            flipped[rt] = rt.localScale;
            rt.localScale = new Vector3(-Mathf.Abs(rt.localScale.x), rt.localScale.y, rt.localScale.z);
        }

        internal void Pair(Image icon, Sprite second, Color colour)
        {
            if (icon == null || second == null) return;
            RectTransform rt = icon.rectTransform;
            float off = Mathf.Max(6f, rt.rect.width * 0.32f);
            if (!moved.ContainsKey(rt)) moved[rt] = rt.anchoredPosition;
            rt.anchoredPosition = moved[rt] + new Vector2(-off, 0f);
            GameObject copy = Instantiate(icon.gameObject, icon.transform.parent);
            copy.name = "HB_InfusedIcon";
            RectTransform crt = copy.GetComponent<RectTransform>();
            crt.anchoredPosition = moved[rt] + new Vector2(off, 0f);
            Image ci = copy.GetComponent<Image>();
            ci.sprite = second;
            extras.Add(copy);
            Add(ci, colour, second);
        }

        void LateUpdate() { Apply(); }

        void Apply()
        {
            foreach (Mark m in marks)
            {
                if (m.Img == null) continue;
                Color c = new Color(m.Color.r, m.Color.g, m.Color.b, m.Img.color.a); // keep the board's fades
                if (m.Img.color != c) m.Img.color = c;
                if (m.Sprite != null && m.Img.sprite != m.Sprite) m.Img.sprite = m.Sprite;
                if (m.Show && !m.Img.enabled) m.Img.enabled = true;
            }
        }
    }

    // Per stage: forget the old stage, and apply Chaos once the new (planned) stage has finished building.
    internal class ChaosStageRunner : MonoBehaviour
    {
        string lastStage;
        float applyAt = -1f;

        internal static void Ensure()
        {
            if (FindObjectOfType<ChaosStageRunner>() != null) return;
            GameObject go = new GameObject("HybridBosses_ChaosStages");
            DontDestroyOnLoad(go);
            go.AddComponent<ChaosStageRunner>();
            EchoRecorder.Ensure(go); // v0.9.0: notes the run's loadout for the Echo
        }

        void Update()
        {
            FinalRun.Tick(); // rolls the run (Chaos plan, champion) on arriving in the Hub
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName == "Hub" || sceneName == "Tutorial") Infusion.Clear(); // infusions last one run
            string stage =UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "|" + Level.tileSetName + "|" + GameController.tierCount + "|" + GameController.stageCount;
            if (stage != lastStage)
            {
                lastStage = stage;
                if (ChaosStages.Active != null) ChaosStages.Revert();
                applyAt = Time.time + 1.5f; // let the stage finish building
            }
            // 0.6.4: no time limit. The plan is made when the stage finishes generating, which on big stages (an Ice
            // stage) came after the old 6.5s window, so a planned Prism stage was never tinted. Now: whenever this
            // stage is planned and not tinted yet, tint it (1.5s after the scene changed at the earliest).
            if (applyAt > 0f && Time.time >= applyAt && ChaosStages.Planned && ChaosStages.Active == null)
            {
                applyAt = -1f;
                try { ChaosStages.Apply(); }
                catch (Exception ex) { Plugin.Log.LogWarning("CHAOS stage apply failed: " + ex); }
            }
        }
    }
}
