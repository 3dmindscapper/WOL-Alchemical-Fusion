using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.51: the Alchemist rival. Once you've beaten the Primordial Alchemist (the Alchemy page is open), its notes
    // are loose in the world, and adepts who read them come through rival portals to test what they learned on you.
    // It casts the alchemy ports (AlchemyPorts): Projection and the Great Work (its signature) always, plus two of
    // Decomposition, Transmutation Circle, Distillation Flask and Citrine Absorption. White and crimson robe, the
    // philosopher's stone on its back (RobeArt.Adept). Prize: a chest and an Alchemy arcana you've unlocked.
    internal static class AlchemistRival
    {
        internal static readonly Color Colour = new Color(0.95f, 0.42f, 0.34f);
        static readonly string[] Names = { "Cinnabar", "Vitriol", "Orpiment", "Antimony", "Mercurio", "Realgar", "Azurite", "Sulphur" };

        static string Pick(params string[] o) { return o[UnityEngine.Random.Range(0, o.Length)]; }
        internal static string PickName() { return Pick(Names); }

        // At its hostile setup: its own robe (the palette and frames repainted), white and crimson.
        internal static void Setup(Enemy e)
        {
            if (e == null) return;
            try { RobeArt.Dress(e, RobeArt.Adept); } catch (Exception ex) { Plugin.Log.LogWarning("ALCHEMIST RIVAL robe: " + ex.Message); }
            Plugin.Log.LogInfo("ALCHEMIST RIVAL ready: alchemy kit, Adept robe");
        }

        internal static string Greet()
        {
            return Pick("The Primordial Alchemist fell to you, and its notes fell to me. You'll be my first experiment.",
                        "Every element is one matter at a different stage. Let me show you yours.",
                        "Lead into gold is a beginner's trick. Wizard into gold takes practice. Hold still.",
                        "You mix arcana like a cook. I mix them like an alchemist. Watch closely.");
        }

        internal static string Half()
        {
            return Pick("Solve... you're coming apart nicely. So am I, it seems.",
                        "Interesting. You resist transmutation. Most things don't.",
                        "Gold doesn't dodge, you know. Stop dodging.");
        }

        internal static string Defeat()
        {
            return Pick("The reaction... was incomplete. Write that down.",
                        "So this is what the Work looks like from the other side.",
                        "Keep the notes, then. You've earned the page.");
        }

        // One of the Alchemy arcana you've unlocked and don't hold this run, dropped as a card. Null if there's none.
        internal static string Prize(Vector2 at)
        {
            if (!Plugin.CustomArcana.Value) return null;
            HashSet<string> held = TomiInfusion.HeldIds();
            List<string> ids = new List<string>();
            foreach (AlchemicalArcanaDef d in AlchemicalArcana.All)
                if (d != null && d.Alchemy && AlchemicalArcana.Unlocked(d) && !held.Contains(d.ID)) ids.Add(d.ID);
            if (ids.Count == 0) return null;
            string id = ids[UnityEngine.Random.Range(0, ids.Count)];
            try { LootManager.DropSkill(at, 1, id, 0f, 0f, null, false, false); } catch (Exception) { return null; }
            return IntroUI.SkillName(id);
        }
    }

    // Its half-health and defeat lines.
    internal class AlchemistBanter : MonoBehaviour
    {
        internal string Speaker;
        Enemy e;
        bool half, done;

        void Update()
        {
            if (e == null) { e = GetComponent<Enemy>(); if (e == null) { Destroy(this); return; } }
            if (e.health == null || done) return;
            if (e.health.CurrentHealthValue <= 0) { done = true; RivalSpeech.Say(Speaker, AlchemistRival.Defeat(), AlchemistRival.Colour, 3f); return; }
            if (!half && e.enabled && e.health.HealthPercentage <= 0.5f) { half = true; RivalSpeech.Say(Speaker, AlchemistRival.Half(), AlchemistRival.Colour, 2.8f); }
        }
    }
}
