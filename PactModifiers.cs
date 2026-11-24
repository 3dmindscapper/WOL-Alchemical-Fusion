using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.3: the Alchemist's Pact (like a heat system): toggleable run modifiers, set at the wizard statue's fourth
    // page and kept between runs. Each adds heat; the Pact level is the sum. Finishing a run (the final room won) at a
    // Pact level raises your best, and the best unlocks the infusion relics (AlchemyRelics) and the alchemical arcana
    // (AlchemicalArcana) step by step. Turn everything off any time: main runs are untouched at Pact 0.
    internal sealed class PactMod
    {
        public string ID, Name, Desc;
        public int Heat;
        public bool On { get { return Progress.GetBool("pact." + ID); } set { Progress.SetBool("pact." + ID, value); } }
    }

    internal static class PactModifiers
    {
        internal static readonly PactMod[] All =
        {
            new PactMod { ID = "thinpurse", Name = "Thin Purse", Desc = "Infusing at Tomix costs double.", Heat = 1 },
            new PactMod { ID = "sealedtome", Name = "Sealed Tome", Desc = "Tomix doesn't come to the first section's merchant.", Heat = 1 },
            new PactMod { ID = "chaostide", Name = "Chaos Tide", Desc = "Variant stages are twice as likely.", Heat = 1 },
            new PactMod { ID = "unstable", Name = "Unstable Mixture", Desc = "Dual arcana pick their element at random each cast.", Heat = 1 },
            new PactMod { ID = "eliteswarm", Name = "Elite Swarm", Desc = "Elites are twice as likely.", Heat = 2 },
            new PactMod { ID = "rivalseason", Name = "Rival Season", Desc = "Rival portals twice as likely, their rivals a difficulty step up.", Heat = 2 },
            new PactMod { ID = "volatile", Name = "Volatile Elements", Desc = "Plain enemy attacks carry a random element and its status.", Heat = 2 },
            new PactMod { ID = "glass", Name = "Glass Wizard", Desc = "You take 25% more damage.", Heat = 2 },
            new PactMod { ID = "shadetouched", Name = "Shade-touched", Desc = "Council fights open the Shade's draining pools under you.", Heat = 2 },
            new PactMod { ID = "ascendant", Name = "Council Ascendant", Desc = "Every Council member is a variant or infused.", Heat = 3 },
            new PactMod { ID = "ouroboros", Name = "Ouroboros Bound", Desc = "The last Council fight is always Ouroboros (once the elements are free).", Heat = 3 },
        };

        internal static int MaxLevel { get { int n = 0; foreach (PactMod m in All) n += m.Heat; return n; } }
        internal static int Level { get { int n = 0; foreach (PactMod m in All) if (m.On) n += m.Heat; return n; } }
        internal static int Best { get { return Progress.GetInt("pact.best"); } }

        internal static bool Is(string id) { foreach (PactMod m in All) if (m.ID == id) return m.On; return false; }
        internal static bool ThinPurse { get { return Is("thinpurse"); } }
        internal static bool SealedTome { get { return Is("sealedtome"); } }
        internal static bool ChaosTide { get { return Is("chaostide"); } }
        internal static bool Unstable { get { return Is("unstable"); } }
        internal static bool EliteSwarm { get { return Is("eliteswarm"); } }
        internal static bool RivalSeason { get { return Is("rivalseason"); } }
        internal static bool Volatile { get { return Is("volatile"); } }
        internal static bool Glass { get { return Is("glass"); } }
        internal static bool ShadeTouched { get { return Is("shadetouched"); } }
        internal static bool Ascendant { get { return Is("ascendant"); } }
        internal static bool OuroborosBound { get { return Is("ouroboros"); } }

        static bool paidThisRun;
        internal static void ResetRun() { paidThisRun = false; }

        // The final room won: a new best Pact level unlocks what it reaches.
        internal static void RunCleared()
        {
            if (paidThisRun) return;
            paidThisRun = true;
            int level = Level, best = Best;
            Progress.AddInt("pact.clears." + level, 1);
            if (level <= best) { if (level > 0) Plugin.Log.LogInfo("PACT run cleared at level " + level + " (best " + best + ")"); return; }
            Progress.SetInt("pact.best", level);
            List<string> unlocked = new List<string>();
            foreach (AlchemyRelicDef d in AlchemyRelics.All) if (d.PactLevel > best && d.PactLevel <= level) unlocked.Add(d.Name);
            foreach (AlchemicalArcanaDef a in AlchemicalArcana.All) if (a.PactLevel > 0 && a.PactLevel > best && a.PactLevel <= level && AlchemicalArcana.Unlocked(a)) unlocked.Add(a.Name); // v2.4.19: they also need a win over their Master
            IntroUI.Show("Pact level " + level + " cleared", unlocked.Count > 0 ? "Unlocked: " + string.Join(", ", unlocked.ToArray()) : "New best  ·  " + NextUnlock(), new Color(0.95f, 0.75f, 0.4f), null, 5f);
            Plugin.Log.LogInfo("PACT new best " + level + (unlocked.Count > 0 ? ": " + string.Join(", ", unlocked.ToArray()) : ""));
        }

        internal static string NextUnlock()
        {
            int best = Best, next = int.MaxValue; string name = null;
            foreach (AlchemyRelicDef d in AlchemyRelics.All) if (d.PactLevel > best && d.PactLevel < next) { next = d.PactLevel; name = d.Name; }
            foreach (AlchemicalArcanaDef a in AlchemicalArcana.All) if (a.PactLevel > best && a.PactLevel < next) { next = a.PactLevel; name = a.Name; }
            return name != null ? "next: " + name + " at Pact " + next : "everything unlocked";
        }
    }

    // Glass Wizard: the player takes 25% more damage (the hit's info put back after).
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class PactGlassPatch
    {
        static void Prefix(Health __instance, AttackInfo __0, ref int __state)
        {
            __state = int.MinValue;
            if (!PactModifiers.Glass || __0 == null || __instance == null || __0.entity is Player) return;
            try { if (__instance.GetComponentInParent<Player>() == null) return; __state = __0.damage; __0.damage = Mathf.RoundToInt(__0.damage * 1.25f); } catch (Exception) { }
        }
        static void Postfix(AttackInfo __0, int __state) { if (__state != int.MinValue && __0 != null) __0.damage = __state; }
    }

    // The final room won: Pact unlocks.
    [HarmonyPatch(typeof(FinalBossRoomEventHandler), "BossOutro")]
    static class PactVictoryPatch
    {
        static void Prefix() { try { PactModifiers.RunCleared(); } catch (Exception) { } }
    }

    // Shade-touched: the Shade's pools follow the Council member around its fight.
    internal class PactShadeRoom : MonoBehaviour
    {
        public BossRoomEventHandler Room;
        System.Collections.IEnumerator Start()
        {
            Traverse tr = Traverse.Create(Room);
            float guard = Time.time + 120f;
            while (Room != null && Time.time < guard && !tr.Field("bossSpawned").GetValue<bool>()) yield return new WaitForSeconds(0.5f);
            Boss b = Room != null ? tr.Field("boss").GetValue() as Boss : null;
            if (b == null || b.GetComponent<ShadePools>() != null) yield break;
            yield return new WaitForSeconds(2f);
            if (b == null) yield break;
            ShadePools sp = b.gameObject.AddComponent<ShadePools>();
            sp.Owner = b;
            Plugin.Log.LogInfo("PACT Shade-touched: pools in this Council fight");
        }
    }

    // Volatile Elements: a plain enemy attack (no element of its own, nothing else converting it) takes a random base
    // element and its status, once per attack info.
    internal static class PactVolatile
    {
        static readonly HashSet<AttackInfo> done = new HashSet<AttackInfo>();
        static readonly ElementType[] Els = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning };
        internal static void Apply(Attack atk)
        {
            if (!PactModifiers.Volatile || atk == null || atk.atkInfo == null || Level.isBossRushMode) return;
            AttackInfo info = atk.atkInfo;
            if (info.entity is Player || info.skillCategory == "Player" || done.Contains(info)) return;
            if (info.elementType != ElementType.Neutral) return;
            if (done.Count > 4096) done.Clear();
            done.Add(info);
            ElementType el = Els[UnityEngine.Random.Range(0, Els.Length)];
            try { Infusion.ConvertEnemyInfo(info, el); string key = Infusion.RampKey(el); if (key != null) CouncilCorruption.TintAttack(atk, true, StageVariant.Chaos, null, key); } catch (Exception) { }
        }
    }
}