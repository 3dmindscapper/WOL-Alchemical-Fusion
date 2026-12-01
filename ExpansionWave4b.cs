using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.53: The Two Dragons: alchemy's two dragons, Solve (white, winged: what dissolves) and Coagula (gold since 2.4.57, was red: what
    // binds), as serpents of segments following their heads. They circle the same enemy from opposite sides and breathe
    // in turn: Solve's mist dissolves (Water, slows), Coagula's breath turns to gold (Aurification stacks). One caught by
    // both within 3s is transmuted: a burst, and a gold statue for a moment (brittle: your next hit shatters it).
    internal static class Dragons
    {
        sealed class Serpent
        {
            internal SpriteRenderer Head;
            internal SpriteRenderer[] Body;
            internal readonly List<Vector2> Trail = new List<Vector2>();
            internal Vector2 Pos, Vel;
            internal bool Coagula;
            internal float NextBreath;
            internal Sprite[] Frames; // the game's Dragon Arc heads, recoloured (null: the drawn head)
        }

        const int Segments = 10;                 // v2.4.56: jointed body sections that bend along the trail (were teardrop beads)
        const float Spacing = 0.5f, Speed = 7.5f;
        static readonly Dictionary<Enemy, float> solved = new Dictionary<Enemy, float>(), coagulated = new Dictionary<Enemy, float>();
        static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
        static readonly AlchemyPalette Mist = new AlchemyPalette("DragonMist", C(62, 68, 88), C(126, 136, 162), C(188, 198, 218), C(232, 238, 248), C(255, 255, 255));

        static int S(int d) { return AlchemicalArcana.Scaled(d); }
        static Vector2 Feet(Player p) { return p.transform.position; }

        static Serpent Make(Player p, bool coagula, float side)
        {
            Serpent s = new Serpent { Coagula = coagula, Pos = Feet(p) + new Vector2(side * 0.9f, 0.5f), Vel = new Vector2(side, 0.6f) * 3f };
            s.Frames = TransmuteArt.GameDragonHeads(coagula);
            Sprite body = null; // v2.4.56: the drawn body sections (the Aqua Dragon's segments read as teardrops)
            bool game = s.Frames != null && s.Frames.Length > 0;
            s.Head = TransmuteArt.Renderer(coagula ? "DragonCoagula" : "DragonSolve", game ? s.Frames[0] : TransmuteArt.DragonHeadSprite(coagula), s.Pos);
            if (s.Head != null && game) s.Head.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            s.Body = new SpriteRenderer[Segments];
            for (int k = 0; k < Segments; k++)
            {
                s.Body[k] = TransmuteArt.Renderer("DragonSegment", body ?? TransmuteArt.DragonSegmentSprite(coagula), s.Pos);
                float u = k / (float)(Segments - 1);
                float sc = 1.35f * (1f - 0.5f * u * u); // thick at the neck, tapering to the tail
                if (s.Body[k] != null) s.Body[k].transform.localScale = new Vector3(sc, sc, 1f);
            }
            for (int i = 0; i < 40; i++) s.Trail.Add(s.Pos);
            return s;
        }

        static void Steer(Serpent s, Vector2 want, float dt)
        {
            Vector2 d = want - s.Pos;
            Vector2 goal = d.sqrMagnitude > 0.0001f ? d.normalized * Speed : s.Vel;
            s.Vel = Vector2.Lerp(s.Vel, goal, Mathf.Clamp01(5f * dt));
            s.Pos += s.Vel * dt;
            s.Trail.Insert(0, s.Pos);
            if (s.Trail.Count > 80) s.Trail.RemoveAt(s.Trail.Count - 1);
            Place(s);
        }

        static void Place(Serpent s)
        {
            if (s.Head != null)
            {
                s.Head.transform.position = AlchemyArt.SnapTo(s.Pos);
                s.Head.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(s.Vel.y, s.Vel.x) * Mathf.Rad2Deg);
                s.Head.flipY = s.Vel.x < 0f; // never upside down
                if (s.Frames != null && s.Frames.Length > 0) s.Head.sprite = s.Frames[(int)(Time.time / 0.08f) % s.Frames.Length]; // its flames flicker
                TransmuteArt.Sort(s.Head, s.Pos - new Vector2(0f, 0.6f));
                s.Head.sortingOrder += 1;
            }
            // segments along the trail, every Spacing units behind the head
            float need = Spacing, walked = 0f;
            int k = 0;
            for (int i = 1; i < s.Trail.Count && k < Segments; i++)
            {
                float step = Vector2.Distance(s.Trail[i - 1], s.Trail[i]);
                walked += step;
                while (walked >= need && k < Segments)
                {
                    float over = walked - need, u = step > 0.0001f ? 1f - over / step : 0f;
                    Vector2 at = Vector2.Lerp(s.Trail[i - 1], s.Trail[i], u);
                    if (s.Body[k] != null)
                    {
                        s.Body[k].transform.position = AlchemyArt.SnapTo(at);
                        Vector2 toward = s.Trail[i - 1] - s.Trail[i]; // v2.4.56: each section turns along the curve: the body bends
                        if (toward.sqrMagnitude > 0.000001f) { s.Body[k].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg); s.Body[k].flipY = toward.x < 0f; }
                        TransmuteArt.Sort(s.Body[k], at - new Vector2(0f, 0.6f));
                        s.Body[k].sortingOrder -= k / 3; // nearer the head drawn on top
                    }
                    k++;
                    need += Spacing;
                }
            }
            for (; k < Segments; k++) if (s.Body[k] != null) s.Body[k].transform.position = AlchemyArt.SnapTo(s.Trail[s.Trail.Count - 1]);
        }

        static void Clear(Serpent s)
        {
            if (s == null) return;
            if (s.Head != null) { AlchemyArt.Motes(s.Pos, 6, s.Coagula ? AlchemyArt.Gold : Mist, 0.3f, 1.4f); UnityEngine.Object.Destroy(s.Head.gameObject); }
            foreach (SpriteRenderer b in s.Body) if (b != null) { AlchemyArt.Motes(b.transform.position, 1, s.Coagula ? AlchemyArt.Gold : Mist, 0.1f, 0.8f); UnityEngine.Object.Destroy(b.gameObject); }
        }

        internal static IEnumerator Run(Player p, string id, bool sig)
        {
            float end = Time.time + (sig ? 7f : 5f), t0 = Time.time;
            AlchemyArt.Clap(Feet(p), AlchemyArt.Main);
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, Feet(p), 1.4f, 1f, AlchemyArt.Main, p.transform, null, 5f, AlchemyArt.GMercury);
            Serpent[] s = { Make(p, false, -1f), Make(p, true, 1f) };
            Enemy target = null;
            float switchAt = 0f;
            try
            {
                while (p != null && Time.time < end)
                {
                    if (target == null || !X.Alive(target) || Time.time > switchAt) { target = X.Nearest(Feet(p), 10f); switchAt = Time.time + 2.5f; }
                    Vector2 center = target != null ? (Vector2)target.transform.position + new Vector2(0f, 0.4f) : Feet(p) + new Vector2(0f, 0.5f);
                    float orbit = target != null ? 1.7f : 1.4f, ph = (Time.time - t0) * 3f;
                    for (int i = 0; i < 2; i++)
                    {
                        float a = ph + i * Mathf.PI;
                        Steer(s[i], center + new Vector2(Mathf.Cos(a) * orbit, Mathf.Sin(a) * orbit * 0.6f), Time.deltaTime);
                        if (target != null && Time.time >= s[i].NextBreath && Vector2.Distance(s[i].Pos, center) < 2.8f)
                        {
                            s[i].NextBreath = Time.time + 0.75f + i * 0.1f;
                            Breathe(p, id, s[i], target);
                        }
                    }
                    yield return null;
                }
                if (sig && p != null)
                {
                    // the ouroboros: both coil round the nearest enemy, faster and closer, then the ring detonates
                    Enemy e = X.Nearest(Feet(p), 10f);
                    Vector2 c = e != null ? (Vector2)e.transform.position + new Vector2(0f, 0.4f) : Feet(p) + new Vector2(0f, 0.5f);
                    AlchemyArt.Circle(AlchemyArt.Design.Node, c - new Vector2(0f, 0.4f), 2f, 1.2f, AlchemyArt.Gold, null, () => true, 8f, AlchemyArt.GSun);
                    for (float t = 0f; t < 0.8f && p != null; t += Time.deltaTime)
                    {
                        for (int i = 0; i < 2; i++) { float a = t * 11f + i * Mathf.PI; Steer(s[i], c + new Vector2(Mathf.Cos(a) * 1.25f, Mathf.Sin(a) * 0.8f), Time.deltaTime); }
                        yield return null;
                    }
                    if (p != null)
                    {
                        AlchemyArt.Nova(c, 2.1f, AlchemyArt.Gold);
                        AlchemyArt.Nova(c, 1.6f, Mist);
                        X.Emit("GlassCircleBreakEffect", c, new Color(1f, 0.85f, 0.35f));
                        X.Hit(p, id, c, 2.1f, S(50), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None);
                        foreach (Enemy o in X.Around(c, 2.1f)) EnemyGilded.Put(o, p, id, 1.5f, true);
                        X.Shake(0.5f);
                    }
                }
            }
            finally { Clear(s[0]); Clear(s[1]); }
        }

        static void Breathe(Player p, string id, Serpent s, Enemy target)
        {
            Vector2 to = (Vector2)target.transform.position + new Vector2(0f, 0.3f);
            AlchemyPalette pal = s.Coagula ? AlchemyArt.Gold : Mist;
            Color tint = s.Coagula ? GildedFx.Gold : GildedFx.Silver;
            // v2.4.57: a wider breath (it was a thin line onto one enemy): a widening cone of motes, a burst where it lands
            for (int k = 1; k <= 4; k++) AlchemyArt.Motes(Vector2.Lerp(s.Pos, to, k / 4f), 4 + 2 * k, pal, 0.2f * k, 0.5f);
            AlchemyArt.Chain(s.Pos, to, pal, false, 14f);
            GildedFx.Sparks(to, 1, tint, 1.2f);
            GildedFx.Burst(to, 1.2f, 3, tint);
            X.Emit(s.Coagula ? "SparkleEffect" : "WaterRingEffect", to, tint);
            float now = Time.time;
            foreach (Enemy e in X.Around(to, 1.9f))
            {
                if (s.Coagula) { X.Hit(p, id, e.transform.position, 0.7f, S(12), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None); coagulated[e] = now + 3f; }
                else { X.Hit(p, id, e.transform.position, 0.7f, S(12), ElementType.Water, 0.5f, AlchemicalArcana.Fx.None); solved[e] = now + 3f; }
                float a, b;
                if (solved.TryGetValue(e, out a) && coagulated.TryGetValue(e, out b) && a > now && b > now) Transmute(p, id, e);
            }
            if (solved.Count > 64) solved.Clear();
            if (coagulated.Count > 64) coagulated.Clear();
        }

        // Caught by both: transmuted.
        static void Transmute(Player p, string id, Enemy e)
        {
            solved.Remove(e); coagulated.Remove(e);
            Vector2 at = e.transform.position;
            AlchemyArt.Nova(at, 1.4f, AlchemyArt.Gold);
            AlchemyArt.Ripple(at, Mist);
            GildedFx.Sparks(at + new Vector2(0f, 0.4f), 2, GildedFx.Pale, 1.2f);
            GildedFx.HitStop(0.04f);
            X.Emit("GlassCircleBreakEffect", at, new Color(1f, 0.9f, 0.6f));
            X.Hit(p, id, at, 1.1f, S(36), ElementType.Neutral, 0f, AlchemicalArcana.Fx.None);
            EnemyGilded.Put(e, p, id, 1.2f, true);
        }
    }

    // v2.4.53: Homunculi: the game's own elemental agents (the player's Fire / Water / Earth / Wind / Thunder / Chaos
    // minions, set up as UseBaseMinion does), grown beside you; every 4s each one is transmuted into the next element in
    // a flash. Signature: three, for longer, each bursting in its element at the end.
    internal static class Homunculi
    {
        static readonly string[] Classes = { "FireMinion", "WaterMinion", "EarthMinion", "WindMinion", "LightningMinion", "ChaosMinion" };
        static readonly string[] Skills = { "UseFireMinion", "UseWaterMinion", "UseEarthMinion", "UseWindMinion", "UseLightningMinion", "UseChaosMinion" };
        static readonly ElementType[] Els = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Chaos };
        static bool warned;

        internal static void Grow(Player p, string id, bool sig)
        {
            int n = sig ? 3 : 2;
            float total = sig ? 15f : 12f;
            AlchemyArt.Clap(p.transform.position, AlchemyArt.Main);
            AlchemyArt.Circle(AlchemyArt.Design.Alembic, p.transform.position, 1.5f, 1.2f, AlchemyArt.Main, null, null, 5f, AlchemyArt.GMercury);
            int start = UnityEngine.Random.Range(0, Els.Length);
            for (int i = 0; i < n; i++) p.StartCoroutine(Life(p, id, (start + i * (Els.Length / n)) % Els.Length, total, sig, i, n));
        }

        static IEnumerator Life(Player p, string id, int el, float total, bool sig, int i, int n)
        {
            float end = Time.time + total;
            Vector2 at = (Vector2)p.transform.position + (Vector2)(Quaternion.Euler(0f, 0f, 90f + i * 360f / n) * Vector3.right * 1.3f);
            int last = el;
            while (p != null && Time.time < end)
            {
                float life = Mathf.Min(4f, end - Time.time);
                BasicMinion bm = Spawn(p, el, at, life + 0.5f, sig);
                Flash(at, Els[el]);
                last = el;
                float until = Time.time + life;
                while (p != null && Time.time < until && bm != null) { at = bm.transform.position; yield return null; }
                if (bm != null) { at = bm.transform.position; try { bm.DestroyMinion(); } catch (Exception) { UnityEngine.Object.Destroy(bm.gameObject); } }
                if (bm == null && Time.time < until - 0.5f) yield return new WaitForSeconds(0.5f); // fell in battle: a breath before it regrows
                el = (el + 1) % Els.Length;
            }
            if (sig && p != null)
            {
                X.Hit(p, id, at, 1.6f, AlchemicalArcana.Scaled(20), Els[last], 0.4f, AlchemicalArcana.Fx.Explosion);
                AlchemyArt.Nova(at, 1.4f, AlchemyArt.Of(Els[last]));
            }
        }

        static void Flash(Vector2 at, ElementType el)
        {
            AlchemyArt.Circle(AlchemyArt.Design.Node, at, 0.8f, 0.8f, AlchemyArt.Of(el), null, null, 3f, AlchemyArt.GlyphOf(el));
            AlchemyArt.Ripple(at, AlchemyArt.Main);
            AlchemyArt.Motes(at + new Vector2(0f, 0.4f), 8, AlchemyArt.Of(el), 0.35f, 1.4f);
            X.Effect(el, at);
        }

        static BasicMinion Spawn(Player p, int el, Vector2 at, float secs, bool sig)
        {
            try
            {
                Type t = AccessTools.TypeByName(Classes[el]);
                System.Reflection.PropertyInfo pr = t != null ? AccessTools.Property(t, "Prefab") : null;
                GameObject prefab = pr != null ? pr.GetValue(null, null) as GameObject : null;
                if (prefab == null) { if (!warned) { warned = true; Plugin.Log.LogWarning("HOMUNCULI: no prefab for " + Classes[el]); } return null; }
                try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
                GameObject go = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity) as GameObject;
                BasicMinion bm = go != null ? go.GetComponentInChildren<BasicMinion>() : null;
                if (bm == null) { if (go != null) UnityEngine.Object.Destroy(go); return null; }
                go.name = prefab.name + p.skillCategory;
                bm.parentTrans = p.transform;
                object list = Traverse.Create(p).Field("playerSummonsList").GetValue();
                try { Traverse.Create(bm).Field("parentSummonList").SetValue(list); } catch (Exception) { }
                bm.SetSkillInfo(p.skillCategory, Skills[el], 1, sig);
                bm.useSummonDuration = true;
                bm.summonDuration = secs;
                bm.startingHealth = sig ? 80 : 60;
                bm.isEmpowered = sig;
                bm.useBurst = sig;
                System.Collections.IList l = list as System.Collections.IList;
                if (l != null) l.Add(go);
                return bm;
            }
            catch (Exception ex) { if (!warned) { warned = true; Plugin.Log.LogWarning("HOMUNCULI spawn failed: " + ex.Message); } return null; }
        }
    }

    // v2.4.53: Aurification, the gold arcana's combo (Projection, Chrysopoeia, Aurum Fist, The Two Dragons): each of
    // their hits adds a stack; 3 turn an enemy silver (it takes 10% more of your damage), 6 turn it gold (gilded:
    // slowed, 20% more). A gold enemy held still (a statue, or frozen) is brittle: your next hit, of any kind, shatters it
    // for double damage, and if that kills it, it drops triple gold. Stacks fade after 4s without a hit.
    internal class Aurified : MonoBehaviour
    {
        internal static readonly HashSet<string> Arcana = new HashSet<string>(new[] { "AlchemicalXProjection", "AlchemicalXChrysopoeia", "AlchemicalXAurumFist", "AlchemicalXTwoDragons" }.Concat(ExpansionWave5.Ids));
        static int SilverAt { get { return AlchemyRelics.Holds("AlchemicalGoldLeaf") ? 2 : 3; } } // v2.4.56: Gold Leaf relic
        static int GoldAt { get { return AlchemyRelics.Holds("AlchemicalGoldLeaf") ? 5 : 6; } }
        internal bool Silver { get { return silver; } }

        // v2.4.56: extra steps toward gold (the gilded wave's arcana add more than one a hit).
        internal static void Stack(Enemy e, string id, int n)
        {
            if (e == null) return;
            EnemyGilded g = e.GetComponent<EnemyGilded>();
            if (g != null && g.On) return;
            for (int i = 0; i < n; i++) { Add(e, id); g = e != null ? e.GetComponent<EnemyGilded>() : null; if (g != null && g.On) break; }
        }
        const float Fade = 4f;
        static readonly Color SilverTint = new Color(0.8f, 0.85f, 0.96f);
        int stacks;
        float last, nextGlint;
        bool silver;
        Enemy e;
        Dictionary<SpriteRenderer, Color> tint;

        // From ExpansionDamagePatch, for each of your hits on an enemy (before the damage).
        internal static void OnHit(Enemy e, AttackInfo info, ref float mult)
        {
            if (e == null || info == null) return;
            EnemyGilded g = e.GetComponent<EnemyGilded>();
            if (g != null && g.Brittle) { mult *= 2f; g.Shatter(); return; }
            Aurified a = e.GetComponent<Aurified>();
            if (a != null && a.silver) mult *= 1.1f;
            if (AlchemyRelics.Holds("AlchemicalTouchstone") && ((a != null && a.silver) || (g != null && g.On))) mult *= 1.1f; // v2.4.56: Touchstone
            bool gilded = AurumInfusion.Has(info.skillID); // v2.4.53: an arcana gilded at Tomix counts too
            if (gilded && UnityEngine.Random.value < 0.5f) AlchemyArt.Motes((Vector2)e.transform.position + new Vector2(0f, 0.6f), 2, AlchemyArt.Gold, 0.3f, 1f);
            if (info.skillID != null && (Arcana.Contains(info.skillID) || gilded) && (g == null || !g.On)) Add(e, info.skillID);
        }

        static void Add(Enemy e, string id)
        {
            if (!X.Alive(e)) return;
            Aurified a = e.GetComponent<Aurified>() ?? e.gameObject.AddComponent<Aurified>();
            a.e = e;
            a.last = Time.time;
            a.stacks++;
            if (a.stacks >= GoldAt)
            {
                a.Restore();
                Vector2 at = e.transform.position;
                EnemyGilded.Put(e, Elites.Player0, id, 3f, false);
                ExpansionProgress.Count("aurum.golds"); // v2.4.56: gilded-wave unlocks
                AlchemyArt.Ripple(at, AlchemyArt.Gold);
                Destroy(a);
                return;
            }
            if (a.stacks >= SilverAt && !a.silver)
            {
                a.silver = true;
                a.tint = new Dictionary<SpriteRenderer, Color>();
                foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>()) if (sr != null) { a.tint[sr] = sr.color; sr.color = new Color(SilverTint.r, SilverTint.g, SilverTint.b, sr.color.a); }
                AlchemyArt.Motes((Vector2)e.transform.position + new Vector2(0f, 0.6f), 6, X4.Silver, 0.4f, 1.2f);
            }
        }

        void Update()
        {
            if (e == null) { Destroy(this); return; }
            if (Time.time - last > Fade || e.health == null || e.health.CurrentHealthValue <= 0) { Restore(); Destroy(this); return; }
            if (silver && Time.time >= nextGlint) { nextGlint = Time.time + 0.4f; AlchemyArt.Motes((Vector2)e.transform.position + new Vector2(0f, 0.7f), 1, X4.Silver, 0.3f, 0.5f); }
        }

        void Restore()
        {
            if (tint != null) foreach (KeyValuePair<SpriteRenderer, Color> kv in tint) if (kv.Key != null) kv.Key.color = kv.Value;
            tint = null;
            silver = false;
        }

        void OnDestroy() { Restore(); }
    }
}

namespace WolHybridBosses
{
    // v2.4.53: gilding at Tomix: in a run, sacrificing an Alchemy arcana gilds the kept one for the rest of the run. It
    // keeps its element and infusions; its hits build Aurification (silver, gold, shatter) like the gold arcana's.
    internal static class AurumInfusion
    {
        static readonly HashSet<string> gilded = new HashSet<string>();

        internal static bool IsAlchemy(Player.SkillState s)
        {
            if (s == null) return false;
            AlchemicalArcanaDef d = AlchemicalArcana.Def(s.skillID);
            return d != null && d.Alchemy;
        }

        internal static bool Has(string skillID) { return skillID != null && gilded.Contains(skillID); }
        internal static void Gild(string skillID) { if (skillID != null && gilded.Add(skillID)) ExpansionProgress.Count("aurum.gilds"); }
        internal static void Clear() { if (gilded.Count > 0) { gilded.Clear(); Plugin.Log.LogInfo("INFUSION gilding cleared (new run)"); } }
    }
}