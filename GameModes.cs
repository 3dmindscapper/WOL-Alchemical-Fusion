using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.1: the game's two modes, aligned with the mod. Main runs are unchanged; each mode has a toggle.
    //   Alchemical Rush (Boss Rush, Sir Goodspeed): the mini-boss floors draw from the special mini-boss pool (each
    //     fight once before any repeats); each Council floor can be a variant, an infused Master or the Shade, and
    //     the last Council floor is Ouroboros once the elements are free; Tomix comes to Iris' shop; the final floor
    //     rolls the final champions as usual; clearing it earns League points.
    //   Hard Work (Hard Mode, Mah-Linda): the mod's rolls lean harder (rival difficulty one step up, elites x1.5,
    //     variant stages, infused Masters, the Shade and Ouroboros x1.5) and pay more (fused / dual / Pure drop
    //     chances x1.5, +1 League point per rival win).
    internal static class GameModes
    {
        internal static bool BossRush { get { return Level.isBossRushMode; } }
        internal static bool AlchemicalRush { get { return BossRush && Plugin.AlchemicalRush.Value; } }

        // Hard Mode (HardRunMod) raises the game's starting difficulty for the run.
        internal static bool HardMode { get { try { return GameController.startingDifficulty > 0; } catch (Exception) { return false; } } }
        internal static bool HardWork { get { return HardMode && Plugin.HardWork.Value && !BossRush; } }
        internal static float HardScale { get { return HardWork ? 1.5f : 1f; } }

        // ---------- Alchemical Rush state (one rush = from leaving the Hub until back) ----------
        static readonly List<MinibossFight> usedFights = new List<MinibossFight>();
        static int councilFloors;
        static bool rushAnnounced, rushPaid;

        internal static void ResetRun() { usedFights.Clear(); councilFloors = 0; rushAnnounced = false; rushPaid = false; }

        // The next special mini-boss of the rush: one not used yet (all of them before any repeats).
        internal static MinibossFight NextRushFight()
        {
            List<MinibossFight> free = new List<MinibossFight>();
            for (int i = 0; i < MinibossFights.Count; i++) if (!usedFights.Contains((MinibossFight)i)) free.Add((MinibossFight)i);
            if (free.Count == 0) { usedFights.Clear(); for (int i = 0; i < MinibossFights.Count; i++) free.Add((MinibossFight)i); }
            MinibossFight f = free[UnityEngine.Random.Range(0, free.Count)];
            usedFights.Add(f);
            return f;
        }

        internal const int RushCouncilFloors = 5;

        // A Council floor of the rush: which special fight, if any (Ouroboros on the last one once the elements are free).
        internal static CouncilSpecial RushCouncil()
        {
            councilFloors++;
            Announce();
            if (councilFloors >= RushCouncilFloors && InfusedStages.Unlocked) return CouncilSpecial.Ouroboros;
            if (CouncilSpecials.PureBegun && UnityEngine.Random.value < Plugin.ShadeChance.Value * 1.5f) return CouncilSpecial.Shade;
            return CouncilSpecial.None;
        }

        // The rush's Council floors without a special fight: a variant member, else an infused one, else plain.
        internal static StageVariant RushVariant()
        {
            if (UnityEngine.Random.value < 0.35f) { StageVariant v = Variants.RandomVariant(); return v == StageVariant.None ? StageVariant.Chaos : v; }
            return StageVariant.None;
        }

        internal static bool RushInfused() { return UnityEngine.Random.value < 0.35f; }

        static void Announce()
        {
            if (rushAnnounced) return;
            rushAnnounced = true;
            IntroUI.Show("Alchemical Rush", "Special mini-bosses on every mini-boss floor  ·  variant, infused or Shade Masters" + (InfusedStages.Unlocked ? "  ·  Ouroboros on the last Council floor" : ""), new Color(0.95f, 0.8f, 0.45f), null, 4f);
        }

        // The rush cleared (the final floor won): League points.
        internal static void RushCleared()
        {
            if (!AlchemicalRush || rushPaid) return;
            rushPaid = true;
            int before = League.RankIndex;
            Progress.AddInt("league.points", 5);
            Progress.AddInt("rush.clears", 1);
            IntroUI.Show("Alchemical Rush cleared", "+5 League points  ·  " + League.RankName, new Color(0.95f, 0.8f, 0.45f), null, 4f);
            if (League.RankIndex > before) IntroUI.Show("League rank: " + League.RankName, League.Points + " pts", new Color(1f, 0.85f, 0.45f), null, 4f);
            Plugin.Log.LogInfo("RUSH cleared: +5 League points (" + League.Points + ")");
        }
    }

    // The final floor won (the room's victory): the rush pays out.
    [HarmonyPatch(typeof(FinalBossRoomEventHandler), "BossOutro")]
    static class RushVictoryPatch
    {
        static void Prefix() { try { GameModes.RushCleared(); } catch (Exception) { } }
    }
}
