using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.56: the gilded wave: Alchemy arcana built round Aurification (silver, gold, shatter), rounding out the kit
    // with two basics and two dashes. Every hit of these is a gold-arcana hit (Aurified.Arcana), so they all build stacks.
    //   Basics: Midas Touch (a three-hit gold combo, two stacks a hit), Auric Cleaver (a gold crescent that boomerangs).
    //   Dashes: Quicksilver Lance (you flow as mercury: stacks, and gold enemies flash-freeze), Mint Step (you land in a
    //           stamped gold coin that gilds).
    //   Spells: Gold Leaf Storm, Crucible, Golden Cage, Philosopher's Hoard, Electrum Arc, Golden Rain, and (v2.4.58) Gemini, twin agents.
    internal static class ExpansionWave5
    {
        internal static readonly string[] Ids =
        {
            "AlchemicalXMidasTouch", "AlchemicalXAuricCleaver", "AlchemicalXQuicksilver", "AlchemicalXMintStep",
            "AlchemicalXGoldLeafStorm", "AlchemicalXCrucible", "AlchemicalXGoldenCage", "AlchemicalXHoard", "AlchemicalXElectrum", "AlchemicalXGoldenRain", "AlchemicalXGemini",
        };

        static int P(string k) { return ExpansionProgress.Get(k); }

        internal static AlchemicalArcanaDef[] Defs()
        {
            return new[]
            {
                ExpansionArcana.D("XMidasTouch", "Midas Touch", ElementType.Chaos, typeof(XMidasTouchState), 0f, "UseFlameCrossBasic", "Pure",
                    () => P("aurum.shatters") >= 5, "Shatter 5 gold enemies", 0,
                    "A basic: three strikes of a gold-gloved hand, each turning what it hits twice as far toward gold; the third is a heavy palm.", "A gold shockwave round you, two steps toward gold for everything it touches."),
                ExpansionArcana.D("XAuricCleaver", "Auric Cleaver", ElementType.Chaos, typeof(XAuricCleaverState), 0f, "UseIceBoomerang", "Pure",
                    () => P("aurum.gilds") >= 3, "Gild 3 arcana at Tomix", 0,
                    "A basic: throws a crescent blade of gold that cuts out and boomerangs back, striking on both ways.", "Three blades, fanned."),
                ExpansionArcana.D("XQuicksilver", "Quicksilver Lance", ElementType.Chaos, typeof(XQuicksilverState), 1.1f, "UseAirTrail", "Pure",
                    () => ExpansionProgress.Get("alchemist.rival.wins") >= 2, "Beat 2 Alchemist rivals", 0,
                    "A dash: you melt into a lance of mercury that streaks through enemies and over chasms, leaving each three steps toward gold; gold ones flash-freeze.", "Farther, and the trail lingers."),
                ExpansionArcana.D("XMintStep", "Mint Step", ElementType.Chaos, typeof(XMintStepState), 1.3f, "UseFrostSurf", "Pure",
                    () => P("aurum.shatters") >= 15, "Shatter 15 gold enemies", 0,
                    "A dash that lands in a stamped gold coin: enemies under it take three steps toward gold.", "Coins at both ends, and everyone under them is gilded at once."),
                ExpansionArcana.D("XGoldLeafStorm", "Gold Leaf Storm", ElementType.Chaos, typeof(XGoldLeafStormState), 13f, "UseVortexOrbital", "Pure",
                    () => P("aurum.golds") >= 50, "Turn 50 enemies gold", 0,
                    "Gold leaf whirls round you for 6s; every leaf that touches an enemy turns it a step toward gold.", "9s, and the storm widens."),
                ExpansionArcana.D("XCrucible", "Crucible", ElementType.Chaos, typeof(XCrucibleState), 14f, "UseFlameTrap", "Pure",
                    () => P("aurum.golds") >= 150, "Turn 150 enemies gold", 0,
                    "A pool of molten gold for 5s: enemies in it burn toward gold, and a gold enemy that leaves hardens into a statue (brittle).", "A wider pool for 7s."),
                ExpansionArcana.D("XGoldenCage", "Golden Cage", ElementType.Chaos, typeof(XGoldenCageState), 15f, "UseFrostBlock", "Pure",
                    () => P("aurum.shatters") >= 40, "Shatter 40 gold enemies", 0,
                    "Gold bars rise round a zone for 4s: enemies inside can't get out, turn toward gold, and a caged gold enemy is brittle.", "A wider cage for 6s."),
                ExpansionArcana.D("XHoard", "Philosopher's Hoard", ElementType.Chaos, typeof(XHoardState), 14f, "UseChaosNullifier", "Pure",
                    () => P("aurum.shatterkills") >= 30, "Kill 30 enemies by shattering them", 0,
                    "Every gold enemy near you collapses into coins at once, harder the more there are; silver ones turn gold.", "Each collapse also bursts round the enemy."),
                ExpansionArcana.D("XElectrum", "Electrum Arc", ElementType.Chaos, typeof(XElectrumState), 10f, "UseShockWhip", "Pure",
                    () => ExpansionProgress.Versions(null) >= 30, "Unlock 30 versions at Tomix", 0,
                    "Electrum, gold and silver alloyed: lightning leaps between up to six enemies, turning each silver at once and a silver one gold; a gold one is struck twice as hard and flash-frozen. A lone enemy is struck again and again.", "Nine leaps."),
                ExpansionArcana.D("XGemini", "Gemini", ElementType.Chaos, typeof(XGeminiState), 16f, "UseFireMinion", "Pure",
                    () => P("aurum.golds") >= 100, "Turn 100 enemies gold", 0,
                    "Castor and Pollux, gold and silver twin agents, fight beside you for 12s, taking turns: gold shots turn enemies toward gold, silver shots slow them too.", "15s, and every fourth volley they cast together: electrum leaping between three enemies."),
                ExpansionArcana.D("XGoldenRain", "Golden Rain", ElementType.Chaos, typeof(XGoldenRainState), 13f, "SummonMeteorStrike", "Pure",
                    () => Philosopher.Defeated, "Beat Azoth", 0,
                    "Gold ingots rain over a zone, each turning what it lands on toward gold and shattering what's brittle.", "Twice the ingots, then a great ingot."),
            };
        }
    }

    // Basics and dashes: the game reads those slots from the state's own flags.
    internal abstract class XBasicState : XState
    {
        protected XBasicState(string id, FSM f, Player p) : base(id, f, p) { isBasic = true; isMeleeSkill = true; SetAnimTimes(0.04f, 0.07f, 0.1f, 0.2f, 0.26f, 0.34f); }
    }
    internal abstract class XDashState : XState
    {
        protected XDashState(string id, FSM f, Player p) : base(id, f, p) { isDash = true; isMovementSkill = true; SetAnimTimes(0.01f, 0.02f, 0.04f, 0.16f, 0.2f, 0.26f); }
    }
    internal class XMidasTouchState : XBasicState { public XMidasTouchState(FSM f, Player p) : base("AlchemicalXMidasTouch", f, p) { } }
    internal class XAuricCleaverState : XBasicState { public XAuricCleaverState(FSM f, Player p) : base("AlchemicalXAuricCleaver", f, p) { } }
    internal class XQuicksilverState : XDashState { public XQuicksilverState(FSM f, Player p) : base("AlchemicalXQuicksilver", f, p) { } }
    internal class XMintStepState : XDashState { public XMintStepState(FSM f, Player p) : base("AlchemicalXMintStep", f, p) { } }
    internal class XGoldLeafStormState : XState { public XGoldLeafStormState(FSM f, Player p) : base("AlchemicalXGoldLeafStorm", f, p) { } }
    internal class XCrucibleState : XState { public XCrucibleState(FSM f, Player p) : base("AlchemicalXCrucible", f, p) { } }
    internal class XGoldenCageState : XState { public XGoldenCageState(FSM f, Player p) : base("AlchemicalXGoldenCage", f, p) { } }
    internal class XHoardState : XState { public XHoardState(FSM f, Player p) : base("AlchemicalXHoard", f, p) { } }
    internal class XElectrumState : XState { public XElectrumState(FSM f, Player p) : base("AlchemicalXElectrum", f, p) { } }
    internal class XGeminiState : XState { public XGeminiState(FSM f, Player p) : base("AlchemicalXGemini", f, p) { } }
    internal class XGoldenRainState : XState { public XGoldenRainState(FSM f, Player p) : base("AlchemicalXGoldenRain", f, p) { } }

    internal static class X5
    {
        internal static void Cast(string id, Player p, bool sig, Vector2 dir)
        {
            switch (id)
            {
                case "AlchemicalXMidasTouch": Midas(p, id, sig, dir); break;
                case "AlchemicalXAuricCleaver": for (int i = 0; i < (sig ? 3 : 1); i++) p.StartCoroutine(Cleaver(p, id, ArcanaCaster.Rotate(dir, sig ? (i - 1) * 25f : 0f))); break;
                case "AlchemicalXQuicksilver": p.StartCoroutine(Quicksilver(p, id, sig, dir)); break;
                case "AlchemicalXMintStep": p.StartCoroutine(Mint(p, id, sig, dir)); break;
                case "AlchemicalXGoldLeafStorm": p.StartCoroutine(LeafStorm(p, id, sig)); break;
                case "AlchemicalXCrucible": p.StartCoroutine(Crucible(p, id, sig, dir)); break;
                case "AlchemicalXGoldenCage": p.StartCoroutine(Cage(p, id, sig, dir)); break;
                case "AlchemicalXHoard": Hoard(p, id, sig); break;
                case "AlchemicalXElectrum": p.StartCoroutine(Electrum(p, id, sig)); break;
                case "AlchemicalXGoldenRain": p.StartCoroutine(Rain(p, id, sig, dir)); break;
                case "AlchemicalXGemini": p.StartCoroutine(Gemini(p, id, sig)); break;
                default: X6.Cast(id, p, sig, dir); break; // v2.4.59: necromancy
            }
        }

        static int S(int d) { return AlchemicalArcana.Scaled(d); }
        static Vector2 Feet(Player p) { return p.transform.position; }
        static Vector2 Body(Player p) { return (Vector2)p.transform.position + new Vector2(0f, 0.45f); }
        static readonly Color GoldTint = new Color(1f, 0.82f, 0.32f);
        static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
        static readonly AlchemyPalette ElectrumPal = new AlchemyPalette("Electrum", C(110, 96, 50), C(190, 176, 110), C(236, 226, 160), C(250, 246, 214), C(255, 255, 255));

        static void Hit(Player p, string id, Vector2 at, float r, int dmg, ElementType el = ElementType.Neutral, float status = 0f) { X.Hit(p, id, at, r, dmg, el, status, AlchemicalArcana.Fx.None); }

        // ---------- Midas Touch ----------
        // v2.4.57: two swipes of a gold-gloved hand (the game's own slash smear, gilded), each with a step into it, then a
        // palm strike: the open gold hand thrust out with a burst and a beat of hit-stop. Each hit is two steps toward
        // gold. Signature: the palm slams the floor, a gold shockwave round you.
        static readonly Dictionary<int, float> lastMidas = new Dictionary<int, float>();
        static int midasStep;
        static void Midas(Player p, string id, bool sig, Vector2 dir)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            if (sig)
            {
                Vector2 f = Feet(p);
                Sprite palm = TransmuteArt.HandBackSprites()[TransmuteArt.HandRiseFrames - 1];
                GildedFx.Pop("MidasPalm", palm, f + new Vector2(0f, -0.2f), 0f, 0.75f, 0.12f, 0.2f, 2);
                GildedFx.HitStop(0.07f);
                AlchemyArt.Nova(f, 2.6f, AlchemyArt.Gold); AlchemyArt.Clap(f, AlchemyArt.Gold); X.Shake(0.4f);
                X.Emit("FloorCraterMed", f, null); X.Emit("GlassCircleBreakEffect", f, GoldTint);
                GildedFx.Burst(f, 2.2f, 8, GildedFx.Gold);
                Hit(p, id, f, 2.4f, S(32));
                foreach (Enemy e in X.Around(f, 2.8f)) Aurified.Stack(e, id, 1);
                return;
            }
            float last; lastMidas.TryGetValue(0, out last);
            midasStep = Time.time - last < 0.8f ? (midasStep + 1) % 3 : 0;
            lastMidas[0] = Time.time;
            bool palmStrike = midasStep == 2;
            try { p.transform.position = X.Walled(Feet(p), Feet(p) + dir * (palmStrike ? 0.35f : 0.22f)); } catch (Exception) { } // a step into it
            Vector2 at = Body(p) + dir * (palmStrike ? 1.25f : 1f);
            float r = palmStrike ? 1.35f : 1.05f;
            if (!palmStrike)
            {
                GildedFx.Slash(Body(p) + dir * 0.75f, ang, 0.42f, midasStep == 1, GildedFx.Gold);
                AlchemyArt.Motes(at, 3, AlchemyArt.Gold, 0.5f, 0.8f);
            }
            else
            {
                Sprite palm = TransmuteArt.HandBackSprites()[2]; // the open hand from the cuff up, fingers along the strike
                SpriteRenderer sr = GildedFx.Pop("MidasPalm", palm, Body(p) - dir * 0.3f, ang - 90f, 0.6f, 0.1f, 0.16f, 6);
                if (sr != null) GildedFx.Spawn(Thrust(sr, dir));
                GildedFx.Sparks(at, 2, GildedFx.Pale, 1.1f);
                AlchemyArt.Ripple(at, AlchemyArt.Gold);
                X.Emit("GlassCircleBreakEffect", at, GoldTint);
                X.Shake(0.15f);
            }
            List<Enemy> struck = X.Around(at, r + 0.2f);
            Hit(p, id, at, r, S(palmStrike ? 18 : 10));
            foreach (Enemy e in struck) { Aurified.Stack(e, id, 1); GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 0.5f), palmStrike ? 1 : 0, GildedFx.Gold); } // twice as far toward gold (the hit counts one)
            if (palmStrike && struck.Count > 0) GildedFx.HitStop(0.05f);
        }

        // The palm shoved forward a short way.
        static IEnumerator Thrust(SpriteRenderer sr, Vector2 dir)
        {
            Vector2 from = sr.transform.position;
            for (float t = 0f; t < 0.06f && sr != null; t += Time.deltaTime) { sr.transform.position = AlchemyArt.SnapTo(from + dir * 0.6f * (t / 0.06f)); yield return null; }
        }

        // ---------- Auric Cleaver ----------
        // v2.4.57: bigger (a 24px blade, was 13), wider cuts, a trail of after-images, sparks on every hit.
        static IEnumerator Cleaver(Player p, string id, Vector2 dir)
        {
            Vector2 pos = Body(p), from = pos;
            SpriteRenderer sr = TransmuteArt.Renderer("AuricCleaver", TransmuteArt.BladeSprite(), pos);
            if (sr != null) sr.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            HashSet<Enemy> outHit = new HashSet<Enemy>(), backHit = new HashSet<Enemy>();
            float t = 0f, range = 5f, spin = 0f, nextGhost = 0f;
            bool back = false;
            GildedFx.Slash(Body(p) + dir * 0.6f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 0.35f, false, GildedFx.Gold); // the throw
            while (p != null && sr != null && t < 1.7f)
            {
                t += Time.deltaTime;
                spin -= Time.deltaTime * 1080f;
                Vector2 next;
                if (!back)
                {
                    float sp = Mathf.Lerp(14f, 5f, Vector2.Distance(from, pos) / range); // slowing at the far end, as it turns
                    next = pos + dir * sp * Time.deltaTime;
                    if (Vector2.Distance(from, next) >= range || (X.Walled(pos, next) - next).sqrMagnitude > 0.001f) back = true;
                }
                else
                {
                    Vector2 home = Body(p) - pos;
                    if (home.magnitude < 0.5f) break;
                    next = pos + home.normalized * 14f * Time.deltaTime;
                }
                pos = next;
                sr.transform.position = AlchemyArt.SnapTo(pos);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, spin);
                TransmuteArt.Sort(sr, pos - new Vector2(0f, 0.45f));
                if (Time.time >= nextGhost) { nextGhost = Time.time + 0.025f; GildedFx.Ghost(sr, new Color(1f, 0.85f, 0.4f, 0.5f), 0.12f); }
                if (UnityEngine.Random.value < 0.4f) AlchemyArt.Motes(pos, 1, AlchemyArt.Gold, 0.1f, 0.4f);
                foreach (Enemy e in X.Around(pos - new Vector2(0f, 0.3f), 1.1f))
                    if ((back ? backHit : outHit).Add(e)) { Hit(p, id, e.transform.position, 0.6f, S(9)); GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 0.5f), 1, GildedFx.Gold); X.Emit("GlassCircleBreakEffect", e.transform.position, GoldTint); }
                yield return null;
            }
            if (sr != null) { GildedFx.Sparks(sr.transform.position, 0, GildedFx.Pale); UnityEngine.Object.Destroy(sr.gameObject); }
        }

        // ---------- Quicksilver Lance (v2.4.70: rebuilt) ----------
        // You melt into a streak of living mercury: your body is gone, a chrome droplet drawn out into a lance shoots
        // forward (over chasms: you're airborne and the pit edge doesn't stop you), leaving a mirror trail; everything it
        // pierces takes quicksilver (silver stacks; gold enemies flash-freeze). At the end it splashes and the puddle
        // stands back up as you. If you stop over a hole you fall, as with any dash. Signature: longer, and the trail
        // lingers as a quicksilver streak on the floor.
        static readonly BoolVarStatMod Airborne = new BoolVarStatMod("HB_QuicksilverAir", true, 10);

        static Vector2 OverPits(Vector2 from, Vector2 to)
        {
            // walls stop it, pits don't: the wall-and-obstacle mask without any pit layers
            int mask = ChaosCollisions.layerAllWallAndObst;
            for (int i = 0; i < 32; i++) { string n = LayerMask.LayerToName(i) ?? ""; if (n.IndexOf("Pit", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Fall", StringComparison.OrdinalIgnoreCase) >= 0) mask &= ~(1 << i); }
            try { return Globals.GetLinecastVector(from, to, mask); } catch (Exception) { return to; }
        }

        static IEnumerator Quicksilver(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = Feet(p), to = OverPits(from, from + dir * (sig ? 9f : 6.8f));
            float time = sig ? 0.26f : 0.21f, t0 = Time.time;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(time + 0.2f, false); } catch (Exception) { }
            try { p.airborneStat.Modify(Airborne, true); } catch (Exception) { }
            try { p.TogglePreventFallCollider(false); } catch (Exception) { }
            SpriteRenderer body = p.spriteRenderer;
            Color orig = body != null ? body.color : Color.white;
            HashSet<Enemy> passed = new HashSet<Enemy>();
            List<Vector2> trail = new List<Vector2>();
            Sprite[] lance = TransmuteArt.MercuryLances(), splash = TransmuteArt.MercurySplashes();
            // it melts: a little splash where you stood
            GildedFx.Play(splash, 0, 2, from, 0f, 0.04f, Color.white, 1.1f, false, 2);
            SpriteRenderer sr = TransmuteArt.Renderer("QuicksilverLance", lance[0], from + new Vector2(0f, 0.45f));
            if (sr != null) { sr.transform.rotation = Quaternion.Euler(0f, 0f, ang); sr.transform.localScale = new Vector3(1.35f, 1.35f, 1f); sr.sortingOrder += 12; }
            try
            {
                if (body != null) body.color = new Color(orig.r, orig.g, orig.b, 0f); // you are the mercury now
                float nextGhost = 0f;
                while (p != null && Time.time - t0 < time)
                {
                    float k = (Time.time - t0) / time;
                    Vector2 at = Vector2.Lerp(from, to, 1f - (1f - k) * (1f - k)); // fast out, easing in
                    p.transform.position = at;
                    trail.Add(at);
                    if (sr != null)
                    {
                        sr.transform.position = AlchemyArt.SnapTo(at + new Vector2(0f, 0.45f));
                        sr.sprite = lance[(int)((Time.time - t0) / 0.035f) % lance.Length];
                        if (Time.time >= nextGhost) { nextGhost = Time.time + 0.02f; GildedFx.Ghost(sr, new Color(0.86f, 0.92f, 1f, 0.55f), 0.16f); } // the mirror trail
                    }
                    if (UnityEngine.Random.value < 0.5f) AlchemyArt.Motes(at + new Vector2(0f, 0.3f), 1, X4.Silver, 0.2f, 0.2f);
                    foreach (Enemy e in X.Around(at, 1.1f)) if (passed.Add(e)) { Flow(p, id, e); GildedFx.Slash((Vector2)e.transform.position + new Vector2(0f, 0.5f), ang, 0.45f, false, GildedFx.Silver); }
                    yield return null;
                }
            }
            finally
            {
                if (body != null) body.color = orig;
                if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
                if (p != null) { try { p.airborneStat.Modify(Airborne, false); } catch (Exception) { } try { p.TogglePreventFallCollider(true); } catch (Exception) { } }
            }
            if (p == null) yield break;
            p.transform.position = to;
            // it splashes, and stands back up as you
            GildedFx.Play(splash, 0, splash.Length, to, 0f, 0.05f, Color.white, sig ? 1.6f : 1.3f, false, 2);
            AlchemyArt.Ripple(to, X4.Silver);
            GildedFx.Sparks(to + new Vector2(0f, 0.4f), sig ? 2 : 1, GildedFx.Silver);
            if (passed.Count > 0) GildedFx.HitStop(0.03f);
            if (!sig) yield break;
            // the silver trail lingers
            HashSet<Enemy> touched = new HashSet<Enemy>(passed);
            for (float t = 0f; t < 2f && p != null; t += 0.2f)
            {
                for (int i = 0; i < trail.Count; i += 3)
                {
                    if (UnityEngine.Random.value < 0.3f) AlchemyArt.Motes(trail[i], 1, X4.Silver, 0.2f, 0.4f);
                    foreach (Enemy e in X.Around(trail[i], 0.8f)) if (touched.Add(e)) Flow(p, id, e);
                }
                yield return new WaitForSeconds(0.2f);
            }
        }

        static void Flow(Player p, string id, Enemy e)
        {
            EnemyGilded g = e.GetComponent<EnemyGilded>();
            bool gold = g != null && g.On;
            Hit(p, id, e.transform.position, 0.6f, S(10));
            if (gold) EnemyGilded.Put(e, p, id, 1f, true); // flash-frozen: brittle
            else Aurified.Stack(e, id, 2);
            AlchemyArt.Motes((Vector2)e.transform.position + new Vector2(0f, 0.5f), 4, X4.Silver, 0.3f, 1f);
            GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 0.5f), gold ? 2 : 1, gold ? GildedFx.Pale : GildedFx.Silver);
        }

        // ---------- Mint Step ----------
        static IEnumerator Mint(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = Feet(p), to = X.Walled(from, from + dir * 5f);
            if (sig) Stamp(p, id, from, true);
            float time = 0.16f, t0 = Time.time;
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(time + 0.25f, false); } catch (Exception) { }
            while (p != null && Time.time - t0 < time) { Vector2 at = Vector2.Lerp(from, to, (Time.time - t0) / time); p.transform.position = at; AlchemyArt.Motes(at + new Vector2(0f, 0.4f), 2, AlchemyArt.Gold, 0.3f, 0.6f); GildedFx.Ghost(p.spriteRenderer, new Color(1f, 0.85f, 0.45f, 0.55f), 0.2f); yield return null; }
            if (p == null) yield break;
            p.transform.position = to;
            Stamp(p, id, to, sig);
        }

        static void Stamp(Player p, string id, Vector2 at, bool gild)
        {
            AlchemyArt.Circle(AlchemyArt.Design.Node, at, 1.8f, 0.9f, AlchemyArt.Gold, null, () => true, 6f, AlchemyArt.GSun);
            AlchemyArt.Clap(at, AlchemyArt.Gold, true);
            X.Emit("GlassCircleBreakEffect", at, GoldTint);
            X.Emit("FloorCraterMed", at, null);
            GildedFx.Spawn(CoinDrop(at)); // v2.4.57: the coin itself, struck into the floor
            GildedFx.Burst(at, 1.6f, 5, GildedFx.Gold);
            X.Shake(0.18f);
            Hit(p, id, at, 1.8f, S(12));
            foreach (Enemy e in X.Around(at, 1.8f)) { if (gild) EnemyGilded.Put(e, p, id, 2.5f, false); else Aurified.Stack(e, id, 2); }
        }

        // A big gold coin falls onto the spot, squashes as it's stamped, glints and fades.
        static IEnumerator CoinDrop(Vector2 at)
        {
            SpriteRenderer sr = TransmuteArt.Renderer("MintCoin", TransmuteArt.CoinSprite(), at + new Vector2(0f, 1.6f));
            if (sr == null) yield break;
            sr.sortingOrder += 4;
            for (float t = 0f; t < 0.08f && sr != null; t += Time.deltaTime) { float u = t / 0.08f; sr.transform.position = AlchemyArt.SnapTo(at + new Vector2(0f, 1.6f * (1f - u * u) + 0.3f)); sr.transform.localScale = new Vector3(1.6f, 1.6f, 1f); yield return null; }
            for (float t = 0f; t < 0.1f && sr != null; t += Time.deltaTime) { float u = t / 0.1f; sr.transform.position = AlchemyArt.SnapTo(at + new Vector2(0f, 0.3f)); sr.transform.localScale = new Vector3(1.6f + 0.4f * Mathf.Sin(u * Mathf.PI), 1.6f - 0.6f * Mathf.Sin(u * Mathf.PI), 1f); yield return null; }
            if (sr != null) GildedFx.Sparks(at + new Vector2(-0.3f, 0.7f), 1, GildedFx.Pale, 0.8f);
            yield return new WaitForSeconds(0.25f);
            for (float t = 0f; t < 0.25f && sr != null; t += Time.deltaTime) { sr.color = new Color(1f, 1f, 1f, 1f - t / 0.25f); yield return null; }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        // ---------- Gold Leaf Storm ----------
        // v2.4.58: the game's own spinning wind ring (Air Spinner's burst), gilded, whirls round you while big tumbling
        // gold leaves (4-frame tumble, after-image trails) orbit in two layers and cut what they touch.
        const string SpinnerSheet = "Assets/Sprites/Effects/Wind/AirSpinnerBurst.png";
        static IEnumerator LeafStorm(Player p, string id, bool sig)
        {
            int n = sig ? 16 : 12;
            float end = Time.time + (sig ? 9f : 6f), R = sig ? 2.4f : 1.8f;
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold);
            Sprite[] tumble = TransmuteArt.LeafTumbleSprites(), ring = GildedFx.Sheet(SpinnerSheet);
            float ringScale = ring != null && ring.Length > 0 ? R * 2.3f / (ring[0].rect.width / AlchemyArt.PPU) : 1f;
            SpriteRenderer[] leaves = new SpriteRenderer[n];
            float[] ph = new float[n], rad = new float[n], sp = new float[n], spin = new float[n];
            for (int i = 0; i < n; i++)
            {
                leaves[i] = TransmuteArt.Renderer("GoldLeaf", tumble[0], Body(p));
                ph[i] = i * Mathf.PI * 2f / n;
                rad[i] = R * (i % 2 == 0 ? UnityEngine.Random.Range(0.85f, 1.05f) : UnityEngine.Random.Range(0.5f, 0.7f)); // an outer and an inner layer
                sp[i] = (i % 2 == 0 ? 1f : 1.35f) * UnityEngine.Random.Range(3f, 4f);
                spin[i] = UnityEngine.Random.Range(0f, 360f);
            }
            GildedFx.Burst(Body(p), R, 6, GildedFx.Gold);
            Dictionary<Enemy, float> next = new Dictionary<Enemy, float>();
            float nextRing = 0f, nextGhost = 0f; bool mirror = false;
            while (p != null && Time.time < end)
            {
                Vector2 c = Body(p);
                if (Time.time >= nextRing && ring != null)
                {
                    nextRing = Time.time + 0.32f; mirror = !mirror;
                    SpriteRenderer w = GildedFx.Play(ring, 0, ring.Length, Feet(p) + new Vector2(0f, 0.3f), 0f, 0.04f, new Color(1f, 0.85f, 0.4f, 0.75f), ringScale, mirror, -2);
                    if (w != null) w.transform.localScale = new Vector3(mirror ? -ringScale : ringScale, ringScale * 0.62f, 1f); // flattened onto the floor
                }
                bool ghost = Time.time >= nextGhost;
                if (ghost) nextGhost = Time.time + 0.07f;
                for (int i = 0; i < n; i++)
                {
                    if (leaves[i] == null) continue;
                    ph[i] += sp[i] * Time.deltaTime;
                    spin[i] += Time.deltaTime * 420f;
                    float r = rad[i] * (0.88f + 0.12f * Mathf.Sin(Time.time * 3f + i));
                    Vector2 at = c + new Vector2(Mathf.Cos(ph[i]) * r, Mathf.Sin(ph[i]) * r * 0.6f + 0.25f * Mathf.Sin(Time.time * 5f + i * 1.7f));
                    leaves[i].transform.position = AlchemyArt.SnapTo(at);
                    leaves[i].sprite = tumble[(int)(Time.time * 12f + i) % tumble.Length]; // tumbling
                    leaves[i].transform.rotation = Quaternion.Euler(0f, 0f, spin[i]);
                    TransmuteArt.Sort(leaves[i], at - new Vector2(0f, 0.45f));
                    if (ghost && i % 2 == 0) GildedFx.Ghost(leaves[i], new Color(1f, 0.85f, 0.4f, 0.45f), 0.14f);
                    foreach (Enemy e in X.Around(at - new Vector2(0f, 0.3f), 0.6f))
                    {
                        float t;
                        if (next.TryGetValue(e, out t) && Time.time < t) continue;
                        next[e] = Time.time + 0.3f;
                        Hit(p, id, e.transform.position, 0.5f, S(5));
                        GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 0.5f), 0, GildedFx.Gold, 0.9f);
                        GildedFx.Slash((Vector2)e.transform.position + new Vector2(0f, 0.5f), Mathf.Atan2(at.y - c.y, at.x - c.x) * Mathf.Rad2Deg + 90f, 0.18f, i % 2 == 0, GildedFx.Gold); // the leaf's cut
                    }
                }
                yield return null;
            }
            // the storm scatters: the leaves fly outward and fade
            if (p != null) GildedFx.Burst(Body(p), R * 1.2f, 8, GildedFx.Gold);
            Vector2 cc = p != null ? Body(p) : Vector2.zero;
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                for (int i = 0; i < n; i++)
                {
                    if (leaves[i] == null) continue;
                    Vector2 d = ((Vector2)leaves[i].transform.position - cc); d = d.sqrMagnitude > 0.001f ? d.normalized : Vector2.up;
                    leaves[i].transform.position += (Vector3)(d * 9f * Time.deltaTime);
                    leaves[i].color = new Color(1f, 1f, 1f, 1f - t / 0.3f);
                }
                yield return null;
            }
            foreach (SpriteRenderer l in leaves) if (l != null) UnityEngine.Object.Destroy(l.gameObject);
        }

        // ---------- Crucible ----------
        static IEnumerator Crucible(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 at = X.AimPoint(p, dir, 8f);
            float R = sig ? 2.8f : 2.2f, end = Time.time + (sig ? 7f : 5f);
            Sprite[] frames = TransmuteArt.PoolSprites();
            SpriteRenderer pool = TransmuteArt.Renderer("Crucible", frames[0], at);
            if (pool != null)
            {
                pool.transform.localScale = new Vector3(R * 2f / (TransmuteArt.PoolW / AlchemyArt.PPU), R * 2f / (TransmuteArt.PoolW / AlchemyArt.PPU), 1f);
                Player me = Elites.Player0; if (me != null && me.spriteRenderer != null) { pool.sortingLayerID = me.spriteRenderer.sortingLayerID; pool.sortingOrder = me.spriteRenderer.sortingOrder - 20; } // on the floor
            }
            AlchemyArt.Circle(AlchemyArt.Design.Vessel, at, R + 0.2f, end - Time.time + 0.3f, AlchemyArt.Gold, null, null, 3f, AlchemyArt.GSun);
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold);
            HashSet<Enemy> inside = new HashSet<Enemy>();
            float nextTick = 0f;
            while (p != null && Time.time < end)
            {
                if (pool != null) pool.sprite = frames[(int)(Time.time / 0.15f) % frames.Length];
                if (UnityEngine.Random.value < 0.3f) AlchemyArt.Motes(at + UnityEngine.Random.insideUnitCircle * R * 0.8f, 1, AlchemyArt.Gold, 0.1f, 0.9f);
                if (Time.time >= nextTick)
                {
                    nextTick = Time.time + 0.5f;
                    HashSet<Enemy> now = new HashSet<Enemy>(X.Around(at, R));
                    foreach (Enemy e in now) Hit(p, id, e.transform.position, 0.5f, S(6), ElementType.Fire, 0.15f);
                    foreach (Enemy e in inside)
                        if (!now.Contains(e) && X.Alive(e)) { EnemyGilded g = e.GetComponent<EnemyGilded>(); if (g != null && g.On) { EnemyGilded.Put(e, p, id, 1.4f, true); AlchemyArt.Motes(e.transform.position, 6, AlchemyArt.Gold, 0.3f, 1f); } } // it hardens
                    inside = now;
                }
                yield return null;
            }
            if (pool != null)
            {
                for (float t = 0f; t < 0.4f && pool != null; t += Time.deltaTime) { pool.color = new Color(1f, 1f, 1f, 1f - t / 0.4f); yield return null; }
                if (pool != null) UnityEngine.Object.Destroy(pool.gameObject);
            }
        }

        // ---------- Golden Cage ----------
        static readonly HashSet<Enemy> caged = new HashSet<Enemy>();
        internal static bool Caged(Enemy e) { return e != null && caged.Contains(e); }

        static IEnumerator Cage(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 at = X.AimPoint(p, dir, 8f);
            float R = sig ? 3f : 2.4f, end = Time.time + (sig ? 6f : 4f);
            int n = sig ? 16 : 12;
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold);
            AlchemyArt.Circle(AlchemyArt.Design.Squared, at, R, end - Time.time + 0.3f, AlchemyArt.Gold, null, null, 3f, AlchemyArt.GSun);
            Sprite[] frames = TransmuteArt.BarFramesSprites();
            List<SpriteRenderer> bars = new List<SpriteRenderer>();
            for (int i = 0; i < n; i++) { Vector2 b = at + (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / n) * new Vector3(R, R * 0.62f, 0f)); bars.Add(TransmuteArt.Renderer("CageBar", frames[0], b)); }
            List<Enemy> held = X.Around(at, R);
            foreach (Enemy e in held) caged.Add(e);
            for (int f = 0; f < frames.Length; f++) { foreach (SpriteRenderer b in bars) if (b != null) b.sprite = frames[f]; yield return new WaitForSeconds(0.035f); }
            Hit(p, id, at, R, S(12));
            GildedFx.Burst(at, R, 10, GildedFx.Gold); // v2.4.57: the bars ring as they lock
            X.Shake(0.2f);
            float nextTick = Time.time + 1f;
            try
            {
                while (p != null && Time.time < end)
                {
                    foreach (Enemy e in held)
                    {
                        if (!X.Alive(e) || e is Boss) continue;
                        Vector2 d = (Vector2)e.transform.position - at;
                        Vector2 ell = new Vector2(d.x / R, d.y / (R * 0.62f));
                        if (ell.magnitude > 0.92f) e.transform.position = at + new Vector2(ell.normalized.x * R * 0.9f, ell.normalized.y * R * 0.62f * 0.9f); // the bars hold it in
                    }
                    if (Time.time >= nextTick) { nextTick = Time.time + 1f; foreach (Enemy e in held) if (X.Alive(e)) { Hit(p, id, e.transform.position, 0.5f, S(5)); AlchemyArt.Chain(at, e.transform.position, AlchemyArt.Gold, true, 20f); } }
                    yield return null;
                }
            }
            finally { foreach (Enemy e in held) caged.Remove(e); }
            for (int f = frames.Length - 1; f >= 0; f--) { foreach (SpriteRenderer b in bars) if (b != null) b.sprite = frames[f]; yield return new WaitForSeconds(0.03f); }
            foreach (SpriteRenderer b in bars) if (b != null) UnityEngine.Object.Destroy(b.gameObject);
        }

        // ---------- Philosopher's Hoard ----------
        static void Hoard(Player p, string id, bool sig)
        {
            List<Enemy> gold = new List<Enemy>(), silver = new List<Enemy>();
            foreach (Enemy e in X.Around(Feet(p), 12f))
            {
                EnemyGilded g = e.GetComponent<EnemyGilded>();
                if (g != null && g.On) gold.Add(e);
                else { Aurified a = e.GetComponent<Aurified>(); if (a != null && a.Silver) silver.Add(e); }
            }
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, Feet(p), 1.6f, 1f, AlchemyArt.Gold, p.transform, () => true, 6f, AlchemyArt.GSun);
            if (gold.Count == 0 && silver.Count == 0)
            {
                AlchemyArt.Nova(Feet(p), 2f, AlchemyArt.Gold);
                Hit(p, id, Feet(p), 2f, S(16));
                foreach (Enemy e in X.Around(Feet(p), 2.2f)) Aurified.Stack(e, id, 1);
                return;
            }
            int dmg = S(30 + 8 * Mathf.Min(6, gold.Count));
            if (gold.Count > 0) GildedFx.HitStop(0.06f + 0.01f * Mathf.Min(6, gold.Count));
            foreach (Enemy e in gold)
            {
                Vector2 at = e.transform.position;
                AlchemyArt.Stream(at, p.transform, 6, AlchemyArt.Gold);
                AlchemyArt.Nova(at, sig ? 1.6f : 1f, AlchemyArt.Gold);
                X.Emit("GlassCircleBreakEffect", at, GoldTint);
                GildedFx.Sparks(at + new Vector2(0f, 0.5f), 2, GildedFx.Pale, 1.2f);
                GildedFx.Burst(at, 0.9f, 4, GildedFx.Gold);
                Hit(p, id, at, sig ? 1.6f : 0.7f, dmg);
                Enemy v = e;
                AlchemyArt.After(0.15f, () => { if (v != null && v.health != null && v.health.CurrentHealthValue <= 0) try { LootManager.DropGold(v.transform.position, 3 + Mathf.Max(0, GameController.tierCount) * 2); } catch (Exception) { } });
            }
            foreach (Enemy e in silver) EnemyGilded.Put(e, p, id, 3f, false);
            X.Shake(0.15f + 0.05f * Mathf.Min(6, gold.Count));
        }

        // ---------- Electrum Arc ----------
        // v2.4.58: works on its own now (it leaned on other gold arcana): electrum is gold and silver alloyed, so every
        // enemy it strikes is turned silver at once, a silver one gold, and a gold one is struck twice as hard and
        // flash-frozen (brittle). It leaps between up to six enemies (nine on the signature); a lone enemy is struck
        // again and again by the returning arc.
        static IEnumerator Electrum(Player p, string id, bool sig)
        {
            int leaps = sig ? 9 : 6;
            Dictionary<Enemy, int> struck = new Dictionary<Enemy, int>();
            Vector2 from = Body(p);
            AlchemyArt.Clap(Feet(p), ElectrumPal, true);
            GildedFx.Sparks(Body(p) + new Vector2(0f, 0.3f), 1, GildedFx.Pale);
            for (int i = 0; i < leaps && p != null; i++)
            {
                Enemy best = null; float bestScore = float.MaxValue;
                foreach (Enemy e in X.Around(from, i == 0 ? 8f : 5f))
                {
                    int times; struck.TryGetValue(e, out times);
                    float score = Vector2.Distance(from, e.transform.position) + times * 20f; // fresh enemies first, then back to the struck ones
                    if (score < bestScore) { bestScore = score; best = e; }
                }
                if (best == null) break;
                int n0; struck.TryGetValue(best, out n0); struck[best] = n0 + 1;
                Vector2 to = (Vector2)best.transform.position + new Vector2(0f, 0.4f);
                if ((to - from).sqrMagnitude < 0.3f) from = Body(p); // the same enemy again: the arc returns from you
                AlchemyArt.Chain(from, to, ElectrumPal, false, 30f);
                AlchemyArt.Chain(from, to, AlchemyArt.Spark, false, 35f);
                EnemyGilded bg = best.GetComponent<EnemyGilded>();
                Aurified am = best.GetComponent<Aurified>();
                bool gold = bg != null && bg.On, silver = am != null && am.Silver;
                int dmg = S(gold ? 32 : 18); if (n0 > 0) dmg = Mathf.RoundToInt(dmg * 0.6f); // a returning arc hits softer
                Hit(p, id, best.transform.position, 0.7f, dmg, ElementType.Lightning, 0.3f);
                if (gold) EnemyGilded.Put(best, p, id, 0.9f, true);   // flash-frozen
                else Aurified.Stack(best, id, silver ? 3 : 2);        // silver at once, or silver to gold (the hit counts one)
                X.Emit("LightningHitEffectLarge", best.transform.position, null);
                GildedFx.Sparks(to, gold ? 2 : 1, gold ? GildedFx.Pale : (i % 2 == 0 ? GildedFx.Gold : GildedFx.Silver), 1.1f);
                if (gold) GildedFx.HitStop(0.03f);
                from = to;
                yield return new WaitForSeconds(0.07f);
            }
        }

        // ---------- Gemini ----------
        // v2.4.58: an agent arcana. Castor (gold, a sun mask) and Pollux (silver, a moon mask), floating hooded twins in
        // the way of the game's agents, fight beside you for 12s, taking turns: a gold shot (a step toward gold) and a
        // silver shot (a step toward gold, and it slows). Signature: 15s, and every fourth volley they cast together, a
        // bolt of electrum that leaps between three enemies.
        sealed class Twin
        {
            internal SpriteRenderer Sr, Shadow;
            internal Sprite[] Frames;
            internal bool Silver;
            internal Vector2 Pos;
            internal float CastUntil;
        }

        static Sprite shadowSprite;
        static Sprite ShadowSprite()
        {
            if (shadowSprite != null) return shadowSprite;
            const int W = 14, H = 5;
            Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float e = Mathf.Pow((x + 0.5f - 7f) / 7f, 2) + Mathf.Pow((y + 0.5f - 2.5f) / 2.5f, 2); px[y * W + x] = new Color32(10, 6, 14, (byte)(e <= 0.55f ? 90 : e <= 1f ? 50 : 0)); }
            t.SetPixels32(px); t.Apply(false, true);
            shadowSprite = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), AlchemyArt.PPU);
            return shadowSprite;
        }

        static Twin MakeTwin(Player p, bool silver)
        {
            Twin t = new Twin { Silver = silver, Frames = TransmuteArt.TwinSprites(silver), Pos = Feet(p) + new Vector2(silver ? 1f : -1f, 0.2f) };
            t.Sr = TransmuteArt.Renderer(silver ? "Pollux" : "Castor", t.Frames[0], t.Pos);
            t.Shadow = TransmuteArt.Renderer("TwinShadow", ShadowSprite(), t.Pos);
            if (t.Sr != null) UnityEngine.Object.Destroy(t.Sr.gameObject, 20f);
            if (t.Shadow != null) UnityEngine.Object.Destroy(t.Shadow.gameObject, 20f);
            GildedFx.Sparks(t.Pos + new Vector2(0f, 0.8f), 1, silver ? GildedFx.Silver : GildedFx.Gold);
            AlchemyArt.Ripple(t.Pos, silver ? X4.Silver : AlchemyArt.Gold);
            return t;
        }

        static void PlaceTwin(Twin t, Vector2 want, Enemy target, int i)
        {
            t.Pos = Vector2.Lerp(t.Pos, want, Mathf.Clamp01(6f * Time.deltaTime));
            float bob = 0.12f * Mathf.Sin(Time.time * 4f + i * Mathf.PI);
            Vector2 at = t.Pos + new Vector2(0f, 0.55f + bob); // floating
            if (t.Sr != null)
            {
                t.Sr.transform.position = AlchemyArt.SnapTo(at);
                t.Sr.sprite = t.Frames[Time.time < t.CastUntil ? 2 : ((int)(Time.time * 5f) % 2)];
                if (target != null) t.Sr.flipX = target.transform.position.x < t.Pos.x; // facing its target (the casting arm is on its right)
                TransmuteArt.Sort(t.Sr, t.Pos);
            }
            if (t.Shadow != null) { t.Shadow.transform.position = AlchemyArt.SnapTo(t.Pos); TransmuteArt.Sort(t.Shadow, t.Pos); t.Shadow.sortingOrder -= 3; }
        }

        static IEnumerator Gemini(Player p, string id, bool sig)
        {
            float end = Time.time + (sig ? 15f : 12f), nextShot = Time.time + 0.4f;
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, Feet(p), 1.4f, 1f, AlchemyArt.Gold, p.transform, null, 5f, AlchemyArt.GMercury);
            Twin[] tw = { MakeTwin(p, false), MakeTwin(p, true) };
            int turn = 0, volley = 0;
            try
            {
                while (p != null && Time.time < end)
                {
                    Enemy target = X.Nearest(Feet(p), 9f);
                    for (int i = 0; i < 2; i++)
                    {
                        float side = i == 0 ? -1f : 1f;
                        Vector2 want = Feet(p) + new Vector2(side * 1.15f, 0.35f + 0.15f * Mathf.Sin(Time.time * 1.3f + i));
                        PlaceTwin(tw[i], want, target, i);
                    }
                    if (target != null && Time.time >= nextShot)
                    {
                        nextShot = Time.time + 0.42f;
                        Twin t = tw[turn % 2];
                        turn++;
                        if (turn % 2 == 0) volley++;
                        if (sig && volley > 0 && volley % 4 == 0 && turn % 2 == 0)
                        {
                            foreach (Twin x in tw) x.CastUntil = Time.time + 0.3f;
                            p.StartCoroutine(Fused(p, id, tw[0].Pos + new Vector2(0f, 1f), tw[1].Pos + new Vector2(0f, 1f)));
                        }
                        else
                        {
                            t.CastUntil = Time.time + 0.22f;
                            Vector2 hand = t.Pos + new Vector2(t.Sr != null && t.Sr.flipX ? -0.6f : 0.6f, 1.15f);
                            p.StartCoroutine(Shot(p, id, t.Silver, hand, target));
                        }
                    }
                    yield return null;
                }
            }
            finally
            {
                foreach (Twin t in tw)
                {
                    if (t.Sr != null) { GildedFx.Sparks(t.Sr.transform.position, 1, t.Silver ? GildedFx.Silver : GildedFx.Gold); AlchemyArt.Motes(t.Sr.transform.position, 8, t.Silver ? X4.Silver : AlchemyArt.Gold, 0.4f, 1.4f); UnityEngine.Object.Destroy(t.Sr.gameObject); }
                    if (t.Shadow != null) UnityEngine.Object.Destroy(t.Shadow.gameObject);
                }
            }
        }

        // A shot: a glowing orb with an after-image trail, homing a little toward its target.
        static IEnumerator Shot(Player p, string id, bool silver, Vector2 from, Enemy target)
        {
            Color tint = silver ? GildedFx.Silver : GildedFx.Gold;
            GildedFx.Sparks(from, 0, tint, 0.7f);
            SpriteRenderer sr = TransmuteArt.Renderer(silver ? "PolluxShot" : "CastorShot", TransmuteArt.TwinShotSprite(silver), from);
            if (sr != null) sr.sortingOrder += 6;
            Vector2 pos = from, aim = target != null ? (Vector2)target.transform.position + new Vector2(0f, 0.5f) : from + Vector2.right;
            Vector2 vel = (aim - from).normalized * 11f;
            float nextGhost = 0f;
            for (float t = 0f; t < 1f && p != null && sr != null; t += Time.deltaTime)
            {
                if (target != null && X.Alive(target)) { Vector2 want = ((Vector2)target.transform.position + new Vector2(0f, 0.5f) - pos).normalized * 11f; vel = Vector2.Lerp(vel, want, Mathf.Clamp01(8f * Time.deltaTime)); }
                Vector2 next = pos + vel * Time.deltaTime;
                if ((X.Walled(pos, next) - next).sqrMagnitude > 0.001f) break;
                pos = next;
                sr.transform.position = AlchemyArt.SnapTo(pos);
                TransmuteArt.Sort(sr, pos - new Vector2(0f, 0.5f));
                sr.sortingOrder += 6;
                if (Time.time >= nextGhost) { nextGhost = Time.time + 0.02f; GildedFx.Ghost(sr, new Color(tint.r, tint.g, tint.b, 0.55f), 0.12f); }
                Enemy hitE = X.Nearest(pos - new Vector2(0f, 0.5f), 0.55f);
                if (hitE != null)
                {
                    Hit(p, id, hitE.transform.position, 0.5f, S(9), silver ? ElementType.Water : ElementType.Neutral, silver ? 0.3f : 0f);
                    GildedFx.Sparks(pos, 1, tint, 1f);
                    X.Emit("GlassCircleBreakEffect", pos, tint);
                    break;
                }
                yield return null;
            }
            if (sr != null) { AlchemyArt.Motes(sr.transform.position, 3, silver ? X4.Silver : AlchemyArt.Gold, 0.15f, 0.8f); UnityEngine.Object.Destroy(sr.gameObject); }
        }

        // The signature's fused cast: both twins' orbs meet between them and leap as electrum through three enemies.
        static IEnumerator Fused(Player p, string id, Vector2 a, Vector2 b)
        {
            Vector2 mid = (a + b) * 0.5f + new Vector2(0f, 0.3f);
            AlchemyArt.Chain(a, mid, AlchemyArt.Gold, false, 20f);
            AlchemyArt.Chain(b, mid, X4.Silver, false, 20f);
            GildedFx.Sparks(mid, 2, GildedFx.Pale, 1.2f);
            yield return new WaitForSeconds(0.1f);
            Vector2 from = mid;
            HashSet<Enemy> done = new HashSet<Enemy>();
            for (int i = 0; i < 3 && p != null; i++)
            {
                Enemy best = null; float bd = float.MaxValue;
                foreach (Enemy e in X.Around(from, 7f)) { if (done.Contains(e)) continue; float d = Vector2.Distance(from, e.transform.position); if (d < bd) { bd = d; best = e; } }
                if (best == null) break;
                done.Add(best);
                Vector2 to = (Vector2)best.transform.position + new Vector2(0f, 0.4f);
                AlchemyArt.Chain(from, to, ElectrumPal, false, 30f);
                Hit(p, id, best.transform.position, 0.8f, S(22), ElementType.Lightning, 0.3f);
                Aurified.Stack(best, id, 2);
                GildedFx.Sparks(to, 2, GildedFx.Pale, 1.1f);
                X.Emit("LightningHitEffectLarge", best.transform.position, null);
                from = to;
                yield return new WaitForSeconds(0.06f);
            }
        }

        // Electrum Coil relic: a shatter arcs to the nearest gold enemy within 5 and bursts it too.
        static bool coiling;
        internal static void Coil(Enemy from, Vector2 at)
        {
            if (coiling) return;
            Enemy best = null; float bd = 25f;
            foreach (Enemy e in X.Around(at, 5f))
            {
                if (e == from) continue;
                EnemyGilded g = e.GetComponent<EnemyGilded>();
                if (g == null || !g.On) continue;
                float d = ((Vector2)e.transform.position - at).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            if (best == null) return;
            Enemy target = best;
            AlchemyArt.Chain(at + new Vector2(0f, 0.4f), (Vector2)target.transform.position + new Vector2(0f, 0.4f), ElectrumPal, false, 30f);
            AlchemyArt.After(0.1f, () =>
            {
                if (target == null) return;
                EnemyGilded g = target.GetComponent<EnemyGilded>();
                if (g == null || !g.On) return;
                coiling = true;
                try { Player p = Elites.Player0; if (p != null) Hit(p, "AlchemicalXElectrum", target.transform.position, 0.8f, S(20), ElementType.Lightning, 0.2f); g.Shatter(); }
                finally { coiling = false; }
            });
        }

        // ---------- Golden Rain ----------
        static IEnumerator Rain(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 at = X.AimPoint(p, dir, 9f);
            float R = 3f;
            int n = sig ? 20 : 10;
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, at, R, 2.2f, AlchemyArt.Gold, null, null, 4f, AlchemyArt.GSun);
            for (int i = 0; i < n && p != null; i++)
            {
                Enemy target = UnityEngine.Random.value < 0.5f ? X.Nearest(at + UnityEngine.Random.insideUnitCircle * R, 1.5f) : null;
                Vector2 spot = target != null ? (Vector2)target.transform.position : at + UnityEngine.Random.insideUnitCircle * R;
                p.StartCoroutine(Ingot(p, id, spot, 1));
                yield return new WaitForSeconds(sig ? 0.06f : 0.1f);
            }
            if (sig && p != null) { yield return new WaitForSeconds(0.25f); p.StartCoroutine(Ingot(p, id, at, 3)); }
        }

        static IEnumerator Ingot(Player p, string id, Vector2 spot, int scale)
        {
            SpriteRenderer sr = TransmuteArt.Renderer("GoldIngot", TransmuteArt.IngotSprite(), spot + new Vector2(0f, 4.5f));
            if (sr != null) { sr.transform.localScale = new Vector3(scale * 1.5f, scale * 1.5f, 1f); sr.sortingOrder += 10; } // v2.4.57: bigger ingots
            X.Warn(spot, 0.5f * scale, 0.3f, GoldTint);
            float dur = 0.3f;
            for (float t = 0f; t < dur && sr != null; t += Time.deltaTime) { float u = t / dur; sr.transform.position = AlchemyArt.SnapTo(spot + new Vector2(0f, 4.5f * (1f - u * u))); yield return null; }
            if (p != null)
            {
                Hit(p, id, spot, 0.8f * scale, S(scale > 1 ? 40 : 10));
                AlchemyArt.Motes(spot, 4 * scale, AlchemyArt.Gold, 0.3f * scale, 1.4f);
                GildedFx.Sparks(spot + new Vector2(0f, 0.3f), scale > 1 ? 2 : 0, GildedFx.Gold, scale > 1 ? 1.6f : 0.9f);
                if (scale > 1) { GildedFx.Burst(spot, 2f, 8, GildedFx.Gold); GildedFx.HitStop(0.08f); }
                X.Emit(scale > 1 ? "FloorCraterMed" : "GlassCircleBreakEffect", spot, GoldTint);
                if (scale > 1) { AlchemyArt.Nova(spot, 2f, AlchemyArt.Gold); X.Shake(0.4f); foreach (Enemy e in X.Around(spot, 2f)) Aurified.Stack(e, id, 2); }
            }
            yield return new WaitForSeconds(scale > 1 ? 0.5f : 0.25f);
            if (sr != null)
            {
                for (float t = 0f; t < 0.25f && sr != null; t += Time.deltaTime) { sr.color = new Color(1f, 1f, 1f, 1f - t / 0.25f); yield return null; }
                if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
            }
        }
    }
}
