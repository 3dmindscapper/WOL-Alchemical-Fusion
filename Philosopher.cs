using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.3.0: the true final boss. v2.3.1: named Azoth (alchemy's universal solvent, "the first letter and the last"),
    // the philosopher who completed the Great Work before the Council existed (LORE.md). Once your Work is complete
    // (Rubedo), the final room can hold it (v2.3.2: Azoth is an "it": the Work left nothing to call he or she): crimson and
    // gold, every attack an empowered Pure arcana (Rubedo): it cycles through every element with full status and extra
    // damage. It fights in the alchemist's two motions: Solve at 50% (it dissolves: more arcana, faster) and Coagula at 20%
    // (the Stone: heals to 40%, faster still). Beating it
    // unlocks the Philosopher's Stone relic (the Museum's empty plinth: "Lapis, on loan").
    internal static class Philosopher
    {
        internal const string Name = "Azoth, the Philosopher";
        internal const string Short = "Azoth";
        internal const string SolveTitle = "Azoth: Solve", CoagulaTitle = "Azoth: Coagula";
        internal static readonly Color Colour = new Color(0.95f, 0.4f, 0.28f);
        internal const float DamageBonus = 1.25f;
        internal static bool Defeated { get { return Progress.GetInt("philosopher.wins") > 0; } }
        internal static bool JustDefeated;

        static string Pick(params string[] o) { return o[UnityEngine.Random.Range(0, o.Length)]; }

        internal static List<string> IntroLines()
        {
            List<string> l = new List<string>
            {
                Pick("Before the Trials, before the Council had a name, I made the Stone. I am Azoth.",
                     "So the Museum finally sent someone to collect. I am Azoth. I finished the Great Work while your Council was still learning to light a candle.",
                     "Nigredo, albedo, citrinitas, rubedo. You walked all four colours. I have been waiting at the end of the road. I am Azoth."),
            };
            int total = 0, pure = 0;
            Player p = Elites.Player0;
            if (p != null && p.assignedSkills != null)
                foreach (Player.SkillState s in p.assignedSkills)
                {
                    if (s == null || string.IsNullOrEmpty(s.skillID)) continue;
                    total++;
                    if (Infusion.IsPure(s.skillID)) pure++;
                }
            if (PhilosophersRobe.Worn) l.Add(Pick("Red and gold. You wear the Work as if it were yours. Good. It should be.", "My colours, on your shoulders. Then this is a mirror of a mirror."));
            else if (total > 0 && pure == total) l.Add("Every arcana washed white. Albedo. Now let me show you what comes after the white.");
            else l.Add(Pick("The Council taught you one element and called it mastery. Chaos taught you that was a lie. Sura learned it the hard way.",
                            "Chaos is not hard to wield, wizard. It is only a recipe no one bothered to write down. I wrote it."));
            l.Add(Pick("Solve et coagula. I dissolve; you bind. Let us see what is left.",
                       "The Alchemist was the first matter. I am the last. Between us, there is only you."));
            return l;
        }

        internal static IEnumerator Monologue(Enemy boss) { return ChampionSpeech.Monologue(boss, Short, IntroLines(), Colour); }

        // At its hostile setup (two frames after the spawn): crimson and gold, a red-gold aura, every attack Rubedo.
        internal static void Setup(Enemy e)
        {
            if (e == null) return;
            EchoInfusions ei = e.GetComponent<EchoInfusions>();
            if (ei != null) UnityEngine.Object.Destroy(ei);
            VariantMark.Set(e, StageVariant.Pure);
            if (e.GetComponent<PhilosopherMark>() == null) e.gameObject.AddComponent<PhilosopherMark>();
            try { RecolorEngine.RecolorBody(e, "Rubedo", false); } catch (Exception) { }
            WhiteAura.Attach(e.transform, e.spriteRenderer != null ? e.spriteRenderer.material : null, new Color(1.6f, 0.65f, 0.4f, 0.55f));
            if (e.GetComponent<PhilosopherFight>() == null) e.gameObject.AddComponent<PhilosopherFight>();
            RobeArt.Dress(e, RobeArt.Philosopher); // v2.4.44: its own robe (crimson and gold, a crown)
            Plugin.Log.LogInfo("PHILOSOPHER ready: Rubedo body, aura, every attack an empowered Pure arcana");
        }

        // FinalChampion.Finish.
        internal static void Rewards()
        {
            bool first = !Defeated;
            Progress.AddInt("philosopher.wins", 1);
            JustDefeated = true;
            Plugin.Log.LogInfo("PHILOSOPHER defeated (wins " + Progress.GetInt("philosopher.wins") + ")");
            if (!PhilosophersRobe.Unlocked) PhilosophersRobe.Unlock(); // v2.3.7: whoever beats Azoth has finished the Work
            if (first) IntroUI.Show("Azoth's gift: the Philosopher's Stone", "Pick it from the relic chest at home to start a run with it (it's in the Plaza's shop and runs too): one of your arcana is Pure while you carry it", Colour, null, 6f);
        }

        internal static readonly string[] Last =
        {
            "So. The Stone passes on, as it always must.",
            "Chaos was never your enemy, wizard. It was only the unwritten recipe. You wrote it.",
            "There is an empty plinth in the Museum. The plate says 'on loan'. It always meant: to you.",
        };
    }

    // Marks the Philosopher: its Pure attacks are empowered (Rubedo look, full status, more damage).
    internal class PhilosopherMark : MonoBehaviour { }

    // Its half-health line and its last phase, "the Stone", at 20%.
    internal class PhilosopherFight : MonoBehaviour
    {
        Enemy owner;
        RivalMarker mk;
        bool half, stone;
        const float StoneAt = 0.2f, StoneHealTo = 0.4f;

        void Update()
        {
            if (owner == null) { owner = GetComponent<Enemy>(); mk = GetComponent<RivalMarker>(); return; }
            if (owner.health == null || owner.health.CurrentHealthValue <= 0 || !owner.enabled) return;
            float pct = owner.health.HealthPercentage;
            if (!half && pct <= 0.5f) { half = true; RivalSpeech.Say(Philosopher.Short, "Solve. Everything dissolves... even me. Especially me.", Philosopher.Colour, 2.8f); }
            ChampionPhase cp = GetComponent<ChampionPhase>();
            if (!stone && half && pct <= StoneAt && (cp == null || cp.Shifted)) { stone = true; StartCoroutine(Stone()); }
        }

        IEnumerator Stone()
        {
            owner.enabled = false;
            if (owner.movement != null) owner.movement.EndMovement();
            owner.health.SetInvulnerabilityDuration(4f, false);
            try { CameraController.ShakeCamera(3.5f, true); } catch (Exception) { }
            RivalSpeech.Say(Philosopher.Short, "Coagula. Every element, bound into one. This is what the Work was for.", Philosopher.Colour, 3.2f);
            IntroUI.Show(Philosopher.CoagulaTitle, "Final phase  ·  the Stone  ·  every element, bound into one", Philosopher.Colour, null, 3f);
            try
            {
                int max = Mathf.RoundToInt(owner.health.healthStat.CurrentValue);
                owner.health.CurrentHealthValue = Mathf.Max(owner.health.CurrentHealthValue, Mathf.RoundToInt(max * StoneHealTo));
            }
            catch (Exception) { }
            BossBar bar = owner.GetComponent<BossBar>();
            if (bar != null) bar.SetName(Philosopher.CoagulaTitle);
            if (mk != null) mk.GapMultiplier = Mathf.Min(mk.GapMultiplier, 0.5f);
            try { ArenaTint.Retint("Rubedo", Philosopher.Colour); } catch (Exception) { }
            Plugin.Log.LogInfo("PHILOSOPHER Coagula (final phase)");
            yield return new WaitForSeconds(3.2f);
            if (owner == null) yield break;
            Rivals.DelayCasts(owner, 0.5f);
            owner.enabled = true;
        }
    }

    // ---------- the Philosopher's Stone (relic) ----------

    // While carried: one of your equipped arcana (one that isn't Pure yet) is Pure, even without its Pure version
    // unlocked. Unlocked for runs and the shop by beating the Philosopher. Its icon: a vanilla stone / gem relic's,
    // recoloured crimson and gold.
    internal class PhilosophersStoneRelic : Item
    {
        internal const string StaticID = "AlchemicalPhilosophersStone";
        string transmuted;

        public PhilosophersStoneRelic()
        {
            ID = StaticID;
            category = Category.Misc;
        }

        protected override string ExtraInfo { get { return transmuted != null ? IntroUI.SkillName(transmuted) + " is Pure while you carry it" : "Transmutes one of your arcana into its Pure version"; } }

        public override void Activate()
        {
            try
            {
                Player p = parentEntity as Player ?? parentPlayer;
                if (p == null || p.assignedSkills == null || transmuted != null) return;
                List<Player.SkillState> options = new List<Player.SkillState>();
                foreach (Player.SkillState s in p.assignedSkills)
                    if (s != null && !string.IsNullOrEmpty(s.skillID) && !Infusion.IsPure(s.skillID)) options.Add(s);
                if (options.Count == 0) return;
                Player.SkillState pick = options[UnityEngine.Random.Range(0, options.Count)];
                transmuted = pick.skillID;
                Infusion.SetRunPick(transmuted, InfusionUnlocks.PureRaw);
                try { p.AnnounceSkillChanged(pick); } catch (Exception) { }
                IntroUI.Show("The Philosopher's Stone", IntroUI.SkillName(transmuted) + " is Pure while you carry it", Philosopher.Colour, null, 3.5f);
                Plugin.Log.LogInfo("STONE transmuted " + transmuted + " (Pure)");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("STONE activate failed: " + ex.Message); }
        }

        public override void Deactivate()
        {
            if (transmuted == null) return;
            Infusion.ClearRunPick(transmuted, InfusionUnlocks.PureRaw);
            Plugin.Log.LogInfo("STONE released " + transmuted);
            transmuted = null;
        }
    }

    internal static class PhilosophersStone
    {
        internal const string DisplayName = "Philosopher's Stone";
        internal const string Description = "One of your arcana becomes Pure while you carry this, even if you haven't unlocked its Pure version.";

        internal static void TryRegister()
        {
            if (!MantleRobe.LegendApiPresent) return;
            try { Register(); Plugin.Log.LogInfo("RELIC registered " + DisplayName); }
            catch (Exception ex) { Plugin.Log.LogWarning("RELIC: " + DisplayName + " not registered: " + ex.Message); }
        }

        static void Register()
        {
            LegendAPI.ItemInfo info = new LegendAPI.ItemInfo
            {
                item = new PhilosophersStoneRelic(),
                name = DisplayName,
                tier = 3,
                priceMultiplier = 1,
                unlockCondition = () => Philosopher.Defeated,
            };
            // The game's text record (TextManager.ItemInfo) is private: built and set by reflection.
            Type textType = AccessTools.TypeByName("TextManager+ItemInfo");
            object text = Activator.CreateInstance(textType);
            Traverse t = Traverse.Create(text);
            t.Field("itemID").SetValue(PhilosophersStoneRelic.StaticID);
            t.Field("displayName").SetValue(DisplayName);
            t.Field("description").SetValue(Description);
            object boxed = info;
            Traverse.Create(boxed).Field("text").SetValue(text);
            LegendAPI.Items.Register((LegendAPI.ItemInfo)boxed);
        }


        // The icon: the first vanilla relic whose name reads like a stone or gem, recoloured onto the Rubedo ramp.
        static Sprite icon;
        static bool searched;

        internal static Sprite Icon()
        {
            if (icon != null || searched) return icon;
            searched = true;
            try
            {
                List<string> ids = Traverse.Create(typeof(LootManager)).Field("availableItemIDList").GetValue() as List<string>;
                string[] words = { "stone", "gem", "crystal", "ruby", "jewel", "orb", "rock", "core" };
                string pick = null;
                if (ids != null)
                    foreach (string w in words)
                    {
                        foreach (string id in ids)
                        {
                            string n = null;
                            try { n = TextManager.GetItemName(id); } catch (Exception) { }
                            if (!string.IsNullOrEmpty(n) && n.ToLowerInvariant().Contains(w) && IconManager.GetItemIcon(id) != null) { pick = id; break; }
                        }
                        if (pick != null) break;
                    }
                if (pick == null && ids != null && ids.Count > 0) pick = ids[0];
                Sprite src = pick != null ? IconManager.GetItemIcon(pick) : null;
                icon = src != null ? (RecolorEngine.Twin(src, "Rubedo") ?? src) : null;
                Plugin.Log.LogInfo("RELIC Philosopher's Stone icon from " + (pick ?? "nothing") + (icon != null ? "" : " (none)"));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("RELIC icon failed: " + ex.Message); }
            return icon;
        }
    }

    // v2.3.8: the relic chest at home (and anywhere the game asks "is this relic unlocked?" without unlocking it) sees the
    // Stone as unlocked once Azoth is beaten, so it can be chosen to start a run with. The game's save isn't touched.
    [HarmonyPatch(typeof(Item), "IsUnlocked")]
    static class PhilosophersStoneUnlockPatch
    {
        static void Postfix(string __0, bool __1, ref bool __result)
        {
            if (__0 == PhilosophersStoneRelic.StaticID && !__1) __result = Philosopher.Defeated;
        }
    }

    // Diagnostic: is the Stone in the catalog the relic chest lists (LootManager.completeItemDict)?
    [HarmonyPatch(typeof(RelicChestUI), "LoadPlayerRelics")]
    static class PhilosophersStoneChestCheck
    {
        static bool logged;
        static void Postfix()
        {
            if (logged) return;
            logged = true;
            try
            {
                System.Collections.IDictionary d = Traverse.Create(typeof(LootManager)).Field("completeItemDict").GetValue() as System.Collections.IDictionary;
                Plugin.Log.LogInfo("RELIC chest: Philosopher's Stone " + (d != null && d.Contains(PhilosophersStoneRelic.StaticID) ? "listed" : "NOT in the item catalog") + ", unlocked " + Philosopher.Defeated);
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(IconManager), "GetItemIcon")]
    static class PhilosophersStoneIconPatch
    {
        static bool inside;
        static void Postfix(string __0, ref Sprite __result)
        {
            if (__0 != PhilosophersStoneRelic.StaticID || inside) return;
            inside = true;
            try { Sprite s = PhilosophersStone.Icon(); if (s != null) __result = s; }
            finally { inside = false; }
        }
    }
}
