using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.59: the Necromancer, a rival portal (after the Alchemist falls, like the Alchemist rival), and the gate to
    // necromancy: your first win over it opens the Nigredo arcana (Necro.Open). Its kit is necromancy rebuilt for an
    // enemy, in the AlchemyPorts way (every one telegraphed, hits owned by the caster):
    //   Bone Darts   a fan of three darts you can see coming.
    //   Grave Hands  a dark circle under you; a bone hand tears out of it (it slows what it catches).
    //   Raise        it raises Skeleton Mages, the game's own undead (up to four).
    //   Death's Toll (its signature) a bell over it rings twice; the dead air round it hurts, wider each toll.
    internal static class NecroPorts
    {
        internal const string Darts = "N:Darts", Hands = "N:Hands", Raise = "N:Raise", Toll = "N:Toll";
        internal static bool Is(string port) { return port != null && port.StartsWith("N:"); }

        static ArcanaDef Make(string port, string id, Delivery del, ArcanaFamily fam, float windup, float cd, float min, float max, int prio)
        {
            ArcanaDef d = new ArcanaDef("Chaos", id, null, del, windup, cd, min, max, prio);
            d.AlchemyPort = port;
            d.Family = fam;
            return d;
        }

        internal static List<ArcanaDef> Kit(int n)
        {
            List<ArcanaDef> kit = new List<ArcanaDef>
            {
                Make(Toll, "AlchemicalXDeathsToll", Delivery.AtSelf, ArcanaFamily.Spell, 0.5f, 14f, 0f, 6f, 7),
                Make(Raise, "AlchemicalXRaiseDead", Delivery.AtSelf, ArcanaFamily.Spell, 0.5f, 12f, 0f, 14f, 6),
                Make(Darts, "AlchemicalXBoneDarts", Delivery.Projectile, ArcanaFamily.Projectile, 0.35f, 4f, 1.5f, 10f, 5),
                Make(Hands, "AlchemicalXGraveHands", Delivery.AtTarget, ArcanaFamily.Spell, 0.3f, 7f, 0f, 11f, 5),
            };
            if (n < 4) kit.RemoveRange(Mathf.Max(3, n), kit.Count - Mathf.Max(3, n));
            return kit;
        }

        internal static ArcanaDef SignatureOf(List<ArcanaDef> kit) { ArcanaDef t = kit.Find(d => d.AlchemyPort == Toll); return t ?? (kit.Count > 0 ? kit[0] : null); }

        internal static string CastAnim(string port)
        {
            switch (port) { case Darts: return "Forehand"; case Hands: return "GroundSlam"; default: return "PBAoE"; }
        }

        internal static void Cast(Enemy c, ArcanaDef def, Vector2 dir, bool empowered, bool sig)
        {
            IEnumerator run = null;
            switch (def.AlchemyPort)
            {
                case Darts: run = FireDarts(c, empowered || sig ? 5 : 3); break;
                case Hands: run = GraveHand(c, sig); break;
                case Raise: run = RaiseMages(c, sig ? 3 : 2); break;
                case Toll: run = Bell(c, sig); break;
            }
            if (run != null) c.StartCoroutine(Guard(run));
        }

        static IEnumerator Guard(IEnumerator inner)
        {
            while (true)
            {
                object cur;
                try { if (!inner.MoveNext()) yield break; cur = inner.Current; }
                catch (Exception ex) { Plugin.Log.LogWarning("NECRO port failed: " + ex.Message); yield break; }
                yield return cur;
            }
        }

        static bool Alive(Enemy e) { return e != null && e.health != null && e.health.CurrentHealthValue > 0; }
        static Vector2 Origin(Enemy c) { return c.hurtBoxTransform != null ? (Vector2)c.hurtBoxTransform.position : (Vector2)c.transform.position + new Vector2(0f, 0.45f); }
        static Player Foe(Enemy c)
        {
            Player best = null; float bd = float.MaxValue;
            if (GameController.playerScripts != null)
                foreach (Player p in GameController.playerScripts) { if (p == null || p.IsDead) continue; float d = (p.transform.position - c.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = p; } }
            return best;
        }
        static bool Touches(Vector2 at, float r)
        {
            if (GameController.playerScripts == null) return false;
            foreach (Player p in GameController.playerScripts) { if (p == null || p.IsDead) continue; Vector2 b = p.hurtBoxTransform != null ? (Vector2)p.hurtBoxTransform.position : (Vector2)p.transform.position; if ((b - at).sqrMagnitude <= r * r) return true; }
            return false;
        }

        // ---------- Bone Darts ----------
        static IEnumerator FireDarts(Enemy c, int n)
        {
            Player p = Foe(c); if (p == null) yield break;
            Vector2 from = Origin(c), to = (Vector2)p.transform.position + new Vector2(0f, 0.45f);
            Vector2 dir = (to - from).sqrMagnitude > 0.01f ? (to - from).normalized : Vector2.right;
            X.Emit("GlassCircleBreakEffect", from + dir * 0.5f, Necro.BoneWhite);
            for (int i = 0; i < n; i++) c.StartCoroutine(Guard(Dart(c, from, ArcanaCaster.Rotate(dir, (i - (n - 1) / 2f) * 14f))));
        }

        static IEnumerator Dart(Enemy c, Vector2 from, Vector2 dir)
        {
            SpriteRenderer sr = TransmuteArt.Renderer("NecroDart", NecroArt.DartSprite(), from);
            if (sr == null) yield break;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            Vector2 pos = from; float nextGhost = 0f;
            while (sr != null && Alive(c) && Vector2.Distance(from, pos) < 10f)
            {
                Vector2 next = pos + dir * 9.5f * Time.deltaTime; // slow enough to read and dodge
                if ((X.Walled(pos, next) - next).sqrMagnitude > 0.001f) break;
                pos = next;
                sr.transform.position = AlchemyArt.SnapTo(pos);
                TransmuteArt.Sort(sr, pos - new Vector2(0f, 0.45f));
                if (Time.time >= nextGhost) { nextGhost = Time.time + 0.03f; GildedFx.Ghost(sr, new Color(0.6f, 1f, 0.8f, 0.4f), 0.1f); }
                if (Touches(pos, 0.45f)) { AlchemyPorts.Hit(c, pos, 0.4f, 14, ElementType.Chaos, 0f, false); GildedFx.Sparks(pos, 0, Necro.BoneWhite); break; }
                yield return null;
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        // ---------- Grave Hands ----------
        static IEnumerator GraveHand(Enemy c, bool sig)
        {
            Player p = Foe(c); if (p == null) yield break;
            List<Vector2> spots = new List<Vector2> { p.transform.position };
            if (sig) for (int i = 0; i < 2; i++) spots.Add((Vector2)p.transform.position + UnityEngine.Random.insideUnitCircle * 2.5f);
            foreach (Vector2 s in spots) { AlchemyArt.Circle(AlchemyArt.Design.Node, s, 1.1f, 0.9f, Necro.Doom, null, () => true, 4f, AlchemyArt.GSalt); X.Warn(s, 1.1f, 0.7f, Necro.Violet); }
            yield return new WaitForSeconds(0.75f); // the circle is the warning
            if (!Alive(c)) yield break;
            Sprite[] back = NecroArt.HandBack();
            foreach (Vector2 s in spots)
            {
                SpriteRenderer sr = TransmuteArt.Renderer("NecroGraveHand", back[0], s - new Vector2(0f, 1.2f));
                if (sr != null) { sr.transform.localScale = new Vector3(0.75f, 0.75f, 1f); c.StartCoroutine(Guard(HandRise(sr, back))); }
                X.Emit("FloorCraterMed", s, null);
                AlchemyPorts.Hit(c, s, 1.05f, 20, ElementType.Water, 0.7f, false); // the grip slows
                GildedFx.Sparks(s + new Vector2(0f, 0.6f), 1, Necro.BoneWhite);
            }
            X.Shake(0.15f);
        }

        static IEnumerator HandRise(SpriteRenderer sr, Sprite[] f)
        {
            for (int k = 0; k < f.Length && sr != null; k++) { sr.sprite = f[k]; yield return new WaitForSeconds(0.026f); }
            yield return new WaitForSeconds(0.3f);
            for (int k = f.Length - 1; k >= 0 && sr != null; k--) { sr.sprite = f[k]; yield return new WaitForSeconds(0.022f); }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        // ---------- Raise: the game's Skeleton Mages, its undead ----------
        internal static readonly List<Enemy> Raised = new List<Enemy>();
        static IEnumerator RaiseMages(Enemy c, int n)
        {
            Raised.RemoveAll(e => e == null || !Alive(e));
            AlchemyArt.Clap(c.transform.position, Necro.Doom);
            for (int i = 0; i < n && Raised.Count < 4 && Alive(c); i++)
            {
                Vector2 at = (Vector2)c.transform.position + (Vector2)(Quaternion.Euler(0f, 0f, 200f + i * 140f) * Vector3.right * 1.8f);
                try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
                AlchemyArt.Circle(AlchemyArt.Design.Node, at, 0.9f, 0.9f, Necro.Doom, null, () => true, 5f, AlchemyArt.GSalt);
                yield return new WaitForSeconds(0.4f);
                if (!Alive(c)) yield break;
                Enemy m = null;
                try { m = Enemy.Spawn("SkeletonMage", at, null, false, true, false, false, true); } catch (Exception) { m = null; }
                if (m == null) continue;
                m.gameObject.AddComponent<BossEventEnemy>();
                Raised.Add(m);
                X.Emit("FloorCraterMed", at, null);
                AlchemyArt.Motes(at + new Vector2(0f, 0.4f), 10, Necro.Ecto, 0.4f, 1.5f);
                GildedFx.Sparks(at + new Vector2(0f, 0.6f), 1, Necro.Green);
            }
        }

        internal static void Unraise()
        {
            foreach (Enemy e in Raised) if (e != null) { AlchemyArt.Motes(e.transform.position, 8, Necro.Bone, 0.4f, 1.2f); try { GameController.enemies.Remove(e.gameObject); } catch (Exception) { } UnityEngine.Object.Destroy(e.gameObject); }
            Raised.Clear();
        }

        // ---------- Death's Toll (its signature) ----------
        static IEnumerator Bell(Enemy c, bool sig)
        {
            SpriteRenderer bell = TransmuteArt.Renderer("NecroToll", NecroArt.BellSprite(), (Vector2)c.transform.position + new Vector2(0f, 4.6f));
            if (bell != null) bell.sortingOrder += 20;
            int tolls = sig ? 3 : 2;
            for (int k = 0; k < tolls && Alive(c); k++)
            {
                float r = 2.6f + k * 1.4f;
                X.Warn(c.transform.position, r, 0.6f, Necro.Violet);
                for (float t = 0f; t < 0.6f && Alive(c); t += Time.deltaTime)
                {
                    if (bell != null) { bell.transform.position = AlchemyArt.SnapTo((Vector2)c.transform.position + new Vector2(0f, 4.6f)); bell.transform.rotation = Quaternion.Euler(0f, 0f, 26f * Mathf.Sin(t / 0.6f * Mathf.PI) * (k % 2 == 0 ? 1f : -1f)); }
                    yield return null;
                }
                if (!Alive(c)) break;
                Vector2 at = c.transform.position;
                AlchemyArt.Nova(at, r, Necro.Doom);
                GildedFx.Sparks(at + new Vector2(0f, 2.2f), 2, Necro.BoneWhite, 1.3f);
                X.Shake(0.3f);
                AlchemyPorts.Hit(c, at, r, 18, ElementType.Chaos, 0f, false);
            }
            if (bell != null) UnityEngine.Object.Destroy(bell.gameObject);
        }
    }

    internal static class NecromancerRival
    {
        internal static readonly Color Colour = new Color(0.62f, 0.4f, 0.86f);
        static readonly string[] Names = { "Mortis", "Ashgrave", "Vesper", "Lethe", "Sepulchra", "Hollowmere", "Cairn", "Morrow" };
        static string Pick(params string[] o) { return o[UnityEngine.Random.Range(0, o.Length)]; }
        internal static string PickName() { return Pick(Names); }

        internal static void Setup(Enemy e)
        {
            if (e == null) return;
            try { RobeArt.Dress(e, RobeArt.Necromancer); } catch (Exception ex) { Plugin.Log.LogWarning("NECROMANCER robe: " + ex.Message); }
            e.gameObject.AddComponent<NecroAura>();
            Plugin.Log.LogInfo("NECROMANCER ready: necromancy kit, its own robe");
        }

        internal static string Greet()
        {
            return Pick("You turned lead to gold. Cute. I turn the dead to soldiers.",
                        "Every Great Work starts with a death. Nigredo, the blackening. Yours, today.",
                        "The Alchemist taught you how things change. I'll teach you how they end.",
                        "Don't worry about dying here. I'll put you back on your feet. Mine, anyway.");
        }
        internal static string Half()
        {
            return Pick("Rise! All of you, rise!", "Pain is just the body forgetting it's already a corpse.", "You're stubborn. The stubborn ones make the best revenants.");
        }
        internal static string Defeat()
        {
            return Pick("So... this is the blackening. From the inside.", "Take the bones, then. Take the book. Raise them better than I did.", "Death was always the first stage. I'll see you at the last.");
        }

        // One of the necromancy arcana you've unlocked and don't hold, as a card.
        internal static string Prize(Vector2 at)
        {
            if (!Plugin.CustomArcana.Value) return null;
            HashSet<string> held = TomiInfusion.HeldIds();
            List<string> ids = new List<string>();
            foreach (string id in ExpansionWave6.Ids) { AlchemicalArcanaDef d = AlchemicalArcana.Def(id); if (d != null && AlchemicalArcana.Unlocked(d) && !held.Contains(id)) ids.Add(id); }
            if (ids.Count == 0) return null;
            string pick = ids[UnityEngine.Random.Range(0, ids.Count)];
            try { LootManager.DropSkill(at, 1, pick, 0f, 0f, null, false, false); } catch (Exception) { return null; }
            return IntroUI.SkillName(pick);
        }
    }

    // Violet smoke and green wisps round the Necromancer.
    internal class NecroAura : MonoBehaviour
    {
        float next;
        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.25f;
            AlchemyArt.Motes((Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-0.4f, 0.4f), 0.3f), 1, Necro.Doom, 0.3f, 0.8f);
            if (UnityEngine.Random.value < 0.25f) AlchemyArt.Motes((Vector2)transform.position + new Vector2(0f, 1.2f), 1, Necro.Ecto, 0.4f, 0.6f);
        }
    }

    internal class NecromancerBanter : MonoBehaviour
    {
        internal string Speaker;
        Enemy e; bool half, done;
        void Update()
        {
            if (e == null) { e = GetComponent<Enemy>(); if (e == null) { Destroy(this); return; } }
            if (e.health == null || done) return;
            if (e.health.CurrentHealthValue <= 0) { done = true; RivalSpeech.Say(Speaker, NecromancerRival.Defeat(), NecromancerRival.Colour, 3f); return; }
            if (!half && e.enabled && e.health.HealthPercentage <= 0.5f) { half = true; RivalSpeech.Say(Speaker, NecromancerRival.Half(), NecromancerRival.Colour, 2.8f); }
        }
    }
}
