using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.0.0, Magnum Opus part 1: Albedo, the Pure versions.
    // An arcana with every base element unlocked as a single version can be chosen Pure at Tomix. A Pure arcana is the
    // adaptive generalist: white, and each hit strikes with the element the target is weakest to (the game's own
    // Health.GetElementalDamageModifier and per-enemy resistances), with that element's status at 60% of the usual
    // chance. No flat infusion bonus (its extra damage is the weakness itself), no Primordial robe bonus (no fixed
    // element); the White Mantle does boost it. Against a target with no weakness it uses its strongest attunement:
    // in a run, Tomix lets a Pure arcana absorb a sacrificed arcana (attunement: +15% damage whenever it strikes with
    // that element, stacking). Its signature strikes with the target's two weakest elements (DualSignature's split).
    internal static class Albedo
    {
        internal const float StatusShare = 0.6f, AttunementBonus = 0.15f;
        internal static readonly Color White = new Color(0.96f, 0.95f, 1f);

        static readonly ElementType[] Elements = { ElementType.Fire, ElementType.Water, ElementType.Ice, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Chaos };

        struct Cast { public float chance; public int level; }
        static readonly Dictionary<AttackInfo, Cast> casts = new Dictionary<AttackInfo, Cast>();
        static readonly HashSet<AttackInfo> mantled = new HashSet<AttackInfo>();
        // This run's attunements: skill -> element name -> stacks.
        static readonly Dictionary<string, Dictionary<string, int>> attuned = new Dictionary<string, Dictionary<string, int>>();
        static readonly Dictionary<string, int> cycle = new Dictionary<string, int>();
        static int logged;

        static readonly Dictionary<string, string> lastStruck = new Dictionary<string, string>(); // skill -> ramp key of its last hit
        internal static void ClearRun() { attuned.Clear(); cycle.Clear(); casts.Clear(); mantled.Clear(); }

        // A Pure arcana's attack (Infusion.ApplyToAttack): white look and accents now, its element per hit.
        internal static void OnCast(Attack atk)
        {
            AttackInfo info = atk.atkInfo;
            if (!casts.ContainsKey(info))
            {
                if (casts.Count > 4096) { casts.Clear(); mantled.Clear(); }
                float chance = Mathf.Max(Mathf.Max(info.burnChance, info.slowChance), Mathf.Max(Mathf.Max(info.poisonChance, info.shockChance), Mathf.Max(info.freezeChance, info.chaosChance)));
                int level = Mathf.Max(1, Mathf.Max(Mathf.Max(info.burnLevel, info.slowLevel), Mathf.Max(info.poisonLevel, info.shockLevel)));
                casts[info] = new Cast { chance = Mathf.Max(chance, 0.15f), level = level };
                if (WhiteMantle.Active && mantled.Add(info)) info.damage = Mathf.Max(1, Mathf.RoundToInt(info.damage * WhiteMantle.DamageBonus)); // the Alchemist's robe boosts Pure
                if (PhilosophersRobe.Worn) info.damage = Mathf.Max(1, Mathf.RoundToInt(info.damage * Infusion.DamageBonus)); // v2.2.0: the +10% back
            }
            // White, with a touch of the element it last struck with (the touch follows what it's exploiting).
            // v2.2.0: in the Philosopher's Robe, Rubedo (crimson and gold) instead of white: the robe empowered it.
            string k, baseKey = PhilosophersRobe.Worn ? "Rubedo" : "Pure", look = baseKey;
            if (info.skillID != null && lastStruck.TryGetValue(info.skillID, out k) && ElementRamps.Has(baseKey + "~" + k)) look = baseKey + "~" + k;
            CouncilCorruption.PreviewRecolor(atk, look);
            Infusion.PaletteFx(atk, look);
            Infusion.Recent(look, atk);
        }

        internal static bool IsPureHit(AttackInfo info) { return info != null && casts.ContainsKey(info); }

        static MethodInfo modMethod;
        static float Modifier(Health h, ElementType el)
        {
            float m = 1f;
            try
            {
                if (modMethod == null) modMethod = AccessTools.Method(typeof(Health), "GetElementalDamageModifier");
                if (modMethod != null) m = (float)modMethod.Invoke(h, new object[] { el });
            }
            catch (Exception) { }
            try
            {
                IDictionary d = Traverse.Create(h).Field("elemModDict").GetValue() as IDictionary;
                if (d != null && d.Contains(el)) m *= Traverse.Create(d[el]).Property("CurrentValue").GetValue<float>();
            }
            catch (Exception) { }
            return m;
        }

        internal static int Stacks(string skillID, string element)
        {
            Dictionary<string, int> a; int n;
            return skillID != null && attuned.TryGetValue(skillID, out a) && a.TryGetValue(element, out n) ? n : 0;
        }

        // The element a Pure hit takes on this target: the weakest; with no weakness, the strongest attunement; else
        // the next element in turn (a plain hit with a little status).
        static ElementType Choose(Health h, string skillID, out ElementType second, out bool weak)
        {
            ElementType best = Elements[0], next = Elements[1];
            float bestM = float.MinValue, nextM = float.MinValue;
            foreach (ElementType el in Elements)
            {
                float m = Modifier(h, el);
                if (m > bestM) { nextM = bestM; next = best; bestM = m; best = el; }
                else if (m > nextM) { nextM = m; next = el; }
            }
            weak = bestM > 1.001f;
            second = next;
            if (weak) return best;
            Dictionary<string, int> a;
            if (skillID != null && attuned.TryGetValue(skillID, out a) && a.Count > 0)
            {
                string top = null; int topN = 0;
                foreach (KeyValuePair<string, int> kv in a) if (kv.Value > topN) { topN = kv.Value; top = kv.Key; }
                ElementType? t = InfusionUnlocks.FromName(top);
                if (t.HasValue) { second = best; return t.Value; }
            }
            int i; cycle.TryGetValue(skillID ?? "", out i); cycle[skillID ?? ""] = i + 1;
            ElementType pick = Elements[i % Elements.Length];
            second = Elements[(i + 3) % Elements.Length];
            return pick;
        }

        internal struct HitState { public bool active; public int damage; }

        internal static void BeforeHit(Health h, AttackInfo info, ref HitState st)
        {
            st.active = false;
            Cast c;
            if (h == null || info == null || !casts.TryGetValue(info, out c) || h.GetComponentInParent<Player>() != null) return;
            ElementType second; bool weak;
            ElementType el = Choose(h, info.skillID, out second, out weak);
            info.burnChance = info.slowChance = info.poisonChance = info.shockChance = info.freezeChance = info.chaosChance = 0f;
            Infusion.SetStatus(info, el, Infusion.Drained ? 0f : c.chance * (PhilosophersRobe.Worn ? 1f : StatusShare), c.level); // v2.3.18: no status in a Shade's pool // v2.2.0: full chance in the Philosopher's Robe
            string rk = Infusion.RampKey(el);
            InfusionAccents.SetHitKey(info, rk);
            if (rk != null && info.skillID != null) lastStruck[info.skillID] = rk;
            int n = Stacks(info.skillID, Infusion.Name(el));
            st.active = true; st.damage = info.damage;
            if (n > 0) info.damage = Mathf.Max(1, Mathf.RoundToInt(info.damage * (1f + AttunementBonus * n)));
            // Its signature: the two weakest elements at once (a reused info from a regular cast is never split).
            if (!info.isUltimate) DualSignature.Unmark(info);
            if (info.isUltimate && Infusion.Name(second) != Infusion.Name(el)) DualSignature.Mark(info, el, second);
            if (logged++ < 6) Plugin.Log.LogInfo("ALBEDO " + info.skillID + " strikes with " + Infusion.Name(el) + (weak ? " (weakness)" : n > 0 ? " (attunement)" : " (no weakness)") + (n > 0 ? ", attuned x" + n : ""));
        }

        internal static void AfterHit(AttackInfo info, ref HitState st)
        {
            if (st.active && info != null) info.damage = st.damage;
        }

        // Tomix, in a run: a Pure arcana absorbs a sacrificed arcana's element.
        internal static int Attune(string skillID, ElementType el)
        {
            Dictionary<string, int> a;
            if (!attuned.TryGetValue(skillID, out a)) attuned[skillID] = a = new Dictionary<string, int>();
            string n = Infusion.Name(el);
            int s; a.TryGetValue(n, out s);
            int add = AlchemyRelics.SalAmmoniac ? 2 : 1; // v2.4.3: Sal Ammoniac
            a[n] = s + add;
            Plugin.Log.LogInfo("ALBEDO " + skillID + " attuned to " + n + " x" + (s + add));
            return s + add;
        }

        internal static string AttunementText(string skillID)
        {
            Dictionary<string, int> a;
            if (skillID == null || !attuned.TryGetValue(skillID, out a) || a.Count == 0) return null;
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, int> kv in a)
            {
                ElementType? e = InfusionUnlocks.FromName(kv.Key);
                string hex = e.HasValue ? ColorUtility.ToHtmlStringRGB(Infusion.ColorOf(e.Value)) : "ffffff";
                parts.Add("<color=#" + hex + ">" + kv.Key + "</color> +" + Mathf.RoundToInt(AttunementBonus * 100f * kv.Value) + "%");
            }
            return string.Join(", ", parts.ToArray());
        }

        internal static string Describe(string skillID)
        {
            string line = "<color=#f4f2ff>Pure (Albedo):</color> each hit strikes with the target's weakest element (its status at " + Mathf.RoundToInt(StatusShare * 100f) + "% chance)"
                + "\n<color=#f4f2ff>Signature:</color> the two weakest elements at once" + (WhiteMantle.Active ? "  ·  White Mantle: +" + Mathf.RoundToInt((WhiteMantle.DamageBonus - 1f) * 100f) + "% damage" : "");
            string att = AttunementText(skillID);
            if (att != null) line += "\nAttuned this run: " + att;
            if (PhilosophersRobe.Worn) line += "\n<color=#ff8a5a>Rubedo (Philosopher's Robe):</color> full status chance and +" + Mathf.RoundToInt((Infusion.DamageBonus - 1f) * 100f) + "% damage";
            return line;
        }

        // Progress toward Pure, for Tomix's hint bar at home.
        internal static string Progress(string skillID)
        {
            int need, have = InfusionUnlocks.PureProgress(skillID, out need);
            if (need == 0) return null;
            if (have >= need) return "<color=#f4f2ff>Pure (Albedo) unlocked</color>: pick it with [I]";
            return "Toward Pure (Albedo): " + have + " / " + need + " elements  ·  missing " + string.Join(", ", InfusionUnlocks.PureMissing(skillID).ToArray());
        }

        // The first time an arcana can be Pure.
        internal static void Unlocked(string skillID)
        {
            Plugin.Log.LogInfo("ALBEDO " + skillID + " can be Pure");
            RunSummary.Unlocked(skillID, "Pure");
            try { IntroUI.Show("Albedo  ·  Pure " + IntroUI.SkillName(skillID), "Every element joined: choose its Pure version in Tomix's book. It strikes with each enemy's weakest element.", White, null, 5f); } catch (Exception) { }
        }
    }

    // A Pure hit's element is chosen against its target. Outermost of the damage-changing patches on the way in
    // (before the Grandmaster's Robe and the dual-signature split), innermost on the way out, so each restores the
    // value it saw.
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class AlbedoHitPatch
    {
        [HarmonyPriority(Priority.High)]
        static void Prefix(Health __instance, AttackInfo __0, ref Albedo.HitState __state) { try { Albedo.BeforeHit(__instance, __0, ref __state); } catch (Exception) { } }
        [HarmonyPriority(Priority.Low)]
        static void Postfix(AttackInfo __0, ref Albedo.HitState __state) { Albedo.AfterHit(__0, ref __state); }
    }
}
