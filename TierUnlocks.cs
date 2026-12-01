using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.93: when the new tiers join the run's pick, and when the school tiers start coming shifted (the user's
    // "revise the unlocks for all this content"). A ladder, each step opened by beating what came before:
    //   the Athanor (Alchemy)     the Alchemy page open (the Primordial Alchemist beaten, or the White Mantle won)
    //   the Ossuary (Necromancy)  the Necromancy page open (the Necromancer rival beaten)
    //   Chaos                     any school boss beaten once (the Philosopher's Golem or the Bone Wyrm Magus)
    //   Radiance                  the Herald of Sura beaten once (Chaos's boss)
    //   Prism                     the Dawn Seraph beaten once (Radiance's boss)
    //   shifted school tiers      three different school bosses beaten
    // Each newly opened step is announced on arriving in the Hub, with what opens the next one.
    // StageVariants.UnlockAllTiers (or the all-robes test key) opens everything.
    internal static class TierUnlocks
    {
        internal enum Step { Athanor, Ossuary, Chaos, Radiance, Prism, Shifts }
        static readonly Step[] Order = { Step.Athanor, Step.Ossuary, Step.Chaos, Step.Radiance, Step.Prism, Step.Shifts };

        static bool All { get { return (Plugin.UnlockAllTiers != null && Plugin.UnlockAllTiers.Value) || TestKeys.AllRobes; } }
        static int Wins(string k) { return Progress.GetInt(k); }
        internal static int SchoolBossesBeaten()
        {
            int n = 0;
            foreach (string k in new[] { "wyrm.wins", "golem.wins", "herald.wins", "seraph.wins", "prismeye.wins" }) if (Wins(k) > 0) n++;
            return n;
        }

        internal static bool Open(Step s)
        {
            if (All) return true;
            switch (s)
            {
                case Step.Athanor: return AlchemyElement.Open;
                case Step.Ossuary: return Necro.Open;
                case Step.Chaos: return Wins("golem.wins") > 0 || Wins("wyrm.wins") > 0;
                case Step.Radiance: return Wins("herald.wins") > 0;
                case Step.Prism: return Wins("seraph.wins") > 0;
                case Step.Shifts: return SchoolBossesBeaten() >= 3;
            }
            return false;
        }

        internal static bool Open(RunTiers.Kind k)
        {
            switch (k)
            {
                case RunTiers.Kind.Alchemy: return Open(Step.Athanor);
                case RunTiers.Kind.Necromancy: return Open(Step.Ossuary);
                case RunTiers.Kind.Chaos: return Open(Step.Chaos);
                case RunTiers.Kind.Radiance: return Open(Step.Radiance);
                case RunTiers.Kind.Prism: return Open(Step.Prism);
            }
            return true;
        }

        static string Name(Step s)
        {
            switch (s) { case Step.Athanor: return "The Athanor"; case Step.Ossuary: return "The Ossuary"; case Step.Chaos: return "The Chaos stage"; case Step.Radiance: return "Radiance"; case Step.Prism: return "Prism"; case Step.Shifts: return "Shifted tiers"; }
            return s.ToString();
        }
        static string What(Step s)
        {
            switch (s)
            {
                case Step.Athanor: return "alchemy's laboratory now appears among the run's tiers, its Philosopher's Golem in the Master's place";
                case Step.Ossuary: return "the crypt now appears among the run's tiers, the Bone Wyrm Magus in the Master's place";
                case Step.Chaos: return "Sura's corruption now appears among the run's tiers, the Herald of Sura in the Master's place";
                case Step.Radiance: return "the sanctum of light now appears among the run's tiers, the Dawn Seraph in the Master's place";
                case Step.Prism: return "the crystal spire now appears among the run's tiers, the Prism Eye in the Master's place";
                case Step.Shifts: return "the school tiers may now come shifted into an element or another school, their bosses with them";
            }
            return "";
        }
        static string How(Step s)
        {
            switch (s)
            {
                case Step.Athanor: return "open the Alchemy page (beat the Primordial Alchemist)";
                case Step.Ossuary: return "open the Necromancy page (beat the Necromancer)";
                case Step.Chaos: return "beat the Philosopher's Golem or the Bone Wyrm Magus";
                case Step.Radiance: return "beat the Herald of Sura";
                case Step.Prism: return "beat the Dawn Seraph";
                case Step.Shifts: return "beat three different school bosses";
            }
            return "";
        }

        // On arriving in the Hub: each step opened since it was last seen, one card each, with the next step's hint.
        internal static void AnnounceIfNew()
        {
            try
            {
                List<Step> fresh = new List<Step>();
                foreach (Step s in Order) if (Open(s) && !Progress.GetBool("tier.seen." + s)) { fresh.Add(s); Progress.SetBool("tier.seen." + s, true); }
                if (fresh.Count == 0 || All) return;
                Step? next = null; foreach (Step s in Order) if (!Open(s)) { next = s; break; }
                string names = string.Join(", ", fresh.ConvertAll(Name).ToArray());
                string text = What(fresh[fresh.Count - 1]) + (next.HasValue ? "  ·  next: " + How(next.Value) : "  ·  every tier is open");
                BountyBoard.Announce(names + (fresh.Count > 1 ? " are open" : " is open"), text, 4.5f, 7f);
                Plugin.Log.LogInfo("TIERS unlocked: " + names);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("TIERS unlock check: " + ex.Message); }
        }

        internal static int OpenCount() { int n = 0; foreach (Step s in Order) if (Open(s)) n++; return n; }
        internal static string NextHint() { foreach (Step s in Order) if (!Open(s)) return Name(s) + ": " + How(s); return "everything is open"; }

        internal static string Summary()
        {
            List<string> parts = new List<string>();
            foreach (Step s in Order) parts.Add(Name(s) + (Open(s) ? " open" : " (" + How(s) + ")"));
            return string.Join("  ·  ", parts.ToArray());
        }
    }
}
