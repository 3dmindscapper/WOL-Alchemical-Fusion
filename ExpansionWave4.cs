using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.52: the fourth wave: transmutation. Seven Alchemy arcana, each turning one thing into another on screen, with
    // one showpiece drawn in pixel art (AlchemyArt, TransmuteArt). Like every Alchemy arcana they stay hidden until the
    // Primordial Alchemist falls, then each unlocks on its own condition.
    internal static class ExpansionWave4
    {
        internal static readonly string[] Ids =
        {
            "AlchemicalXProjection", "AlchemicalXChrysopoeia", "AlchemicalXAurumFist", "AlchemicalXTriaPrima",
            "AlchemicalXConjunction", "AlchemicalXSublimation", // v2.4.53: the Red Lion is a Fire arcana
            "AlchemicalXTwoDragons", "AlchemicalXHomunculi", // v2.4.53
        };

        static bool RelicsOpen(params string[] ids)
        {
            foreach (string id in ids) { AlchemyRelicDef d = AlchemyRelics.Def(id); if (d == null || !AlchemyRelics.Unlocked(d)) return false; }
            return true;
        }

        internal static AlchemicalArcanaDef[] Defs()
        {
            return new[]
            {
                ExpansionArcana.D("XProjection", "Projection", ElementType.Chaos, typeof(XProjectionState), 9f, "UseCircleBurner", "Pure",
                    () => ExpansionProgress.Get("alchemist.rival.wins") >= 1, "Beat an Alchemist rival", 0,
                    "Throws the Stone's dust in a cone. Enemies it touches are gilded for 2.5s: slowed, taking 20% more damage, and one that dies gilded bursts into gold.", "Then a great coin falls: everything under it is a gold statue for 1.5s, then shatters into gold."),
                ExpansionArcana.D("XChrysopoeia", "Chrysopoeia", ElementType.Chaos, typeof(XChrysopoeiaState), 13f, "UseBabylonScales", "Pure",
                    () => ExpansionProgress.Get("alchemist.rival.wins") >= 3, "Beat 3 Alchemist rivals", 0,
                    "Lead into gold, in two claps: a circle turns the enemies in it to lead (grey and slowed), then a second clap turns the lead to gold, bursting through them one after another.", "A wider circle; bigger bursts, and they stay gilded."),
                ExpansionArcana.D("XAurumFist", "Aurum Fist", ElementType.Chaos, typeof(XAurumFistState), 10f, "UseShatterStone", "Pure",
                    () => Progress.GetInt("alchemist.wins") >= 2, "Beat the Primordial Alchemist twice", 0,
                    "A golden circle opens over a zone: a golden fist rises under each enemy in it, grabs it and drags it to the middle, where they're slammed together and gilded.", "The fists haul everyone in, then a giant fist falls from above onto the pile, leaving them gold statues: your next hit shatters them."),
                ExpansionArcana.D("XTriaPrima", "Tria Prima", ElementType.Chaos, typeof(XTriaPrimaState), 14f, "UseChaosNullifier", "Pure",
                    () => RelicsOpen("AlchemicalMercuryVial", "AlchemicalSaltOfSaturn", "AlchemicalSalAmmoniac"), "Unlock the Mercury Vial, Salt of Saturn and Sal Ammoniac relics", 0,
                    "Salt, sulphur and mercury orbit you for 6s. What they touch is transmuted: salt crystallises (freeze), sulphur ignites (burn), mercury dissolves (slow). Then they form a triangle and detonate.", "8s, and the triangle forms round the nearest enemy."),
                ExpansionArcana.D("XConjunction", "Conjunction", ElementType.Chaos, typeof(XConjunctionState), 11f, "UseFireBeam", "Pure",
                    () => ExpansionProgress.Versions(null) >= 20, "Unlock 20 versions at Tomix", 0,
                    "Your last two elements, joined: a beam of both braided together, hitting with each in turn.", "Three strands: your last three elements."),
                ExpansionArcana.D("XSublimation", "Sublimation", ElementType.Chaos, typeof(XSublimationState), 8f, "UseAirTrail", "Pure",
                    () => ExpansionProgress.Get("elite.Blinking") >= 10, "Slay 10 Blinking elites", 0,
                    "You turn to vapour and pass through enemies (untouchable), striking each with your last element, then re-form in a burst.", "Farther, and the vapour rains your element along the way."),
                ExpansionArcana.D("XRedLion", "The Red Lion", ElementType.Fire, typeof(XRedLionState), 14f, "SummonTornado", "Fire", // v2.4.53: a Fire arcana
                    () => Progress.GetBool("robe.Flame"), "Beat the Flame Archon", 0,
                    "The Red Lion, alchemy's sulphur: a lion of fire leaps from enemy to enemy three times, mauling each and leaving the ground burning.", "A great lion, five leaps."),
                // v2.4.53
                ExpansionArcana.D("XTwoDragons", "The Two Dragons", ElementType.Chaos, typeof(XTwoDragonsState), 15f, "UseAquaDragon", "Pure",
                    () => Progress.GetBool("elements.unbound"), "Beat the Alchemist's true form", 0,
                    "Alchemy's two dragons hunt beside you for 5s: Solve, the white, breathes a mist that dissolves (slows); Coagula, the red, breathes gold. An enemy caught by both is transmuted in a burst and left a gold statue for a moment: your next hit shatters it.", "7s, then they coil round the nearest enemy as an ouroboros and detonate."),
                ExpansionArcana.D("XHomunculi", "Homunculi", ElementType.Chaos, typeof(XHomunculiState), 16f, "UseChaosMinion", "Pure",
                    () => ExpansionProgress.Get("bestiary.Homunculus") >= 3, "Beat the Homunculus 3 times", 0,
                    "Grows two homunculi: elemental agents that fight beside you for 12s. Every 4s each transmutes into the next element (fire, water, earth, wind, thunder, chaos) in a flash.", "Three homunculi for 15s; each bursts in its element when it ends."),
            };
        }
    }

    internal class XProjectionState : XState { public XProjectionState(FSM f, Player p) : base("AlchemicalXProjection", f, p) { } }
    internal class XChrysopoeiaState : XState { public XChrysopoeiaState(FSM f, Player p) : base("AlchemicalXChrysopoeia", f, p) { } }
    internal class XAurumFistState : XState { public XAurumFistState(FSM f, Player p) : base("AlchemicalXAurumFist", f, p) { } }
    internal class XTriaPrimaState : XState { public XTriaPrimaState(FSM f, Player p) : base("AlchemicalXTriaPrima", f, p) { } }
    internal class XConjunctionState : XState { public XConjunctionState(FSM f, Player p) : base("AlchemicalXConjunction", f, p) { } }
    internal class XSublimationState : XState { public XSublimationState(FSM f, Player p) : base("AlchemicalXSublimation", f, p) { } }
    internal class XRedLionState : XState { public XRedLionState(FSM f, Player p) : base("AlchemicalXRedLion", f, p) { } }
    internal class XTwoDragonsState : XState { public XTwoDragonsState(FSM f, Player p) : base("AlchemicalXTwoDragons", f, p) { } }
    internal class XHomunculiState : XState { public XHomunculiState(FSM f, Player p) : base("AlchemicalXHomunculi", f, p) { } }

    internal static class X4
    {
        internal static void Cast(string id, Player p, bool sig, Vector2 dir)
        {
            switch (id)
            {
                case "AlchemicalXProjection": p.StartCoroutine(Projection(p, id, sig, dir)); break;
                case "AlchemicalXChrysopoeia": p.StartCoroutine(Chrysopoeia(p, id, sig, dir)); break;
                case "AlchemicalXAurumFist": p.StartCoroutine(sig ? Clap(p, id, dir) : Fist(p, id, dir)); break;
                case "AlchemicalXTriaPrima": p.StartCoroutine(Tria(p, id, sig)); break;
                case "AlchemicalXConjunction": p.StartCoroutine(Conjunction(p, id, sig, dir)); break;
                case "AlchemicalXSublimation": p.StartCoroutine(Sublimation(p, id, sig, dir)); break;
                case "AlchemicalXRedLion": p.StartCoroutine(Lion(p, id, sig, dir)); break;
                case "AlchemicalXTwoDragons": p.StartCoroutine(Dragons.Run(p, id, sig)); break;
                case "AlchemicalXHomunculi": Homunculi.Grow(p, id, sig); break;
                default: X5.Cast(id, p, sig, dir); break; // v2.4.56: the gilded wave
            }
        }

        static int S(int d) { return AlchemicalArcana.Scaled(d); }
        static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
        internal static readonly AlchemyPalette Lead = new AlchemyPalette("Lead", C(30, 32, 38), C(56, 60, 70), C(92, 98, 110), C(140, 146, 158), C(196, 200, 210));
        static readonly AlchemyPalette Vapour = new AlchemyPalette("Vapour", C(110, 120, 140), C(160, 170, 190), C(205, 212, 228), C(232, 238, 248), C(255, 255, 255));
        static readonly AlchemyPalette Salt = new AlchemyPalette("Salt", C(74, 88, 104), C(136, 152, 168), C(196, 208, 220), C(234, 242, 250), C(255, 255, 255));
        static readonly AlchemyPalette Sulphur = new AlchemyPalette("Sulphur", C(106, 74, 8), C(192, 138, 16), C(244, 200, 42), C(255, 232, 120), C(255, 250, 208));
        internal static readonly AlchemyPalette Silver = new AlchemyPalette("Silver", C(70, 76, 92), C(130, 138, 156), C(186, 194, 212), C(226, 232, 244), C(255, 255, 255)); // v2.4.53: Aurification's silver
        static readonly AlchemyPalette Mercury = new AlchemyPalette("Mercury", C(52, 56, 74), C(100, 106, 126), C(154, 160, 180), C(204, 210, 226), C(246, 248, 255));
        static readonly Color GoldTint = new Color(1f, 0.82f, 0.32f);

        static Vector2 Feet(Player p) { return p.transform.position; }
        static Vector2 Body(Player p) { return (Vector2)p.transform.position + new Vector2(0f, 0.45f); }

        // ---------- Projection ----------
        // The Stone's dust in five widening puffs; everything it touches is gilded. Signature: a great coin falls.
        static IEnumerator Projection(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = Body(p);
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold, true);
            AlchemyArt.Circle(AlchemyArt.Design.Node, Feet(p), 0.7f, 0.7f, AlchemyArt.Gold, p.transform, null, 3f, AlchemyArt.GSun);
            HashSet<Enemy> hit = new HashSet<Enemy>();
            float[] fan = sig ? new[] { -14f, 14f } : new[] { 0f };
            for (int k = 0; k < 5; k++)
            {
                if (p == null) yield break;
                foreach (float a in fan)
                {
                    Vector2 d = ArcanaCaster.Rotate(dir, a);
                    float dist = 0.9f + k * 1.15f, width = 0.5f + k * 0.24f;
                    Vector2 at = X.Walled(from, from + d * dist);
                    AlchemyArt.Motes(at, 5 + k, AlchemyArt.Gold, width, 0.5f);
                    AlchemyArt.Bolt(at, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + UnityEngine.Random.Range(-50f, 50f), k > 2 ? 1 : 0, AlchemyArt.Gold, false);
                    foreach (Enemy e in X.Around(at, width + 0.35f))
                    {
                        if (!hit.Add(e)) continue;
                        X.Hit(p, id, e.transform.position, 0.6f, S(12), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None);
                        EnemyGilded.Put(e, p, id, sig ? 3.5f : 2.5f, false);
                        GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 0.5f), 0, GildedFx.Gold);
                    }
                }
                yield return new WaitForSeconds(0.055f);
            }
            if (!sig || p == null) yield break;
            Vector2 coin = X.AimPoint(p, dir, 9f);
            const float R = 2.6f;
            AlchemyArt.Circle(AlchemyArt.Design.Node, coin, R, 1.3f, AlchemyArt.Gold, null, () => true, 7f, AlchemyArt.GSun);
            X.Warn(coin, R, 0.4f, GoldTint);
            yield return new WaitForSeconds(0.4f);
            if (p == null) yield break;
            AlchemyArt.Nova(coin, R, AlchemyArt.Gold);
            X.Emit("GlassCircleBreakEffect", coin, GoldTint);
            X.Emit("FloorCraterMed", coin, null);
            GildedFx.Burst(coin, R, 9, GildedFx.Gold);
            GildedFx.HitStop(0.07f);
            X.Shake(0.4f);
            foreach (Enemy e in X.Around(coin, R)) EnemyGilded.Put(e, p, id, 1.5f, true);
        }

        // ---------- Chrysopoeia ----------
        // Lead, then gold: the enemies in a grey circle turn to lead; a second clap turns it gold, bursting through them in
        // a chain. Signature: wider, bigger bursts, and they stay gilded.
        static IEnumerator Chrysopoeia(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 at = X.AimPoint(p, dir, 9f);
            float R = sig ? 3.4f : 2.5f;
            AlchemyArt.Clap(Feet(p), Lead, true);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, at, R, 1.5f, Lead, null, null, 4f, AlchemyArt.GIron);
            List<Enemy> lead = X.Around(at, R);
            foreach (Enemy e in lead) LeadMark.Put(e, 1.7f);
            X.Hit(p, id, at, R, S(8), ElementType.Earth, 0.2f, AlchemicalArcana.Fx.None);
            AlchemyArt.Motes(at, 10, Lead, R * 0.6f, 0.8f);
            yield return new WaitForSeconds(1.1f);
            if (p == null) yield break;
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, at, R, 1.2f, AlchemyArt.Gold, null, () => true, 8f, AlchemyArt.GSun);
            X.Shake(0.25f);
            yield return new WaitForSeconds(0.15f);
            Vector2 prev = Body(p);
            Vector2 me = Feet(p);
            lead.Sort((a, b) => Vector2.Distance(a.transform.position, me).CompareTo(Vector2.Distance(b.transform.position, me)));
            float br = sig ? 1.8f : 1.3f;
            int bursts = 0;
            foreach (Enemy e in lead)
            {
                if (p == null) yield break;
                if (e == null) continue;
                Vector2 ep = e.transform.position;
                LeadMark.Lift(e);
                AlchemyArt.Chain(prev, ep, AlchemyArt.Gold, false, 18f);
                prev = ep;
                AlchemyArt.Nova(ep, br, AlchemyArt.Gold);
                X.Emit("GlassCircleBreakEffect", ep, GoldTint);
                GildedFx.Sparks(ep + new Vector2(0f, 0.5f), 2, GildedFx.Pale);
                X.Hit(p, id, ep, br, S(sig ? 34 : 28), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None);
                Enemy victim = e;
                AlchemyArt.After(0.15f, () => { if (victim != null && victim.health != null && victim.health.CurrentHealthValue <= 0) try { LootManager.DropGold(victim.transform.position, 2 + Mathf.Max(0, GameController.tierCount)); } catch (Exception) { } });
                if (sig) EnemyGilded.Put(e, p, id, 2.5f, false);
                bursts++;
                yield return new WaitForSeconds(0.12f);
            }
            if (bursts == 0) { AlchemyArt.Nova(at, R * 0.6f, AlchemyArt.Gold); X.Hit(p, id, at, R * 0.6f, S(20), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None); }
        }

        // ---------- Aurum Fist ----------
        // v2.4.57: open golden hands erupt under the enemies in a zone, clench round them and yank them into the middle,
        // where they're slammed together (hit-stop, crater, sparks, a ring of spikes; everyone gilded). With fewer than
        // three caught, empty hands rise round the edge and punch in too. Bosses are held where they stand. Signature:
        // the hands haul everyone in, then a giant golden fist (the icon's) winds up overhead and smashes down onto the
        // pile, leaving gold statues (brittle: your next hit shatters them).
        const float FistZone = 3.4f, HandScale = 0.8f, HandDrop = 1.45f; // the palm closes round the enemy's legs

        sealed class Grab
        {
            internal SpriteRenderer Back, Front;
            internal Enemy E;
            internal Vector2 From, Pos;
            internal bool Moves;
        }

        static bool Movable(Enemy e) { return e != null && !(e is Boss) && !(e is MiniBoss); }

        static SpriteRenderer HandLayer(string name, Sprite s, Vector2 pos)
        {
            SpriteRenderer sr = TransmuteArt.Renderer(name, s, pos - new Vector2(0f, HandDrop));
            if (sr != null) sr.transform.localScale = new Vector3(HandScale, HandScale, 1f);
            return sr;
        }

        // Both layers of a hand at pos (where what it holds stands), sorted round that enemy: the hand behind it, the
        // curled fingers in front.
        static void Place(Grab x, Vector2 pos, float jitter)
        {
            x.Pos = pos;
            Vector2 at = pos - new Vector2(0f, HandDrop) + (jitter > 0f ? new Vector2(UnityEngine.Random.Range(-jitter, jitter), 0f) : Vector2.zero);
            SpriteRenderer body = x.E != null ? x.E.GetComponentInChildren<SpriteRenderer>() : null;
            foreach (SpriteRenderer sr in new[] { x.Back, x.Front })
            {
                if (sr == null) continue;
                sr.transform.position = AlchemyArt.SnapTo(at);
                if (body != null) { sr.sortingLayerID = body.sortingLayerID; sr.sortingOrder = body.sortingOrder + (sr == x.Front ? 2 : -1); }
                else TransmuteArt.Sort(sr, pos);
            }
        }

        static void Frame(List<Grab> g, Sprite[] back, Sprite[] front, int f)
        {
            foreach (Grab x in g) { if (x.Back != null) x.Back.sprite = back[f]; if (x.Front != null) x.Front.sprite = front[f]; }
        }

        static List<Grab> Rise(Player p, Vector2 at, out Sprite[] back, out Sprite[] front)
        {
            back = TransmuteArt.HandBackSprites(); front = TransmuteArt.HandFrontSprites();
            List<Grab> g = new List<Grab>();
            List<Enemy> caught = X.Around(at, FistZone);
            if (caught.Count > 5) caught.RemoveRange(5, caught.Count - 5);
            foreach (Enemy e in caught) { Vector2 pos = e.transform.position; g.Add(new Grab { E = e, From = pos, Moves = Movable(e), Back = HandLayer("AurumHand", back[0], pos), Front = HandLayer("AurumHandFront", front[0], pos) }); }
            // empty hands round the edge, punching in, so a lone enemy still gets slammed from both sides
            int empty = Mathf.Max(0, 3 - g.Count);
            for (int i = 0; i < empty; i++)
            {
                float a = (empty == 1 ? 0f : i * 360f / empty) + (g.Count > 0 ? Mathf.Atan2(g[0].From.y - at.y, g[0].From.x - at.x) * Mathf.Rad2Deg + 180f / Mathf.Max(1, empty) : 0f);
                Vector2 pos = X.Walled(at, at + (Vector2)(Quaternion.Euler(0f, 0f, a) * Vector3.right * 2.7f));
                g.Add(new Grab { From = pos, Back = HandLayer("AurumHand", back[0], pos), Front = HandLayer("AurumHandFront", front[0], pos) });
            }
            foreach (Grab x in g)
            {
                bool flip = x.From.x > at.x; // each hand's thumb toward the middle
                if (x.Back != null) x.Back.flipX = flip;
                if (x.Front != null) x.Front.flipX = flip;
                Place(x, x.From, 0f);
                X.Emit("FloorCraterMed", x.From, null);
                AlchemyArt.Motes(x.From, 8, AlchemyArt.Gold, 0.5f, 1.8f);
                GildedFx.Sparks(x.From + new Vector2(0f, 0.3f), 0, GildedFx.Gold);
                if (x.E != null && x.Moves && X.Alive(x.E)) x.E.transform.position = x.From + new Vector2(0f, 0.15f); // popped off the floor
            }
            return g;
        }

        // Every hand (and what it holds) from where it rose to the middle; d = how far it stops from the centre; lift =
        // how high it carries them. ease: accelerating (a yank) or steady (a haul, the hands trembling).
        static IEnumerator Drag(List<Grab> g, Vector2 at, float secs, float d, float lift, bool ease)
        {
            for (float t = 0f; t < secs; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / secs); u = ease ? u * u * u : u;
                foreach (Grab x in g)
                {
                    Vector2 to = at + ((x.From - at).sqrMagnitude > 0.01f ? (x.From - at).normalized * d : Vector2.zero);
                    Vector2 pos = Vector2.Lerp(x.From, to, u) + new Vector2(0f, lift * Mathf.Sin(u * Mathf.PI * 0.5f));
                    Place(x, pos, ease ? 0f : 0.04f);
                    if (x.E != null && x.Moves && X.Alive(x.E)) { x.E.transform.position = pos + new Vector2(0f, 0.15f); X.Stagger(x.E); }
                    if (UnityEngine.Random.value < (ease ? 0.5f : 0.15f)) AlchemyArt.Motes(pos, 1, AlchemyArt.Gold, 0.25f, 0.6f);
                }
                yield return null;
            }
        }

        // Rise, then clench: the hands burst up open (fast), close round their enemies (the grab hit), and hold a beat.
        static IEnumerator Clench(Player p, string id, List<Grab> g, Sprite[] back, Sprite[] front)
        {
            X.Shake(0.2f);
            for (int f = 0; f < TransmuteArt.HandRiseFrames; f++) { Frame(g, back, front, f); yield return new WaitForSeconds(0.022f); }
            for (int f = TransmuteArt.HandRiseFrames; f < TransmuteArt.HandFrames; f++)
            {
                Frame(g, back, front, f);
                if (f == TransmuteArt.HandFrames - 1)
                {
                    foreach (Grab x in g) if (x.E != null) { X.Hit(p, id, x.From, 0.8f, S(10), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None); X.Stagger(x.E); GildedFx.Sparks(x.Pos + new Vector2(0f, 0.5f), 1, GildedFx.Gold); }
                    GildedFx.HitStop(0.04f);
                }
                yield return new WaitForSeconds(0.028f);
            }
            for (float t = 0f; t < 0.14f; t += Time.deltaTime) { foreach (Grab x in g) Place(x, x.Pos, 0.05f); yield return null; } // the squeeze: trembling
        }

        static IEnumerator Fist(Player p, string id, Vector2 dir)
        {
            Vector2 at = X.AimPoint(p, dir, 8f);
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold);
            AlchemyArt.Circle(AlchemyArt.Design.Squared, at, FistZone, 1.6f, AlchemyArt.Gold, null, null, 7f, AlchemyArt.GSun);
            yield return new WaitForSeconds(0.14f);
            if (p == null) yield break;
            Sprite[] back, front;
            List<Grab> g = Rise(p, at, out back, out front);
            yield return p.StartCoroutine(Clench(p, id, g, back, front));
            if (p == null) { Drop(g); yield break; }
            yield return p.StartCoroutine(Drag(g, at, 0.15f, 0.55f, 0.5f, true)); // the yank
            if (p == null) { Drop(g); yield break; }
            // the slam
            GildedFx.HitStop(0.09f);
            X.Hit(p, id, at, 1.7f, S(40 + 6 * Mathf.Min(4, g.Count)), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None);
            foreach (Enemy e in X.Around(at, 2.1f)) { X.Stagger(e); EnemyGilded.Put(e, p, id, 2f, false); }
            foreach (Grab x in g) if (x.E != null && x.Moves && X.Alive(x.E)) x.E.transform.position = x.Pos;
            Impact(at, 1.9f, 0.6f);
            for (int i = 0; i < 8; i++) { Vector2 s = X.Walled(at, at + (Vector2)(Quaternion.Euler(0f, 0f, i * 45f + 22f) * Vector3.right * 2f)); AlchemyArt.Spike(s, 12 + (i % 2) * 6, 0.3f, AlchemyArt.Gold); }
            yield return new WaitForSeconds(0.12f);
            foreach (Grab x in g) p.StartCoroutine(Crumble(x, back, front));
        }

        // The slam's impact: the game's crater and glass burst, a gold nova, a ring of sparks, the camera.
        static void Impact(Vector2 at, float r, float shake)
        {
            AlchemyArt.Nova(at, r, AlchemyArt.Gold);
            AlchemyArt.Clap(at, AlchemyArt.Gold);
            X.Emit("GlassCircleBreakEffect", at, GoldTint);
            X.Emit("FloorCraterMed", at, null);
            X.Emit("RockFormEffect", at, GoldTint);
            GildedFx.Sparks(at + new Vector2(0f, 0.4f), 2, GildedFx.Pale, 1.4f);
            GildedFx.Burst(at, r, 7, GildedFx.Gold);
            X.Shake(shake);
        }

        // The hands open and sink back into the floor, bursting into gold dust.
        static IEnumerator Crumble(Grab x, Sprite[] back, Sprite[] front)
        {
            for (int f = TransmuteArt.HandFrames - 1; f >= 0; f--)
            {
                if (x.Back == null) break;
                x.Back.sprite = back[f];
                if (x.Front != null) x.Front.sprite = front[f];
                if (f % 2 == 0) AlchemyArt.Motes((Vector2)x.Back.transform.position + new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f), 1.2f), 2, AlchemyArt.Gold, 0.3f, 0.9f);
                yield return new WaitForSeconds(0.022f);
            }
            AlchemyArt.Ripple(x.Pos, AlchemyArt.Gold);
            Drop(new List<Grab> { x });
        }

        static void Drop(List<Grab> g)
        {
            foreach (Grab x in g) { if (x.Back != null) UnityEngine.Object.Destroy(x.Back.gameObject); if (x.Front != null) UnityEngine.Object.Destroy(x.Front.gameObject); }
        }

        // The shine sweeping across the giant fist.
        static WaitForSeconds Shine(SpriteRenderer a, SpriteRenderer b = null)
        {
            Sprite[] glint = TransmuteArt.FistShine();
            for (int k = 0; k < glint.Length; k++) { int kk = k; AlchemyArt.After(kk * 0.045f, () => { if (a != null) a.sprite = glint[kk]; if (b != null) b.sprite = glint[kk]; }); }
            return new WaitForSeconds(glint.Length * 0.045f + 0.05f);
        }

        // Signature: the hands haul everyone in; the giant fist hangs overhead, winds up, and smashes down.
        static IEnumerator Clap(Player p, string id, Vector2 dir)
        {
            Vector2 at = X.AimPoint(p, dir, 8f);
            AlchemyArt.Clap(Feet(p), AlchemyArt.Gold);
            AlchemyArt.Circle(AlchemyArt.Design.Squared, at, FistZone + 0.6f, 2.6f, AlchemyArt.Gold, null, null, 8f, AlchemyArt.GSun);
            yield return new WaitForSeconds(0.14f);
            if (p == null) yield break;
            Sprite[] back, front;
            List<Grab> g = Rise(p, at, out back, out front);
            yield return p.StartCoroutine(Clench(p, id, g, back, front));
            if (p == null) { Drop(g); yield break; }
            // the giant fist appears high above and sinks while they're hauled in
            Sprite[] frames = TransmuteArt.FistFrames();
            SpriteRenderer giant = TransmuteArt.Renderer("AurumFistGiant", frames[frames.Length - 1], at + new Vector2(0f, 12f));
            if (giant != null) { giant.flipY = true; giant.transform.localScale = new Vector3(2.2f, 2.2f, 1f); giant.sortingOrder += 20; }
            X.Warn(at, 2.4f, 0.75f, GoldTint);
            // flipped about its wrist pivot it hangs ~6.9 units down: at land + 6.6 the knuckles meet the centre
            Vector2 high = at + new Vector2(0f, 12f), hover = at + new Vector2(0f, 9.6f), wind = at + new Vector2(0f, 10.4f), land = at + new Vector2(0f, 6.6f);
            Coroutine haul = p.StartCoroutine(Drag(g, at, 0.5f, 0.9f, 0.35f, false));
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { if (giant != null) giant.transform.position = AlchemyArt.SnapTo(Vector2.Lerp(high, hover, 1f - (1f - t / 0.5f) * (1f - t / 0.5f))); yield return null; }
            yield return haul;
            if (p == null) { Drop(g); if (giant != null) UnityEngine.Object.Destroy(giant.gameObject); yield break; }
            yield return Shine(giant);
            // the wind-up, then the smash
            for (float t = 0f; t < 0.12f; t += Time.deltaTime) { if (giant != null) giant.transform.position = AlchemyArt.SnapTo(Vector2.Lerp(hover, wind, t / 0.12f)); foreach (Grab x in g) Place(x, x.Pos, 0.05f); yield return null; }
            for (float t = 0f; t < 0.08f; t += Time.deltaTime) { if (giant != null) giant.transform.position = AlchemyArt.SnapTo(Vector2.Lerp(wind, land, (t / 0.08f) * (t / 0.08f))); yield return null; }
            if (giant != null) giant.transform.position = AlchemyArt.SnapTo(land);
            if (p == null) { Drop(g); if (giant != null) UnityEngine.Object.Destroy(giant.gameObject); yield break; }
            GildedFx.HitStop(0.14f);
            X.Hit(p, id, at, 2.4f, S(75), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None);
            foreach (Enemy e in X.Around(at, 2.6f)) EnemyGilded.Put(e, p, id, 1.6f, true);
            foreach (Grab x in g) p.StartCoroutine(Crumble(x, back, front)); // crushed under it
            Impact(at, 2.6f, 1f);
            AlchemyArt.Nova(at, 3.2f, AlchemyArt.Gold);
            for (int i = 0; i < 12; i++) { Vector2 s = X.Walled(at, at + (Vector2)(Quaternion.Euler(0f, 0f, i * 30f) * Vector3.right * (i % 2 == 0 ? 2.6f : 3.3f))); AlchemyArt.Spike(s, 16 + (i % 2) * 8, 0.45f, AlchemyArt.Gold); X.Hit(p, id, s, 0.8f, S(12), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None); }
            // a bounce of the fist as it settles, then it fades
            yield return new WaitForSeconds(0.1f);
            for (float t = 0f; t < 0.12f && giant != null; t += Time.deltaTime) { giant.transform.position = AlchemyArt.SnapTo(land + new Vector2(0f, 0.35f * Mathf.Sin(t / 0.12f * Mathf.PI))); yield return null; }
            yield return new WaitForSeconds(0.25f);
            if (giant != null)
            {
                for (float t = 0f; t < 0.3f && giant != null; t += Time.deltaTime) { giant.color = new Color(1f, 1f, 1f, 1f - t / 0.3f); AlchemyArt.Motes(at + UnityEngine.Random.insideUnitCircle * 1.5f, 1, AlchemyArt.Gold, 0.2f, 1.5f); yield return null; }
                if (giant != null) UnityEngine.Object.Destroy(giant.gameObject);
            }
        }

        // ---------- Tria Prima ----------
        // Salt, sulphur and mercury orbit you; each transmutes what it touches. Then they form a triangle and detonate.
        static IEnumerator Tria(Player p, string id, bool sig)
        {
            float dur = sig ? 8f : 6f, R = 1.35f;
            string[] names = { "Salt", "Sulphur", "Mercury" };
            int[][] ramps = { TransmuteArt.SaltRamp, TransmuteArt.SulphurRamp, TransmuteArt.MercuryRamp };
            AlchemyPalette[] pals = { Salt, Sulphur, Mercury };
            ElementType[] els = { ElementType.Ice, ElementType.Fire, ElementType.Water };
            float[] status = { 0.45f, 0.5f, 0.5f };
            string[] touch = { "IcicleBreakEffect", "FloorFlameBurstEffect", "WaterRingEffect" };
            AlchemyArt.Clap(Feet(p), AlchemyArt.Main);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, Feet(p), 1.1f, 0.9f, AlchemyArt.Main, p.transform, null, 4f, AlchemyArt.GMercury);
            SpriteRenderer[] orbs = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++) { orbs[i] = TransmuteArt.Renderer("Tria" + names[i], TransmuteArt.OrbSprite(names[i], ramps[i]), Body(p)); if (orbs[i] != null) orbs[i].transform.localScale = new Vector3(2f, 2f, 1f); }
            Dictionary<Enemy, float>[] next = { new Dictionary<Enemy, float>(), new Dictionary<Enemy, float>(), new Dictionary<Enemy, float>() };
            float end = Time.time + dur, a0 = 0f;
            Vector2[] pos = new Vector2[3];
            while (p != null && Time.time < end)
            {
                a0 += Time.deltaTime * 4f;
                Vector2 c = Body(p);
                for (int i = 0; i < 3; i++)
                {
                    float a = a0 + i * Mathf.PI * 2f / 3f;
                    pos[i] = c + new Vector2(Mathf.Cos(a) * R, Mathf.Sin(a) * R * 0.55f);
                    if (orbs[i] != null) { orbs[i].transform.position = AlchemyArt.SnapTo(pos[i]); TransmuteArt.Sort(orbs[i], pos[i] - new Vector2(0f, 0.45f)); }
                    if (UnityEngine.Random.value < 0.25f) AlchemyArt.Motes(pos[i], 1, pals[i], 0.05f, 0.4f);
                    foreach (Enemy e in X.Around(pos[i], 0.65f))
                    {
                        float t;
                        if (next[i].TryGetValue(e, out t) && Time.time < t) continue;
                        next[i][e] = Time.time + 0.4f;
                        X.Hit(p, id, e.transform.position, 0.55f, S(9), els[i], status[i], AlchemicalArcana.Fx.None);
                        X.Emit(touch[i], e.transform.position, null);
                    }
                }
                yield return null;
            }
            if (p == null) { foreach (SpriteRenderer o in orbs) if (o != null) UnityEngine.Object.Destroy(o.gameObject); yield break; }
            Enemy target = sig ? X.Nearest(Feet(p), 9f) : null;
            Vector2 center = target != null ? (Vector2)target.transform.position : Feet(p);
            float tr = sig ? 1.9f : 2.1f;
            Vector2[] corners = new Vector2[3];
            for (int i = 0; i < 3; i++) corners[i] = X.Walled(center, center + (Vector2)(Quaternion.Euler(0f, 0f, 90f + i * 120f) * Vector3.right * tr));
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                for (int i = 0; i < 3; i++) if (orbs[i] != null) orbs[i].transform.position = AlchemyArt.SnapTo(Vector2.Lerp(pos[i], corners[i], t / 0.2f));
                yield return null;
            }
            for (int i = 0; i < 3; i++) AlchemyArt.Chain(corners[i], corners[(i + 1) % 3], AlchemyArt.Main, true);
            AlchemyArt.Circle(AlchemyArt.Design.Node, center, tr * 0.7f, 0.8f, AlchemyArt.Main, null, () => true, 6f, AlchemyArt.GSun);
            yield return new WaitForSeconds(0.3f);
            for (int i = 0; i < 3; i++)
            {
                if (orbs[i] != null) UnityEngine.Object.Destroy(orbs[i].gameObject);
                if (p == null) continue;
                X.Hit(p, id, corners[i], sig ? 1.7f : 1.4f, S(sig ? 26 : 20), els[i], status[i], AlchemicalArcana.Fx.Explosion);
                AlchemyArt.Nova(corners[i], 1.2f, pals[i]);
            }
            X.Shake(0.3f);
        }

        // ---------- Conjunction ----------
        // Your last two elements braided into one beam (three with the signature), each strand hitting in turn.
        static IEnumerator Conjunction(Player p, string id, bool sig, Vector2 dir)
        {
            List<ElementType> els = CastMemory.Recent(sig ? 3 : 2);
            Vector2 from = Body(p);
            Enemy aimAt = X.Nearest(Feet(p), 10f);
            if (aimAt != null) { Vector2 d = (Vector2)aimAt.transform.position + new Vector2(0f, 0.3f) - from; if (d.sqrMagnitude > 0.01f) dir = d.normalized; }
            Vector2 to = X.Walled(from, from + dir * 7.5f);
            float len = Mathf.Max(1f, Vector2.Distance(from, to));
            int[][] ramps = new int[els.Count][];
            string key = "";
            for (int i = 0; i < els.Count; i++) { ramps[i] = TransmuteArt.RampOf(els[i]); key += (int)els[i] + "+"; }
            Sprite[] frames = TransmuteArt.Braid(Mathf.RoundToInt(len * AlchemyArt.PPU), ramps, key);
            SpriteRenderer sr = TransmuteArt.Renderer("Conjunction", frames[0], from);
            if (sr != null)
            {
                sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                float k = len / (frames[0].rect.width / AlchemyArt.PPU); // its length snaps to 8 pixels: fit it exactly
                sr.transform.localScale = new Vector3(k, 1f, 1f);
                Player me = Elites.Player0;
                if (me != null && me.spriteRenderer != null) { sr.sortingLayerID = me.spriteRenderer.sortingLayerID; sr.sortingOrder = me.spriteRenderer.sortingOrder + 5; }
            }
            AlchemyArt.Circle(AlchemyArt.Design.Node, Feet(p), 0.7f, 1.4f, AlchemyArt.Main, p.transform, null, 4f, AlchemyArt.GMercury);
            AlchemyArt.Clap(Feet(p), AlchemyArt.Main, true);
            float dur = sig ? 1.3f : 0.95f, t0 = Time.time, nextTick = 0f;
            int tick = 0;
            while (p != null && Time.time - t0 < dur)
            {
                if (sr != null) sr.sprite = frames[(int)((Time.time - t0) / 0.05f) % frames.Length];
                if (Time.time >= nextTick)
                {
                    nextTick = Time.time + 0.16f;
                    ElementType el = els[tick++ % els.Count];
                    HashSet<Enemy> struck = new HashSet<Enemy>();
                    for (float d = 0.5f; d <= len + 0.01f; d += 0.8f) foreach (Enemy e in X.Around(from + dir * d, 0.7f)) struck.Add(e);
                    foreach (Enemy e in struck) X.Hit(p, id, e.transform.position, 0.5f, S(sig ? 8 : 7), el, 0.35f, AlchemicalArcana.Fx.None);
                    AlchemyArt.Motes(to, 3, AlchemyArt.Of(el), 0.2f, 1.2f);
                    if (tick % 2 == 0) X.Effect(el, to);
                }
                yield return null;
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
            AlchemyArt.Nova(to, 1f, AlchemyArt.Main);
        }

        // ---------- Sublimation ----------
        // You turn to vapour (untouchable, see-through), pass through enemies striking each with your last element, and
        // re-form in a burst. Signature: farther, and the vapour rains your element along the way.
        static IEnumerator Sublimation(Player p, string id, bool sig, Vector2 dir)
        {
            ElementType el = CastMemory.Recent(1)[0];
            Vector2 from = Feet(p), to = X.Walled(from, from + dir * (sig ? 8f : 6f));
            float time = sig ? 0.34f : 0.28f, t0 = Time.time;
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(time + 0.25f, false); } catch (Exception) { }
            SpriteRenderer body = p.spriteRenderer;
            Color orig = body != null ? body.color : Color.white;
            AlchemyArt.Clap(from, Vapour, true);
            HashSet<Enemy> passed = new HashSet<Enemy>();
            List<Vector2> trail = new List<Vector2>();
            float nextMark = 0f;
            try
            {
                if (body != null) body.color = new Color(orig.r, orig.g, orig.b, 0.25f);
                while (p != null && Time.time - t0 < time)
                {
                    Vector2 at = Vector2.Lerp(from, to, (Time.time - t0) / time);
                    p.transform.position = at;
                    AlchemyArt.Motes(at + new Vector2(0f, 0.4f), 3, Vapour, 0.35f, 0.6f);
                    if (Time.time >= nextMark) { nextMark = Time.time + 0.04f; trail.Add(at); }
                    foreach (Enemy e in X.Around(at, 1f)) if (passed.Add(e)) X.Hit(p, id, e.transform.position, 0.6f, S(12), el, 0.6f, AlchemicalArcana.Fx.None);
                    yield return null;
                }
            }
            finally { if (body != null) body.color = orig; }
            if (p == null) yield break;
            p.transform.position = to;
            AlchemyArt.Clap(to, AlchemyArt.Of(el));
            AlchemyArt.Ripple(to, Vapour);
            X.Hit(p, id, to, 1.4f, S(16), el, 0.4f, AlchemicalArcana.Fx.Explosion);
            if (!sig) yield break;
            yield return new WaitForSeconds(0.25f);
            for (int i = 0; i < trail.Count && p != null; i += 2)
            {
                AlchemyArt.Motes(trail[i] + new Vector2(0f, 1.3f), 3, Vapour, 0.25f, -1.6f); // the rain falls
                X.Effect(el, trail[i]);
                X.Hit(p, id, trail[i], 1f, S(12), el, 0.3f, AlchemicalArcana.Fx.None);
                yield return new WaitForSeconds(0.04f);
            }
        }

        // ---------- The Red Lion ----------
        // Alchemy's sulphur as a lion of fire: it leaps from enemy to enemy, mauling each and leaving the ground burning.
        static IEnumerator Lion(Player p, string id, bool sig, Vector2 dir)
        {
            Sprite[] frames = TransmuteArt.LionSprites();
            int leaps = sig ? 5 : 3, scale = sig ? 2 : 1;
            Vector2 pos = X.Walled(Feet(p), Feet(p) + dir * 0.9f);
            AlchemyArt.Clap(Feet(p), AlchemyArt.Flame);
            AlchemyArt.Circle(AlchemyArt.Design.Node, pos, 0.8f * scale, 0.8f, AlchemyArt.Flame, null, null, 4f, AlchemyArt.GSulfur);
            X.Emit("FlameGeiser", pos, null);
            SpriteRenderer sr = TransmuteArt.Renderer("RedLion", frames[0], pos);
            if (sr == null) yield break;
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.flipX = dir.x < 0f;
            for (int k = 0; k < 4; k++) { sr.sprite = frames[k]; yield return new WaitForSeconds(0.05f); }
            HashSet<Enemy> chosen = new HashSet<Enemy>();
            Vector2 heading = dir;
            for (int i = 0; i < leaps && p != null && sr != null; i++)
            {
                Enemy e = null;
                foreach (Enemy o in X.Around(pos, 9f)) if (!chosen.Contains(o)) { e = o; break; }
                if (e == null) e = X.Nearest(pos, 9f);
                if (e != null) chosen.Add(e);
                Vector2 land = X.Walled(pos, e != null ? (Vector2)e.transform.position : pos + heading * 2.6f);
                if ((land - pos).sqrMagnitude > 0.01f) heading = (land - pos).normalized;
                AlchemyArt.Circle(AlchemyArt.Design.Node, land, 0.9f * scale, 0.6f, AlchemyArt.Flame, null, null, 3f, AlchemyArt.GSulfur);
                sr.flipX = land.x < pos.x;
                float dur = Mathf.Clamp(Vector2.Distance(pos, land) / 9f, 0.18f, 0.4f);
                for (float t = 0f; t < dur && sr != null; t += Time.deltaTime)
                {
                    float u = t / dur;
                    Vector2 at = Vector2.Lerp(pos, land, u) + Vector2.up * (1.2f * scale * 4f * u * (1f - u));
                    sr.transform.position = AlchemyArt.SnapTo(at);
                    sr.sprite = frames[4];
                    TransmuteArt.Sort(sr, Vector2.Lerp(pos, land, u));
                    if (UnityEngine.Random.value < 0.6f) AlchemyArt.Motes(at + new Vector2(0f, 0.3f), 1, AlchemyArt.Flame, 0.2f, 0.6f);
                    yield return null;
                }
                if (sr == null || p == null) break;
                pos = land;
                sr.transform.position = AlchemyArt.SnapTo(land);
                sr.sprite = frames[0];
                X.Hit(p, id, land, 1.2f * (sig ? 1.3f : 1f), S(sig ? 22 : 18), ElementType.Fire, 0.5f, AlchemicalArcana.Fx.Explosion);
                X.Emit("FloorFlameBurstEffect", land, null);
                AlchemyArt.Ripple(land, AlchemyArt.Flame);
                AlchemyArt.Motes(land, 10, AlchemyArt.Flame, 0.5f, 2f);
                X.Shake(0.12f);
                p.StartCoroutine(Burning(p, id, land));
                for (int k = 0; k < 4 && sr != null; k++) { sr.sprite = frames[k]; yield return new WaitForSeconds(0.05f); }
            }
            if (sr != null)
            {
                AlchemyArt.Nova(pos, 1.2f, AlchemyArt.Flame);
                X.Emit("FlameGeiser", pos, null);
                UnityEngine.Object.Destroy(sr.gameObject);
            }
        }

        // The ground where it landed burns a moment.
        static IEnumerator Burning(Player p, string id, Vector2 at)
        {
            for (int i = 0; i < 3 && p != null; i++)
            {
                yield return new WaitForSeconds(0.4f);
                if (p == null) yield break;
                X.Emit(i % 2 == 0 ? "FlameGeiser" : "FloorFlameBurstEffect", at + UnityEngine.Random.insideUnitCircle * 0.5f, null);
                X.Hit(p, id, at, 1f, S(5), ElementType.Fire, 0.4f, AlchemicalArcana.Fx.None);
            }
        }
    }

    // v2.4.52: the elements you last cast (Conjunction braids them, Sublimation strikes with the newest), most recent
    // first; topped up from your build, then a classic pair.
    internal static class CastMemory
    {
        static readonly List<ElementType> recent = new List<ElementType>();
        static readonly ElementType[] Fallback = { ElementType.Fire, ElementType.Water, ElementType.Lightning, ElementType.Earth, ElementType.Air, ElementType.Chaos };

        static bool Base(ElementType el) { return el == ElementType.Fire || el == ElementType.Water || el == ElementType.Ice || el == ElementType.Earth || el == ElementType.Air || el == ElementType.Lightning || el == ElementType.Chaos; }

        internal static void Note(ElementType el)
        {
            if (!Base(el)) return;
            recent.Remove(el);
            recent.Insert(0, el);
            if (recent.Count > 4) recent.RemoveAt(4);
        }

        internal static List<ElementType> Recent(int n)
        {
            List<ElementType> l = new List<ElementType>(recent);
            try
            {
                Player p = Elites.Player0;
                if (p != null && p.assignedSkills != null)
                    foreach (Player.SkillState s in p.assignedSkills)
                    {
                        if (s == null || string.IsNullOrEmpty(s.skillID) || s.skillID.StartsWith("Alchemical")) continue;
                        ElementType el = Infusion.CurrentElement(s);
                        if (Base(el) && !l.Contains(el)) l.Add(el);
                    }
            }
            catch (Exception) { }
            foreach (ElementType el in Fallback) if (!l.Contains(el)) l.Add(el);
            return l.GetRange(0, Mathf.Clamp(n, 1, l.Count));
        }
    }

    [HarmonyPatch(typeof(FSM), "ChangeState", new Type[] { typeof(string), typeof(bool) })]
    static class CastMemoryPatch
    {
        static void Postfix(FSM __instance, string __0)
        {
            if (__0 == null || __0.StartsWith("Alchemical")) return;
            try
            {
                Player p = Elites.Player0;
                if (p == null || p.fsm != __instance || p.skillsDict == null) return;
                Player.SkillState s;
                if (p.skillsDict.TryGetValue(__0, out s) && s != null) CastMemory.Note(Infusion.CurrentElement(s));
            }
            catch (Exception) { }
        }
    }

    // v2.4.52: gilded (Projection, Chrysopoeia's signature): gold, slowed, taking 20% more of your damage
    // (ExpansionDamagePatch); one that dies gilded bursts into gold. A statue (Projection's signature) is also held
    // still, then shatters (a hit and a little gold) when it ends.
    internal class EnemyGilded : MonoBehaviour
    {
        Player owner; string id; float until, nextStun, nextGlint; bool statue, ended, shattered; Enemy e; float brittleFrom;
        // v2.4.53: gold and held still (a statue, or frozen) = brittle: your next hit shatters it (Aurification)
        internal bool Brittle { get { return On && !shattered && Time.time >= brittleFrom && (statue || X5.Caged(e) || (e != null && e.fsm != null && (e.fsm.currentStateName ?? "").Contains("Frozen"))); } } // v2.4.56: caged gold is brittle too
        internal void Shatter()
        {
            if (shattered) return;
            shattered = true;
            Vector2 at = transform.position;
            ExpansionProgress.Count("aurum.shatters"); // v2.4.56: gilded-wave unlocks
            if (AlchemyRelics.Holds("AlchemicalElectrumCoil")) X5.Coil(e, at); // v2.4.56: Electrum Coil relic
            X.Emit("GlassCircleBreakEffect", at, new Color(1f, 0.85f, 0.35f));
            AlchemyArt.Nova(at, 1.3f, AlchemyArt.Gold);
            X.Shake(0.2f);
            AlchemyArt.After(0.12f, () => { if (this != null && !ended) { if (e != null && e.health != null && e.health.CurrentHealthValue <= 0) { ExpansionProgress.Count("aurum.shatterkills"); Burst(true); } End(); } });
        }
        NumVarStatMod slow; bool slowed;
        Dictionary<SpriteRenderer, Color> tint;
        internal bool On { get { return !ended && Time.time < until; } }

        internal static void Put(Enemy e, Player p, string id, float secs, bool statue)
        {
            if (e == null || !X.Alive(e)) return;
            EnemyGilded g = e.GetComponent<EnemyGilded>() ?? e.gameObject.AddComponent<EnemyGilded>();
            g.owner = p; g.id = id; g.e = e; g.until = Mathf.Max(g.until, Time.time + secs); if (statue && !g.statue) g.brittleFrom = Time.time + 0.25f; g.statue |= statue; // the hit that made it doesn't shatter it
            g.Begin();
        }

        void Begin()
        {
            if (tint == null)
            {
                tint = new Dictionary<SpriteRenderer, Color>();
                foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>()) if (sr != null) tint[sr] = sr.color;
            }
            foreach (KeyValuePair<SpriteRenderer, Color> kv in tint) if (kv.Key != null) kv.Key.color = statue ? new Color(1f, 0.8f, 0.3f, kv.Value.a) : new Color(1f, 0.9f, 0.55f, kv.Value.a);
            if (!slowed && e.movement != null)
            {
                slow = new NumVarStatMod("HB_Gilded", statue ? 0.2f : 0.55f, 10, VarStatModType.Multiplicative, false);
                try { e.movement.moveSpeedStat.Modify(slow, true); slowed = true; } catch (Exception) { }
            }
            AlchemyArt.Motes((Vector2)e.transform.position + new Vector2(0f, 0.6f), 6, AlchemyArt.Gold, 0.4f, 1.2f);
        }

        void Update()
        {
            if (e == null) { Destroy(this); return; }
            if (ended) return;
            if (e.health != null && e.health.CurrentHealthValue <= 0) { Burst(true); End(); return; }
            if (Time.time < until)
            {
                if (statue && Time.time >= nextStun) { nextStun = Time.time + 0.25f; X.Stagger(e); }
                if (Time.time >= nextGlint) { nextGlint = Time.time + 0.3f; AlchemyArt.Motes((Vector2)e.transform.position + new Vector2(0f, 0.7f), 1, AlchemyArt.Gold, 0.35f, 0.6f); }
                return;
            }
            if (statue && owner != null && X.Alive(e)) { AlchemicalArcana.Hit(owner, id, e.transform.position, 1.2f, AlchemicalArcana.Scaled(26), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None); Burst(false); }
            End();
        }

        void Burst(bool died)
        {
            Vector2 at = transform.position;
            AlchemyArt.Motes(at + new Vector2(0f, 0.5f), 14, AlchemyArt.Gold, 0.5f, 2.2f);
            AlchemyArt.Ripple(at, AlchemyArt.Gold);
            X.Emit("GlassCircleBreakEffect", at, new Color(1f, 0.82f, 0.32f));
            int gold = (died ? 4 : 2) + Mathf.Max(0, GameController.tierCount) * (died ? 2 : 1);
            if (died && shattered) { gold *= 3; AlchemyArt.Motes(at + new Vector2(0f, 0.6f), 20, AlchemyArt.Gold, 0.7f, 3f); } // shattered gold: triple
            if (died || statue) try { LootManager.DropGold(at, gold); } catch (Exception) { }
        }

        void End()
        {
            if (ended) return;
            ended = true;
            if (tint != null) foreach (KeyValuePair<SpriteRenderer, Color> kv in tint) if (kv.Key != null) kv.Key.color = kv.Value;
            if (slowed && e != null && e.movement != null) try { e.movement.moveSpeedStat.Modify(slow, false); } catch (Exception) { }
            slowed = false;
            Destroy(this);
        }

        void OnDestroy() { if (!ended) { ended = true; if (tint != null) foreach (KeyValuePair<SpriteRenderer, Color> kv in tint) if (kv.Key != null) kv.Key.color = kv.Value; if (slowed && e != null && e.movement != null) try { e.movement.moveSpeedStat.Modify(slow, false); } catch (Exception) { } } }
    }

    // Chrysopoeia's lead: grey creeping over the enemy, slowed, until the gold clap lifts it.
    internal class LeadMark : MonoBehaviour
    {
        float start, until; Enemy e; bool ended;
        NumVarStatMod slow; bool slowed;
        Dictionary<SpriteRenderer, Color> tint;
        static readonly Color Grey = new Color(0.55f, 0.57f, 0.62f);

        internal static void Put(Enemy e, float secs)
        {
            if (e == null || !X.Alive(e) || e.GetComponent<LeadMark>() != null) return;
            LeadMark m = e.gameObject.AddComponent<LeadMark>();
            m.e = e; m.start = Time.time; m.until = Time.time + secs;
            m.tint = new Dictionary<SpriteRenderer, Color>();
            foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>()) if (sr != null) m.tint[sr] = sr.color;
            if (e.movement != null) { m.slow = new NumVarStatMod("HB_Lead", 0.5f, 10, VarStatModType.Multiplicative, false); try { e.movement.moveSpeedStat.Modify(m.slow, true); m.slowed = true; } catch (Exception) { } }
        }

        internal static void Lift(Enemy e) { LeadMark m = e != null ? e.GetComponent<LeadMark>() : null; if (m != null) m.End(); }

        void Update()
        {
            if (e == null || ended) return;
            if (Time.time >= until) { End(); return; }
            float k = Mathf.Clamp01((Time.time - start) / 0.5f); // the grey creeps in
            foreach (KeyValuePair<SpriteRenderer, Color> kv in tint) if (kv.Key != null) { Color c = Color.Lerp(kv.Value, Grey, k); c.a = kv.Value.a; kv.Key.color = c; }
        }

        void End()
        {
            if (ended) return;
            ended = true;
            if (tint != null) foreach (KeyValuePair<SpriteRenderer, Color> kv in tint) if (kv.Key != null) kv.Key.color = kv.Value;
            if (slowed && e != null && e.movement != null) try { e.movement.moveSpeedStat.Modify(slow, false); } catch (Exception) { }
            Destroy(this);
        }

        void OnDestroy() { if (!ended) { ended = true; if (tint != null) foreach (KeyValuePair<SpriteRenderer, Color> kv in tint) if (kv.Key != null) kv.Key.color = kv.Value; if (slowed && e != null && e.movement != null) try { e.movement.moveSpeedStat.Modify(slow, false); } catch (Exception) { } } }
    }
}
