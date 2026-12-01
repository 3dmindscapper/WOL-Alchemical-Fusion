using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.2.0, Magnum Opus part 3: Rubedo, True Fusion.
    //   - The Primordial Alchemist notices Pure arcana (its intro comment).
    //   - The Mirror: every equipped arcana Pure (signature, basic and dash included) and the White Mantle worn. Then,
    //     after its true form, at 10% it becomes the Pure Alchemist (a fourth phase: white, Pure arcana cycling the
    //     elements). Once the Mirror has happened, every later true-form fight has that phase.
    //   - Beating the fourth phase: "the elements have achieved true fusion". Pure stages unlock, and the final reward,
    //     the Philosopher's Robe.
    internal static class Rubedo
    {
        internal const string FusedKey = "elements.fused", MirroredKey = "alchemist.mirrored";
        internal static bool Fused { get { return Progress.GetBool(FusedKey) || ForceFused; } }
        internal static bool ForceFused, ForceMirror; // test keys (this session only)
        internal static bool Mirrored { get { return Progress.GetBool(MirroredKey); } }
        internal static bool MirrorThisFight;   // decided at the fight's intro
        internal static bool FourthPhaseThisFight;
        internal static bool JustFused;         // this victory completed the Work (the epilogue's line)
        internal static readonly Color Crimson = new Color(0.95f, 0.35f, 0.25f);

        internal static bool FourthPhaseAllowed { get { return MirrorThisFight || Mirrored || ForceMirror; } }

        // Every equipped arcana Pure (signature included) and the White Mantle on.
        internal static bool MirrorReady()
        {
            Player p = Elites.Player0;
            if (p == null || p.assignedSkills == null || !WhiteMantle.Worn) return false;
            int n = 0;
            foreach (Player.SkillState s in p.assignedSkills)
            {
                if (s == null || string.IsNullOrEmpty(s.skillID)) continue;
                if (!Infusion.IsPure(s.skillID)) return false;
                n++;
            }
            return n > 0;
        }

        static int PureCount(out int total)
        {
            total = 0;
            int pure = 0;
            Player p = Elites.Player0;
            if (p == null || p.assignedSkills == null) return 0;
            foreach (Player.SkillState s in p.assignedSkills)
            {
                if (s == null || string.IsNullOrEmpty(s.skillID)) continue;
                total++;
                if (Infusion.IsPure(s.skillID)) pure++;
            }
            return pure;
        }

        static string Pick(params string[] o) { return o[UnityEngine.Random.Range(0, o.Length)]; }

        // Its intro comment when Pure arcana are involved (null: none, the usual comment then). Also decides the Mirror.
        internal static string IntroComment()
        {
            FourthPhaseThisFight = false;
            JustFused = false;
            MirrorThisFight = MirrorReady();
            int total, pure = PureCount(out total);
            if (MirrorThisFight) return "You wear my robe. You carry my work. Then you will face all of it.";
            if (pure > 0 && pure == total) return Pick("All of it purified... yet you hide it under someone else's robe.", "Every arcana white as bone. Only the robe is missing.");
            if (pure > 0) return Pick("You have made something white of it. Let us see if it holds.", "A Pure arcana. You are closer to me than you know.");
            return null;
        }

        // The fourth phase began (AlchemistTrueForm).
        internal static void FourthPhaseBegan()
        {
            FourthPhaseThisFight = true;
            if (!Mirrored) { Progress.SetBool(MirroredKey, true); Plugin.Log.LogInfo("RUBEDO the Mirror happened: the fourth phase is on from now on"); }
        }

        // The Alchemist fell (WhiteAlchemist.Rewards).
        internal static void Victory()
        {
            if (!FourthPhaseThisFight) return;
            FourthPhaseThisFight = false;
            bool first = !Progress.GetBool(FusedKey);
            if (first) { Progress.SetBool(FusedKey, true); JustFused = true; }
            if (!PhilosophersRobe.Unlocked) PhilosophersRobe.Unlock();
            Plugin.Log.LogInfo("RUBEDO the Pure Alchemist defeated" + (first ? ": true fusion, Pure stages unlocked" : ""));
        }

        // Back in the Hub: the announcements, once each.
        internal static void AnnounceIfNew()
        {
            if (Progress.GetBool(FusedKey) && !Progress.GetBool(FusedKey + ".announced"))
            {
                Progress.SetBool(FusedKey + ".announced", true);
                BountyBoard.Announce("True Fusion", "The Great Work is complete: variant stages can now be Pure, where enemies wield every element. The Philosopher's Robe is in your wardrobe.", 3f, 7f);
                return;
            }
            // The hint toward the Mirror, after the true form was first beaten.
            if (Progress.GetBool(InfusedStages.UnlockKey) && !Mirrored && !Progress.GetBool("rubedo.hinted"))
            {
                Progress.SetBool("rubedo.hinted", true);
                BountyBoard.Announce("Tomix has a theory", "\"It watched your Pure arcana like a mirror. Bring it nothing but Pure, signature too, and wear its own robe...\"", 9f, 7f);
            }
        }
    }

    // ---------- Pure stages ----------

    // A variant stage once the Work is complete: pearl white, its enemies wield arcana of every element, their attacks
    // cycling through the elements (each with its status at half the usual chance), bodies and attacks white with a
    // touch of the element in use. Rewards: Chaos-stage gold and drops, infused drops twice as common.
    internal static class PureStages
    {
        internal static bool OnStage { get { return ChaosStages.Planned && ChaosStages.PlannedVariant == StageVariant.Pure; } }
        internal const float DropBoost = 2f, StatusShare = 0.5f;

        static readonly ElementType[] Cycle = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Ice, ElementType.Chaos };

        static VariantInfo info;
        internal static VariantInfo Info
        {
            get
            {
                if (info != null) return info;
                info = new VariantInfo
                {
                    Variant = StageVariant.Pure, Prefix = "Chaos", StageTitle = "Pure", CouncilTitle = "Purified", ArcanosElement = "",
                    Color = new Color(0.96f, 0.95f, 1f), RampDark = ElementRamps.Sample("Pure", 0.15f), RampBright = Color.white,
                    BodyTint = Color.white, AttackTint = Color.white, LightTint = new Color(1f, 0.97f, 0.92f),
                    BoardSquare = new Color(0.86f, 0.85f, 0.9f), BoardIcon = Color.white,
                    Tiles = new ChaosVariant("Pure", new Color(1f, 0.98f, 0.96f), new Color(1f, 0.97f, 0.92f)) { RampKey = "Pure" },
                };
                return info;
            }
        }

        static readonly Dictionary<AttackInfo, ElementType> picked = new Dictionary<AttackInfo, ElementType>();
        static readonly Dictionary<int, int> turn = new Dictionary<int, int>();

        // Each attack info takes the next element of its caster's cycle, once.
        internal static ElementType ElementFor(AttackInfo info, Component caster)
        {
            ElementType el;
            if (info != null && picked.TryGetValue(info, out el)) return el;
            int id = caster != null ? caster.GetInstanceID() : 0;
            int n; turn.TryGetValue(id, out n); turn[id] = n + 1;
            if (turn.Count > 512) turn.Clear();
            el = Cycle[n % Cycle.Length];
            if (info != null) { if (picked.Count > 4096) picked.Clear(); picked[info] = el; }
            return el;
        }

        static readonly HashSet<AttackInfo> converted = new HashSet<AttackInfo>();

        internal static void Convert(AttackInfo info, ElementType el) { Convert(info, el, false); }

        // empowered (the Philosopher): full status chance and more damage.
        internal static void Convert(AttackInfo info, ElementType el, bool empowered)
        {
            if (info == null || !converted.Add(info)) return;
            if (converted.Count > 4096) converted.Clear();
            if (empowered) info.damage = Mathf.Max(1, Mathf.RoundToInt(info.damage * Philosopher.DamageBonus));
            float chance = Mathf.Max(Mathf.Max(info.burnChance, info.slowChance), Mathf.Max(Mathf.Max(info.poisonChance, info.shockChance), Mathf.Max(info.freezeChance, info.chaosChance)));
            int level = Mathf.Max(1, Mathf.Max(Mathf.Max(info.burnLevel, info.slowLevel), Mathf.Max(info.poisonLevel, info.shockLevel)));
            info.burnChance = info.slowChance = info.poisonChance = info.shockChance = info.freezeChance = info.chaosChance = 0f;
            Infusion.SetStatus(info, el, Mathf.Max(chance, 0.15f) * (empowered ? 1f : StatusShare), level);
        }

        // A Pure caster's attack (a Pure stage's enemies, the Pure Alchemist): the next element, white with its touch.
        internal static void ApplyAttack(Attack atk, bool stage)
        {
            if (atk == null || atk.atkInfo == null) return;
            Entity owner = atk.atkInfo.entity ?? atk.GetComponentInParent<Entity>();
            ElementType el = ElementFor(atk.atkInfo, owner);
            bool empowered = owner != null && owner.GetComponent<PhilosopherMark>() != null; // v2.3.0: the Philosopher's Rubedo
            Convert(atk.atkInfo, el, empowered);
            string k = Infusion.RampKey(el), b = empowered ? "Rubedo" : "Pure", look = k != null ? b + "~" + k : b;
            CouncilCorruption.TintAttack(atk, stage, StageVariant.Pure, null, look);
            Infusion.PaletteFx(atk, look); // v2.3.7: palette-shaded attack sprites too (they kept their element's colours)
        }

        internal static List<ArcanaDef> CastPool()
        {
            List<ArcanaDef> pool = ArcanaCatalog.Pool("Chaos"); // "Chaos" = every element's arcana
            pool.RemoveAll(d => d.Family == ArcanaFamily.Minion || d.Family == ArcanaFamily.Seeker || d.Family == ArcanaFamily.Ward);
            return pool;
        }

        internal static void TintBody(Entity e)
        {
            Enemy en = e as Enemy;
            if (en == null) return;
            ElementalGiants.RecolorOrTint(en, "Pure", Info.Color);
            ElementalNeutrals.TintLaser(en as Cyclops, "Pure");
        }

        // The Pure Alchemist and a Pure stage's rival: white, and their attacks Pure.
        internal static void MakePure(Enemy e)
        {
            if (e == null) return;
            EchoInfusions ei = e.GetComponent<EchoInfusions>();
            if (ei != null) UnityEngine.Object.Destroy(ei); // no more alternating pairs: every attack cycles the elements
            VariantMark.Set(e, StageVariant.Pure);
            try { RecolorEngine.RecolorBody(e, "Pure", false); } catch (Exception) { }
        }

        internal static void AnnounceStage()
        {
            BountyBoard.Announce("Pure stage", "The elements in true fusion: enemies wield every element, cycling attack by attack  ·  more gold, and infused drops twice as common", 2f, 6f);
        }
    }

    // ---------- the final reward ----------

    // The Philosopher's Robe: the Work's red stage made cloth. While worn, Pure arcana lose their generalist limits:
    // full status chance and the +10% infusion bonus on top of striking each enemy's weakness. Crimson and gold.
    internal static class PhilosophersRobe
    {
        internal const string OutfitID = "AlchemicalPhilosopher";
        internal const string Name = "Philosopher's Robe";
        internal static bool Unlocked { get { return Progress.GetBool("robe.Philosopher") || TestKeys.AllRobes; } } // v2.3.9: Alt+R
        internal static bool Worn { get; private set; }

        internal static void Unlock()
        {
            Progress.SetBool("robe.Philosopher", true);
            Plugin.Log.LogInfo("ROBES " + Name + " unlocked");
            try { IntroUI.Show(Name + " unlocked", "The Great Work, complete  ·  in your wardrobe  ·  your Pure arcana lose their limits while you wear it", Rubedo.Crimson, null, 6f); } catch (Exception) { }
        }

        internal static void TryRegister()
        {
            if (!MantleRobe.LegendApiPresent) return;
            try { Register(); Plugin.Log.LogInfo("ROBES registered " + Name); }
            catch (Exception ex) { Plugin.Log.LogWarning("ROBES: " + Name + " not registered: " + ex.Message); }
        }

        static void Register()
        {
            List<OutfitModStat> mods = new List<OutfitModStat> { new OutfitModStat(LegendAPI.Outfits.CustomModType, 0f, 0f, 0f, false) };
            LegendAPI.Outfits.Register(new LegendAPI.OutfitInfo
            {
                outfit = new Outfit(OutfitID, 0, mods, false, false),
                name = Name,
                unlockCondition = () => Unlocked,
                customMod = (player, on, outfitChange, stat) => { Worn = on; Plugin.Log.LogInfo("ROBES " + Name + (on ? " worn" : " taken off")); },
                customDesc = (showNumbers, stat) => RobeText.Lines(showNumbers, // v2.4.50: its boosts, like the game's robes
                    RobeText.Up("Pure Damage", Infusion.DamageBonus),
                    RobeText.UpBy("Pure Status Chance", Mathf.RoundToInt(Albedo.StatusShare * 100f) + "% to 100%")),
            });
        }
    }
}
