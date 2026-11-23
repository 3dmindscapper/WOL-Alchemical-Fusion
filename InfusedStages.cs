using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.1.0, Magnum Opus part 2: the Unbound Elements. Beating the Primordial Alchemist with every Primordial robe
    // (its true form) frees the elements: from then on a variant stage can come out Infused, two base elements merged.
    //   - The pair comes from the run seed (tier, stage), so the loading board, the stage and its Council agree.
    //   - Tiles, decorations and lights in both elements' colours (the two-tone ramp "A+B": A in the shadows, B in
    //     the highlights); "Infused Fire / Water ..." title; both element icons on the board square.
    //   - Enemies, giants and escorts take both elements: two-tone bodies, attacks alternating A and B per attack
    //     (with each element's damage type and status), arcana from both elements. The stage's rival is a dual wizard;
    //     that section's Council member is infused with the second element.
    //   - Rewards: Chaos-stage gold and drops, and infused drops / stock lean toward the pair.
    internal static class InfusedStages
    {
        internal const string UnlockKey = "elements.unbound";
        internal static bool Unlocked { get { return Progress.GetBool(UnlockKey) || ForceUnlocked; } }
        internal static bool ForceUnlocked; // test key (this session only)
        internal static bool JustUnlocked;  // this run's Alchemist victory freed them (the epilogue's extra line)

        internal static readonly string[] Prefixes = { "Flame", "Frost", "Earth", "Wind", "Thunder" };

        internal sealed class Pair
        {
            public string A, B;            // prefixes
            public ElementType ElA, ElB;
            public string Key;             // "Fire+Water" ramp key
            public string Names;           // "Fire / Water"
            public Color Colour;           // mix of both
        }

        static readonly Dictionary<string, Pair> pairs = new Dictionary<string, Pair>();

        internal static Pair Make(string a, string b)
        {
            string id = a + "|" + b;
            Pair p;
            if (pairs.TryGetValue(id, out p)) return p;
            p = new Pair { A = a, B = b, ElA = ElementalNeutrals.ElementOf(a), ElB = ElementalNeutrals.ElementOf(b) };
            p.Key = Infusion.RampKey(p.ElA) + "+" + Infusion.RampKey(p.ElB);
            p.Names = ElementalGiants.ElementColorName(a) + " / " + ElementalGiants.ElementColorName(b);
            p.Colour = Color.Lerp(ElementalGiants.ElementColor(a), ElementalGiants.ElementColor(b), 0.5f);
            pairs[id] = p;
            return p;
        }

        // The pair of a variant stage that comes out Infused: two different base elements, from a third hash of the seed.
        internal static Pair PairFor(int tier, int stage)
        {
            unchecked
            {
                int h = FinalRun.Seed ^ 0x6a09e66;
                h = h * 43 + tier * 5003;
                h = h * 43 + stage * 70001;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                int i = (h & 0x7fffffff) % Prefixes.Length;
                int j = ((h >> 9) & 0x7fffffff) % (Prefixes.Length - 1);
                if (j >= i) j++;
                return Make(Prefixes[i], Prefixes[j]);
            }
        }

        internal static Pair Current { get { return PairFor(GameController.tierCount, GameController.stageCount - 1); } }
        internal static bool OnStage { get { return ChaosStages.Planned && ChaosStages.PlannedVariant == StageVariant.Infused; } }

        // A tier's Council: infused with the second element of the tier's first Infused stage.
        internal static ElementType? CouncilElement(int tier)
        {
            for (int s = 0; s < ChaosRun.RegularStages; s++)
            {
                StageVariant v = ChaosRun.VariantOf(tier, s);
                if (v == StageVariant.Infused) return PairFor(tier, s).ElB;
                if (v != StageVariant.None) return null; // the tier's first variant stage decides, as for the others
            }
            return null;
        }

        // ---------- the variant's look ----------

        static readonly Dictionary<string, VariantInfo> infos = new Dictionary<string, VariantInfo>();

        internal static VariantInfo InfoFor(Pair p)
        {
            VariantInfo vi;
            if (infos.TryGetValue(p.Key, out vi)) return vi;
            Color ca = ElementalGiants.ElementColor(p.A), cb = ElementalGiants.ElementColor(p.B), mix = p.Colour;
            vi = new VariantInfo
            {
                Variant = StageVariant.Infused, Prefix = p.A, StageTitle = "Infused " + p.Names, CouncilTitle = "Infused", ArcanosElement = "",
                Color = mix, RampDark = ElementRamps.Sample(p.Key, 0.15f), RampBright = ElementRamps.Sample(p.Key, 0.85f),
                BodyTint = Color.Lerp(Color.white, mix, 0.4f), AttackTint = Color.Lerp(Color.white, mix, 0.5f), LightTint = Color.Lerp(ca, cb, 0.5f),
                BoardSquare = new Color(mix.r * 0.35f, mix.g * 0.35f, mix.b * 0.35f), BoardIcon = Color.white,
                Tiles = new ChaosVariant("Infused " + p.Key, Color.Lerp(Color.white, mix, 0.35f), Color.Lerp(ca, cb, 0.5f)) { RampKey = p.Key },
            };
            infos[p.Key] = vi;
            return vi;
        }

        // ---------- attacks ----------

        static readonly Dictionary<AttackInfo, ElementType> picked = new Dictionary<AttackInfo, ElementType>();
        static readonly Dictionary<int, int> turn = new Dictionary<int, int>();

        // Each attack info takes the next element of its caster's pair (A, B, A, B...), once.
        internal static ElementType ElementFor(AttackInfo info, Component caster)
        {
            ElementType el;
            if (info != null && picked.TryGetValue(info, out el)) return el;
            Pair p = Current;
            int id = caster != null ? caster.GetInstanceID() : 0;
            int n; turn.TryGetValue(id, out n); turn[id] = n + 1;
            if (turn.Count > 512) turn.Clear();
            el = n % 2 == 0 ? p.ElA : p.ElB;
            if (info != null) { if (picked.Count > 4096) picked.Clear(); picked[info] = el; }
            return el;
        }

        internal static void ApplyAttack(Attack atk, bool stage)
        {
            if (atk == null || atk.atkInfo == null) return;
            Entity owner = atk.atkInfo.entity ?? atk.GetComponentInParent<Entity>();
            ElementType el = ElementFor(atk.atkInfo, owner);
            Infusion.ConvertEnemyInfo(atk.atkInfo, el);
            string key = Infusion.RampKey(el);
            CouncilCorruption.TintAttack(atk, stage, StageVariant.Infused, null, key);
            if (key != null) Infusion.PaletteFx(atk, key); // v2.3.7: palette-shaded attack sprites too
        }

        // What these stages' enemies cast: arcana of both elements.
        internal static List<ArcanaDef> CastPool()
        {
            Pair p = Current;
            List<ArcanaDef> pool = new List<ArcanaDef>(ArcanaCatalog.Pool(p.A));
            pool.AddRange(ArcanaCatalog.Pool(p.B));
            pool.RemoveAll(d => d.Family == ArcanaFamily.Minion || d.Family == ArcanaFamily.Seeker || d.Family == ArcanaFamily.Ward);
            return pool;
        }

        // A giant: one arcana of each element.
        internal static List<ArcanaDef> GiantPicks()
        {
            Pair p = Current;
            List<ArcanaDef> res = new List<ArcanaDef>();
            foreach (string pre in new[] { p.A, p.B })
            {
                List<ArcanaDef> pool = ArcanaCatalog.Pool(pre);
                pool.RemoveAll(d => d.Family == ArcanaFamily.Minion || d.Family == ArcanaFamily.Seeker || d.Family == ArcanaFamily.Ward);
                if (pool.Count > 0) res.AddRange(Rivals.PickVaried(pool, 1, false));
            }
            return res;
        }

        internal static void TintBody(Entity e)
        {
            Enemy en = e as Enemy;
            if (en == null) return;
            Pair p = Current;
            ElementalGiants.RecolorOrTint(en, p.Key, p.Colour);
            ElementalNeutrals.TintLaser(en as Cyclops, p.Key);
        }

        // ---------- rewards ----------

        // On an Infused stage, infused drops and stock take one of the pair's elements (not the arcana's own).
        internal static ElementType? DropElement(string skillID)
        {
            if (!OnStage) return null;
            Pair p = Current;
            ElementType? own = InfusionUnlocks.OwnElement(skillID);
            string ownName = own.HasValue ? Infusion.Name(own.Value) : null;
            List<ElementType> options = new List<ElementType>();
            if (Infusion.Name(p.ElA) != ownName) options.Add(p.ElA);
            if (Infusion.Name(p.ElB) != ownName) options.Add(p.ElB);
            if (options.Count == 0) return null;
            return options[UnityEngine.Random.Range(0, options.Count)];
        }

        internal const float DropBoost = 3f;

        // ---------- unlock ----------

        internal static void Unlock()
        {
            if (Progress.GetBool(UnlockKey)) return;
            Progress.SetBool(UnlockKey, true);
            JustUnlocked = true;
            Plugin.Log.LogInfo("UNBOUND the elements are free: infused stages unlocked");
        }

        // Back in the Hub after the unlock: the announcement, once.
        internal static void AnnounceIfNew()
        {
            if (!Progress.GetBool(UnlockKey) || Progress.GetBool(UnlockKey + ".announced")) return;
            Progress.SetBool(UnlockKey + ".announced", true);
            BountyBoard.Announce("The Unbound Elements", "The elements roam free: variant stages can now be Infused, two elements merged, with enemies that use both. Drops there lean toward that pair.", 3f, 7f);
        }
    }
}
