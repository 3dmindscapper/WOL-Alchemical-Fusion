using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.84: it now replaces a whole element: one Fire, Frost, Wind or Thunder tier, both its stages and its Council.
    // v2.4.81: the Athanor, alchemy's stage (EXPANSION_PLAN.md section 3), built on the Ossuary's pattern. Not a variant
    // of every stage: once a run (AthanorChance), one of its Fire, Frost, Wind or Thunder stages is taken over by the
    // Athanor: a laboratory of checkered marble and brass (AthanorArt), its enemies the Work's servants, and every hit
    // they land transmutes you (AthanorCurse): silver first, slowing you; then gold, a statue for a moment, and the
    // next hit on a gold statue lands harder.
    //   - The slot: a tier whose element is Fire, Ice, Air or Lightning, and one of its regular stages (from the seed, so
    //     the board and the stage agree). The Ossuary keeps the Earth tier for itself (its own roll).
    //   - Its rival portal holds the Alchemist rival.
    //   - Test only for now (Rolls false) until its enemies are drawn: Alt+J turns the current stage into it.
    internal static class AthanorStage
    {
        internal const bool Rolls = true; // v2.4.84: a whole Fire, Frost, Wind or Thunder tier
        internal static readonly string[] Hosts = { "Ice" }; // v2.4.85: one host only (the Frost stage's scene), so one atlas to draw
        internal static readonly Color Colour = new Color(0.98f, 0.8f, 0.42f);
        internal static bool OnStage { get { return ChaosStages.Planned && ChaosStages.PlannedVariant == StageVariant.Athanor; } }

        internal static readonly VariantInfo Info = new VariantInfo
        {
            Variant = StageVariant.Athanor, Prefix = "Chaos", StageTitle = "Athanor", CouncilTitle = "Gilded", ArcanosElement = "Chaos",
            Color = Colour, RampDark = new Color(0.16f, 0.1f, 0.05f), RampBright = new Color(1f, 0.92f, 0.66f),
            BodyTint = new Color(1f, 0.88f, 0.6f), AttackTint = new Color(1f, 0.8f, 0.38f), LightTint = new Color(1f, 0.78f, 0.45f),
            BoardSquare = new Color(0.2f, 0.15f, 0.06f), BoardIcon = new Color(1f, 0.84f, 0.4f),
            // the props and decorations onto the Work's gold ramp; warm amber light (the tile cells are drawn: AthanorArt)
            Tiles = new ChaosVariant("Athanor", new Color(1f, 0.9f, 0.7f), new Color(1f, 0.78f, 0.45f)) { RampKey = "Athanor" },
        };

        // The scene of a tier (GameController.levelNameList, as NextLevelLoader.GetCurrentTierScene reads it).
        internal static string TierScene(int tier)
        {
            try { List<string> l = GameController.levelNameList; if (l != null && tier >= 0 && tier < l.Count) return l[tier]; } catch (Exception) { }
            return null;
        }
        internal static bool IsHost(string scene) { return scene != null && Array.IndexOf(Hosts, scene) >= 0; }

        // The run's one Athanor, if it rolled one: a host tier and one of its stages, from the seed.
        internal static bool IsAthanor(int tier, int stage)
        {
            if (!Rolls || tier < 0 || tier > 2 || stage < 0 || stage >= ChaosRun.RegularStages) return false;
            unchecked
            {
                int h = FinalRun.Seed ^ 0x3a7b0e15;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return RunTiers.KindOf(tier) == RunTiers.Kind.Alchemy; // v2.4.85: a tier of its own in the run's pick (RunTiers)
            }
        }

        // ---------- its enemies (placeholders on the gold ramp until each is drawn) ----------
        static string PortFor(Enemy e)
        {
            for (Type t = e.GetType(); t != null && t != typeof(Enemy); t = t.BaseType)
                switch (t.Name)
                {
                    case "Knight": case "Lancer": case "Coffin": return AlchemyPorts.Decompose;
                    case "Mage": case "Summoner": return AlchemyPorts.Flask;
                    case "Archer": case "Rogue": case "Cyclops": return AlchemyPorts.Projection;
                    case "Ghoul": case "GhoulLarge": return null; // the ghoul's own claws transmute you
                }
            return null;
        }

        internal static bool Eligible(Enemy e)
        {
            if (e == null || e is Boss || e is MiniBoss || Rivals.IsRival(e) || GiantCyclops.IsGiant(e)) return false;
            if (e.GetComponent<Revenant>() != null || e.GetComponent<ChaosArmed>() != null || e.GetComponent<FriendlyCouncil>() != null) return false;
            return true;
        }

        internal static bool Arm(Enemy e)
        {
            if (!Eligible(e)) return false;
            e.gameObject.AddComponent<ChaosArmed>();
            VariantMark.Set(e, StageVariant.Athanor); // its hits transmute you (AthanorCurse)
            // v2.4.82: drawn by us where a design exists (Alembic Knight, Adept, Quicksilver Archer, Gilded Thief,
            // Homunculus Breeder, Leaden Ghoul); the rest on the gold ramp until drawn
            Action<DrawnSkin> design = DrawnSkin.AthanorDesign(e.gameObject);
            if (design != null) design(e.gameObject.AddComponent<DrawnSkin>());
            else if (!GiantSkins.Dress(e, "Alchemy")) ElementalGiants.RecolorOrTint(e, "Athanor", Colour); // v2.4.95: the rest on the Work's theme
            string port = PortFor(e);
            if (port != null)
            {
                ArcanaDef d = AlchemyPorts.All().Find(k => k.AlchemyPort == port);
                if (d != null) EnemyArcana.Give(e, new List<ArcanaDef> { d }, 1.8f);
            }
            return true;
        }

        internal static void ArmGiant(Enemy e)
        {
            if (e == null) return;
            VariantMark.Set(e, StageVariant.Athanor);
            // v2.4.83: the Super Knight is the Athanor Colossus; giants on the cast's other sheets wear theirs with a gold outline
            bool knight = false;
            foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true)) if (sr != null && sr.sprite != null && sr.sprite.texture != null && sr.sprite.texture.name == "Knight") { knight = true; break; }
            Action<DrawnSkin> design = knight ? DrawnSkin.WearAthanorColossus : DrawnSkin.AthanorDesign(e.gameObject);
            if (design != null) { DrawnSkin d = e.gameObject.AddComponent<DrawnSkin>(); design(d); if (!d.Outline.HasValue) d.Outline = new Color(1f, 0.82f, 0.36f, 1f); }
            else if (!GiantSkins.Dress(e, "Alchemy")) ElementalGiants.RecolorOrTint(e, "Athanor", Colour); // v2.4.94: other sheets on the Work's theme
            List<ArcanaDef> kit = AlchemyPorts.All().FindAll(k => k.AlchemyPort == AlchemyPorts.Transmute || k.AlchemyPort == AlchemyPorts.Decompose);
            int n = EnemyArcana.Give(e, kit);
            if (Plugin.GiantIntros.Value) GiantIntro.Attach(e, "Athanor", knight ? "Colossus" : "");
            Plugin.Log.LogInfo("GIANT " + e.GetType().Name + " -> an Athanor giant, " + n + " alchemy spells");
        }

        internal static List<ArcanaDef> Pool() { return AlchemyPorts.All(); }
    }

    // v2.4.81: what the Athanor's servants do to you. A hit from anything carrying the Athanor's mark:
    //   silver  you're silvered for 5s: slowed (x0.82) and grey-white
    //   gold    hit again while silvered and you turn to gold: a statue for 1.4s (the game's freeze, in gold: mash to
    //           break out sooner), and the next hit on you within 4s lands x1.5 and shatters the gold
    // After a gilding you can't be gilded again for 7s (silver still lands).
    internal class AthanorCurse : MonoBehaviour
    {
        internal const float SilverSeconds = 5f, Slow = 0.82f, GoldSeconds = 1.4f, BrittleSeconds = 4f, Immunity = 7f, Shatter = 1.5f;
        internal static readonly Color SilverTint = new Color(0.8f, 0.86f, 0.96f, 1f), GoldTint = new Color(1f, 0.82f, 0.36f, 1f);
        internal static bool Gilding; // while we put the player into its freeze (the overlay and sounds turn gold / quiet)

        Player p;
        float silverUntil, brittleUntil, immuneUntil, nextMote;
        bool slowed;
        NumVarStatMod slow;
        Color orig = Color.white;
        bool tinted;

        internal static AthanorCurse For(Player p) { if (p == null) return null; AthanorCurse c = p.GetComponent<AthanorCurse>() ?? p.gameObject.AddComponent<AthanorCurse>(); c.p = p; return c; }
        internal bool Brittle { get { return Time.time < brittleUntil; } }

        // A landed hit from the Athanor's side.
        internal void Struck()
        {
            if (p == null || p.IsDead) return;
            Vector2 at = (Vector2)p.transform.position + new Vector2(0f, 0.5f);
            if (Time.time < silverUntil && Time.time >= immuneUntil)
            {
                silverUntil = 0f;
                SetSlow(false);
                Gild();
                return;
            }
            silverUntil = Time.time + SilverSeconds;
            SetSlow(true);
            AlchemyArt.Motes(at, 10, X4.Silver, 0.35f, 1.2f);
            AlchemyArt.Ripple(p.transform.position, X4.Silver);
        }

        void Gild()
        {
            brittleUntil = Time.time + GoldSeconds + BrittleSeconds;
            immuneUntil = Time.time + Immunity;
            Vector2 at = (Vector2)p.transform.position + new Vector2(0f, 0.5f);
            AlchemyArt.Motes(at, 18, AlchemyArt.Gold, 0.45f, 1.6f);
            AlchemyArt.Nova(p.transform.position, 1.2f, AlchemyArt.Gold);
            X.Shake(0.25f);
            try
            {
                AttackInfo last = p.health != null ? Traverse.Create(p.health).Field("lastAttack").GetValue<AttackInfo>() : null;
                float saved = last != null ? last.freezeDuration : 0f;
                if (last != null) last.freezeDuration = GoldSeconds;
                Gilding = true;
                if (last != null && p.fsm != null && p.fsm.HasState("Frozen")) p.fsm.ChangeState("Frozen", true);
                Gilding = false;
                if (last != null) last.freezeDuration = saved; // attack infos are shared: put it back
            }
            catch (Exception ex) { Gilding = false; Plugin.Log.LogWarning("ATHANOR gild: " + ex.Message); }
        }

        // The hit on a gold statue: harder, and the gold shatters.
        internal void Shattered()
        {
            brittleUntil = 0f;
            Vector2 at = (Vector2)p.transform.position + new Vector2(0f, 0.5f);
            AlchemyArt.Motes(at, 22, AlchemyArt.Gold, 0.6f, 2.2f);
            GildedFx.Sparks(at, 2, AlchemyArt.Gold.Light, 1.4f);
            X.Shake(0.35f);
        }

        void SetSlow(bool on)
        {
            if (on == slowed || p == null) return;
            slowed = on;
            if (slow == null) slow = new NumVarStatMod("HB_AthanorSilver", Slow, 10, VarStatModType.Multiplicative, false);
            try { if (p.movement != null) p.movement.moveSpeedStat.Modify(slow, on); } catch (Exception) { }
        }

        void Update()
        {
            if (p == null) { Destroy(this); return; }
            if (p.IsDead) { silverUntil = brittleUntil = 0f; }
            bool silver = Time.time < silverUntil, gold = Brittle;
            if (!silver && slowed) SetSlow(false);
            Color want = gold ? GoldTint : silver ? SilverTint : Color.white;
            if (p.spriteRenderer != null)
            {
                if (gold || silver)
                {
                    if (!tinted) { orig = p.spriteRenderer.color; tinted = true; }
                    if (p.spriteRenderer.color != new Color(want.r, want.g, want.b, orig.a)) p.spriteRenderer.color = new Color(want.r, want.g, want.b, orig.a);
                }
                else if (tinted) { p.spriteRenderer.color = orig; tinted = false; }
            }
            if ((gold || silver) && Time.time >= nextMote)
            {
                nextMote = Time.time + (gold ? 0.1f : 0.2f);
                AlchemyArt.Motes((Vector2)p.transform.position + new Vector2(0f, 0.5f), 1, gold ? AlchemyArt.Gold : X4.Silver, 0.35f, 0.7f);
            }
        }

        void OnDestroy() { SetSlow(false); if (tinted && p != null && p.spriteRenderer != null) p.spriteRenderer.color = orig; }

        internal static bool FromAthanor(AttackInfo info)
        {
            if (info == null || info.entity == null) return false;
            VariantMark m = info.entity.GetComponent<VariantMark>();
            return m != null && m.Variant == StageVariant.Athanor;
        }
    }

    // A hit on a player: a gold statue takes x1.5 (and shatters); a landed Athanor hit silvers or gilds.
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class AthanorCursePatch
    {
        struct State { public int Hp, Damage; public Player P; public bool Shatter; }

        static void Prefix(Health __instance, AttackInfo __0, out State __state)
        {
            __state = new State { Hp = __instance != null ? __instance.CurrentHealthValue : 0, Damage = -1 };
            try
            {
                if (__instance == null || __0 == null || !Elites.IsPlayers(__instance)) return;
                Player p = __instance.GetComponent<Player>();
                if (p == null) return;
                __state.P = p;
                AthanorCurse c = p.GetComponent<AthanorCurse>();
                if (c != null && c.Brittle && __0.damage > 0)
                {
                    // not the freeze's own hit: only once it has turned to gold (it has taken this hit already in Struck)
                    __state.Damage = __0.damage;
                    __0.damage = Mathf.CeilToInt(__0.damage * AthanorCurse.Shatter);
                    __state.Shatter = true;
                }
            }
            catch (Exception) { }
        }

        static void Postfix(Health __instance, AttackInfo __0, State __state)
        {
            try
            {
                if (__state.P == null || __0 == null) return;
                if (__state.Damage >= 0) __0.damage = __state.Damage; // attack infos are reused
                bool landed = __instance.CurrentHealthValue < __state.Hp;
                AthanorCurse c = __state.P.GetComponent<AthanorCurse>();
                if (__state.Shatter && landed && c != null) { c.Shattered(); return; }
                if (landed && AthanorCurse.FromAthanor(__0)) AthanorCurse.For(__state.P).Struck();
            }
            catch (Exception) { }
        }
    }

    // The freeze's overlay in gold while gilding (pooled: every other freeze puts it back to white).
    [HarmonyPatch(typeof(FrozenOverlay), "Freeze")]
    static class AthanorGoldOverlayPatch
    {
        static void Postfix(FrozenOverlay __instance)
        {
            try { foreach (SpriteRenderer sr in __instance.GetComponentsInChildren<SpriteRenderer>(true)) sr.color = AthanorCurse.Gilding ? AthanorCurse.GoldTint : Color.white; } catch (Exception) { }
        }
    }

    // Quiet ice sounds while gilding (gold doesn't crackle like ice).
    [HarmonyPatch(typeof(SoundManager), "PlayAudioWithDistance")]
    static class AthanorQuietIcePatch
    {
        static bool Prefix(string __0) { return !(AthanorCurse.Gilding && (__0 == "IceSolidify" || __0 == "Frozen")); }
    }
    [HarmonyPatch(typeof(SoundManager), "PlayAudio", new Type[] { typeof(string), typeof(float), typeof(bool), typeof(float), typeof(float) })]
    static class AthanorQuietIcePatch2
    {
        static bool Prefix(string __0) { return !(AthanorCurse.Gilding && (__0 == "IceSolidify" || __0 == "Frozen")); }
    }
}

namespace WolHybridBosses
{
    // v2.4.85 (the user's call): Necromancy and Alchemy are tiers of their own in the run's pick. When the game shuffles its
    // five element scenes for a new run (GameController.set_NextLevelName, which also moves a chosen first element to the
    // front), the run's three tiers are drawn again from seven: Earth, Fire, Frost, Wind, Thunder, Necromancy, Alchemy.
    //   - Necromancy is the Ossuary, played on the Earth stage's scene (its tileset redrawn as the crypt), so it never comes
    //     with Earth in the same run; Alchemy is the Athanor on the Frost stage's scene, never with Frost.
    //   - Each has a weight (StageVariants.NecromancyWeight / AlchemyWeight, 1 = as likely as any element).
    //   - Their tier's Council fight is the school's boss (the Bone Wyrm Magus / the Philosopher's Golem).
    internal static class RunTiers
    {
        internal enum Kind { Element, Necromancy, Alchemy, Chaos, Radiance, Prism } // v2.4.90: Radiance on the Air scene, Prism on the Fire scene // v2.4.86: Chaos, on the Lightning stage's scene
        static readonly Kind[] kinds = new Kind[3];
        internal static Kind KindOf(int tier) { return tier >= 0 && tier < 3 ? kinds[tier] : Kind.Element; }
        internal static string Describe() { return KindOf(0) + "/" + KindOf(1) + "/" + KindOf(2); }

        internal static void Pick(string chosenFirst)
        {
            List<string> list = GameController.levelNameList;
            for (int i = 0; i < 3; i++) kinds[i] = Kind.Element;
            if (list == null || list.Count < 3) return;
            // the pool: the game's element scenes (Hub-style names: Earth, Fire, Ice, Air, Lightning) and the two schools
            List<string> pool = new List<string>(list);
            pool.Add("#Necromancy"); pool.Add("#Alchemy"); pool.Add("#Chaos"); pool.Add("#Radiance"); pool.Add("#Prism");
            List<string> picks = new List<string>();
            bool keepFirst = !string.IsNullOrEmpty(chosenFirst) && list.Count > 0 && list[0] == chosenFirst;
            if (keepFirst) picks.Add(list[0]);
            while (picks.Count < 3 && pool.Count > 0)
            {
                float total = 0f;
                foreach (string o in pool) total += Weight(o, picks);
                if (total <= 0f) break;
                float r = UnityEngine.Random.value * total;
                string got = null;
                foreach (string o in pool) { float w = Weight(o, picks); if (r < w) { got = o; break; } r -= w; }
                if (got == null) got = pool[pool.Count - 1];
                pool.Remove(got);
                if (Weight(got, picks) <= 0f) continue;
                picks.Add(got);
            }
            if (picks.Count < 3) return;
            // the run's list: the three tiers' scenes first, the rest after (unused)
            List<string> scenes = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                string p = picks[i];
                kinds[i] = p == "#Necromancy" ? Kind.Necromancy : p == "#Alchemy" ? Kind.Alchemy : p == "#Chaos" ? Kind.Chaos : p == "#Radiance" ? Kind.Radiance : p == "#Prism" ? Kind.Prism : Kind.Element;
                scenes.Add(p == "#Necromancy" ? "Earth" : p == "#Alchemy" ? "Ice" : p == "#Chaos" ? "Lightning" : p == "#Radiance" ? "Air" : p == "#Prism" ? "Fire" : p);
            }
            List<string> rest = new List<string>(list);
            foreach (string s in scenes) rest.Remove(s);
            list.Clear(); list.AddRange(scenes); list.AddRange(rest);
            Plugin.Log.LogInfo("TIERS this run: " + string.Join(", ", picks.ToArray()).Replace("#", "") + " (scenes " + string.Join(", ", scenes.ToArray()) + ")");
        }

        // An option's weight given what's already picked: the schools share their host's scene, so never both.
        static float Weight(string o, List<string> picks)
        {
            if (picks.Contains(o)) return 0f;
            // v2.4.93: each school tier joins the pick once its step of the unlock ladder is open (TierUnlocks)
            if (o == "#Necromancy") return picks.Contains("Earth") || !NecroStage.Rolls || !TierUnlocks.Open(Kind.Necromancy) ? 0f : Mathf.Max(0f, Plugin.NecromancyWeight.Value);
            if (o == "#Alchemy") return picks.Contains("Ice") || !AthanorStage.Rolls || !TierUnlocks.Open(Kind.Alchemy) ? 0f : Mathf.Max(0f, Plugin.AlchemyWeight.Value);
            if (o == "#Radiance") return picks.Contains("Air") || !TierUnlocks.Open(Kind.Radiance) ? 0f : Mathf.Max(0f, Plugin.RadianceWeight.Value);
            if (o == "Air" && picks.Contains("#Radiance")) return 0f;
            if (o == "#Prism") return picks.Contains("Fire") || !TierUnlocks.Open(Kind.Prism) ? 0f : Mathf.Max(0f, Plugin.PrismWeight.Value);
            if (o == "Fire" && picks.Contains("#Prism")) return 0f;
            if (o == "#Chaos") return picks.Contains("Lightning") || !TierUnlocks.Open(Kind.Chaos) ? 0f : Mathf.Max(0f, Plugin.ChaosWeight.Value);
            if (o == "Lightning" && picks.Contains("#Chaos")) return 0f;
            if (o == "Earth" && picks.Contains("#Necromancy")) return 0f;
            if (o == "Ice" && picks.Contains("#Alchemy")) return 0f;
            return 1f;
        }
    }

    [HarmonyPatch(typeof(GameController), "set_NextLevelName")]
    static class RunTiersPatch
    {
        static void Postfix(string value)
        {
            try
            {
                RunTiers.Pick(value);
                // the board laid its tiers out from the old order: again, from ours
                object ls = Traverse.Create(typeof(GameController)).Field("loadingScreen").GetValue();
                GameProgressBoard board = ls != null ? Traverse.Create(ls).Field("gameProgressBoard").GetValue() as GameProgressBoard : null;
                if (board != null) board.InitializeTierOrders();
            }
            catch (Exception ex) { Plugin.Log.LogWarning("TIERS pick failed: " + ex.Message); }
        }
    }
}
