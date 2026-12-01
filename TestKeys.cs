using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v1.0.0: test keys for the newest systems (Alt + F-keys; only with Debug.Hotkeys on).
    //   Alt+F5   a rematch rival portal beside you
    //   Alt+F6   one step of progress on this run's bounty (rolls one first if there's none)
    //   Alt+F7   +500 gold
    //   Alt+F8   infusion test pack: each equipped arcana unlocks one random infused version for good (so dual pairs
    //            exist), then Nocturne's shuffle is rolled on your loadout as if you had paid for it
    //   Alt+F10  the Echo of your last run, beside you (records your current loadout first if there's no Echo yet)
    //   Alt+F9   a rival tournament portal beside you;  Alt+F11  a team match portal beside you
    //   Alt+F12  jump to the final fight against the Primordial Alchemist
    // v1.1.1: Alt+number twins (Alt+F9 is taken by NVIDIA's recorder on many PCs):
    //   Alt+1  tournament portal   Alt+2  team match portal   Alt+3  final vs the Primordial Alchemist
    //   Alt+4  final vs an Archon (or the Chaos Sovereign)   Alt+5  a Hard rival portal that holds an Archon
    //   Alt+6  instakill on / off (every enemy at 1 HP)
    //   Alt+7  every Primordial robe (this session only), then the Alchemist final: its true form
    //   Alt+8  dual signature pack (in a run): a dual arcana of each element whose signature you own, meter filled
    //   Alt+9  fill the signature meter
    //   Alt+0  Pure pack (equipped arcana set Pure)
    //   Alt+-  the Unbound Elements on / off for this session (infused stages)
    //   Alt+=  Rubedo on / off for this session (the Alchemist's fourth phase, Pure stages)
    //   Alt+P  the Philosopher in the final room (jumps there; from inside a run)
    //   Alt+O  the final champion to just under its next phase (one hit starts it); after the last, 1 HP
    //   Alt+R  every mod robe unlocked in the wardrobe (this session); it opens the Alchemy page too
    //   Alt+M  an Alchemist rival portal beside you (v2.4.51)
    // With the hotkeys on, unlocks aren't saved (Plugin.TestMode; NoTestUnlocksPatch below).
    internal static class TestKeys
    {
        internal static void Update()
        {
            if (!(Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))) return;
            try
            {
                if (Input.GetKeyDown(KeyCode.F5)) RivalEvent.OpenRematchHere();
                else if (Input.GetKeyDown(KeyCode.F6)) BountyStep();
                else if (Input.GetKeyDown(KeyCode.F7)) Gold(500);
                else if (Input.GetKeyDown(KeyCode.F8)) InfusionPack();
                else if (Input.GetKeyDown(KeyCode.F10)) RivalEvent.OpenEchoHere();
                else if (Input.GetKeyDown(KeyCode.F9)) RivalEvent.OpenModeHere(RivalMode.Tournament);  // v1.1.0
                else if (Input.GetKeyDown(KeyCode.F11)) RivalEvent.OpenModeHere(RivalMode.Team);        // v1.1.0
                else if (Input.GetKeyDown(KeyCode.F12)) { FinalRun.ForceAlchemist(); Debug.JumpToFinal(); } // v1.1.0
                else if (Input.GetKeyDown(KeyCode.Alpha1)) RivalEvent.OpenModeHere(RivalMode.Tournament); // v1.1.1
                else if (Input.GetKeyDown(KeyCode.Alpha2)) RivalEvent.OpenModeHere(RivalMode.Team);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) { FinalRun.ForceAlchemist(); Debug.JumpToFinal(); }
                else if (Input.GetKeyDown(KeyCode.Alpha4)) { FinalRun.ForceArchon(); Debug.JumpToFinal(); }
                else if (Input.GetKeyDown(KeyCode.Alpha5)) RivalEvent.OpenArchonHere();
                else if (Input.GetKeyDown(KeyCode.Alpha7)) { foreach (PrimordialRobe r in PrimordialRobes.All) Progress.SetBool("robe." + r.Prefix, true); FinalRun.ForceAlchemist(); Debug.JumpToFinal(); } // v1.1.1
                else if (Input.GetKeyDown(KeyCode.Alpha0)) PurePack();           // v2.0.0
                else if (Input.GetKeyDown(KeyCode.P)) { FinalRun.ForcePhilosopher(); Debug.JumpToFinal(); } // v2.3.0: the Philosopher final
                else if (Input.GetKeyDown(KeyCode.O)) NextPhase(); // v2.3.5
                else if (Input.GetKeyDown(KeyCode.H)) MinibossFights.TestFight(MinibossFight.Homunculus); // v2.3.16
                else if (Input.GetKeyDown(KeyCode.A)) DropAlchemy(true);  // v2.4.6: every new arcana, as cards around you
                else if (Input.GetKeyDown(KeyCode.L)) DropAlchemy(false); // v2.4.6: every new relic, around you
                else if (Input.GetKeyDown(KeyCode.B)) RivalEvent.OpenModeHere(RivalMode.Rebis);        // v2.3.16
                else if (Input.GetKeyDown(KeyCode.M)) RivalEvent.OpenModeHere(RivalMode.Alchemist);    // v2.4.51: an Alchemist rival portal
                else if (Input.GetKeyDown(KeyCode.N)) RivalEvent.OpenModeHere(RivalMode.Necromancer);  // v2.4.59: a Necromancer portal
                else if (Input.GetKeyDown(KeyCode.J)) ChaosStages.ForceHere(StageVariant.Athanor);       // v2.4.81: this stage as the Athanor (test only until its enemies are drawn)
                else if (Input.GetKeyDown(KeyCode.G)) ChaosStages.ForceHere(StageVariant.Necro);         // v2.4.69: this stage as the Ossuary (test only until its custom art lands)
                if (Input.GetKeyDown(KeyCode.I)) TestOverlay.Toggle(); // v2.4.95: the test readout
                // v2.4.92: Shift held with a boss's key: that boss in a random shift
                if (Input.GetKey(KeyCode.LeftShift) && (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.U) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.W))) SchoolShift.ForceTheme = SchoolShift.Themes[UnityEngine.Random.Range(0, SchoolShift.Themes.Length)];
                else if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.U) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.W)) SchoolShift.ForceTheme = null;
                if (Input.GetKeyDown(KeyCode.T)) { CouncilSpecials.ForceNext = CouncilSpecial.Seraph; CouncilCorruption.JumpToCouncil(); }   // v2.4.91: the Dawn Seraph
                else if (Input.GetKeyDown(KeyCode.U)) { CouncilSpecials.ForceNext = CouncilSpecial.PrismEye; CouncilCorruption.JumpToCouncil(); } // v2.4.91: the Prism Eye
                else if (Input.GetKeyDown(KeyCode.E)) { CouncilSpecials.ForceNext = CouncilSpecial.Herald; CouncilCorruption.JumpToCouncil(); } // v2.4.87: this tier's Council as the Herald of Sura (start a run first)
                else if (Input.GetKeyDown(KeyCode.Q)) { CouncilSpecials.ForceNext = CouncilSpecial.Golem; CouncilCorruption.JumpToCouncil(); } // v2.4.83: this tier's Council as the Philosopher's Golem (start a run first)
                else if (Input.GetKeyDown(KeyCode.W)) { CouncilSpecials.ForceNext = CouncilSpecial.BoneWyrm; CouncilCorruption.JumpToCouncil(); } // v2.4.77: this tier's Council as the Bone Wyrm Magus (start a run first)
                else if (Input.GetKeyDown(KeyCode.D)) ArtDump.Run();                                     // v2.4.70: dump this stage's tilesets and enemy sheets (BepInEx/hb_dump)
                else if (Input.GetKeyDown(KeyCode.S)) { CouncilSpecials.ForceNext = CouncilSpecial.Shade; CouncilCorruption.JumpToCouncil(); }     // v2.3.18: this tier's Council as the Shade
                else if (Input.GetKeyDown(KeyCode.Y)) { CouncilSpecials.ForceNext = CouncilSpecial.Ouroboros; CouncilCorruption.JumpToCouncil(); } // v2.3.18: this tier's Council as Ouroboros
                else if (Input.GetKeyDown(KeyCode.K)) CouncilCorruption.JumpToCouncilPlain(); // v2.4.28: this tier's Council fight, plain (start a run first)
                else if (Input.GetKeyDown(KeyCode.C)) { FinalRun.ForceCitrinitas(); Debug.JumpToFinal(); }                                      // v2.3.18: Citrinitas in the final room
                else if (Input.GetKeyDown(KeyCode.R)) // v2.3.9: every mod robe in the wardrobe, this session
                {
                    AllRobes = !AllRobes;
                    RobeWardrobe.Sync(); // v2.3.10: straight into (or back out of) the wardrobe
                    IntroUI.Show("All robes " + (AllRobes ? "unlocked" : "back to normal"), "Test key (this session)  ·  the 8 Primordial robes, the White Mantle, the Grandmaster's Robe, the Philosopher's Robe  ·  reopen the wardrobe to see them", AllRobes ? new Color(1f, 0.85f, 0.45f) : Color.white, null, 3.5f);
                    Plugin.Log.LogInfo("TEST all robes " + (AllRobes ? "unlocked" : "off"));
                }
                else if (Input.GetKeyDown(KeyCode.Equals)) { bool on = !Rubedo.ForceMirror; Rubedo.ForceMirror = on; Rubedo.ForceFused = on; IntroUI.Show("Rubedo " + (on ? "on" : "off"), "Test key (this session)  ·  the Alchemist's fourth phase always on, Pure stages possible  ·  Shift+F11 cycles to Pure", on ? Rubedo.Crimson : Color.white, null, 3f); } // v2.2.0
                else if (Input.GetKeyDown(KeyCode.Minus)) { InfusedStages.ForceUnlocked = !InfusedStages.ForceUnlocked; IntroUI.Show("Unbound Elements " + (InfusedStages.ForceUnlocked ? "on" : "off"), "Test key (this session)  ·  variant stages can be Infused  ·  Shift+F11 on a stage cycles to Infused", InfusedStages.ForceUnlocked ? new Color(0.9f, 0.8f, 1f) : Color.white, null, 3f); } // v2.1.0
                else if (Input.GetKeyDown(KeyCode.Alpha8)) DualSignaturePack(); // v1.1.13
                else if (Input.GetKeyDown(KeyCode.Alpha9)) FillSignature();     // v1.1.13
                else if (Input.GetKeyDown(KeyCode.Alpha6)) { Instakill = !Instakill; IntroUI.Show("Instakill " + (Instakill ? "on" : "off"), "Test key  ·  every enemy dies to one hit", new Color(1f, 0.5f, 0.4f), null, 2f); Plugin.Log.LogInfo("TEST instakill " + Instakill); }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("TEST key failed: " + ex.Message); }
        }

        // v2.3.9 (Alt+R): every mod robe counts as unlocked this session (nothing saved).
        internal static bool AllRobes;

        // v1.1.1 (Alt+6): every enemy sits at 1 HP, so any hit kills (allies and players untouched).
        internal static bool Instakill;
        static float nextKillTick;

        internal static void Tick()
        {
            if (!Instakill || Time.time < nextKillTick || GameController.enemies == null) return;
            nextKillTick = Time.time + 0.2f;
            foreach (GameObject go in GameController.enemies.ToArray())
            {
                if (go == null) continue;
                Enemy e = go.GetComponent<Enemy>();
                if (e == null || e.health == null || e.health.CurrentHealthValue <= 1) continue;
                try { e.health.CurrentHealthValue = 1; } catch (Exception) { }
            }
        }

        static void BountyStep()
        {
            if (!Bounties.Active || Bounties.Done) Bounties.Roll();
            if (!Bounties.Active) { IntroUI.Show("No bounty", "Bounties are off (or every system they use is)", Color.white, null, 2f); return; }
            Bounties.Have = Mathf.Max(0, Bounties.Need - 1);
            BountyKind k = Bounties.Kind == BountyKind.Elites ? BountyKind.Elite : Bounties.Kind;
            Bounties.Report(k, Bounties.Detail);
        }

        // v2.4.6 (Alt+A / Alt+L): the mod's arcana (Solve, Coagula, Athanor, Azoth's Mirror, the Council Echoes) or
        // its infusion relics, dropped in a ring around you, whether unlocked or not.
        static void DropAlchemy(bool arcana)
        {
            Player p = Elites.Player0;
            if (p == null) return;
            List<string> ids = new List<string>();
            if (arcana) { if (Plugin.CustomArcana.Value) foreach (AlchemicalArcanaDef d in ExpansionArcana.Defs) ids.Add(d.ID); } // v2.4.35: the expansion arcana (the Council ones work now)
            else foreach (AlchemyRelicDef d in AlchemyRelics.All) ids.Add(d.ID);
            if (ids.Count == 0) { IntroUI.Show("Nothing to drop", "The mod's arcana are off (config Arcana.CustomArcana)", Color.white, null, 2.5f); return; }
            for (int i = 0; i < ids.Count; i++)
            {
                Vector2 at = (Vector2)p.transform.position + (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / ids.Count) * Vector3.right * 3f);
                try
                {
                    if (arcana) LootManager.DropSkill(at, 1, ids[i], 0f, 0f, null, false, false);
                    else LootManager.DropItem(at, 1, ids[i], false, 0f);
                }
                catch (Exception ex) { Plugin.Log.LogWarning("TEST drop " + ids[i] + ": " + ex.Message); }
            }
            IntroUI.Show(arcana ? "The mod's arcana" : "The infusion relics", ids.Count + " dropped around you  ·  test key", new Color(0.95f, 0.8f, 0.45f), null, 2.5f);
            Plugin.Log.LogInfo("TEST dropped " + string.Join(", ", ids.ToArray()));
        }

        static void Gold(int amount)
        {
            if (Player.goldWallet == null) return;
            Player.goldWallet.Deposit(amount);
            IntroUI.Show("+" + amount + " gold", "Test key", new Color(1f, 0.82f, 0.3f), null, 1.5f);
        }

        // v1.1.13 (Alt+8, in a run): one arcana of each element whose signature you've unlocked, dropped as cards around
        // you, each a dual of its own element and a contrasting one for this run, and the signature meter filled.
        // Only signatures you already own are used (the game's save isn't touched); elements without one are listed.
        static readonly ElementType[] PackElements = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Chaos };

        static ElementType Partner(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: return ElementType.Water;
                case ElementType.Water: return ElementType.Fire;
                case ElementType.Earth: return ElementType.Lightning;
                case ElementType.Air: return ElementType.Earth;
                case ElementType.Lightning: return ElementType.Fire;
                default: return ElementType.Air; // Chaos
            }
        }

        static void DualSignaturePack()
        {
            Player p = Elites.Player0;
            if (p == null || p.skillsDict == null) return;
            if (!TomiInfusion.InRun) { IntroUI.Show("Dual signature pack", "Test key  ·  use it during a run", new Color(1f, 0.5f, 0.4f), null, 2.5f); return; }
            List<string> given = new List<string>(), missing = new List<string>();
            int i = 0;
            foreach (ElementType el in PackElements)
            {
                Player.SkillState pick = null;
                foreach (Player.SkillState s in p.skillsDict.Values)
                {
                    if (s == null || s.element != el || !s.isUnlocked || !s.hasSignatureVariant || !s.signatureUnlocked || s.isSignature || s.isBasic || s.isDash) continue;
                    if (pick == null || UnityEngine.Random.value < 0.35f) pick = s;
                }
                if (pick == null) { missing.Add(Infusion.Name(el)); continue; }
                Vector2 at = (Vector2)p.transform.position + (Vector2)(Quaternion.Euler(0f, 0f, i++ * 60f) * Vector3.right * 2.6f);
                try { LootManager.DropSkill(at, 1, pick.skillID, 0f, 0f, null, false, false); } catch (Exception ex) { Plugin.Log.LogWarning("TEST drop " + pick.skillID + ": " + ex.Message); continue; }
                Infusion.RemovePending(pick.skillID); // the drop's own infused roll, if any
                ElementType other = Partner(el);
                Infusion.TestDual(pick.skillID, el, other);
                given.Add(IntroUI.SkillName(pick.skillID) + " (" + Infusion.Name(el) + " / " + Infusion.Name(other) + ")");
            }
            FillSignature();
            Plugin.Log.LogInfo("TEST dual signature pack: " + string.Join(", ", given.ToArray()) + (missing.Count > 0 ? " | no unlocked signature for " + string.Join(", ", missing.ToArray()) : ""));
            IntroUI.Show("Dual signature pack", (given.Count > 0 ? given.Count + " cards around you, signature ready" : "No arcana with an unlocked signature")
                + (missing.Count > 0 ? "  ·  none for " + string.Join(", ", missing.ToArray()) : "") + "  ·  Alt+9 refills the meter", new Color(1f, 0.82f, 0.3f), null, 4.5f);
        }

        // v2.0.0 (Alt+0): every equipped arcana (not signatures) gets every element unlocked and is set to Pure. With
        // the test hotkeys on, nothing of it is saved (test mode): it lasts until the game closes.
        static void PurePack()
        {
            Player p = Elites.Player0;
            if (p == null || p.assignedSkills == null) return;
            List<string> made = new List<string>();
            ElementType[] all = { ElementType.Fire, ElementType.Water, ElementType.Ice, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Chaos };
            foreach (Player.SkillState s in p.assignedSkills)
            {
                if (s == null || string.IsNullOrEmpty(s.skillID)) continue;
                foreach (ElementType el in all) if (Infusion.Name(el) != Infusion.Name(s.element)) InfusionUnlocks.Unlock(s.skillID, el); // v2.2.0: signature included
                InfusionUnlocks.SelectRaw(s.skillID, InfusionUnlocks.PureRaw);
                try { p.AnnounceSkillChanged(s); } catch (Exception) { }
                made.Add(IntroUI.SkillName(s.skillID));
            }
            Plugin.Log.LogInfo("TEST pure pack: " + string.Join(", ", made.ToArray()));
            IntroUI.Show("Pure pack", made.Count + " equipped arcana set Pure  ·  Alt+9 fills the signature meter", Albedo.White, null, 4f);
        }

        // v2.3.5 (Alt+O): the final champion just under its next phase threshold, so one hit starts that phase; after
        // its last phase, 1 HP. (Instakill skips the Alchemist's true form: that phase needs its health seen above 27%
        // after the second phase.) Order: second phase (50%), true form (25%), the Pure Alchemist (10%) / Azoth's
        // Coagula (20%), then the end.
        static void NextPhase()
        {
            RivalMarker mk = null;
            foreach (RivalMarker m in UnityEngine.Object.FindObjectsOfType<RivalMarker>())
            {
                if (m == null || m.Tier != RivalTier.Final) continue;
                Enemy e = m.GetComponent<Enemy>();
                if (e != null && e.health != null && e.health.CurrentHealthValue > 0) { mk = m; break; }
            }
            if (mk == null) { IntroUI.Show("No final champion here", "Alt+3 / Alt+7 / Alt+P jump to a final room first", Color.white, null, 2.5f); return; }
            Enemy boss = mk.GetComponent<Enemy>();
            ChampionPhase cp = boss.GetComponent<ChampionPhase>();
            AlchemistTrueForm tf = boss.GetComponent<AlchemistTrueForm>();
            PhilosopherFight pf = boss.GetComponent<PhilosopherFight>();
            float to; string what;
            if (cp != null && !cp.Shifted) { to = 0.49f; what = "second phase"; }
            else if (mk.Alchemist && tf != null && tf.enabled && AlchemistTrueForm.Earned && !tf.Started) { to = 0.24f; what = "true form"; }
            else if (mk.Alchemist && tf != null && tf.Cycling && Rubedo.FourthPhaseAllowed && !tf.PureStarted) { to = 0.09f; what = "the Pure Alchemist"; }
            else if (mk.Philosopher && pf != null && boss.health.HealthPercentage > 0.21f) { to = 0.19f; what = "Coagula"; }
            else { to = 0f; what = "the end"; }
            try
            {
                int max = Mathf.RoundToInt(boss.health.healthStat.CurrentValue);
                boss.health.CurrentHealthValue = Mathf.Max(1, Mathf.RoundToInt(max * to));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("TEST next phase: " + ex.Message); return; }
            IntroUI.Show("Next: " + what, to > 0f ? "Hit it once to start it" : "1 HP: one hit ends the fight", Color.white, null, 2f);
            Plugin.Log.LogInfo("TEST next phase: " + what + " (" + Mathf.RoundToInt(to * 100f) + "%)");
        }

        // v1.1.13 (Alt+9): the signature (overdrive) meter full, ready to cast.
        static void FillSignature()
        {
            Player p = Elites.Player0;
            if (p == null) return;
            try { p.OverdriveProgress = 100f; } catch (Exception) { }
        }

        static void InfusionPack()
        {
            Player p = Elites.Player0;
            if (p == null || p.assignedSkills == null) return;
            List<string> unlocked = new List<string>();
            foreach (Player.SkillState s in p.assignedSkills)
            {
                if (s == null || string.IsNullOrEmpty(s.skillID) || s.isSignature) continue;
                ElementType el = Infusion.RandomOther(s.skillID);
                InfusionUnlocks.Unlock(s.skillID, el);
                unlocked.Add(IntroUI.SkillName(s.skillID) + " (" + Infusion.Name(el) + ")");
            }
            Infusion.RollShuffled(p);
            Plugin.Log.LogInfo("TEST infusion pack: unlocked " + string.Join(", ", unlocked.ToArray()));
            IntroUI.Show("Infusion test pack", "Unlocked: " + string.Join("  ·  ", unlocked.GetRange(0, Mathf.Min(3, unlocked.Count)).ToArray()) + "  ·  shuffle rolled", new Color(1f, 0.82f, 0.3f), null, 4f);
        }
    }

    // v1.1.1: test mode (hotkeys on): the game's own arcana unlocks are skipped too, picked-up drops and the final
    // boss's Chaos arcana alike, so testing doesn't unlock anything in your save.
    [HarmonyLib.HarmonyPatch(typeof(Player), "HandleSkillUnlock", new[] { typeof(Player.SkillState), typeof(bool) })]
    static class NoTestUnlocksPatch
    {
        static bool Prefix(Player.SkillState __0)
        {
            if (!Plugin.TestMode) return true;
            Plugin.Log.LogInfo("TEST mode: unlock of " + (__0 != null ? __0.skillID : "?") + " not saved");
            return false;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(LootManager), "GetLockedChaosArcana")]
    static class NoTestChaosUnlockPatch
    {
        static bool Prefix(ref string __result)
        {
            if (!Plugin.TestMode) return true;
            __result = string.Empty;
            return false;
        }
    }
}