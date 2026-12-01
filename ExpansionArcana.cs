using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.35: the expansion arcana (EXPANSION_COMPENDIUM.md), first wave: the ideas built from systems this mod already
    // proved (the Council bosses' objects and hidden casts, elite traits, the new bosses' mechanics, infusion). Each is a
    // real player arcana (LegendAPI), cast through AlchemicalArcana.Hit and the game's own effects, with its own unlock.
    // Balance: a standard arcana's worth per cast (about 60-110 total at tier 0, scaled by tier like the others) on an
    // 8-14s cooldown; signatures roughly 1.5x.
    internal static class ExpansionArcana
    {
        // v2.4.37: the first wave plus the second (ExpansionWave2).
        internal static readonly AlchemicalArcanaDef[] Defs = Join(Join(Join(Wave1(), ExpansionWave2.Defs()), ExpansionWave3.Defs()), Join(Join(ExpansionWave4.Defs(), ExpansionWave5.Defs()), ExpansionWave6.Defs())); // v2.4.42: the third wave; v2.4.52: the fourth (transmutation)
        static AlchemicalArcanaDef[] Join(AlchemicalArcanaDef[] a, AlchemicalArcanaDef[] b) { List<AlchemicalArcanaDef> l = new List<AlchemicalArcanaDef>(a); l.AddRange(b); return l.ToArray(); }

        static AlchemicalArcanaDef[] Wave1() { return new AlchemicalArcanaDef[]
        {
            // Fire
            D("XFireCyclone", "Fire Cyclone", ElementType.Fire, typeof(XFireCycloneState), 14f, "SummonTornado", "Fire",
                () => AlchemicalArcana.Beaten("FireBoss") && AlchemicalArcana.Beaten("AirBoss") && PactModifiers.Best >= 9, "Beat Zeal and Shu changed  ·  Pact 9", 9,
                "A fire vortex that drifts to enemies, pulls them in, trails flame and spits embers, then bursts.", "Lasts longer, bigger, a bigger burst."),
            D("XKindlingSeal", "Kindling Seal", ElementType.Fire, typeof(XKindlingSealState), 10f, "UseFlameTrap", null,
                () => ExpansionProgress.Get("elite.Volatile") >= 10, "Slay 10 Volatile elites", 0,
                "Marks enemies near your aim for 8s. A marked enemy that dies explodes and marks those around it.", "Marks every enemy around you."),
            D("XVacuumBurst", "Vacuum Burst", ElementType.Fire, typeof(XVacuumBurstState), 10f, "UseVacuumFlame", null,
                () => AlchemicalArcana.Beaten("FireBoss") && PactModifiers.Best >= 11, "Beat Zeal changed  ·  Pact 11", 11,
                "Zeal's Vacuum Explosion: a point that sucks enemies in, then detonates.", "A bigger implosion."),
            D("XCalcination", "Calcination", ElementType.Fire, typeof(XCalcinationState), 14f, "UseFireWard", null,
                () => ExpansionProgress.Versions(ElementType.Fire) >= 3, "Unlock 3 Fire versions at Tomix", 0,
                "For 6s every attack you land can burn, and your Fire attacks deal 12% more.", "Lasts 10s."),
            // Water / Ice
            D("XUndertow", "Undertow", ElementType.Water, typeof(XUndertowState), 9f, "UseWhirlpool", null,
                () => League.RankIndex >= 2, "Reach League rank Duelist", 0,
                "A line of crashing water that drags the enemies it hits back toward you.", "Two lines, fanned out."),
            D("XCongelation", "Congelation", ElementType.Water, typeof(XCongelationState), 14f, "UseAquaCooling", null,
                () => ExpansionProgress.Versions(ElementType.Water) + ExpansionProgress.Versions(ElementType.Ice) >= 3, "Unlock 3 Water or Ice versions at Tomix", 0,
                "For 5s your slows become freezes.", "Lasts 8s."),
            // Earth
            D("XGolemSlam", "Golem Slam", ElementType.Earth, typeof(XGolemSlamState), 8f, "UseShatterStone", null,
                () => ExpansionProgress.Get("bestiary.GolemGauntlet") >= 1, "Win the Golem Gauntlet", 0,
                "A heavy ground slam that staggers enemies.", "Three slams walking forward."),
            D("XCoagulation", "Coagulation", ElementType.Earth, typeof(XCoagulationState), 12f, "UseEarthWard", null,
                () => ExpansionProgress.Get("elite.Anchored") >= 10, "Slay 10 Anchored elites", 0,
                "Petrifies enemies near your aim: stunned and taking 30% more damage for 1.6s, then they crack.", "A wider circle; they shatter into stones."),
            D("XAtlasLeap", "Atlas' Leap", ElementType.Earth, typeof(XAtlasLeapState), 11f, "UseHeroicLeap", "Earth",
                () => Progress.GetBool("ghost.EarthBoss") && PactModifiers.Best >= 13, "Beat the Earth Master Purified  ·  Pact 13", 13,
                "Leap to an enemy and slam down, raising a ring of stone bursts.", "A second, wider ring."),
            // Air
            D("XPressureWave", "Pressure Wave", ElementType.Air, typeof(XPressureWaveState), 10f, "UseSonicBoom", null,
                () => AlchemicalArcana.Beaten("AirBoss") && PactModifiers.Best >= 15, "Beat Shu changed  ·  Pact 15", 15,
                "Shu's Pressure Wave, from you.", "A bigger wave."),
            D("XSlipstream", "Slipstream", ElementType.Air, typeof(XSlipstreamState), 13f, "UseAirTrail", null,
                () => League.RankIndex >= 3, "Reach League rank Champion", 0,
                "A wind lane for 5s: you're faster inside it, enemies inside are slowed and buffeted.", "Lasts 8s."),
            D("XWanderingSpirits", "Wandering Spirits", ElementType.Air, typeof(XWanderingSpiritsState), 9f, "UseWindMinion", null,
                () => ExpansionProgress.Get("elite.Haunting") >= 10, "Slay 10 Haunting elites", 0,
                "Three wind spirits drift through walls to enemies and burst.", "Five spirits."),
            // Lightning
            D("XOvercharge", "Overcharge", ElementType.Lightning, typeof(XOverchargeState), 12f, "UseElectricAura", null,
                () => ExpansionProgress.Get("elite.Overcharged") >= 10, "Slay 10 Overcharged elites", 0,
                "Your next 3 hits deal 80% more and arc to a nearby enemy.", "5 hits."),
            D("XTeleStrike", "Tele Strike", ElementType.Lightning, typeof(XTeleStrikeState), 12f, "UseLightningXStrike", "Thunder",
                () => Progress.GetBool("ghost.LightningBoss") && PactModifiers.Best >= 18, "Beat the twins Purified  ·  Pact 18", 18,
                "Blink between up to 4 enemies, striking each with lightning, then blink back.", "Up to 6 enemies."),
            D("XSkyJavelin", "Sky Javelin", ElementType.Lightning, typeof(XSkyJavelinState), 9f, "UseShockSpear", null,
                () => AlchemicalArcana.Beaten("LightningBoss") && PactModifiers.Best >= 16, "Beat the twins changed  ·  Pact 16", 16,
                "A javelin of lightning crashes down on your target.", "Three javelins on the nearest enemies."),
            // Chaos
            D("XSurasAegis", "Sura's Aegis", ElementType.Chaos, typeof(XSurasAegisState), 15f, "UseChaosWard", null,
                () => AlchemicalArcana.SuraBeatenAt(8), "Beat Sura  ·  Pact 8", 0,
                "Sura's chaos spirit shields you for 6s (30% of your max health), then shatters, blasting enemies around you.", "45% of your max health for 9s."),
            D("XShadesPools", "Shade's Pools", ElementType.Chaos, typeof(XShadesPoolsState), 12f, "UseChaosStasis", null,
                () => ExpansionProgress.Get("shade.wins") >= 1, "Beat the Shade", 0,
                "The Shade's pools open under the nearest enemies for 5s: they drain them and heal you a little.", "Five pools for 7s."),
            D("XCitrine", "Citrine Absorption", ElementType.Chaos, typeof(XCitrineState), 13f, "UseChaosNullifier", "Radiant",
                () => ExpansionProgress.Get("citrinitas.wins") >= 1, "Beat Citrinitas", 0,
                "For 3s enemy projectiles near you are absorbed; then golden orbs strike enemies, more for each absorbed.", "Absorbs for 5s; stronger orbs."),
            D("XRebisTether", "Rebis Tether", ElementType.Chaos, typeof(XRebisTetherState), 11f, "UseChaosMirror", null,
                () => ExpansionProgress.Get("rebis.wins") >= 1, "Beat the Rebis", 0,
                "Links two enemies for 6s: half of what you deal to one hits the other.", "Links three."),
            // Alchemical
            D("XTransmutation", "Transmutation Circle", ElementType.Chaos, typeof(XTransmutationState), 14f, "UseCircleBurner", "Pure",
                () => ExpansionProgress.Versions(null) >= 10, "Unlock 10 versions at Tomix", 0,
                "A circle for 6s: while you stand in it, your arcana take the element of the last enemy you hit.", "A wider circle for 10s."),
            D("XElementTheft", "Element Theft", ElementType.Chaos, typeof(XElementTheftState), 11f, "UseVoidShift", null,
                () => ExpansionProgress.Get("trials.cleared") >= 3, "Clear 3 infusion trials", 0,
                "Strikes the nearest elemental enemy and steals its element: your arcana are that element for 5s.", "8s, and every elemental enemy near you is struck."),
            D("XGreatWork", "Great Work", ElementType.Chaos, typeof(XGreatWorkState), 12f, "UseBabylonScales", "Rubedo",
                () => Philosopher.Defeated, "Beat Azoth", 0,
                "Every element you've unlocked a version of bursts around you in turn.", "Two rings, then a crimson blast."),
        }; }

        internal static AlchemicalArcanaDef D(string id, string name, ElementType el, Type state, float cd, string card, string ramp, Func<bool> unlock, string how, int pact, string desc, string sig)
        {
            Func<bool> u = unlock;
            return new AlchemicalArcanaDef
            {
                ID = "AlchemicalX" + id.Substring(1), Name = name, Element = el, State = state, Cooldown = cd, Card = card, CardRamp = ramp, PactLevel = pact,
                Unlock = () => { try { return u() || TestKeys.AllRobes; } catch (Exception) { return false; } }, How = how, Desc = desc, Signature = sig,
            };
        }
    }

    // ---------- progress for the unlocks ----------
    internal static class ExpansionProgress
    {
        internal static int Get(string key) { return Progress.GetInt(key); }

        internal static void Count(string key)
        {
            try
            {
                List<AlchemicalArcanaDef> before = AlchemicalUnlocks.Locked();
                Progress.AddInt(key, 1);
                AlchemicalUnlocks.Announce(before, "A new arcana answers you");
            }
            catch (Exception) { }
        }

        // Unlocked infused versions at Tomix (of one element, or all of them with null).
        internal static int Versions(ElementType? el)
        {
            int n = 0;
            try
            {
                foreach (string id in InfusionUnlocks.UnlockedIds)
                {
                    List<ElementType> vs = InfusionUnlocks.Versions(id);
                    if (vs == null) continue;
                    foreach (ElementType v in vs) if (!el.HasValue || v == el.Value) n++;
                }
            }
            catch (Exception) { }
            return n;
        }
    }

    // ---------- the states ----------
    internal abstract class XState : AlchemicalState
    {
        protected XState(string id, FSM fsm, Player p) : base(id, fsm, p) { }
        protected override void Cast(Player p, bool sig) { X.Cast(skillID, p, sig, inputVector); }
    }
    internal class XFireCycloneState : XState { public XFireCycloneState(FSM f, Player p) : base("AlchemicalXFireCyclone", f, p) { } }
    internal class XKindlingSealState : XState { public XKindlingSealState(FSM f, Player p) : base("AlchemicalXKindlingSeal", f, p) { } }
    internal class XVacuumBurstState : XState { public XVacuumBurstState(FSM f, Player p) : base("AlchemicalXVacuumBurst", f, p) { } }
    internal class XCalcinationState : XState { public XCalcinationState(FSM f, Player p) : base("AlchemicalXCalcination", f, p) { } }
    internal class XUndertowState : XState { public XUndertowState(FSM f, Player p) : base("AlchemicalXUndertow", f, p) { } }
    internal class XCongelationState : XState { public XCongelationState(FSM f, Player p) : base("AlchemicalXCongelation", f, p) { } }
    internal class XGolemSlamState : XState { public XGolemSlamState(FSM f, Player p) : base("AlchemicalXGolemSlam", f, p) { } }
    internal class XCoagulationState : XState { public XCoagulationState(FSM f, Player p) : base("AlchemicalXCoagulation", f, p) { } }
    internal class XAtlasLeapState : XState { public XAtlasLeapState(FSM f, Player p) : base("AlchemicalXAtlasLeap", f, p) { } }
    internal class XPressureWaveState : XState { public XPressureWaveState(FSM f, Player p) : base("AlchemicalXPressureWave", f, p) { } }
    internal class XSlipstreamState : XState { public XSlipstreamState(FSM f, Player p) : base("AlchemicalXSlipstream", f, p) { } }
    internal class XWanderingSpiritsState : XState { public XWanderingSpiritsState(FSM f, Player p) : base("AlchemicalXWanderingSpirits", f, p) { } }
    internal class XOverchargeState : XState { public XOverchargeState(FSM f, Player p) : base("AlchemicalXOvercharge", f, p) { } }
    internal class XTeleStrikeState : XState { public XTeleStrikeState(FSM f, Player p) : base("AlchemicalXTeleStrike", f, p) { } }
    internal class XSkyJavelinState : XState { public XSkyJavelinState(FSM f, Player p) : base("AlchemicalXSkyJavelin", f, p) { } }
    internal class XSurasAegisState : XState { public XSurasAegisState(FSM f, Player p) : base("AlchemicalXSurasAegis", f, p) { } }
    internal class XShadesPoolsState : XState { public XShadesPoolsState(FSM f, Player p) : base("AlchemicalXShadesPools", f, p) { } }
    internal class XCitrineState : XState { public XCitrineState(FSM f, Player p) : base("AlchemicalXCitrine", f, p) { } }
    internal class XRebisTetherState : XState { public XRebisTetherState(FSM f, Player p) : base("AlchemicalXRebisTether", f, p) { } }
    internal class XTransmutationState : XState { public XTransmutationState(FSM f, Player p) : base("AlchemicalXTransmutation", f, p) { } }
    internal class XElementTheftState : XState { public XElementTheftState(FSM f, Player p) : base("AlchemicalXElementTheft", f, p) { } }
    internal class XGreatWorkState : XState { public XGreatWorkState(FSM f, Player p) : base("AlchemicalXGreatWork", f, p) { } }

    // ---------- the casts ----------
    internal static class X
    {
        internal static void Cast(string id, Player p, bool sig, Vector2 input)
        {
            if (p == null) return;
            Vector2 dir = Dir(p, input);
            if (sig) Flourish(id, p); // v2.4.43
            switch (id)            {
                case "AlchemicalXFireCyclone": p.StartCoroutine(Cyclone(p, id, sig, dir)); break;
                case "AlchemicalXKindlingSeal": Seal(p, id, sig); break;
                case "AlchemicalXVacuumBurst": CouncilEcho.Cast("FireBoss", p, "VacuumExplosion", id, sig ? "Big:1.5" : null); break;
                case "AlchemicalXCalcination": Stance.Calcination = Time.time + (sig ? 10f : 6f); p.StartCoroutine(Aura(p, () => Time.time < Stance.Calcination, new Color(1f, 0.55f, 0.15f))); break;
                case "AlchemicalXUndertow": p.StartCoroutine(Undertow(p, id, sig, dir)); break;
                case "AlchemicalXCongelation": Stance.Congelation = Time.time + (sig ? 8f : 5f); p.StartCoroutine(Aura(p, () => Time.time < Stance.Congelation, new[] { "SnowEmitter", "IcicleBreakEffect" })); break;
                case "AlchemicalXGolemSlam": p.StartCoroutine(Golem(p, id, sig, dir)); break;
                case "AlchemicalXCoagulation": Coagulate(p, id, sig); break;
                case "AlchemicalXAtlasLeap": p.StartCoroutine(Leap(p, id, sig, dir)); break;
                case "AlchemicalXPressureWave": CouncilEcho.Cast("AirBoss", p, "PressureWave", id, sig ? "Big:1.5" : null); break;
                case "AlchemicalXSlipstream": p.StartCoroutine(Slipstream(p, id, sig, dir)); break;
                case "AlchemicalXWanderingSpirits": Spirits(p, id, sig); break;
                case "AlchemicalXOvercharge": Stance.Charges = sig ? 5 : 3; p.StartCoroutine(Aura(p, () => Stance.Charges > 0, new[] { "LightningAuraEffect", "GenericSparkEmitter", "LightningChargeEffect" })); break;
                case "AlchemicalXTeleStrike": p.StartCoroutine(Tele(p, id, sig)); break;
                case "AlchemicalXSkyJavelin": p.StartCoroutine(Javelin(p, id, sig, dir)); break;
                case "AlchemicalXSurasAegis": Aegis.Raise(p, id, sig); break;
                case "AlchemicalXShadesPools": p.StartCoroutine(Pools(p, id, sig)); break;
                case "AlchemicalXCitrine": p.StartCoroutine(Citrine(p, id, sig)); break;
                case "AlchemicalXRebisTether": Tether(p, id, sig, dir); break;
                case "AlchemicalXTransmutation": p.StartCoroutine(Circle(p, id, sig)); break;
                case "AlchemicalXElementTheft": Theft(p, id, sig); break;
                case "AlchemicalXGreatWork": p.StartCoroutine(GreatWork(p, id, sig)); break;
                default: X2.Cast(id, p, sig, dir); break; // v2.4.37: the second wave
            }
        }

        // ---------- helpers ----------
        internal static int S(int dmg) { return AlchemicalArcana.Scaled(dmg); }
        // v2.4.36: an "explosion" hit shows its element's own game effect (flame geyser, water burst, rock forming, wind burst,
        // lightning hit, chaos geyser...), not the recoloured explosion.
        internal static void Hit(Player p, string id, Vector2 at, float r, int dmg, ElementType el, float status, AlchemicalArcana.Fx fx)
        {
            if (fx == AlchemicalArcana.Fx.Explosion) { AlchemicalArcana.Hit(p, id, at, r, dmg, el, status, AlchemicalArcana.Fx.None); Effect(el, at); }
            else AlchemicalArcana.Hit(p, id, at, r, dmg, el, status, fx);
        }

        static readonly Dictionary<ElementType, string[]> fxByElement = new Dictionary<ElementType, string[]>
        {
            { ElementType.Fire, new[] { "FlameGeiser", "FloorFlameBurstEffect" } },
            { ElementType.Water, new[] { "WaterExplosion", "WaterRingEffect" } },
            { ElementType.Ice, new[] { "IceFloorBurst", "IcicleBreakEffect" } },
            { ElementType.Earth, new[] { "RockFormEffect", "FloorCraterMed" } },
            { ElementType.Air, new[] { "WindBurstEffect", "SpinningAirBurst" } },
            { ElementType.Lightning, new[] { "LightningHitEffectLarge", "GenericSparkEmitter" } },
            { ElementType.Chaos, new[] { "ChaosGeiser", "ChaosLightningBurst" } },
        };

        internal static void Effect(ElementType el, Vector2 at)
        {
            string[] names;
            if (!fxByElement.TryGetValue(el, out names)) { Emit("SparkleEffect", at, new Color(1f, 0.85f, 0.35f)); Emit("GlassCircleBreakEffect", at, new Color(1f, 0.85f, 0.35f)); return; }
            foreach (string n in names) Emit(n, at, null);
        }

        // One of the game's pooled effects, in its own colours (or tinted).
        internal static void Emit(string name, Vector2 at, Color? tint)
        {
            try
            {
                ParticleEffect fx = PoolManager.GetPoolItem<ParticleEffect>(name);
                if (fx == null) return;
                ParticleSystemOverride o = new ParticleSystemOverride();
                if (tint.HasValue) o.startColor = (Color32)tint.Value;
                InfusionAccents.Playing = true;
                try { fx.Emit(null, (Vector3)at, o, null, 0f, null, null); }
                finally { InfusionAccents.Playing = false; }
            }
            catch (Exception) { }
        }

        internal static bool Alive(Enemy e) { return e != null && e.gameObject.activeInHierarchy && e.health != null && e.health.CurrentHealthValue > 0 && e.GetComponent<FriendlyCouncil>() == null; }

        internal static List<Enemy> Around(Vector2 at, float r)
        {
            List<Enemy> l = new List<Enemy>();
            if (GameController.enemies == null) return l;
            foreach (GameObject go in GameController.enemies.ToArray())
            {
                if (go == null) continue;
                Enemy e = go.GetComponent<Enemy>();
                if (Alive(e) && Vector2.Distance(e.transform.position, at) <= r) l.Add(e);
            }
            l.Sort((a, b) => Vector2.Distance(a.transform.position, at).CompareTo(Vector2.Distance(b.transform.position, at)));
            return l;
        }

        internal static Enemy Nearest(Vector2 at, float r) { List<Enemy> l = Around(at, r); return l.Count > 0 ? l[0] : null; }

        internal static Vector2 Dir(Player p, Vector2 input)
        {
            if (input.sqrMagnitude > 0.01f) return input.normalized;
            Enemy e = Nearest(p.transform.position, 12f);
            if (e != null) { Vector2 d = (Vector2)(e.transform.position - p.transform.position); if (d.sqrMagnitude > 0.01f) return d.normalized; }
            return p.spriteRenderer != null && p.spriteRenderer.flipX ? Vector2.left : Vector2.right;
        }

        internal static Vector2 AimPoint(Player p, Vector2 dir, float range)
        {
            Enemy e = Nearest(p.transform.position, range);
            return e != null ? (Vector2)e.transform.position : (Vector2)p.transform.position + dir * Mathf.Min(3f, range);
        }

        internal static Vector2 Walled(Vector2 from, Vector2 to)
        {
            try { return Globals.GetLinecastVector(from, to, ChaosCollisions.layerAllWallAndObst); } catch (Exception) { return to; }
        }

        internal static void Stagger(Enemy e)
        {
            try
            {
                if (!Alive(e) || e is Boss || e.fsm == null || !e.fsm.HasState("Hurt")) return;
                string cur = e.fsm.currentStateName ?? "";
                if (cur.Contains("Dead") || cur.Contains("Frozen") || cur.StartsWith("WolArcanos")) return;
                e.fsm.ChangeState("Hurt", true);
            }
            catch (Exception) { }
        }

        internal static void Shake(float a) { try { CameraController.ShakeCamera(a, true); } catch (Exception) { } }

        internal static void Warn(Vector2 at, float r, float delay, Color c)
        {
            try { CastingCirclePool.Spawn("Draw", (Vector3)at, false, null, false, true, delay, r * 2f, r * 2f, (Color?)c, 0f); } catch (Exception) { }
        }

        internal static void Wind(Vector2 at)
        {
            try
            {
                ParticleEffect fx = PoolManager.GetPoolItem<ParticleEffect>("WindBallSmallEffect");
                if (fx != null) fx.Emit(null, (Vector3)at, new ParticleSystemOverride { startColor = (Color32)new Color(0.85f, 1f, 0.9f, 0.9f) }, null, 0f, null, null);
            }
            catch (Exception) { }
        }

        static IEnumerator Aura(Player p, Func<bool> on, Color c)
        {
            while (p != null && on()) { AlchemicalFx.Burst((Vector2)p.transform.position + UnityEngine.Random.insideUnitCircle * 0.5f, c); yield return new WaitForSeconds(0.45f); }
        }

        // v2.4.36: an aura of the game's own effects (lightning sparks, snow...).
        internal static IEnumerator Aura(Player p, Func<bool> on, string[] effects)
        {
            int i = 0;
            while (p != null && on()) { Emit(effects[i++ % effects.Length], (Vector2)p.transform.position + UnityEngine.Random.insideUnitCircle * 0.4f, null); yield return new WaitForSeconds(0.35f); }
        }

        // v2.4.43: a signature is a super move: every expansion signature opens with a burst in its element (a circle
        // traced at your feet, three waves of arcs, a fountain of sparks, a shake), before the move itself.
        static void Flourish(string id, Player p)
        {
            try
            {
                AlchemicalArcanaDef d = AlchemicalArcana.Def(id);
                AlchemyPalette pal = d == null || d.Alchemy ? AlchemyArt.Main : d.Element == ElementType.Fire ? AlchemyArt.Flame : AlchemyArt.Of(d.Element);
                Vector2 at = p.transform.position;
                AlchemyArt.Clap(at, pal);
                AlchemyArt.Circle(AlchemyArt.Design.Hexad, at, 2.2f, 0.75f, pal, null, null, 8f);
                AlchemyArt.Nova(at, 2.4f, pal);
                AlchemyArt.Motes(at, 16, pal, 0.6f, 2.4f);
                Shake(0.35f);
            }
            catch (Exception) { }
        }

        // ---------- Fire ----------
        static IEnumerator Cyclone(Player p, string id, bool sig, Vector2 dir)
        {
            float life = sig ? 9f : 6f, scale = sig ? 1.3f : 1f;
            Vector2 at = Walled(p.transform.position, (Vector2)p.transform.position + dir * 2.5f);
            AirBossVortex v = null;
            try
            {
                GameObject prefab = AirBossVortex.Prefab;
                if (prefab != null) v = Globals.ChaosInst<AirBossVortex>(prefab, null, (Vector3)at, null);
                if (v != null)
                {
                    v.gameObject.AddComponent<PlayerVortex>(); // its pull never takes you (CouncilEchoNoPullPatch)
                    Traverse t = Traverse.Create(v);
                    t.Field("skillCategory").SetValue("Player"); t.Field("skillID").SetValue(id); t.Field("skillLevel").SetValue(1);
                    t.Field("initialGravityForce").SetValue(2f);
                    v.transform.localScale = v.transform.localScale * scale;
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("X cyclone: " + ex.Message); }
            if (v == null) yield break;
            yield return null; yield return null; // its Start: its hitbox and pull
            if (v == null) yield break;
            try
            {
                foreach (Attack a in v.GetComponentsInChildren<Attack>(true)) if (a != null && a.atkInfo != null) a.atkInfo.damage = S(4);
                CouncilCorruption.RecolorTree(v.gameObject, "Fire", null);
            }
            catch (Exception) { }
            AlchemyArt.Loop(AlchemyArt.TornadoFrames(AlchemyArt.Flame), v.transform, new Vector2(0f, -0.45f), life + 0.1f, 0.06f, sig ? 2 : 1, 3); // v2.4.43: a pixel fire tornado spinning on it
            Wave trail = CouncilPorts.FireTrailOn(v.transform, sig ? 30 : 20, life / (sig ? 30f : 20f));
            float end = Time.time + life, nextEmber = Time.time + 0.6f;
            while (v != null && p != null && Time.time < end)
            {
                Vector2 pos = v.transform.position;
                Enemy e = Nearest(pos, 10f);
                if (e != null) v.transform.position = (Vector3)Walled(pos, Vector2.MoveTowards(pos, e.transform.position, 2.2f * Time.deltaTime));
                if (Time.time >= nextEmber)
                {
                    nextEmber = Time.time + 0.9f;
                    Enemy t2 = Nearest(pos, 6f);
                    if (t2 != null) { AlchemicalFx.Burst(pos, new Color(1f, 0.5f, 0.1f)); Hit(p, id, t2.transform.position, 1.2f, S(10), ElementType.Fire, 0.3f, AlchemicalArcana.Fx.Explosion); }
                }
                yield return null;
            }
            if (v != null)
            {
                Vector2 pos = v.transform.position;
                CouncilSignatures.Boom(pos, 2.2f * scale);
                if (p != null) Hit(p, id, pos, 2.6f * scale, S(sig ? 38 : 28), ElementType.Fire, 0.5f, AlchemicalArcana.Fx.Accent);
                Shake(0.6f);
                UnityEngine.Object.Destroy(v.gameObject);
            }
            if (trail != null) UnityEngine.Object.Destroy(trail.gameObject, 1.5f);
        }

        static void Seal(Player p, string id, bool sig)
        {
            List<Enemy> targets = sig ? Around(p.transform.position, 12f) : Around(AimPoint(p, Dir(p, Vector2.zero), 9f), 5f);
            foreach (Enemy e in targets) SealMark.Put(e, p, id, 8f, 0);
            AlchemicalFx.Burst(p.transform.position, new Color(1f, 0.5f, 0.1f));
        }

        // ---------- Water / Ice ----------
        static IEnumerator Undertow(Player p, string id, bool sig, Vector2 dir)
        {
            List<Vector2> dirs = sig ? new List<Vector2> { ArcanaCaster.Rotate(dir, 18f), ArcanaCaster.Rotate(dir, -18f) } : new List<Vector2> { dir };
            HashSet<Enemy> caught = new HashSet<Enemy>();
            Vector2 from = p.transform.position;
            for (int i = 1; i <= 5; i++)
            {
                foreach (Vector2 d in dirs)
                {
                    Vector2 at = Walled(from, from + d * (1.4f * i));
                    Hit(p, id, at, 1.4f, S(12), ElementType.Water, 0.4f, AlchemicalArcana.Fx.Explosion);
                    foreach (Enemy e in Around(at, 1.5f)) caught.Add(e);
                }
                yield return new WaitForSeconds(0.06f);
            }
            float end = Time.time + 0.8f;
            while (p != null && Time.time < end)
            {
                Vector2 to = p.transform.position;
                foreach (Enemy e in caught)
                {
                    if (!Alive(e) || e is Boss) continue;
                    Vector2 pos = e.transform.position;
                    if (Vector2.Distance(pos, to) < 1.5f) continue;
                    Vector2 next = Walled(pos, Vector2.MoveTowards(pos, to, 7f * Time.deltaTime));
                    e.transform.position = new Vector3(next.x, next.y, e.transform.position.z);
                }
                yield return null;
            }
        }

        // ---------- Earth ----------
        static IEnumerator Golem(Player p, string id, bool sig, Vector2 dir)
        {
            int n = sig ? 3 : 1;
            Vector2 at = sig ? (Vector2)p.transform.position + dir * 1.8f : AimPoint(p, dir, 4.5f);
            for (int i = 0; i < n; i++)
            {
                if (p == null) yield break;
                Vector2 spot = Walled(p.transform.position, at + dir * (2.2f * i));
                CouncilSignatures.Boom(spot, 1.8f);
                Hit(p, id, spot, 2.6f, S(sig ? 32 : 42), ElementType.Earth, 0.35f, AlchemicalArcana.Fx.Accent);
                foreach (Enemy e in Around(spot, 2.8f)) Stagger(e);
                Shake(0.8f);
                yield return new WaitForSeconds(0.28f);
            }
        }

        static void Coagulate(Player p, string id, bool sig)
        {
            float r = sig ? 4.5f : 3f;
            Vector2 at = AimPoint(p, Dir(p, Vector2.zero), 8f);
            Warn(at, r, 0.2f, new Color(0.7f, 0.65f, 0.55f));
            foreach (Enemy e in Around(at, r)) Petrified.Put(e, p, id, 1.6f, sig);
        }

        internal static IEnumerator Leap(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = p.transform.position;
            Enemy e = Nearest(from, 9f);
            Vector2 target = e != null ? (Vector2)e.transform.position : from + dir * 5f;
            Vector2 land = Walled(from, target - (target - from).normalized * 0.8f);
            // v2.4.36: a real jump: the player's own jump arc (throwScript, as Flame Leap / Thunder Drop use it), in the
            // ground-slam pose, drawn above everything, safe over pits, untouchable while airborne.
            const float flight = 0.5f;
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(flight + 0.3f, false); } catch (Exception) { }
            ThrownItem ts = p.throwScript;
            string layer = null;
            bool jumped = false, oldCalc = false; float oldTime = 0f, oldHeight = 0f, oldFall = 0f;
            try { if (p.spriteRenderer != null) { layer = p.spriteRenderer.sortingLayerName; p.spriteRenderer.sortingLayerName = "UI"; } } catch (Exception) { }
            try { p.TogglePreventFallCollider(true); } catch (Exception) { }
            if (ts != null)
            {
                try
                {
                    oldCalc = ts.useCalculatedValues; oldTime = ts.baseFlightTime; oldHeight = ts.throwHeight; oldFall = ts.isFallingThreshold;
                    ts.useCalculatedValues = false; ts.baseFlightTime = flight; ts.throwHeight = 3.2f; ts.isFallingThreshold = 0.6f;
                    try { string slam = Traverse.Create(p).Property("GSlamAnimStr").GetValue<string>(); if (!string.IsNullOrEmpty(slam)) Chaos.AnimatorExtensions.AnimationExtension.PlayDirectional(p.anim, slam, -1, 0f); } catch (Exception) { }
                    ts.ThrowToTargetVector(land);
                    jumped = true;
                }
                catch (Exception ex) { Plugin.Log.LogWarning("X leap: " + ex.Message); }
            }
            if (jumped) yield return new WaitForSeconds(flight + 0.05f);
            else
            {
                float t0 = Time.time;
                while (p != null && Time.time - t0 < 0.35f) { p.transform.position = Vector2.Lerp(from, land, (Time.time - t0) / 0.35f); yield return null; }
                if (p != null) p.transform.position = land;
            }
            if (ts != null) try { ts.useCalculatedValues = oldCalc; ts.baseFlightTime = oldTime; ts.throwHeight = oldHeight; ts.isFallingThreshold = oldFall; } catch (Exception) { }
            if (p == null) yield break;
            try { if (layer != null && p.spriteRenderer != null) p.spriteRenderer.sortingLayerName = layer; } catch (Exception) { }
            try { p.TogglePreventFallCollider(false); } catch (Exception) { }
            land = p.transform.position;
            Emit("FloorCraterLarge", land, null); Emit("RockFormEffect", land, null); Emit("EarthWaveEffect", land, null);
            if (id == null) yield break; // v2.4.37: just the jump (Heel Drop lands its own way)
            Hit(p, id, land, 2.2f, S(30), ElementType.Earth, 0.5f, AlchemicalArcana.Fx.None);
            foreach (Enemy near in Around(land, 2.4f)) Stagger(near);
            Shake(1f);
            int rings = sig ? 2 : 1;
            for (int r = 0; r < rings; r++)
            {
                float dist = r == 0 ? 2.6f : 4.2f;
                for (int i = 0; i < 8; i++)
                {
                    if (p == null) yield break;
                    Hit(p, id, land + ArcanaCaster.Rotate(Vector2.right * dist, i * 45f + r * 22.5f), 1.3f, S(12), ElementType.Earth, 0.35f, AlchemicalArcana.Fx.Explosion);
                    yield return new WaitForSeconds(0.03f);
                }
                yield return new WaitForSeconds(0.2f);
            }
        }

        // ---------- Air ----------
        static IEnumerator Slipstream(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 a = p.transform.position, b = Walled(a, a + dir * 9f);
            float end = Time.time + (sig ? 8f : 5f), nextTick = 0f, nextFx = 0f;
            NumVarStatMod fast = new NumVarStatMod("HB_XSlipstream", 1.35f, 10, VarStatModType.Multiplicative, false);
            NumVarStatMod slow = new NumVarStatMod("HB_XSlipSlow", 0.6f, 10, VarStatModType.Multiplicative, false);
            bool playerFast = false;
            Dictionary<Enemy, bool> slowed = new Dictionary<Enemy, bool>();
            while (p != null && Time.time < end)
            {
                bool inside = Lane(a, b, p.transform.position) < 1.6f;
                if (inside != playerFast && p.movement != null) { try { if (inside && !playerFast) p.movement.moveSpeedStat.AddMod(fast); else p.movement.moveSpeedStat.Modify(fast, inside); } catch (Exception) { } playerFast = inside; }
                foreach (Enemy e in Around((a + b) * 0.5f, Vector2.Distance(a, b) * 0.5f + 2f))
                {
                    bool inLane = Lane(a, b, e.transform.position) < 1.6f;
                    bool was; slowed.TryGetValue(e, out was);
                    if (inLane != was && e.movement != null) { try { if (inLane) e.movement.moveSpeedStat.AddMod(slow); else e.movement.moveSpeedStat.Modify(slow, false); } catch (Exception) { } slowed[e] = inLane; }
                    if (inLane && Time.time >= nextTick) Hit(p, id, e.transform.position, 0.8f, S(4), ElementType.Air, 0.25f, AlchemicalArcana.Fx.None);
                }
                if (Time.time >= nextTick) nextTick = Time.time + 0.5f;
                if (Time.time >= nextFx) { nextFx = Time.time + 0.12f; Wind(Vector2.Lerp(a, b, UnityEngine.Random.value) + UnityEngine.Random.insideUnitCircle * 0.8f); }
                yield return null;
            }
            try { if (playerFast && p != null && p.movement != null) p.movement.moveSpeedStat.Modify(fast, false); } catch (Exception) { }
            foreach (KeyValuePair<Enemy, bool> kv in slowed) if (kv.Value && kv.Key != null && kv.Key.movement != null) try { kv.Key.movement.moveSpeedStat.Modify(slow, false); } catch (Exception) { }
        }

        static float Lane(Vector2 a, Vector2 b, Vector2 x)
        {
            Vector2 ab = b - a; float len = ab.sqrMagnitude;
            if (len < 0.001f) return Vector2.Distance(a, x);
            float t = Mathf.Clamp01(Vector2.Dot(x - a, ab) / len);
            return Vector2.Distance(a + ab * t, x);
        }

        static void Spirits(Player p, string id, bool sig)
        {
            int n = sig ? 5 : 3;
            List<Enemy> targets = Around(p.transform.position, 14f);
            for (int i = 0; i < n; i++) p.StartCoroutine(Spirit(p, id, targets.Count > 0 ? targets[i % targets.Count] : null, ArcanaCaster.Rotate(Vector2.up, i * 360f / n)));
        }

        static IEnumerator Spirit(Player p, string id, Enemy target, Vector2 off)
        {
            Vector2 pos = (Vector2)p.transform.position + off * 0.8f;
            float end = Time.time + 5f, nextFx = 0f;
            while (p != null && Time.time < end)
            {
                if (!Alive(target)) target = Nearest(pos, 14f);
                Vector2 to = target != null ? (Vector2)target.transform.position : pos + off;
                pos = Vector2.MoveTowards(pos, to, 5f * Time.deltaTime); // through walls, like the Haunting elite's ghost
                if (Time.time >= nextFx) { nextFx = Time.time + 0.06f; Wind(pos); }
                if (target != null && Vector2.Distance(pos, to) < 0.6f) break;
                yield return null;
            }
            if (p != null) Hit(p, id, pos, 1.6f, S(22), ElementType.Air, 0.4f, AlchemicalArcana.Fx.Explosion);
        }

        // ---------- Lightning ----------
        static IEnumerator Tele(Player p, string id, bool sig)
        {
            Vector2 home = p.transform.position;
            List<Enemy> targets = Around(home, 11f);
            int n = Mathf.Min(targets.Count, sig ? 6 : 4);
            if (n == 0) yield break;
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(0.18f * n + 0.4f, false); } catch (Exception) { }
            for (int i = 0; i < n; i++)
            {
                if (p == null) yield break;
                Enemy e = targets[i];
                if (!Alive(e)) continue;
                Vector2 at = e.transform.position;
                Vector2 spot = at + (home - at).normalized * 1.1f;
                try { spot = Entity.GetAvailableNearbyLocation(spot, false, false); } catch (Exception) { }
                ArcanosBridge.Fx("Teletransporte", p.transform.position);
                p.transform.position = spot;
                Hit(p, id, at, 1.6f, S(sig ? 26 : 24), ElementType.Lightning, 0.45f, AlchemicalArcana.Fx.Explosion);
                yield return new WaitForSeconds(0.18f);
            }
            if (p == null) yield break;
            ArcanosBridge.Fx("Teletransporte", p.transform.position);
            p.transform.position = home;
            ArcanosBridge.Fx("Teletransporte", home);
        }

        static IEnumerator Javelin(Player p, string id, bool sig, Vector2 dir)
        {
            List<Vector2> spots = new List<Vector2>();
            if (sig) { foreach (Enemy e in Around(p.transform.position, 10f)) { spots.Add(e.transform.position); if (spots.Count == 3) break; } }
            if (spots.Count == 0) spots.Add(AimPoint(p, dir, 9f));
            // v2.4.36: the game's own Thunder Javelin (Thunder Drop's and the twins' Sky Javelin) dropping from the sky; its
            // landing burst is yours (this arcana's ID), plus a lightning hit.
            foreach (Vector2 s in spots)
            {
                Warn(s, 1.6f, 0.4f, new Color(1f, 0.95f, 0.4f));
                Emit("LightningStart", s, null);
                try
                {
                    GameObject prefab = ThunderJavelin.Prefab;
                    ThunderJavelin tj = prefab != null ? Globals.ChaosInst<ThunderJavelin>(prefab, null, (Vector3?)s, null) : null;
                    if (tj != null)
                    {
                        tj.baseFlightTime = 0.3f; tj.delayTime = 0.1f; tj.landRadius = 2.2f; tj.useSecondaryBurst = sig; tj.playAudio = true;
                        tj.InitJavelin("Player", id, 3, sig, 7f, 0f, s);
                    }
                }
                catch (Exception ex) { Plugin.Log.LogWarning("X javelin: " + ex.Message); }
            }
            yield return new WaitForSeconds(0.42f);
            foreach (Vector2 s in spots)
            {
                if (p == null) yield break;
                Hit(p, id, s, 2f, S(sig ? 20 : 28), ElementType.Lightning, 0.5f, AlchemicalArcana.Fx.Explosion);
                Shake(0.6f);
                yield return new WaitForSeconds(0.1f);
            }
        }

        // ---------- Chaos ----------
        static IEnumerator Pools(Player p, string id, bool sig)
        {
            int n = sig ? 5 : 3; float secs = sig ? 7f : 5f, r = 1.8f;
            List<Vector2> spots = new List<Vector2>();
            foreach (Enemy e in Around(p.transform.position, 11f)) { spots.Add(e.transform.position); if (spots.Count == n) break; }
            if (spots.Count == 0) spots.Add((Vector2)p.transform.position + Dir(p, Vector2.zero) * 3f);
            foreach (Vector2 s in spots) p.StartCoroutine(AlchemicalFx.Pool(s, r, "Chaos", secs));
            float end = Time.time + secs;
            yield return new WaitForSeconds(0.3f);
            while (p != null && Time.time < end)
            {
                int healed = 0;
                foreach (Vector2 s in spots)
                {
                    List<Enemy> inside = Around(s, r);
                    if (inside.Count == 0) continue;
                    Hit(p, id, s, r, S(5), ElementType.Chaos, 0.2f, AlchemicalArcana.Fx.None);
                    healed += inside.Count;
                }
                if (healed > 0) Heal(p, Mathf.Min(2, healed));
                yield return new WaitForSeconds(0.5f);
            }
        }

        static void Heal(Player p, int n)
        {
            try
            {
                if (p.health == null || n <= 0) return;
                int max = Convert.ToInt32(p.health.healthStat.ModifiedValue);
                p.health.CurrentHealthValue = Mathf.Min(max, p.health.CurrentHealthValue + n);
            }
            catch (Exception) { }
        }

        static IEnumerator Citrine(Player p, string id, bool sig)
        {
            float end = Time.time + (sig ? 5f : 3f), nextScan = 0f;
            int absorbed = 0;
            Emit("SparkleAura", p.transform.position, new Color(1f, 0.85f, 0.35f));
            while (p != null && Time.time < end)
            {
                if (Time.time >= nextScan)
                {
                    nextScan = Time.time + 0.1f;
                    Vector2 me = p.transform.position;
                    foreach (Projectile pr in UnityEngine.Object.FindObjectsOfType<Projectile>())
                    {
                        if (pr == null || !pr.gameObject.activeInHierarchy || Vector2.Distance(pr.transform.position, me) > 3.5f) continue;
                        AttackInfo info = pr.attackBox != null ? pr.attackBox.atkInfo : null;
                        if (info == null || Stance.Mine(info)) continue;
                        Emit("SparkleEffect", pr.transform.position, new Color(1f, 0.85f, 0.35f));
                        pr.gameObject.SetActive(false); // back to its pool
                        absorbed++;
                    }
                    Emit("SparkleEffect", me + UnityEngine.Random.insideUnitCircle * 1.5f, new Color(1f, 0.85f, 0.35f));
                }
                yield return null;
            }
            if (p == null) yield break;
            int orbs = Mathf.Clamp(2 + absorbed, 2, 10);
            List<Enemy> targets = Around(p.transform.position, 10f);
            for (int i = 0; i < orbs && targets.Count > 0; i++)
            {
                Enemy e = targets[i % targets.Count];
                if (!Alive(e)) continue;
                Vector2 at = e.transform.position;
                Hit(p, id, at, 1.2f, S(sig ? 16 : 14), ElementType.Neutral, 0f, AlchemicalArcana.Fx.Explosion); // golden sparkle and shards (Effect)
                yield return new WaitForSeconds(0.08f);
            }
        }

        static void Tether(Player p, string id, bool sig, Vector2 dir)
        {
            List<Enemy> l = Around(AimPoint(p, dir, 9f), 7f);
            int n = Mathf.Min(l.Count, sig ? 3 : 2);
            if (n < 2) return;
            List<Enemy> linked = l.GetRange(0, n);
            RebisLink.Bind(linked, p, id, 6f);
        }

        // ---------- Alchemical ----------
        // v2.4.41: drawn as transmutation arrays and alchemic arcs (AlchemyArt); the game's casting circle is only the
        // fallback if the art can't be made.
        static IEnumerator Circle(Player p, string id, bool sig)
        {
            float r = sig ? 4f : 3f, secs = sig ? 10f : 6f;
            Vector2 at = p.transform.position;
            AlchemyPalette pal = AlchemyArt.Main;
            AlchemyArt.Clap(at, pal);
            if (AlchemyArt.Circle(AlchemyArt.Design.Hexad, at, r, secs, pal, null, () => p != null && Vector2.Distance(p.transform.position, at) <= r, sig ? 7f : 5f) == null)
                Warn(at, r, secs, new Color(1f, 1f, 1f, 0.8f));
            float end = Time.time + secs, nextMote = 0f;
            while (p != null && Time.time < end)
            {
                bool inside = Vector2.Distance(p.transform.position, at) <= r;
                Stance.Force(inside ? (ElementType?)(Stance.LastElement ?? ElementType.Fire) : null, "circle");
                if (inside && Time.time >= nextMote) { nextMote = Time.time + 0.3f; AlchemyArt.Motes(p.transform.position, 2, pal, 0.35f, 1.4f); }
                yield return null;
            }
            Stance.Force(null, "circle");
        }

        static readonly ElementType[] Bases = { ElementType.Fire, ElementType.Water, ElementType.Ice, ElementType.Earth, ElementType.Air, ElementType.Lightning };
        static bool IsBase(ElementType el) { return Array.IndexOf(Bases, el) >= 0; }

        static void Theft(Player p, string id, bool sig)
        {
            Enemy target = null;
            foreach (Enemy e in Around(p.transform.position, 9f)) if (IsBase(e.element)) { target = e; break; }
            ElementType el = target != null ? target.element : Bases[UnityEngine.Random.Range(0, Bases.Length)];
            Vector2 at = target != null ? (Vector2)target.transform.position : AimPoint(p, Dir(p, Vector2.zero), 9f);
            List<Enemy> others = new List<Enemy>();
            if (sig) foreach (Enemy e in Around(p.transform.position, 6f)) if (e != target && IsBase(e.element)) others.Add(e);
            p.StartCoroutine(TheftRun(p, id, sig, target, el, at, others));
        }

        // A siphon array under the target, arcs in its element running from it to you, then the hit and its element
        // streaming into you.
        static IEnumerator TheftRun(Player p, string id, bool sig, Enemy target, ElementType el, Vector2 at, List<Enemy> others)
        {
            AlchemyPalette pal = AlchemyArt.Main, ep = AlchemyArt.Of(el);
            AlchemyArt.Circle(AlchemyArt.Design.Siphon, at, 1.4f, 0.8f, pal, target != null ? target.transform : null, null, 0f);
            foreach (Enemy e in others) AlchemyArt.Circle(AlchemyArt.Design.Siphon, e.transform.position, 1.1f, 0.7f, pal, e.transform, null, 0f);
            AlchemyArt.Clap(p.transform.position, ep, true);
            for (int k = 0; k < 4; k++)
            {
                if (p == null) yield break;
                AlchemyArt.Chain(Alive(target) ? (Vector2)target.transform.position : at, (Vector2)p.transform.position + new Vector2(0f, 0.3f), ep, false);
                foreach (Enemy e in others) if (Alive(e)) AlchemyArt.Chain(e.transform.position, (Vector2)p.transform.position + new Vector2(0f, 0.3f), AlchemyArt.Of(e.element), false);
                yield return new WaitForSeconds(0.06f);
            }
            if (p == null) yield break;
            Vector2 hit = Alive(target) ? (Vector2)target.transform.position : at;
            Hit(p, id, hit, 1.6f, S(22), el, 0.5f, AlchemicalArcana.Fx.Explosion);
            AlchemyArt.Stream(hit, p.transform, 10, ep);
            foreach (Enemy e in others)
            {
                if (!Alive(e)) continue;
                Hit(p, id, e.transform.position, 1.2f, S(16), e.element, 0.4f, AlchemicalArcana.Fx.Explosion);
                AlchemyArt.Stream(e.transform.position, p.transform, 4, AlchemyArt.Of(e.element));
            }
            p.StartCoroutine(Stolen(p, el, sig ? 8f : 5f));
        }

        static IEnumerator Stolen(Player p, ElementType el, float secs)
        {
            float end = Time.time + secs;
            AlchemyPalette ep = AlchemyArt.Of(el);
            while (p != null && Time.time < end)
            {
                Stance.Force(el, "theft");
                Vector2 at = (Vector2)p.transform.position + UnityEngine.Random.insideUnitCircle * 0.35f + new Vector2(0f, 0.2f);
                AlchemyArt.Bolt(at, UnityEngine.Random.Range(0f, 360f), 0, ep, false);
                AlchemyArt.Motes(p.transform.position, 1, ep, 0.3f, 1.2f);
                yield return new WaitForSeconds(0.3f);
            }
            Stance.Force(null, "theft");
        }

        // The squared circle is drawn where you cast it; each element bursts from a node on it, arcs running out to it.
        static IEnumerator GreatWork(Player p, string id, bool sig)
        {
            List<ElementType> els = new List<ElementType>();
            try { foreach (string sid in InfusionUnlocks.UnlockedIds) { List<ElementType> vs = InfusionUnlocks.Versions(sid); if (vs != null) foreach (ElementType v in vs) if (!els.Contains(v)) els.Add(v); } } catch (Exception) { }
            if (els.Count == 0) els.AddRange(new[] { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning });
            int rings = sig ? 2 : 1;
            Vector2 center = p.transform.position;
            AlchemyPalette pal = AlchemyArt.Main;
            float rim = sig ? 4.9f : 3.3f;
            AlchemyArt.Clap(center, pal);
            if (AlchemyArt.Circle(AlchemyArt.Design.Squared, center, rim, 0.75f + els.Count * rings * 0.08f + (sig ? 0.4f : 0f), pal, null, null, 6f) != null)
                yield return new WaitForSeconds(0.3f);
            for (int r = 0; r < rings; r++)
            {
                float dist = r == 0 ? 2.6f : 4.2f;
                for (int i = 0; i < els.Count; i++)
                {
                    if (p == null) yield break;
                    Vector2 at = center + ArcanaCaster.Rotate(Vector2.right * dist, i * 360f / els.Count + r * 30f);
                    AlchemyPalette ep = AlchemyArt.Of(els[i]);
                    AlchemyArt.Circle(AlchemyArt.Design.Node, at, 0.6f, 0.45f, ep, null, null, 0f, AlchemyArt.GlyphOf(els[i]));
                    AlchemyArt.Chain(center, at, ep, true);
                    Hit(p, id, at, 1.8f, S(16), els[i], 0.4f, AlchemicalArcana.Fx.Explosion);
                    yield return new WaitForSeconds(0.08f);
                }
            }
            if (sig && p != null) { AlchemyArt.Nova(center, rim, pal); CouncilSignatures.Boom(center, 2f); Hit(p, id, center, 3f, S(30), ElementType.Fire, 0.4f, AlchemicalArcana.Fx.Accent); }
        }
    }

    // ---------- stances and the hit hooks ----------
    internal static class Stance
    {
        internal static float Calcination, Congelation;
        internal static int Charges;
        internal static ElementType? LastElement;
        static string forcer;
        static ElementType? forced;

        internal static bool Mine(AttackInfo i) { return i != null && ((i.skillCategory != null && i.skillCategory.StartsWith("Player")) || i.entity is Player); }

        // The infusion trials' forced element, borrowed while a circle or a theft is up (never over a running trial's).
        internal static void Force(ElementType? el, string who)
        {
            if (el.HasValue)
            {
                if (Infusion.ForcedElement.HasValue && forced == null) return; // a trial owns it
                forced = el; forcer = who; Infusion.ForcedElement = el;
            }
            else if (forcer == who)
            {
                if (forced.HasValue && Infusion.ForcedElement == forced) Infusion.ForcedElement = null;
                forced = null; forcer = null;
            }
        }
    }

    // Calcination / Congelation: your attacks as they're set up (once each).
    [HarmonyPatch(typeof(Attack), "SetAttackInfo", new Type[] { typeof(string), typeof(string), typeof(int), typeof(bool) })]
    static class ExpansionStancePatch
    {
        static readonly HashSet<AttackInfo> done = new HashSet<AttackInfo>();
        [HarmonyPriority(Priority.Low)]
        static void Postfix(Attack __instance)
        {
            if (Time.time >= Stance.Calcination && Time.time >= Stance.Congelation) return;
            try
            {
                AttackInfo i = __instance != null ? __instance.atkInfo : null;
                if (!Stance.Mine(i) || done.Contains(i)) return;
                if (done.Count > 2048) done.Clear();
                done.Add(i);
                if (Time.time < Stance.Calcination)
                {
                    i.burnChance = Mathf.Max(i.burnChance, 0.3f);
                    if (i.elementType == ElementType.Fire) i.damage = Mathf.RoundToInt(i.damage * 1.12f);
                }
                if (Time.time < Stance.Congelation && i.slowChance > 0f) { i.freezeChance = Mathf.Max(i.freezeChance, Mathf.Max(i.slowChance, 0.25f)); i.slowChance = 0f; }
            }
            catch (Exception) { }
        }
    }

    // Overcharge, petrified damage, the Rebis links, the element you last hit, and the Aegis shield.
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class ExpansionDamagePatch
    {
        [HarmonyPriority(Priority.Low)]
        static bool Prefix(Health __instance, AttackInfo __0, ref int __state)
        {
            __state = int.MinValue;
            if (__instance == null || __0 == null) return true;
            try
            {
                // Sura's Aegis: your hits are absorbed while it holds.
                // v2.4.43: Sura's Aegis is the game's own shield now (it absorbs; the HUD's bar shows it); this only if that failed
                if (Aegis.Fallback && Aegis.Active && __instance.GetComponentInParent<Player>() != null && !Stance.Mine(__0)) return !Aegis.Absorb(__0.damage);
                if (!Stance.Mine(__0)) return true;
                Enemy e = __instance.GetComponentInParent<Enemy>();
                if (e == null || e.GetComponent<FriendlyCouncil>() != null) return true;
                float mult = 1f;
                if (Stance.Charges > 0 && __0.skillID != "AlchemicalXOvercharge")
                {
                    Stance.Charges--; mult *= 1.8f;
                    Vector2 from = e.transform.position; Player p = Elites.Player0;
                    Deferred.Do(() => { Enemy n = null; foreach (Enemy o in X.Around(from, 5f)) if (o != e) { n = o; break; } if (n != null && p != null) { AlchemicalArcana.Hit(p, "AlchemicalXOvercharge", n.transform.position, 1f, AlchemicalArcana.Scaled(14), ElementType.Lightning, 0.4f, AlchemicalArcana.Fx.None); X.Effect(ElementType.Lightning, n.transform.position); } });
                }
                Petrified pet = e.GetComponent<Petrified>();
                if (pet != null && pet.On) mult *= 1.3f;
                EnemyGilded gild = e.GetComponent<EnemyGilded>(); // v2.4.52: gilded by Projection / Chrysopoeia
                if (gild != null && gild.On) mult *= 1.2f;
                Aurified.OnHit(e, __0, ref mult); // v2.4.53: the gold arcana's combo (silver, gold, shatter)
                Necro.OnHit(e, __0); // v2.4.59: necromancy's Doom
                if (mult != 1f) { __state = __0.damage; __0.damage = Mathf.Max(1, Mathf.RoundToInt(__0.damage * mult)); }
            }
            catch (Exception) { }
            return true;
        }

        static void Postfix(Health __instance, AttackInfo __0, int __state)
        {
            if (__0 == null) return;
            try
            {
                if (Stance.Mine(__0) && __instance != null)
                {
                    Enemy e = __instance.GetComponentInParent<Enemy>();
                    if (e != null && e.GetComponent<FriendlyCouncil>() == null)
                    {
                        if (e.element == ElementType.Fire || e.element == ElementType.Water || e.element == ElementType.Ice || e.element == ElementType.Earth || e.element == ElementType.Air || e.element == ElementType.Lightning) Stance.LastElement = e.element;
                        RebisLink link = e.GetComponent<RebisLink>();
                        if (link != null && __0.skillID != link.SkillID) link.Share(e, __0.damage);
                    }
                }
            }
            catch (Exception) { }
            if (__state != int.MinValue) __0.damage = __state;
        }
    }

    // Work queued from inside the game's hit code, done next frame (spawning inside it can crash the game).
    internal class Deferred : MonoBehaviour
    {
        static Deferred inst;
        static readonly List<Action> queue = new List<Action>();
        internal static void Do(Action a)
        {
            if (a == null) return;
            if (inst == null) { GameObject go = new GameObject("HB_Deferred"); DontDestroyOnLoad(go); inst = go.AddComponent<Deferred>(); }
            if (queue.Count < 256) queue.Add(a);
        }
        void Update()
        {
            if (queue.Count == 0) return;
            Action[] list = queue.ToArray(); queue.Clear();
            foreach (Action a in list) try { a(); } catch (Exception) { }
        }
    }

    // ---------- marks ----------
    // Kindling Seal: a marked enemy that dies explodes and marks those around it (up to four links in a chain).
    internal class SealMark : MonoBehaviour
    {
        Player owner; string id; float until, nextFx; int gen; bool fired; Enemy e;

        internal static void Put(Enemy e, Player p, string id, float secs, int gen)
        {
            if (e == null || gen > 3) return;
            SealMark m = e.GetComponent<SealMark>() ?? e.gameObject.AddComponent<SealMark>();
            m.owner = p; m.id = id; m.until = Time.time + secs; m.gen = gen; m.e = e; m.fired = false;
        }

        void Update()
        {
            if (fired) return;
            if (e == null) { Destroy(this); return; }
            if (e.health != null && e.health.CurrentHealthValue <= 0)
            {
                fired = true;
                Vector2 at = transform.position;
                CouncilSignatures.Boom(at, 1.6f);
                if (owner != null) AlchemicalArcana.Hit(owner, id, at, 2.4f, AlchemicalArcana.Scaled(24), ElementType.Fire, 0.5f, AlchemicalArcana.Fx.Accent);
                foreach (Enemy o in X.Around(at, 3f)) if (o != e) Put(o, owner, id, 4f, gen + 1);
                Destroy(this);
                return;
            }
            if (Time.time > until) { Destroy(this); return; }
            if (Time.time >= nextFx) { nextFx = Time.time + 0.6f; AlchemicalFx.Burst((Vector2)transform.position + new Vector2(0f, 0.6f), new Color(1f, 0.45f, 0.1f)); }
        }
    }

    // Coagulation: stunned in stone (bosses only take the extra damage), then cracked.
    internal class Petrified : MonoBehaviour
    {
        Player owner; string id; float until, nextStun; bool sig; Enemy e;
        readonly Dictionary<SpriteRenderer, Color> tint = new Dictionary<SpriteRenderer, Color>();
        internal bool On { get { return Time.time < until; } }

        internal static void Put(Enemy e, Player p, string id, float secs, bool sig)
        {
            if (e == null || e.GetComponent<Petrified>() != null) return;
            Petrified m = e.gameObject.AddComponent<Petrified>();
            m.owner = p; m.id = id; m.until = Time.time + secs; m.sig = sig; m.e = e;
            foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>()) if (sr != null) { m.tint[sr] = sr.color; sr.color = new Color(0.62f, 0.6f, 0.56f, sr.color.a); }
        }

        void Update()
        {
            if (e == null) { Destroy(this); return; }
            if (Time.time < until)
            {
                if (Time.time >= nextStun) { nextStun = Time.time + 0.25f; X.Stagger(e); }
                return;
            }
            foreach (KeyValuePair<SpriteRenderer, Color> kv in tint) if (kv.Key != null) kv.Key.color = kv.Value;
            Vector2 at = transform.position;
            if (owner != null && X.Alive(e))
            {
                AlchemicalArcana.Hit(owner, id, at, 1.2f, AlchemicalArcana.Scaled(26), ElementType.Earth, 0.3f, AlchemicalArcana.Fx.None); X.Emit("ArmorDissipateEffect", at, new Color(0.7f, 0.65f, 0.55f)); X.Effect(ElementType.Earth, at);
                if (sig) for (int i = 0; i < 4; i++) { Vector2 sh = at + ArcanaCaster.Rotate(Vector2.right * 1.5f, i * 90f + 45f); AlchemicalArcana.Hit(owner, id, sh, 0.9f, AlchemicalArcana.Scaled(10), ElementType.Earth, 0.2f, AlchemicalArcana.Fx.None); X.Emit("RockFormEffect", sh, null); }
            }
            Destroy(this);
        }
    }

    // Rebis Tether: linked enemies share half the damage you deal to any of them (the Rebis' bond).
    internal class RebisLink : MonoBehaviour
    {
        internal string SkillID;
        Player owner; float until;
        List<Enemy> group;
        LineRenderer line;

        internal static void Bind(List<Enemy> enemies, Player p, string id, float secs)
        {
            List<Enemy> g = new List<Enemy>(enemies);
            for (int i = 0; i < g.Count; i++)
            {
                RebisLink l = g[i].GetComponent<RebisLink>() ?? g[i].gameObject.AddComponent<RebisLink>();
                l.SkillID = id; l.owner = p; l.until = Time.time + secs; l.group = g;
                if (i == 0) l.MakeLine();
            }
        }

        void MakeLine()
        {
            try
            {
                GameObject go = new GameObject("HB_XRebisLine");
                go.transform.SetParent(transform, false);
                line = go.AddComponent<LineRenderer>();
                line.material = new Material(Shader.Find("Sprites/Default"));
                line.useWorldSpace = true; line.numCapVertices = 4;
                line.startWidth = line.endWidth = 0.12f;
                line.startColor = line.endColor = new Color(0.75f, 0.45f, 1f, 0.85f);
                SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
                if (sr != null) { line.sortingLayerID = sr.sortingLayerID; line.sortingOrder = sr.sortingOrder + 1; }
            }
            catch (Exception) { }
        }

        internal void Share(Enemy hit, int damage)
        {
            if (Time.time > until || group == null || owner == null || damage <= 1) return;
            int share = Mathf.Max(1, damage / 2);
            foreach (Enemy o in group)
            {
                if (o == hit || !X.Alive(o)) continue;
                Enemy target = o; Player p = owner; string id = SkillID;
                Deferred.Do(() => { if (X.Alive(target)) AlchemicalArcana.Hit(p, id, target.transform.position, 0.6f, share, ElementType.Chaos, 0f, AlchemicalArcana.Fx.None); });
            }
        }

        void Update()
        {
            if (Time.time > until || group == null) { if (line != null) Destroy(line.gameObject); Destroy(this); return; }
            if (line == null) return;
            List<Vector3> pts = new List<Vector3>();
            foreach (Enemy o in group) if (X.Alive(o)) pts.Add(o.transform.position + new Vector3(0f, 0.5f, 0f));
            line.positionCount = pts.Count;
            line.SetPositions(pts.ToArray());
        }
    }

    // Sura's Aegis: her chaos spirit around you holds a shield of its own; it shatters when spent or when time's up.
    // v2.4.43: the shield is the game's own (Health's shield stat): the game absorbs with it and the HUD's shield bar
    // shows how much is left. Around you, a pixel bubble pulses, its runes circling, its ring's lit arc shrinking as the
    // shield drains; a hit flashes it. The spirit bobs.
    internal static class Aegis
    {
        static int pool, start;
        static float until, flashUntil;
        static ChaosBarrier spirit;
        static SpriteRenderer bubble;
        static Player owner; static string id; static bool sig;
        const string ModID = "HB_Aegis";

        internal static bool Fallback; // the game's shield wouldn't take the value: absorbed by the hit hook instead
        static int Shield { get { if (Fallback) return Mathf.Max(0, pool); try { return owner != null && owner.health != null ? owner.health.CurrentShieldValue : 0; } catch (Exception) { return 0; } } }
        internal static bool Active { get { return pool > 0 && Time.time < until && Shield > 0; } }

        internal static void Raise(Player p, string skillID, bool signature)
        {
            if (p == null || p.health == null) return;
            End(false);
            owner = p; id = skillID; sig = signature;
            int max = 100;
            try { max = Convert.ToInt32(p.health.healthStat.ModifiedValue); } catch (Exception) { }
            pool = start = Mathf.Max(10, Mathf.RoundToInt(max * (signature ? 0.45f : 0.3f)));
            until = Time.time + (signature ? 9f : 6f);
            try
            {
                NumVarStat st = Traverse.Create(p.health).Field("shieldStat").GetValue<NumVarStat>();
                if (st != null) { st.RemoveMod(ModID); st.AddMod(new NumVarStatMod(ModID, pool, 10, VarStatModType.Override, true)); }
                p.health.CurrentShieldValue = pool;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("X aegis shield: " + ex.Message); }
            Fallback = false;
            try { Fallback = p.health.CurrentShieldValue <= 0; } catch (Exception) { Fallback = true; }
            if (Fallback) Plugin.Log.LogWarning("X aegis: the game's shield refused it; absorbing by hand");
            try
            {
                GameObject prefab = ChaosBarrier.Prefab;
                if (prefab != null)
                {
                    spirit = Globals.ChaosInst<ChaosBarrier>(prefab, null, (Vector3?)p.transform.position, null);
                    if (spirit != null)
                    {
                        spirit.enabled = false; // we drive it (its own code would break it on your health's shield)
                        foreach (Collider2D c in spirit.GetComponentsInChildren<Collider2D>(true)) if (c != null) c.enabled = false;
                        foreach (Rigidbody2D rb in spirit.GetComponentsInChildren<Rigidbody2D>(true)) if (rb != null) rb.isKinematic = true;
                    }
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("X aegis: " + ex.Message); }
            try { bubble = new GameObject("HB_AegisBubble").AddComponent<SpriteRenderer>(); } catch (Exception) { bubble = null; }
            AlchemyArt.Clap(p.transform.position, AlchemyArt.Of(ElementType.Chaos));
            p.StartCoroutine(Hold());
        }

        static IEnumerator Hold()
        {
            Sprite[] frames = AlchemyArt.BubbleFrames(signature() ? 24 : 20, AlchemyArt.Of(ElementType.Chaos));
            int last = Shield;
            while (Active && owner != null)
            {
                int now = Shield;
                if (now < last) { flashUntil = Time.time + 0.12f; if (spirit != null) try { Traverse.Create(spirit).Method("Flash").GetValue(); } catch (Exception) { } AlchemyArt.Motes((Vector2)owner.transform.position + new Vector2(0f, 0.6f), 3, AlchemyArt.Of(ElementType.Chaos), 0.5f, 1.4f); }
                last = now;
                Vector2 me = owner.transform.position;
                if (spirit != null)
                {
                    spirit.transform.position = me + new Vector2(0f, Mathf.Sin(Time.time * 2.4f) * 0.06f);
                    // v2.4.37: its animation turns its collider back on, and a collider glued to you dragged you down.
                    try
                    {
                        Collider2D[] mine = owner.GetComponentsInChildren<Collider2D>();
                        foreach (Collider2D c in spirit.GetComponentsInChildren<Collider2D>(true)) { if (c == null) continue; if (c.enabled && c.gameObject.activeInHierarchy) foreach (Collider2D m in mine) if (m != null && m.enabled) Physics2D.IgnoreCollision(c, m, true); c.enabled = false; }
                        foreach (Rigidbody2D rb in spirit.GetComponentsInChildren<Rigidbody2D>(true)) if (rb != null) { rb.velocity = Vector2.zero; rb.isKinematic = true; }
                    }
                    catch (Exception) { }
                }
                if (bubble != null && frames != null && frames.Length == 54)
                {
                    int level = Mathf.Clamp(Mathf.CeilToInt(now / (float)Mathf.Max(1, start) * 8f), 0, 8);
                    bubble.sprite = frames[level * 6 + (int)(Time.time * 8f) % 6];
                    bubble.transform.position = AlchemyArt.SnapTo(me + new Vector2(0f, 0.55f));
                    float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.04f;
                    bubble.color = Time.time < flashUntil ? new Color(1f, 0.85f, 1f, 1f) : new Color(pulse, pulse, pulse, 1f);
                    if (owner.spriteRenderer != null) { bubble.sortingLayerID = owner.spriteRenderer.sortingLayerID; bubble.sortingOrder = owner.spriteRenderer.sortingOrder + 4; }
                }
                yield return null;
            }
            End(true);
        }

        static bool signature() { return sig; }

        // (v2.4.43: unused: the game's shield absorbs now)
        internal static bool Absorb(int damage) { if (!Active) return false; pool -= Mathf.Max(1, damage); return true; }

        static void End(bool blast)
        {
            pool = 0;
            try
            {
                if (owner != null && owner.health != null)
                {
                    NumVarStat st = Traverse.Create(owner.health).Field("shieldStat").GetValue<NumVarStat>();
                    owner.health.CurrentShieldValue = 0;
                    if (st != null) st.RemoveMod(ModID);
                }
            }
            catch (Exception) { }
            if (bubble != null) { AlchemyArt.Motes(bubble.transform.position, 12, AlchemyArt.Of(ElementType.Chaos), 0.8f, 1.8f); UnityEngine.Object.Destroy(bubble.gameObject); bubble = null; }
            if (spirit != null)
            {
                ChaosBarrier s = spirit; spirit = null;
                try { Traverse.Create(s).Method("BreakShield").GetValue(); } catch (Exception) { }
                UnityEngine.Object.Destroy(s.gameObject, 1.5f);
                if (blast && owner != null)
                {
                    Vector2 at = owner.transform.position; Player p = owner; string sid = id; bool big = sig;
                    AlchemyArt.Nova(at, big ? 3.4f : 2.8f, AlchemyArt.Of(ElementType.Chaos));
                    Deferred.Do(() => AlchemicalArcana.Hit(p, sid, at, big ? 3.6f : 3f, AlchemicalArcana.Scaled(big ? 36 : 28), ElementType.Chaos, 0.4f, AlchemicalArcana.Fx.Accent));
                }
            }
        }
    }
    // Marks your Fire Cyclone's vortex, so its pull never takes you.
    internal class PlayerVortex : MonoBehaviour { }
}
