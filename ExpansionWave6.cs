using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.59: necromancy, the first ten (EXPANSION_PLAN.md section 2, phase 1). Hidden until you beat the Necromancer
    // (Necro.Open), on the Alchemy page beside the rest of the Great Work (Nigredo is its first stage). Every hit of
    // theirs leaves Doom (Necro.OnHit); a Doomed enemy that dies bursts, or rises as a Revenant.
    //   Basics: Reaper's Scythe, Bone Darts.  Dashes: Wraith Step, Grave Leap.
    //   Spells: Raise Dead, Corpse Bloom, Grave Hands, Skeleton Legion, Death's Toll, Nigredo.
    internal static class ExpansionWave6
    {
        internal static readonly string[] Ids =
        {
            "AlchemicalXReaperScythe", "AlchemicalXBoneDarts", "AlchemicalXWraithStep", "AlchemicalXGraveLeap",
            "AlchemicalXRaiseDead", "AlchemicalXCorpseBloom", "AlchemicalXGraveHands", "AlchemicalXSkeletonLegion", "AlchemicalXDeathsToll", "AlchemicalXNigredo",
        };

        static int P(string k) { return ExpansionProgress.Get(k); }
        static bool Page() { return Necro.Open; }

        internal static AlchemicalArcanaDef[] Defs()
        {
            return new[]
            {
                ExpansionArcana.D("XReaperScythe", "Reaper's Scythe", ElementType.Chaos, typeof(XReaperScytheState), 0f, "UseFlameCrossBasic", "Chaos",
                    Page, "Beat the Necromancer", 0,
                    "A basic: three sweeps of a reaper's scythe, each leaving Doom; the third reaps wide and leaves more.", "A full spinning reap round you."),
                ExpansionArcana.D("XBoneDarts", "Bone Darts", ElementType.Chaos, typeof(XBoneDartsState), 0f, "UseIceBoomerang", "Chaos",
                    Page, "Beat the Necromancer", 0,
                    "A basic: a fan of three bone darts, each leaving Doom.", "Five darts that pierce."),
                ExpansionArcana.D("XWraithStep", "Wraith Step", ElementType.Chaos, typeof(XWraithStepState), 1.1f, "UseAirTrail", "Chaos",
                    () => P("necro.doomkills") >= 20, "Kill 20 Doomed enemies", 0,
                    "A dash: you pass through enemies as a wraith (untouchable), Dooming each; the shade you leave behind bursts.", "Farther, and a shade bursts at both ends."),
                ExpansionArcana.D("XGraveLeap", "Grave Leap", ElementType.Chaos, typeof(XGraveLeapState), 1.4f, "UseFrostSurf", "Chaos",
                    () => P("necromancer.wins") >= 2, "Beat the Necromancer twice", 0,
                    "A dash: you sink into the floor and burst out where you aim; bone hands erupt round you and hold what's near, Dooming it.", "Five hands that hold for longer."),
                ExpansionArcana.D("XRaiseDead", "Raise Dead", ElementType.Chaos, typeof(XRaiseDeadState), 14f, "UseFireMinion", "Chaos",
                    Page, "Beat the Necromancer", 0,
                    "The souls of the last three enemies to die near you rise as Revenants and fight for you for 8s, then burst. With no dead around, two skeletons answer instead. While you hold it, the dead leave their souls behind.", "A giant Revenant rises, a ghost knight with bone horns, with two more of the dead."),
                ExpansionArcana.D("XCorpseBloom", "Corpse Bloom", ElementType.Chaos, typeof(XCorpseBloomState), 11f, "UseChaosNullifier", "Chaos",
                    Page, "Beat the Necromancer", 0,
                    "While you hold it, every enemy that dies leaves its soul floating where it fell for 20s. Corpse Bloom bursts every soul near you in turn, a chain of necrotic blooms that Doom what they touch. With no souls around, one bloom where you aim.", "Bigger blooms."),
                ExpansionArcana.D("XGraveHands", "Grave Hands", ElementType.Chaos, typeof(XGraveHandsState), 13f, "UseFlameTrap", "Chaos",
                    () => P("necro.bursts") >= 30, "Set off 30 Corpse Bursts", 0,
                    "Giant bone hands tear out of the ground under the enemies in a zone, small ones clawing up all round them, and squeeze them for 2.5s, Dooming them; what dies in their grip rises.", "4s, and they crush what they hold at the end."),
                ExpansionArcana.D("XSkeletonLegion", "Skeleton Legion", ElementType.Chaos, typeof(XSkeletonLegionState), 18f, "UseFireMinion", "Chaos",
                    () => P("necro.revenants") >= 15, "Raise 15 Revenants", 0,
                    "Three skeleton warriors climb out of the ground and fight beside you for 15s; their blows leave Doom.", "A horde: green grave portals open round you and pour out a dozen weak, fast Revenants."),
                ExpansionArcana.D("XDeathsToll", "Death's Toll", ElementType.Chaos, typeof(XDeathsTollState), 15f, "SummonMeteorStrike", "Chaos",
                    () => P("necro.doomkills") >= 60, "Kill 60 Doomed enemies", 0,
                    "A great bell rings over you, twice: every Doomed enemy in sight takes damage for each stack, and the last toll bursts them. Enemies close to you are Doomed.", "Three tolls."),
                ExpansionArcana.D("XNigredo", "Nigredo", ElementType.Chaos, typeof(XNigredoState), 12f, "UseFrostBlock", "Chaos",
                    () => P("necro.doomkills") >= 10 && P("aurum.golds") >= 25, "Kill 10 Doomed enemies and turn 25 gold", 0,
                    "A black sun bursts over a circle, Dooming everything in it. The scorched ground keeps Dooming. Gold enemies rot and burst.", "Bigger, stronger, lasts longer."),
            };
        }
    }

    internal class XReaperScytheState : XBasicState { public XReaperScytheState(FSM f, Player p) : base("AlchemicalXReaperScythe", f, p) { } }
    internal class XBoneDartsState : XBasicState { public XBoneDartsState(FSM f, Player p) : base("AlchemicalXBoneDarts", f, p) { } }
    internal class XWraithStepState : XDashState { public XWraithStepState(FSM f, Player p) : base("AlchemicalXWraithStep", f, p) { } }
    internal class XGraveLeapState : XDashState { public XGraveLeapState(FSM f, Player p) : base("AlchemicalXGraveLeap", f, p) { } }
    internal class XRaiseDeadState : XState { public XRaiseDeadState(FSM f, Player p) : base("AlchemicalXRaiseDead", f, p) { } }
    internal class XCorpseBloomState : XState { public XCorpseBloomState(FSM f, Player p) : base("AlchemicalXCorpseBloom", f, p) { } }
    internal class XGraveHandsState : XState { public XGraveHandsState(FSM f, Player p) : base("AlchemicalXGraveHands", f, p) { } }
    internal class XSkeletonLegionState : XState { public XSkeletonLegionState(FSM f, Player p) : base("AlchemicalXSkeletonLegion", f, p) { } }
    internal class XDeathsTollState : XState { public XDeathsTollState(FSM f, Player p) : base("AlchemicalXDeathsToll", f, p) { } }
    internal class XNigredoState : XState { public XNigredoState(FSM f, Player p) : base("AlchemicalXNigredo", f, p) { } }

    internal static class X6
    {
        internal static void Cast(string id, Player p, bool sig, Vector2 dir)
        {
            switch (id)
            {
                case "AlchemicalXReaperScythe": Scythe(p, id, sig, dir); break;
                case "AlchemicalXBoneDarts": { int n = sig ? 5 : 3; for (int i = 0; i < n; i++) p.StartCoroutine(Dart(p, id, ArcanaCaster.Rotate(dir, (i - (n - 1) / 2f) * 12f), sig)); X.Emit("GlassCircleBreakEffect", Body(p) + dir * 0.5f, Necro.BoneWhite); break; }
                case "AlchemicalXWraithStep": p.StartCoroutine(Wraith(p, id, sig, dir)); break;
                case "AlchemicalXGraveLeap": p.StartCoroutine(Leap(p, id, sig, dir)); break;
                case "AlchemicalXRaiseDead": p.StartCoroutine(RaiseDead(p, id, sig)); break;
                case "AlchemicalXCorpseBloom": p.StartCoroutine(Bloom(p, id, sig, dir)); break;
                case "AlchemicalXGraveHands": p.StartCoroutine(Hands(p, id, sig, dir)); break;
                case "AlchemicalXSkeletonLegion": p.StartCoroutine(Legion(p, id, sig)); break;
                case "AlchemicalXDeathsToll": p.StartCoroutine(Toll(p, id, sig)); break;
                case "AlchemicalXNigredo": p.StartCoroutine(Nigredo(p, id, sig, dir)); break;
            }
        }

        static int S(int d) { return AlchemicalArcana.Scaled(d); }
        static Vector2 Feet(Player p) { return p.transform.position; }
        static Vector2 Body(Player p) { return (Vector2)p.transform.position + new Vector2(0f, 0.45f); }
        static void Hit(Player p, string id, Vector2 at, float r, int dmg) { X.Hit(p, id, at, r, dmg, ElementType.Chaos, 0f, AlchemicalArcana.Fx.None); }
        static void Doom(Enemy e, int n) { NecroDoom.Add(e, n, Necro.Fate.Rise); }

        // ---------- Reaper's Scythe ----------
        // The scythe itself sweeps through the arc (held at the haft's end, so the blade swings wide), the game's slash
        // smear in violet over it; a step into each swing. The third swing reaps wide.
        static float lastScythe; static int scytheStep;
        static void Scythe(Player p, string id, bool sig, Vector2 dir)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            if (sig)
            {
                GildedFx.Spawn(Sweep(p, ang, ang + 360f, 0.26f, 1.6f)); // v2.4.61: bigger (its blade curves inward)
                GildedFx.Slash(Body(p), ang, 0.8f, false, Necro.Violet);
                GildedFx.Slash(Body(p), ang + 180f, 0.8f, true, Necro.Violet);
                GildedFx.HitStop(0.05f);
                X.Shake(0.3f);
                foreach (Enemy e in X.Around(Feet(p), 3.1f)) { Doom(e, 1); GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 0.5f), 1, Necro.Violet); }
                Hit(p, id, Feet(p), 2.9f, S(26));
                return;
            }
            scytheStep = Time.time - lastScythe < 0.8f ? (scytheStep + 1) % 3 : 0;
            lastScythe = Time.time;
            bool reap = scytheStep == 2, back = scytheStep == 1;
            try { p.transform.position = X.Walled(Feet(p), Feet(p) + dir * (reap ? 0.32f : 0.2f)); } catch (Exception) { }
            float arc = reap ? 85f : 65f;
            GildedFx.Spawn(Sweep(p, back ? ang - arc : ang + arc, back ? ang + arc : ang - arc, reap ? 0.13f : 0.1f, reap ? 1.5f : 1.3f));
            GildedFx.Slash(Body(p) + dir * 1f, ang, reap ? 0.75f : 0.6f, back, Necro.Violet);
            Vector2 at = Body(p) + dir * (reap ? 1.45f : 1.25f);
            float r = reap ? 1.9f : 1.5f;
            List<Enemy> struck = X.Around(at, r + 0.2f);
            Hit(p, id, at, r, S(reap ? 18 : 10));
            foreach (Enemy e in struck) { if (reap) Doom(e, 1); GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 0.5f), reap ? 1 : 0, Necro.Violet); }
            if (reap && struck.Count > 0) { GildedFx.HitStop(0.045f); X.Shake(0.12f); }
        }

        // The scythe sprite swinging from one angle to another round the player, then fading.
        static IEnumerator Sweep(Player p, float from, float to, float secs, float scale)
        {
            if (p == null) yield break;
            SpriteRenderer sr = TransmuteArt.Renderer("ReaperScythe", NecroArt.ScytheSprite(), Body(p));
            if (sr == null) yield break;
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.sortingOrder += 7;
            bool mirror = to < from;
            for (float t = 0f; t <= secs && p != null && sr != null; t += Time.deltaTime)
            {
                float u = t / secs; u = 1f - (1f - u) * (1f - u); // fast out of the wind-up
                float a = Mathf.Lerp(from, to, u);
                sr.transform.position = AlchemyArt.SnapTo(Body(p));
                sr.transform.rotation = Quaternion.Euler(0f, 0f, a - 45f + (mirror ? 0f : 0f)); // the sprite's haft runs at 45 degrees
                sr.flipY = mirror;
                if (UnityEngine.Random.value < 0.5f) GildedFx.Ghost(sr, new Color(0.7f, 0.5f, 0.9f, 0.4f), 0.1f);
                yield return null;
            }
            for (float t = 0f; t < 0.1f && sr != null; t += Time.deltaTime) { sr.color = new Color(1f, 1f, 1f, 1f - t / 0.1f); yield return null; }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        // ---------- Bone Darts ----------
        static IEnumerator Dart(Player p, string id, Vector2 dir, bool pierce)
        {
            Vector2 pos = Body(p) + dir * 0.4f, from = pos;
            SpriteRenderer sr = TransmuteArt.Renderer("BoneDart", NecroArt.DartSprite(), pos);
            if (sr == null) yield break;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            HashSet<Enemy> hit = new HashSet<Enemy>();
            float nextGhost = 0f;
            while (p != null && sr != null && Vector2.Distance(from, pos) < 7.5f)
            {
                Vector2 next = pos + dir * 17f * Time.deltaTime;
                if ((X.Walled(pos, next) - next).sqrMagnitude > 0.001f) { GildedFx.Sparks(pos, 0, Necro.BoneWhite, 0.7f); break; }
                pos = next;
                sr.transform.position = AlchemyArt.SnapTo(pos);
                TransmuteArt.Sort(sr, pos - new Vector2(0f, 0.45f));
                if (Time.time >= nextGhost) { nextGhost = Time.time + 0.02f; GildedFx.Ghost(sr, new Color(0.6f, 1f, 0.8f, 0.4f), 0.1f); }
                Enemy e = X.Nearest(pos - new Vector2(0f, 0.4f), 0.55f);
                if (e != null && hit.Add(e))
                {
                    Hit(p, id, e.transform.position, 0.45f, S(7));
                    GildedFx.Sparks(pos, 0, Necro.BoneWhite, 0.9f);
                    if (!pierce) break;
                }
                yield return null;
            }
            if (sr != null) { AlchemyArt.Motes(sr.transform.position, 2, Necro.Bone, 0.1f, 0.6f); UnityEngine.Object.Destroy(sr.gameObject); }
        }

        // ---------- Wraith Step ----------
        static IEnumerator Wraith(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = Feet(p), to = X.Walled(from, from + dir * (sig ? 7f : 5.2f));
            float time = sig ? 0.22f : 0.18f, t0 = Time.time;
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(time + 0.2f, false); } catch (Exception) { }
            SpriteRenderer body = p.spriteRenderer;
            Color orig = body != null ? body.color : Color.white;
            HashSet<Enemy> passed = new HashSet<Enemy>();
            Shade(from);
            try
            {
                if (body != null) body.color = new Color(0.72f, 0.6f, 0.92f, orig.a * 0.7f);
                while (p != null && Time.time - t0 < time)
                {
                    Vector2 at = Vector2.Lerp(from, to, (Time.time - t0) / time);
                    p.transform.position = at;
                    GildedFx.Ghost(body, new Color(0.62f, 0.42f, 0.86f, 0.55f), 0.26f);
                    AlchemyArt.Motes(at + new Vector2(0f, 0.3f), 2, Necro.Doom, 0.3f, 0.3f);
                    foreach (Enemy e in X.Around(at, 1f))
                        if (passed.Add(e)) { Hit(p, id, e.transform.position, 0.6f, S(9)); Doom(e, 1); GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 0.5f), 1, Necro.Violet); }
                    yield return null;
                }
            }
            finally { if (body != null) body.color = orig; }
            if (p == null) yield break;
            p.transform.position = to;
            AlchemyArt.Ripple(to, Necro.Doom);
            if (sig) Shade(to);
            Player pp = p;
            AlchemyArt.After(0.45f, () => { if (pp != null) Necro.Burst(pp, id, from, 1.5f, 12, false); });
            if (sig) AlchemyArt.After(0.6f, () => { if (pp != null) Necro.Burst(pp, id, to, 1.5f, 12, false); });
        }

        static void Shade(Vector2 at) { AlchemyArt.Circle(AlchemyArt.Design.Node, at, 0.9f, 0.6f, Necro.Doom, null, () => true, 6f, AlchemyArt.GSalt); AlchemyArt.Motes(at + new Vector2(0f, 0.5f), 6, Necro.Doom, 0.3f, 1f); }

        // ---------- bone hands (Grave Leap, Grave Hands): the hand behind what it holds, the curled fingers in front ----------
        // v2.4.60: giant hands for Grave Hands, small ones sprouting and clutching round them, squeezes that shake.
        sealed class Hold { internal SpriteRenderer Back, Front; internal Enemy E; internal Vector2 Pos; internal bool Pin; internal float Scale; internal float Drop { get { return 1.8f * Scale; } } }
        const float HandScale = 0.75f;

        static Hold MakeHand(Vector2 pos, Enemy e, bool flip, float scale)
        {
            Sprite[] back = NecroArt.HandBack(), front = NecroArt.HandFront();
            Hold h = new Hold { E = e, Pos = pos, Pin = e != null && !(e is Boss) && !(e is MiniBoss), Scale = scale };
            h.Back = TransmuteArt.Renderer("BoneHand", back[0], pos - new Vector2(0f, h.Drop));
            h.Front = TransmuteArt.Renderer("BoneHandFront", front[0], pos - new Vector2(0f, h.Drop));
            foreach (SpriteRenderer sr in new[] { h.Back, h.Front }) if (sr != null) { sr.transform.localScale = new Vector3(scale, scale, 1f); sr.flipX = flip; }
            PlaceHand(h, 0f);
            if (scale >= 1f) X.Emit("FloorCraterMed", pos, null); // v2.4.61: only the giant hands crack the floor
            AlchemyArt.Motes(pos, scale >= 1f ? 6 : 3, Necro.Bone, 0.4f, 1.2f);
            return h;
        }

        static void PlaceHand(Hold h, float jitter)
        {
            Vector2 at = h.Pos - new Vector2(0f, h.Drop) + (jitter > 0f ? new Vector2(UnityEngine.Random.Range(-jitter, jitter), UnityEngine.Random.Range(-jitter, jitter) * 0.5f) : Vector2.zero);
            SpriteRenderer body = h.E != null ? h.E.GetComponentInChildren<SpriteRenderer>() : null;
            foreach (SpriteRenderer sr in new[] { h.Back, h.Front })
            {
                if (sr == null) continue;
                sr.transform.position = AlchemyArt.SnapTo(at);
                if (body != null) { sr.sortingLayerID = body.sortingLayerID; sr.sortingOrder = body.sortingOrder + (sr == h.Front ? 2 : -1); }
                else TransmuteArt.Sort(sr, h.Pos);
            }
        }

        static IEnumerator Clench(List<Hold> hs)
        {
            Sprite[] back = NecroArt.HandBack(), front = NecroArt.HandFront();
            for (int f = 0; f < NecroArt.HandFrames; f++)
            {
                foreach (Hold h in hs) { if (h.Back != null) h.Back.sprite = back[f]; if (h.Front != null) h.Front.sprite = front[f]; }
                yield return new WaitForSeconds(f < NecroArt.HandRise ? 0.024f : 0.03f);
            }
        }

        static IEnumerator Release(List<Hold> hs)
        {
            Sprite[] back = NecroArt.HandBack(), front = NecroArt.HandFront();
            for (int f = NecroArt.HandFrames - 1; f >= 0; f--)
            {
                foreach (Hold h in hs) { if (h.Back != null) h.Back.sprite = back[f]; if (h.Front != null) h.Front.sprite = front[f]; }
                yield return new WaitForSeconds(0.022f);
            }
            foreach (Hold h in hs)
            {
                AlchemyArt.Motes(h.Pos, 4, Necro.Bone, 0.3f, 0.8f);
                if (h.Back != null) UnityEngine.Object.Destroy(h.Back.gameObject);
                if (h.Front != null) UnityEngine.Object.Destroy(h.Front.gameObject);
            }
        }

        // Holding: pinned in place and staggered; every tick a squeeze (the fingers flex, the hand and its prey shake)
        // with a hit (each a Doom).
        static IEnumerator Grip(Player p, string id, List<Hold> hs, float secs, float tick, int tickDmg)
        {
            Sprite[] back = NecroArt.HandBack(), front = NecroArt.HandFront();
            int last = NecroArt.HandFrames - 1;
            float next = Time.time + tick, squeezeUntil = 0f;
            for (float t = 0f; t < secs && p != null; t += Time.deltaTime)
            {
                bool squeezing = Time.time < squeezeUntil;
                foreach (Hold h in hs)
                {
                    float shake = squeezing ? 0.09f : 0.035f;
                    if (h.E != null && X.Alive(h.E)) { if (h.Pin) h.E.transform.position = h.Pos + new Vector2(squeezing ? UnityEngine.Random.Range(-0.07f, 0.07f) : 0f, 0.12f); if (UnityEngine.Random.value < 0.08f) X.Stagger(h.E); }
                    PlaceHand(h, shake * h.Scale / HandScale);
                    int f = squeezing ? last - 1 : last; // the fingers flex as they squeeze
                    if (h.Back != null) h.Back.sprite = back[f]; if (h.Front != null) h.Front.sprite = front[f];
                }
                if (Time.time >= next)
                {
                    next = Time.time + tick;
                    squeezeUntil = Time.time + 0.12f;
                    foreach (Hold h in hs) if (h.E != null && X.Alive(h.E)) { Hit(p, id, h.E.transform.position, 0.5f, tickDmg); AlchemyArt.Motes((Vector2)h.E.transform.position + new Vector2(0f, 0.4f), 3, Necro.Doom, 0.25f, 0.7f); GildedFx.Sparks((Vector2)h.E.transform.position + new Vector2(0f, 0.6f), 0, Necro.BoneWhite, 0.8f); }
                    X.Shake(0.06f);
                }
                yield return null;
            }
        }

        // Small hands sprouting round a spot until a time: each claws up out of the dirt, clutches at the air, sinks back.
        static IEnumerator Sprout(Vector2 center, float radius, float until, float delay)
        {
            yield return new WaitForSeconds(delay);
            Sprite[] back = NecroArt.HandBack();
            while (Time.time < until)
            {
                Vector2 at = center + Vector2.Scale(UnityEngine.Random.insideUnitCircle, new Vector2(radius, radius * 0.6f));
                float sc = UnityEngine.Random.Range(0.3f, 0.42f);
                SpriteRenderer sr = TransmuteArt.Renderer("BoneHandSmall", back[0], at - new Vector2(0f, 1.8f * sc * 0.4f));
                if (sr == null) yield break;
                sr.transform.localScale = new Vector3(sc, sc, 1f);
                sr.flipX = UnityEngine.Random.value < 0.5f;
                sr.sortingOrder -= 2;
                AlchemyArt.Motes(at, 2, Necro.Bone, 0.15f, 0.6f);
                for (int f = 0; f < NecroArt.HandFrames && sr != null; f++) { sr.sprite = back[f]; yield return new WaitForSeconds(f < NecroArt.HandRise ? 0.03f : 0.04f); }
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.1f, 0.25f));
                for (int f = NecroArt.HandFrames - 1; f >= 0 && sr != null; f--) { sr.sprite = back[f]; yield return new WaitForSeconds(0.025f); }
                if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.05f, 0.25f));
            }
        }

        static void Sprouts(Player p, Vector2 center, float radius, float until, int n) { for (int i = 0; i < n; i++) p.StartCoroutine(Sprout(center, radius, until, i * 0.12f)); }

        // ---------- Grave Leap ----------
        static IEnumerator Leap(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = Feet(p), to = X.Walled(from, from + dir * 5.5f);
            SpriteRenderer body = p.spriteRenderer;
            Color orig = body != null ? body.color : Color.white;
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(0.5f, false); } catch (Exception) { }
            AlchemyArt.Motes(from, 6, Necro.Bone, 0.4f, 1.1f); // v2.4.61: a puff of grave dirt (it was a crater)
            try
            {
                for (float t = 0f; t < 0.07f && p != null; t += Time.deltaTime) { if (body != null) body.color = new Color(orig.r, orig.g, orig.b, orig.a * (1f - t / 0.07f)); yield return null; }
                if (body != null) body.color = new Color(orig.r, orig.g, orig.b, 0f);
                for (float t = 0f; t < 0.16f && p != null; t += Time.deltaTime)
                {
                    Vector2 at = Vector2.Lerp(from, to, t / 0.16f);
                    p.transform.position = at;
                    if (UnityEngine.Random.value < 0.5f) AlchemyArt.Motes(at, 1, Necro.Bone, 0.2f, 0.5f);
                    yield return null;
                }
            }
            finally { if (body != null) body.color = orig; }
            if (p == null) yield break;
            p.transform.position = to;
            X.Emit("FloorCraterMed", to, null); // one crack where you burst out (no rock burst any more)
            AlchemyArt.Motes(to, 8, Necro.Bone, 0.5f, 1.3f);
            X.Shake(0.12f);
            int n = sig ? 5 : 3;
            List<Enemy> near = X.Around(to, 2.2f);
            List<Hold> hs = new List<Hold>();
            for (int i = 0; i < n; i++)
            {
                Enemy e = i < near.Count ? near[i] : null;
                Vector2 pos = e != null ? (Vector2)e.transform.position : X.Walled(to, to + (Vector2)(Quaternion.Euler(0f, 0f, 90f + i * 360f / n) * Vector3.right * 1.4f));
                hs.Add(MakeHand(pos, e, pos.x > to.x, HandScale));
            }
            float hold = sig ? 2f : 1f;
            Sprouts(p, to, 1.8f, Time.time + hold + 0.4f, 2);
            yield return p.StartCoroutine(Clench(hs));
            foreach (Hold h in hs) if (h.E != null) { Hit(p, id, h.E.transform.position, 0.6f, S(10)); if (sig) Doom(h.E, 1); GildedFx.Sparks((Vector2)h.E.transform.position + new Vector2(0f, 0.5f), 1, Necro.BoneWhite); }
            yield return p.StartCoroutine(Grip(p, id, hs, hold, 99f, 0));
            yield return p.StartCoroutine(Release(hs));
        }

        // ---------- Raise Dead ----------
        // The souls of the last enemies to die near you rise as Revenants. v2.4.60 signature: a giant Revenant instead, a
        // Super Knight risen in a spectral horned helm, wreathed in green fire, plus two more of the dead.
        static IEnumerator RaiseDead(Player p, string id, bool sig)
        {
            AlchemyArt.Clap(Feet(p), Necro.Doom);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, Feet(p), 1.6f, 1.1f, Necro.Doom, p.transform, null, 5f, AlchemyArt.GSalt);
            GildedFx.Sparks(Body(p) + new Vector2(0f, 0.4f), 1, Necro.Green);
            if (sig)
            {
                Vector2 at = X.Walled(Feet(p), Feet(p) + new Vector2(0f, 1.6f));
                AlchemyArt.Circle(AlchemyArt.Design.Squared, at, 2.2f, 1.2f, Necro.Doom, null, () => true, 6f, AlchemyArt.GSalt);
                X.Warn(at, 2f, 0.5f, Necro.Green);
                yield return new WaitForSeconds(0.5f);
                if (p == null) yield break;
                X.Emit("FloorCraterMed", at, null);
                GildedFx.Burst(at, 2f, 8, Necro.Green);
                X.Shake(0.4f);
                Necro.RaiseGiant(p, at, 14f);
            }
            List<Necro.Corpse> cs = Necro.Near(Feet(p), 10f, sig ? 2 : 3);
            int raised = 0;
            foreach (Necro.Corpse c in cs)
            {
                if (p == null) yield break;
                AlchemyArt.Chain(Body(p), c.Pos + new Vector2(0f, 0.4f), Necro.Ecto, false, 18f);
                if (Necro.Raise(p, c, sig ? 12f : 8f, false) != null) { Necro.Take(c); raised++; }
                yield return new WaitForSeconds(0.14f);
            }
            if (raised > 0 || sig || p == null) yield break;
            // nobody to raise: skeletons climb out instead
            for (int i = 0; i < 2; i++)
            {
                Vector2 at = Feet(p) + (Vector2)(Quaternion.Euler(0f, 0f, 200f + i * 140f) * Vector3.right * 1.4f);
                Necro.Skeleton(p, at, 8f, false);
                X.Emit("FloorCraterMed", at, null);
                AlchemyArt.Motes(at, 8, Necro.Bone, 0.4f, 1.3f);
                yield return new WaitForSeconds(0.12f);
            }
        }

        // ---------- Corpse Bloom ----------
        // v2.4.60: the game leaves no corpses, so while you hold Corpse Bloom (or Raise Dead) each enemy that dies leaves
        // its soul floating where it fell for 20s (Necro.Corpse.Wisp). Corpse Bloom bursts every soul near you in turn.
        static IEnumerator Bloom(Player p, string id, bool sig, Vector2 dir)
        {
            AlchemyArt.Clap(Feet(p), Necro.Doom);
            List<Necro.Corpse> cs = Necro.Near(Feet(p), 10f, 10);
            cs.Sort((a, b) => Vector2.Distance(a.Pos, Feet(p)).CompareTo(Vector2.Distance(b.Pos, Feet(p))));
            if (cs.Count == 0)
            {
                Vector2 at = X.AimPoint(p, dir, 8f);
                AlchemyArt.Circle(AlchemyArt.Design.Node, at, 2f, 0.6f, Necro.Doom, null, null, 6f, AlchemyArt.GSalt);
                yield return new WaitForSeconds(0.25f);
                if (p == null) yield break;
                foreach (Enemy e in X.Around(at, 2.3f)) Doom(e, 1);
                Necro.Burst(p, id, at, sig ? 2.4f : 2f, sig ? 26 : 20, sig);
                yield break;
            }
            Vector2 prev = Body(p);
            foreach (Necro.Corpse c in cs)
            {
                if (p == null) yield break;
                Vector2 soul = c.Wisp != null ? (Vector2)c.Wisp.transform.position : c.Pos + new Vector2(0f, 0.8f);
                Necro.Take(c);
                AlchemyArt.Chain(prev, soul, Necro.Ecto, false, 22f);
                prev = soul;
                Necro.Burst(p, id, c.Pos, sig ? 2.2f : 1.8f, (sig ? 24 : 18) + (c.Big ? 10 : 0), c.Big || sig);
                yield return new WaitForSeconds(0.1f);
            }
        }

        // ---------- Grave Hands ----------
        // v2.4.60: giant hands (they were the leap's size), small ones clawing up and clutching all round them, and
        // squeezes that shake hand and prey.
        static IEnumerator Hands(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 at = X.AimPoint(p, dir, 8f);
            float R = 3.4f, hold = sig ? 4f : 2.5f;
            AlchemyArt.Clap(Feet(p), Necro.Doom);
            AlchemyArt.Circle(AlchemyArt.Design.Squared, at, R, hold + 0.8f, Necro.Doom, null, null, 5f, AlchemyArt.GSalt);
            Sprouts(p, at, R, Time.time + hold + 0.9f, 5);
            yield return new WaitForSeconds(0.18f);
            if (p == null) yield break;
            List<Enemy> caught = X.Around(at, R);
            if (caught.Count > 6) caught.RemoveRange(6, caught.Count - 6);
            List<Hold> hs = new List<Hold>();
            foreach (Enemy e in caught) hs.Add(MakeHand(e.transform.position, e, e.transform.position.x > at.x, 1.05f));
            if (hs.Count == 0) for (int i = 0; i < 3; i++) { Vector2 pos = X.Walled(at, at + (Vector2)(Quaternion.Euler(0f, 0f, 90f + i * 120f) * Vector3.right * 1.6f)); hs.Add(MakeHand(pos, null, pos.x > at.x, 1.05f)); }
            X.Shake(0.25f);
            GildedFx.Burst(at, R * 0.8f, 6, Necro.BoneWhite);
            yield return p.StartCoroutine(Clench(hs));
            foreach (Hold h in hs) if (h.E != null) { Hit(p, id, h.E.transform.position, 0.7f, S(9)); GildedFx.Sparks((Vector2)h.E.transform.position + new Vector2(0f, 0.6f), 1, Necro.BoneWhite); }
            GildedFx.HitStop(0.05f);
            yield return p.StartCoroutine(Grip(p, id, hs, hold, 0.55f, S(5)));
            if (p == null) yield break;
            if (sig)
            {
                foreach (Hold h in hs) if (h.E != null && X.Alive(h.E)) { Hit(p, id, h.E.transform.position, 0.9f, S(20)); GildedFx.Sparks((Vector2)h.E.transform.position + new Vector2(0f, 0.6f), 2, Necro.BoneWhite, 1.2f); }
                GildedFx.HitStop(0.07f); X.Shake(0.35f);
            }
            yield return p.StartCoroutine(Release(hs));
        }

        // ---------- Skeleton Legion ----------
        // Three of the game's skeleton warriors climb out and fight beside you. v2.4.60 signature: a horde instead: three
        // green grave portals open round you and pour out a dozen weak, fast Revenants that rush the enemies.
        static readonly string[] HordeKeys = { "Ghoul", "Knight", "Rogue", "Lancer", "Archer", "Ghoul" };
        static IEnumerator Legion(Player p, string id, bool sig)
        {
            Necro.LegionUntil = Time.time + 15f;
            AlchemyArt.Clap(Feet(p), Necro.Doom);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, Feet(p), 1.5f, 1f, Necro.Doom, p.transform, null, 5f, AlchemyArt.GSalt);
            if (sig) { yield return p.StartCoroutine(Horde(p)); yield break; }
            for (int i = 0; i < 3 && p != null; i++)
            {
                Vector2 at = Feet(p) + (Vector2)(Quaternion.Euler(0f, 0f, 90f + i * 120f) * Vector3.right * 1.5f);
                AlchemyArt.Circle(AlchemyArt.Design.Node, at, 0.8f, 0.7f, Necro.Doom, null, () => true, 6f, AlchemyArt.GSalt);
                X.Emit("FloorCraterMed", at, null);
                AlchemyArt.Motes(at, 8, Necro.Bone, 0.4f, 1.4f);
                GildedFx.Sparks(at + new Vector2(0f, 0.5f), 0, Necro.Green);
                Necro.Skeleton(p, at, 15f, false);
                yield return new WaitForSeconds(0.12f);
            }
        }

        static IEnumerator Horde(Player p)
        {
            List<Vector2> gates = new List<Vector2>();
            for (int i = 0; i < 3; i++) gates.Add(X.Walled(Feet(p), Feet(p) + (Vector2)(Quaternion.Euler(0f, 0f, 90f + i * 120f) * Vector3.right * 2.6f)));
            List<SpriteRenderer> portals = new List<SpriteRenderer>();
            Sprite[] frames = NecroArt.Portals();
            foreach (Vector2 g in gates) { SpriteRenderer sr = TransmuteArt.Renderer("GravePortal", frames[0], g); if (sr != null) { sr.transform.localScale = new Vector3(0f, 1f, 1f); portals.Add(sr); } AlchemyArt.Ripple(g, Necro.Ecto); }
            float t0 = Time.time, end = t0 + 3.2f; int spawned = 0; float nextSpawn = t0 + 0.4f;
            while (p != null && Time.time < end)
            {
                float open = Mathf.Clamp01((Time.time - t0) / 0.25f) * Mathf.Clamp01((end - Time.time) / 0.3f);
                foreach (SpriteRenderer sr in portals) if (sr != null) { sr.sprite = frames[(int)(Time.time / 0.07f) % frames.Length]; sr.transform.localScale = new Vector3(open * 1.15f, 1.15f, 1f); }
                if (Time.time >= nextSpawn && spawned < 12)
                {
                    nextSpawn = Time.time + 0.2f;
                    Vector2 g = gates[spawned % gates.Count];
                    Necro.RaiseKey(p, HordeKeys[spawned % HordeKeys.Length], g + new Vector2(0f, 0.2f), 9f, true);
                    GildedFx.Sparks(g + new Vector2(0f, 1f), 0, Necro.Green, 0.8f);
                    spawned++;
                }
                yield return null;
            }
            foreach (SpriteRenderer sr in portals) if (sr != null) { AlchemyArt.Motes(sr.transform.position + new Vector3(0f, 1f, 0f), 8, Necro.Ecto, 0.5f, 1.2f); UnityEngine.Object.Destroy(sr.gameObject); }
        }

        // ---------- Death's Toll ----------
        static IEnumerator Toll(Player p, string id, bool sig)
        {
            SpriteRenderer bell = TransmuteArt.Renderer("DeathsToll", NecroArt.BellSprite(), Feet(p) + new Vector2(0f, 4.6f));
            if (bell != null) { bell.sortingOrder += 20; bell.color = new Color(1f, 1f, 1f, 0f); }
            AlchemyArt.Clap(Feet(p), Necro.Doom);
            int tolls = sig ? 3 : 2;
            float t0 = Time.time;
            for (float t = 0f; t < 0.2f && bell != null; t += Time.deltaTime) { bell.color = new Color(1f, 1f, 1f, t / 0.2f); if (p != null) bell.transform.position = AlchemyArt.SnapTo(Feet(p) + new Vector2(0f, 4.6f + 0.4f * (1f - t / 0.2f))); yield return null; }
            for (int k = 0; k < tolls && p != null; k++)
            {
                // the swing up to the toll
                for (float t = 0f; t < 0.32f && p != null; t += Time.deltaTime)
                {
                    if (bell != null) { bell.transform.position = AlchemyArt.SnapTo(Feet(p) + new Vector2(0f, 4.6f)); bell.transform.rotation = Quaternion.Euler(0f, 0f, 28f * Mathf.Sin((t / 0.32f) * Mathf.PI) * (k % 2 == 0 ? 1f : -1f)); }
                    yield return null;
                }
                if (p == null) break;
                bool last = k == tolls - 1;
                Ring(p, id, last);
            }
            if (bell != null)
            {
                for (float t = 0f; t < 0.3f && bell != null; t += Time.deltaTime) { bell.color = new Color(1f, 1f, 1f, 1f - t / 0.3f); yield return null; }
                if (bell != null) UnityEngine.Object.Destroy(bell.gameObject);
            }
        }

        static void Ring(Player p, string id, bool last)
        {
            Vector2 at = Feet(p);
            AlchemyArt.Nova(at, last ? 4f : 3f, Necro.Doom);
            AlchemyArt.Ripple(at, Necro.Doom);
            GildedFx.Sparks(Feet(p) + new Vector2(0f, 2.2f), 2, Necro.BoneWhite, 1.4f);
            X.Shake(last ? 0.45f : 0.25f);
            if (last) GildedFx.HitStop(0.07f);
            foreach (Enemy e in X.Around(at, 12f))
            {
                NecroDoom d = e.GetComponent<NecroDoom>();
                float dist = Vector2.Distance(e.transform.position, at);
                if (d == null || d.Stacks <= 0) { if (dist <= 3.5f) Doom(e, 2); continue; }
                int stacks = Mathf.Min(6, d.Stacks);
                Hit(p, id, e.transform.position, 0.6f, S(6 * stacks));
                GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 0.6f), 1, Necro.Violet);
                if (last && d.Doomed && X.Alive(e)) { Vector2 ep = e.transform.position; d.Clear(); Necro.Burst(p, id, ep, 1.7f, 16, false); }
            }
        }

        // ---------- Nigredo (v2.4.62: rebuilt as a spectacle) ----------
        // The blackening, in four beats:
        //   1. the world darkens round the circle (a vignette), a double circle burns on the floor, and a black sun rises
        //      over it: an eclipse with a corona of violet fire; tendrils of tar tear out of the ground round the edge and
        //      souls are dragged in out of the dark;
        //   2. the sun swells, then collapses to a point (the world goes nearly black, time stops for a moment);
        //   3. it detonates: rings of darkness race out over the floor, black geysers erupt round the circle, a screaming
        //      skull, the tendrils whip in; everything inside is struck, blackened and Doomed, gold rots and bursts;
        //   4. the ground stays blackened (a tar pool, longer on the signature) that keeps Dooming what stands in it.
        const int Top = 32000; // over the world (the darkening sits at Top, the spectacle above it)

        static IEnumerator Nigredo(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 at = X.AimPoint(p, dir, 8f);
            float R = sig ? 3.6f : 2.8f;
            float px = 1f / AlchemyArt.PPU; // one art pixel in world units
            Vector2 sunAt = at + new Vector2(0f, R * 0.75f + 0.9f);

            // 1. the darkening, the circle, the sun rising
            SpriteRenderer vig = TransmuteArt.Renderer("NigredoDark", NecroArt.Vignette(), at);
            if (vig != null) { float vs = R * 1.35f / (NecroArt.VignetteHole * 0.5f); vig.transform.localScale = new Vector3(vs, vs, 1f); vig.sortingOrder = Top; vig.color = new Color(1f, 1f, 1f, 0f); }
            AlchemyArt.Clap(Feet(p), Necro.Doom);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, at, R, 2.6f, Necro.Doom, null, () => true, 9f, AlchemyArt.GSulfur);
            AlchemyArt.Circle(AlchemyArt.Design.Node, at, R * 0.55f, 2.4f, Necro.Doom, null, () => true, 7f, AlchemyArt.GSalt);
            Sprite[] sun = NecroArt.Suns();
            SpriteRenderer sr = TransmuteArt.Renderer("NigredoSun", sun[0], sunAt);
            float full = R * 1.7f / (NecroArt.SunS * px);
            if (sr != null) { sr.sortingOrder = Top + 20; sr.transform.localScale = Vector3.zero; }
            int n = sig ? 9 : 6;
            for (int i = 0; i < n; i++)
            {
                float ang = (i + 0.5f) * Mathf.PI * 2f / n;
                GildedFx.Spawn(Tendril(at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.62f) * R * 0.92f, at, 0.08f * i, sig ? 1.5f : 1.3f));
            }
            GildedFx.Spawn(Drain(at, sunAt, R * 2.1f, sig ? 18 : 12, 0.85f));
            const float Rise = 0.9f;
            for (float t = 0f; t < Rise; t += Time.deltaTime)
            {
                if (p == null) break;
                float k = t / Rise;
                if (vig != null) vig.color = new Color(1f, 1f, 1f, 0.72f * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 1.6f)));
                if (sr != null)
                {
                    float sc = full * (1f - Mathf.Pow(1f - k, 3f)) * (1f + 0.04f * Mathf.Sin(t * 30f));
                    sr.transform.localScale = new Vector3(sc, sc, 1f);
                    sr.sprite = sun[(int)(t / 0.07f) % NecroArt.SunFrames];
                    sr.transform.position = AlchemyArt.SnapTo(sunAt + new Vector2(0f, 0.08f * Mathf.Sin(t * 5f)));
                }
                if (UnityEngine.Random.value < 0.25f) AlchemyArt.Motes(at + UnityEngine.Random.insideUnitCircle * R, 1, Necro.Doom, 0.3f, 1.2f);
                yield return null;
            }
            if (p == null) { if (sr != null) UnityEngine.Object.Destroy(sr.gameObject); if (vig != null) UnityEngine.Object.Destroy(vig.gameObject); yield break; }
            X.Shake(0.2f);

            // 2. the collapse
            for (float t = 0f; t < 0.14f; t += Time.deltaTime)
            {
                float k = t / 0.14f;
                if (sr != null) { float sc = Mathf.Lerp(full * 1.15f, full * 0.12f, k * k); sr.transform.localScale = new Vector3(sc, sc, 1f); sr.sprite = sun[(int)(t / 0.035f) % NecroArt.SunFrames]; }
                if (vig != null) vig.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.72f, 0.95f, k));
                yield return null;
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
            GildedFx.HitStop(0.12f);

            // 3. the detonation
            List<Enemy> inside = X.Around(at, R);
            Hit(p, id, at, R, S(sig ? 22 : 16));
            Sprite[] rings = NecroArt.DarkRings();
            float ringK = R * 1.35f / (32f * px);
            for (int i = 0; i < 3; i++) GildedFx.Spawn(Ring(rings, at, ringK * (0.62f + 0.32f * i), 0.09f * i));
            SpriteRenderer skull = GildedFx.Play(NecroArt.SkullPuffs(), 0, NecroArt.PuffFrames, sunAt + new Vector2(0f, -0.3f), 0f, 0.07f, Color.white, R * 0.9f, UnityEngine.Random.value < 0.5f, 0);
            if (skull != null) skull.sortingOrder = Top + 25;
            X.Emit("ChaosGeiser", at, null);
            for (int i = 0; i < 6; i++) { float ang = i * Mathf.PI / 3f + 0.4f; X.Emit("ChaosGeiser", at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.62f) * R * 0.62f, null); }
            AlchemyArt.Nova(at, R, Necro.Doom);
            GildedFx.Burst(at, R, 12, Necro.Violet);
            GildedFx.Burst(at, R * 0.55f, 8, Necro.Green);
            GildedFx.Sparks(sunAt, 2, Necro.Green, 1.6f);
            AlchemyArt.Motes(at + new Vector2(0f, 0.4f), 26, Necro.Doom, R * 0.6f, 2.2f);
            X.Shake(sig ? 0.7f : 0.55f);
            foreach (Enemy e in inside)
            {
                if (!X.Alive(e)) continue;
                Blackened.Put(e, sig ? 5f : 3.5f);
                X.Stagger(e);
                EnemyGilded g = e.GetComponent<EnemyGilded>();
                Aurified a = e.GetComponent<Aurified>();
                bool gold = (g != null && g.On) || (a != null && a.Silver);
                int stacks = sig ? 3 : 2;
                if (gold)
                {
                    stacks *= 2; // the gold rots
                    if (a != null) UnityEngine.Object.Destroy(a);
                    Vector2 ep = e.transform.position;
                    GildedFx.Sparks(ep + new Vector2(0f, 0.5f), 2, GildedFx.Gold, 1.1f);
                    AlchemyArt.Motes(ep + new Vector2(0f, 0.6f), 10, Necro.Doom, 0.4f, 1.6f); // gold flakes going black
                    Necro.Burst(p, id, ep, 1.6f, 18, false);
                }
                Doom(e, stacks);
            }

            // 4. the blackened ground; the dark lifts
            GildedFx.Spawn(Blight(at, R, sig ? 5f : 3.2f));
            for (float t = 0f; t < 0.8f && vig != null; t += Time.deltaTime) { vig.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.95f, 0f, t / 0.8f)); yield return null; }
            if (vig != null) UnityEngine.Object.Destroy(vig.gameObject);
        }

        // A tendril tears out of the ground at the circle's edge, rises swaying, then whips over toward the middle and sinks.
        static IEnumerator Tendril(Vector2 at, Vector2 centre, float delay, float scale)
        {
            yield return new WaitForSeconds(delay);
            Sprite[] f = NecroArt.Tendrils();
            SpriteRenderer sr = TransmuteArt.Renderer("NigredoTendril", f[0], at);
            if (sr == null) yield break;
            sr.sortingOrder = Top + 10 + (at.y < centre.y ? 2 : 0);
            sr.flipX = at.x > centre.x; // it leans in
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            AlchemyArt.Motes(at, 4, Necro.Doom, 0.3f, 1f);
            int[] seq = { 0, 1, 2, 3, 3, 2, 3, 3, 2, 3, 4, 4, 5, 1, 0 };
            float[] hold = { 0.05f, 0.05f, 0.06f, 0.1f, 0.1f, 0.09f, 0.1f, 0.1f, 0.08f, 0.06f, 0.07f, 0.06f, 0.07f, 0.06f, 0.06f };
            for (int k = 0; k < seq.Length && sr != null; k++) { sr.sprite = f[seq[k]]; yield return new WaitForSeconds(hold[k]); }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        // Souls dragged in out of the dark toward the black sun.
        static IEnumerator Drain(Vector2 centre, Vector2 sunAt, float r, int n, float secs)
        {
            Sprite[] w = NecroArt.Wisps();
            List<SpriteRenderer> l = new List<SpriteRenderer>(); List<Vector2> from = new List<Vector2>(); List<float> start = new List<float>();
            for (int i = 0; i < n; i++)
            {
                float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                Vector2 o = centre + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.7f) * r * UnityEngine.Random.Range(0.75f, 1f);
                SpriteRenderer s = TransmuteArt.Renderer("NigredoSoul", w[i % w.Length], o);
                if (s == null) continue;
                s.sortingOrder = Top + 18; s.color = new Color(1f, 1f, 1f, 0f);
                l.Add(s); from.Add(o); start.Add(UnityEngine.Random.value * secs * 0.45f);
            }
            for (float t = 0f; t < secs; t += Time.deltaTime)
            {
                for (int i = 0; i < l.Count; i++)
                {
                    if (l[i] == null) continue;
                    float k = Mathf.Clamp01((t - start[i]) / (secs - start[i]));
                    Vector2 mid = Vector2.Lerp(from[i], sunAt, 0.5f) + new Vector2(0f, 0.6f);
                    Vector2 pos = Vector2.Lerp(Vector2.Lerp(from[i], mid, k), Vector2.Lerp(mid, sunAt, k), k);
                    l[i].transform.position = AlchemyArt.SnapTo(pos);
                    l[i].sprite = w[(int)((t + i) / 0.08f) % w.Length];
                    l[i].color = new Color(1f, 1f, 1f, k <= 0f ? 0f : Mathf.Min(1f, k * 4f) * (1f - k * k * 0.6f));
                }
                yield return null;
            }
            foreach (SpriteRenderer s in l) if (s != null) UnityEngine.Object.Destroy(s.gameObject);
        }

        // A ring of darkness racing out over the floor.
        static IEnumerator Ring(Sprite[] f, Vector2 at, float scale, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            SpriteRenderer sr = GildedFx.Play(f, 0, f.Length, at, 0f, 0.06f, Color.white, scale, false, 0);
            if (sr != null) sr.sortingOrder = Top + 12;
        }

        // The blackened ground: a tar pool that bubbles with rot and Dooms whatever stands in it, then dries away.
        static IEnumerator Blight(Vector2 at, float R, float secs)
        {
            Sprite[] f = NecroArt.BlightPools();
            SpriteRenderer sr = TransmuteArt.Renderer("NigredoBlight", f[0], at);
            if (sr == null) yield break;
            float sc = R * 2f / (NecroArt.PoolW / AlchemyArt.PPU);
            sr.transform.localScale = new Vector3(sc, sc, 1f);
            sr.sortingOrder = -32000; // on the floor, under everyone
            float nextDoom = 0.5f;
            for (float t = 0f; t < secs && sr != null; t += Time.deltaTime)
            {
                sr.sprite = f[(int)(t / 0.2f) % NecroArt.PoolFrames];
                float fadeIn = Mathf.Min(1f, t / 0.15f), fadeOut = Mathf.Clamp01((secs - t) / 0.6f);
                sr.color = new Color(1f, 1f, 1f, fadeIn * fadeOut);
                if (t >= nextDoom)
                {
                    nextDoom = t + 0.6f;
                    foreach (Enemy e in X.Around(at, R * 0.95f)) Doom(e, 1);
                    AlchemyArt.Motes(at + UnityEngine.Random.insideUnitCircle * R * 0.7f, 3, Necro.Doom, 0.3f, 1.4f);
                }
                yield return null;
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }
    }

    // Nigredo's blackening: the enemy's colours darkened for a while.
    internal class Blackened : MonoBehaviour
    {
        float until; readonly Dictionary<SpriteRenderer, Color> tint = new Dictionary<SpriteRenderer, Color>();
        internal static void Put(Enemy e, float secs)
        {
            if (e == null || !X.Alive(e)) return;
            Blackened b = e.GetComponent<Blackened>() ?? e.gameObject.AddComponent<Blackened>();
            b.until = Time.time + secs;
            if (b.tint.Count == 0) foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>()) if (sr != null) { b.tint[sr] = sr.color; sr.color = new Color(sr.color.r * 0.38f, sr.color.g * 0.32f, sr.color.b * 0.46f, sr.color.a); }
        }
        void Update() { if (Time.time >= until) Destroy(this); else if (UnityEngine.Random.value < 0.08f) AlchemyArt.Motes((Vector2)transform.position + new Vector2(0f, 0.5f), 1, Necro.Doom, 0.3f, 0.5f); }
        void OnDestroy() { foreach (KeyValuePair<SpriteRenderer, Color> kv in tint) if (kv.Key != null) kv.Key.color = kv.Value; }
    }

    internal static class NecroRelics
    {
        internal static bool Holds(string id) { return AlchemyRelics.Holds(id); }
    }
}
