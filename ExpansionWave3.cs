using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.42: three arcana made for the pixel-art alchemy (AlchemyArt): a line of stone spikes, a spark that runs along
    // the floor and ignites, and a circle that breaks an enemy down.
    internal static class ExpansionWave3
    {
        internal static AlchemicalArcanaDef[] Defs()
        {
            return new[]
            {
                ExpansionArcana.D("XGroundTransmute", "Ground Transmutation", ElementType.Earth, typeof(XGroundTransmuteState), 9f, "UseEarthSpike", null,
                    () => ExpansionProgress.Versions(ElementType.Earth) >= 3, "Unlock 3 Earth versions at Tomix", 0,
                    "Clap a circle onto the floor: a line of stone spikes erupts from it toward your aim, staggering what they hit.", "Two lines, fanned out."),
                ExpansionArcana.D("XSparkLine", "Spark Line", ElementType.Fire, typeof(XSparkLineState), 8f, "ShootFireArc", null,
                    () => { AlchemyRelicDef c = AlchemyRelics.Def("AlchemicalCatalyst"); return c != null && AlchemyRelics.Unlocked(c); }, "Unlock the Catalyst relic", 0,
                    "An alchemic spark runs along the floor to your target, then the whole line bursts into flame.", "Three lines, fanned out."),
                ExpansionArcana.D("XDecomposition", "Decomposition", ElementType.Chaos, typeof(XDecompositionState), 12f, "UseVoidShift", "Pure",
                    () => ExpansionProgress.Get("elite.Splitting") >= 10, "Slay 10 Splitting elites", 0,
                    "Marks the nearest enemy with a circle; a moment later it's broken down for heavy damage. If that kills it, it bursts.", "Marks up to three."),
            };
        }
    }

    internal class XGroundTransmuteState : XState { public XGroundTransmuteState(FSM f, Player p) : base("AlchemicalXGroundTransmute", f, p) { } }
    internal class XSparkLineState : XState { public XSparkLineState(FSM f, Player p) : base("AlchemicalXSparkLine", f, p) { } }
    internal class XDecompositionState : XState { public XDecompositionState(FSM f, Player p) : base("AlchemicalXDecomposition", f, p) { } }

    internal static class X3
    {
        internal static void Cast(string id, Player p, bool sig, Vector2 dir)
        {
            switch (id)
            {
                case "AlchemicalXGroundTransmute": p.StartCoroutine(GroundTransmute(p, id, sig, dir)); break;
                case "AlchemicalXSparkLine": p.StartCoroutine(SparkLine(p, id, sig, dir)); break;
                case "AlchemicalXDecomposition": p.StartCoroutine(Decompose(p, id, sig, dir)); break;
                default: X4.Cast(id, p, sig, dir); break; // v2.4.52: the fourth wave
            }
        }

        static int S(int d) { return AlchemicalArcana.Scaled(d); }
        static Vector2 Aim(Player p, Vector2 dir) { return dir.sqrMagnitude > 0.01f ? dir.normalized : X.Dir(p, Vector2.zero); }

        // A circle at your feet, then stone spikes break out of the floor one after another toward your aim, growing as
        // they go, arcs running between them. Each enemy is staggered once; a wall stops a line.
        static IEnumerator GroundTransmute(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = p.transform.position, d = Aim(p, dir);
            AlchemyPalette pal = AlchemyArt.Main;
            AlchemyArt.Clap(from, pal);
            AlchemyArt.Circle(AlchemyArt.Design.Node, from, 0.9f, 0.7f, pal, null, null, 3f, AlchemyArt.GEarth);
            float[] fan = sig ? new[] { -18f, 18f } : new[] { 0f };
            Vector2[] prev = new Vector2[fan.Length];
            bool[] stopped = new bool[fan.Length];
            for (int l = 0; l < fan.Length; l++) prev[l] = from;
            HashSet<Enemy> staggered = new HashSet<Enemy>();
            yield return new WaitForSeconds(0.12f);
            const int n = 7;
            for (int k = 0; k < n; k++)
            {
                if (p == null) yield break;
                for (int l = 0; l < fan.Length; l++)
                {
                    if (stopped[l]) continue;
                    Vector2 at = from + ArcanaCaster.Rotate(d, fan[l]) * (0.9f + k * 0.75f);
                    if ((X.Walled(from, at) - at).sqrMagnitude > 0.04f) { stopped[l] = true; continue; }
                    AlchemyArt.Spike(at, k < 2 ? 12 : k < 5 ? 17 : 22, 0.45f);
                    AlchemyArt.Chain(prev[l], at, pal, true, 20f);
                    prev[l] = at;
                    X.Hit(p, id, at, 0.85f, S(13), ElementType.Earth, 0.3f, AlchemicalArcana.Fx.None);
                    X.Emit("RockFormEffect", at, null);
                    foreach (Enemy e in X.Around(at, 0.9f)) if (staggered.Add(e)) X.Stagger(e);
                }
                yield return new WaitForSeconds(0.05f);
            }
            X.Shake(0.25f);
        }

        // A spark crawls along the floor from you to your target (or ahead of you), crackles, then every point of the line
        // bursts into flame.
        static IEnumerator SparkLine(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = p.transform.position, d0 = Aim(p, dir);
            AlchemyPalette pal = AlchemyArt.Main, fire = AlchemyArt.Of(ElementType.Fire);
            AlchemyArt.Clap(from, pal, true);
            float[] fan = sig ? new[] { -25f, 0f, 25f } : new[] { 0f };
            List<List<Vector2>> lines = new List<List<Vector2>>();
            Enemy target = X.Nearest(from, 7f);
            foreach (float a in fan)
            {
                Vector2 d = ArcanaCaster.Rotate(d0, a);
                Vector2 end = from + d * 6.5f;
                if (a == 0f && target != null) end = target.transform.position;
                end = X.Walled(from, end);
                List<Vector2> pts = new List<Vector2> { from };
                float len = Vector2.Distance(from, end);
                for (float t = 0.7f; t < len; t += 0.7f) pts.Add(Vector2.Lerp(from, end, t / len));
                if (len > 0.35f) pts.Add(end);
                lines.Add(pts);
            }
            int longest = 0;
            foreach (List<Vector2> l in lines) longest = Mathf.Max(longest, l.Count);
            for (int k = 1; k < longest; k++)
            {
                if (p == null) yield break;
                foreach (List<Vector2> l in lines) if (k < l.Count) { AlchemyArt.Chain(l[k - 1], l[k], pal, true, 25f); AlchemyArt.Motes(l[k], 1, fire, 0.1f, 1f); }
                yield return new WaitForSeconds(0.025f);
            }
            foreach (List<Vector2> l in lines) for (int k = 1; k < l.Count; k++) AlchemyArt.Chain(l[k - 1], l[k], pal, true, 25f);
            yield return new WaitForSeconds(0.12f);
            for (int k = 1; k < longest; k++)
            {
                if (p == null) yield break;
                foreach (List<Vector2> l in lines)
                {
                    if (k >= l.Count) continue;
                    X.Hit(p, id, l[k], 0.65f, S(12), ElementType.Fire, 0.6f, AlchemicalArcana.Fx.None);
                    X.Emit("FloorFlameBurstEffect", l[k], null);
                    if (k % 2 == 0) X.Emit("FlameGeiser", l[k], null);
                }
                yield return new WaitForSeconds(0.03f);
            }
        }

        // Circles under the nearest enemies (they follow them); a moment later arcs close in and break them down. One
        // that dies from it bursts, hurting those around it, and its matter streams back to you as sparks.
        static IEnumerator Decompose(Player p, string id, bool sig, Vector2 dir)
        {
            AlchemyPalette pal = AlchemyArt.Main;
            List<Enemy> marked = X.Around(p.transform.position, 9f);
            int max = sig ? 3 : 1;
            if (marked.Count > max) marked.RemoveRange(max, marked.Count - max);
            Vector2[] last = new Vector2[Mathf.Max(1, marked.Count)];
            AlchemyArt.Clap(p.transform.position, pal, true);
            if (marked.Count == 0)
            {
                last[0] = X.AimPoint(p, Aim(p, dir), 6f);
                AlchemyArt.Circle(AlchemyArt.Design.Sunder, last[0], 1.2f, 1.5f, pal, null, null, 6f);
            }
            for (int i = 0; i < marked.Count; i++) { last[i] = marked[i].transform.position; AlchemyArt.Circle(AlchemyArt.Design.Sunder, last[i], 1.2f, 1.5f, pal, marked[i].transform, null, 6f); }
            for (float t = 0f; t < 1.1f; t += 0.1f)
            {
                for (int i = 0; i < marked.Count; i++) if (X.Alive(marked[i])) last[i] = marked[i].transform.position;
                yield return new WaitForSeconds(0.1f);
            }
            if (p == null) yield break;
            int hits = Mathf.Max(1, marked.Count);
            for (int i = 0; i < hits; i++)
            {
                Vector2 at = i < marked.Count && X.Alive(marked[i]) ? (Vector2)marked[i].transform.position : last[i];
                last[i] = at;
                for (int r = 0; r < 6; r++) { float a = (r * 60f + UnityEngine.Random.Range(-15f, 15f)) * Mathf.Deg2Rad; AlchemyArt.Chain(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.2f, at, pal, true, 15f); }
                AlchemyArt.Motes(at, 10, pal, 0.4f, 1.8f);
                X.Hit(p, id, at, 0.9f, S(32), ElementType.Chaos, 0.3f, AlchemicalArcana.Fx.None);
                X.Emit("GlassCircleBreakEffect", at, (Color)pal.Light);
                if (i < marked.Count) X.Stagger(marked[i]);
            }
            yield return null;
            yield return null;
            for (int i = 0; i < marked.Count; i++)
            {
                if (X.Alive(marked[i]) || p == null) continue;
                X.Hit(p, id, last[i], 1.8f, S(14), ElementType.Chaos, 0.2f, AlchemicalArcana.Fx.None);
                AlchemyArt.Nova(last[i], 1.6f, pal);
                AlchemyArt.Stream(last[i], p.transform, 8, pal);
            }
        }
    }
}
