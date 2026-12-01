using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.59: necromancy, the Nigredo school (EXPANSION_PLAN.md section 2). Its arcana leave Doom on enemies: 3 stacks
    // and an enemy is Doomed (a skull over its head). A Doomed enemy that dies resolves one of two ways:
    //   - a Corpse Burst: a necrotic explosion that hurts and Dooms what's round it, so packs chain;
    //   - it Rises: it stands back up as a Revenant, a ghost of itself fighting for you for a few seconds, then bursts.
    // Revenants are made the way the game's own Mind Control makes allies (Enemy.SetAffiliation(false): the EnemyOnly
    // skill category, enemies as targets, the ally hurtbox names), so each enemy keeps its own AI and attacks.
    // Every enemy death is also kept for a while as a corpse (where, which enemy), for the arcana that raise or burst them.
    internal static class Necro
    {
        static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
        internal static readonly AlchemyPalette Doom = new AlchemyPalette("Doom", C(20, 10, 28), C(46, 22, 64), C(82, 40, 110), C(168, 116, 200), C(246, 232, 255));
        internal static readonly AlchemyPalette Bone = new AlchemyPalette("Bone", C(84, 70, 74), C(128, 114, 110), C(174, 162, 150), C(210, 200, 184), C(255, 255, 246));
        internal static readonly AlchemyPalette Ecto = new AlchemyPalette("Ecto", C(14, 74, 54), C(30, 126, 88), C(60, 180, 124), C(122, 224, 166), C(244, 255, 248));
        internal static readonly Color Violet = new Color(0.66f, 0.45f, 0.86f), Green = new Color(0.48f, 0.9f, 0.66f), BoneWhite = new Color(0.93f, 0.9f, 0.84f);
        internal static readonly Color GhostTint = new Color(0.62f, 1f, 0.84f, 0.85f);

        // The page opens with your first win over the Necromancer (Alt+R, every robe, opens it for testing).
        internal static bool Open { get { return Progress.GetInt("necromancer.wins") > 0 || TestKeys.AllRobes; } }
        internal static bool IsMember(string id) { return id != null && Array.IndexOf(ExpansionWave6.Ids, id) >= 0; }

        internal enum Fate { Burst, Rise }
        static readonly HashSet<string> bursters = new HashSet<string> { "AlchemicalXCorpseBloom", "AlchemicalXDeathsToll", "AlchemicalXNigredo" }; // v2.4.60: a Doomed enemy rises unless these struck it last (it bursts)
        internal static float LegionUntil; // Skeleton Legion's skeletons Doom what they hit while it lasts

        // ---------- Doom ----------
        // From ExpansionDamagePatch, for each of your hits on an enemy.
        internal static void OnHit(Enemy e, AttackInfo info)
        {
            if (e == null || info == null || info.skillID == null) return;
            bool legion = info.skillID == "SummonSkeletonMinion" && Time.time < LegionUntil;
            if (NecroInfusion.Has(info.skillID)) { NecroDoom.Add(e, 1, Fate.Rise); if (UnityEngine.Random.value < 0.4f) AlchemyArt.Motes((Vector2)e.transform.position + new Vector2(0f, 0.6f), 2, Ecto, 0.3f, 0.8f); return; } // v2.4.60: a rotted arcana
            if (!IsMember(info.skillID) && !legion) return;
            NecroDoom.Add(e, 1, bursters.Contains(info.skillID) ? Fate.Burst : Fate.Rise);
        }

        // ---------- corpses ----------
        internal sealed class Corpse { internal string Key, Type; internal Vector2 Pos; internal float Time; internal bool Big; internal SoulWisp Wisp; } // v2.4.60: its soul, when shown
        internal static readonly List<Corpse> Corpses = new List<Corpse>();

        internal static List<Corpse> Near(Vector2 at, float r, int max)
        {
            Corpses.RemoveAll(c => { if (Time.time - c.Time <= 20f) return false; if (c.Wisp != null) c.Wisp.Fade(); return true; });
            List<Corpse> l = Corpses.FindAll(c => Vector2.Distance(c.Pos, at) <= r);
            l.Sort((a, b) => b.Time.CompareTo(a.Time)); // the most recent first
            if (l.Count > max) l.RemoveRange(max, l.Count - max);
            return l;
        }

        // A corpse used up (raised, burst): its soul goes with it.
        internal static void Take(Corpse c) { if (c == null) return; Corpses.Remove(c); if (c.Wisp != null) { c.Wisp.Pop(); c.Wisp = null; } }

        // v2.4.60: the game leaves no corpses, so while you hold an arcana that uses them, each death's soul is shown.
        static readonly string[] soulUsers = { "AlchemicalXCorpseBloom", "AlchemicalXRaiseDead" };
        static bool SoulsShown()
        {
            Player p = Elites.Player0;
            if (p == null || p.assignedSkills == null) return false;
            foreach (Player.SkillState s in p.assignedSkills) if (s != null && Array.IndexOf(soulUsers, s.skillID) >= 0) return true;
            return false;
        }

        static string CleanName(string n)
        {
            if (string.IsNullOrEmpty(n)) return n;
            int cut = n.IndexOf('('); if (cut > 0) n = n.Substring(0, cut);
            return n.Trim();
        }

        // From the dead-state patch: once per death.
        static readonly HashSet<int> seen = new HashSet<int>();
        internal static void OnDeath(Enemy e)
        {
            if (e == null || !seen.Add(e.GetInstanceID())) return;
            if (seen.Count > 512) seen.Clear();
            Revenant rv = e.GetComponent<Revenant>();
            if (rv != null) { rv.Fell(); return; }
            if (e.GetComponent<FriendlyCouncil>() != null || Rivals.IsRival(e)) return;
            Vector2 at = e.transform.position;
            if (!(e is Boss))
            {
                Corpse nc = new Corpse { Key = CleanName(e.gameObject.name), Type = e.GetType().Name, Pos = at, Time = Time.time, Big = e is MiniBoss };
                Corpses.Add(nc);
                if (Corpses.Count > 40) Take(Corpses[0]);
                if (SoulsShown()) nc.Wisp = SoulWisp.Make(at, nc.Big);
            }
            NecroDoom d = e.GetComponent<NecroDoom>();
            if ((d == null || !d.Doomed) && NecroRobe.Worn && !(e is MiniBoss) && !(e is Boss) && UnityEngine.Random.value < NecroRobe.RiseChance) // v2.4.60: the robe raises some of any kill
            {
                Player pr = Elites.Player0; Corpse c0 = Corpses.Count > 0 ? Corpses[Corpses.Count - 1] : null;
                if (pr != null && c0 != null && c0.Pos == at) { Take(c0); Deferred.Do(() => Raise(pr, c0, 6f, false)); }
                return;
            }
            if (d == null || !d.Doomed) return;
            ExpansionProgress.Count("necro.doomkills");
            Player p = Elites.Player0;
            if (p == null) return;
            Corpse mine = Corpses.Count > 0 ? Corpses[Corpses.Count - 1] : null;
            Risen.RemoveAll(x => x == null);
            bool rise = d.Fate == Fate.Rise && !(e is MiniBoss) && !(e is Boss) && mine != null && mine.Pos == at && Risen.Count < Cap; // a full host: it bursts instead
            if (rise) { Take(mine); Deferred.Do(() => Raise(p, mine, 7f, false)); }
            else Deferred.Do(() => Burst(p, "AlchemicalXCorpseBloom", at, 1.8f, 18, false));
        }

        // ---------- Corpse Burst ----------
        // The game's explosion (its Chaos recolour) under a screaming skull of violet smoke, green sparks; it hurts and
        // Dooms what's round it (the hit is a necromancy hit), so a Doomed pack goes off in a chain.
        internal static void Burst(Player p, string id, Vector2 at, float r, int dmg, bool big)
        {
            if (p == null) return;
            if (NecroRelics.Holds("AlchemicalBoneCharm")) r *= 1.3f;
            AlchemicalArcana.Hit(p, id, at, r, AlchemicalArcana.Scaled(dmg), ElementType.Chaos, 0f, AlchemicalArcana.Fx.Explosion);
            Sprite[] puff = NecroArt.SkullPuffs();
            GildedFx.Play(puff, 0, puff.Length, at + new Vector2(0f, 0.4f), 0f, 0.055f, Color.white, big ? 1.4f : 1f, UnityEngine.Random.value < 0.5f, 10);
            GildedFx.Burst(at, r * 0.8f, big ? 8 : 5, Violet);
            GildedFx.Sparks(at + new Vector2(0f, 0.3f), big ? 2 : 1, Green, big ? 1.3f : 1f);
            AlchemyArt.Motes(at + new Vector2(0f, 0.3f), big ? 14 : 8, Doom, r * 0.5f, 1.4f);
            X.Shake(big ? 0.3f : 0.15f);
            GildedFx.HitStop(big ? 0.05f : 0.025f);
            ExpansionProgress.Count("necro.bursts");
        }

        // v2.4.63: proof a Revenant's hit did damage: the target's health now and a moment later, in the log.
        internal static void Verify(string what, Enemy t)
        {
            if (t == null || t.health == null) { Plugin.Log.LogInfo("NECRO revenant " + what); return; }
            int before = t.health.CurrentHealthValue;
            GildedFx.Spawn(VerifyLater(what, t, before));
        }
        static IEnumerator VerifyLater(string what, Enemy t, int before)
        {
            yield return new WaitForSeconds(0.35f);
            string after = t == null || t.health == null ? "gone" : t.health.CurrentHealthValue.ToString();
            Plugin.Log.LogInfo("NECRO revenant " + what + ": its health " + before + " -> " + after);
        }

        // ---------- Revenants ----------
        internal static readonly List<Revenant> Risen = new List<Revenant>();
        internal static int Cap { get { return 6; } }

        // A corpse stands back up on your side for secs. Null if it can't (the cap, or its enemy can't be spawned).
        internal static Enemy Raise(Player p, Corpse c, float secs, bool elite)
        {
            Risen.RemoveAll(r => r == null);
            if (p == null || c == null || Risen.Count >= Cap) return null;
            return Spawn(p, new[] { c.Key, c.Type }, c.Pos, secs, elite, false, false);
        }

        // v2.4.60: one of a horde (Skeleton Legion's signature): weak and fast, outside the cap (a dozen at most).
        internal static Enemy RaiseKey(Player p, string key, Vector2 at, float secs, bool weak)
        {
            Risen.RemoveAll(r => r == null);
            if (p == null || Risen.FindAll(r => r.Weak).Count >= 14) return null;
            return Spawn(p, new[] { key }, at, secs, false, weak, false);
        }

        // v2.4.60: Raise Dead's signature: a giant Revenant (a Super Knight), in a spectral helm, wreathed in green fire.
        internal static Enemy RaiseGiant(Player p, Vector2 at, float secs)
        {
            ElementalNeutralsGuard(true);
            try { return Spawn(p, new[] { "SuperKnight", "Knight" }, at, secs, true, false, true); }
            finally { ElementalNeutralsGuard(false); }
        }
        // a giant spawned for us must not be swapped for a special mini-boss fight (the swap skips while this is set)
        static void ElementalNeutralsGuard(bool on) { GiantCyclops.Pending = on; }

        static Enemy Spawn(Player p, string[] keys, Vector2 at, float secs, bool elite, bool weak, bool giant)
        {
            if (NecroRelics.Holds("AlchemicalBlackCandle")) secs *= 1.5f;
            if (NecroRobe.Worn) secs *= NecroRobe.RevenantTime; // v2.4.60
            Enemy e = null;
            foreach (string key in keys)
            {
                if (string.IsNullOrEmpty(key)) continue;
                try { e = Enemy.Spawn(key, at, null, false, true, false, false, true); } catch (Exception) { e = null; }
                if (e != null) break;
            }
            if (e == null) { Plugin.Log.LogInfo("NECRO: couldn't raise " + string.Join(" / ", keys)); return null; }
            e.gameObject.AddComponent<BossEventEnemy>(); // never an elite, never re-elemented
            Revenant rv = e.gameObject.AddComponent<Revenant>(); // before its Start: the giant pass skips it
            rv.Owner = p; rv.Until = Time.time + secs; rv.Elite = elite; rv.Weak = weak; rv.Giant = giant;
            Risen.Add(rv);
            ExpansionProgress.Count("necro.revenants");
            // it claws its way up: a grave circle, green fire, a soul
            AlchemyArt.Circle(AlchemyArt.Design.Node, at, giant ? 1.8f : weak ? 0.7f : 1f, 0.8f, Doom, null, () => true, 5f, AlchemyArt.GSalt);
            GildedFx.Sparks(at + new Vector2(0f, 0.6f), weak ? 0 : 1, Green);
            AlchemyArt.Motes(at + new Vector2(0f, 0.4f), weak ? 4 : 10, Ecto, 0.4f, 1.6f);
            if (!weak) { Sprite[] w = NecroArt.Wisps(); GildedFx.Play(w, 0, w.Length, at + new Vector2(0f, 1.2f), 0f, 0.08f, Color.white, giant ? 2f : 1.2f, false, 12); }
            return e;
        }

        // ---------- the game's skeleton ally (Summon Skeleton Minion's own prefab and set-up) ----------
        static bool skelWarned;
        internal static BasicMinion Skeleton(Player p, Vector2 at, float secs, bool sig)
        {
            try
            {
                GameObject prefab = ChaosBundle.Get("Assets/Prefabs/Allies/SkeletonMinion.prefab");
                if (prefab == null) { if (!skelWarned) { skelWarned = true; Plugin.Log.LogWarning("NECRO: no skeleton minion prefab"); } return null; }
                try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
                GameObject go = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity) as GameObject;
                BasicMinion bm = go != null ? go.GetComponentInChildren<BasicMinion>() : null;
                if (bm == null) { if (go != null) UnityEngine.Object.Destroy(go); return null; }
                go.name = prefab.name + p.skillCategory;
                bm.parentTrans = p.transform;
                object list = Traverse.Create(p).Field("playerSummonsList").GetValue();
                try { Traverse.Create(bm).Field("parentSummonList").SetValue(list); } catch (Exception) { }
                bm.SetSkillInfo(p.skillCategory, "SummonSkeletonMinion", sig ? 2 : 1, sig);
                bm.useSummonDuration = true;
                bm.summonDuration = secs;
                bm.startingHealth = sig ? 90 : 70;
                bm.isEmpowered = sig;
                System.Collections.IList l = list as System.Collections.IList;
                if (l != null) l.Add(go);
                foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>()) if (sr != null) sr.color = new Color(0.86f, 0.8f, 1f, sr.color.a); // a violet cast: raised by necromancy
                return bm;
            }
            catch (Exception ex) { if (!skelWarned) { skelWarned = true; Plugin.Log.LogWarning("NECRO skeleton failed: " + ex.Message); } return null; }
        }
    }

    // Doom on an enemy: stacks, a skull over its head once Doomed, violet smoke; fades 5s after the last necromancy hit.
    internal class NecroDoom : MonoBehaviour
    {
        internal int Stacks;
        internal Necro.Fate Fate;
        float last, nextSmoke;
        Enemy e;
        SpriteRenderer mark;

        internal bool Doomed { get { return Stacks >= DoomAt; } }
        static int DoomAt { get { return NecroRelics.Holds("AlchemicalGraveDust") ? 2 : 3; } }

        internal static NecroDoom Add(Enemy e, int n, Necro.Fate fate)
        {
            if (e == null || !X.Alive(e) || e.GetComponent<Revenant>() != null) return null;
            NecroDoom d = e.GetComponent<NecroDoom>() ?? e.gameObject.AddComponent<NecroDoom>();
            bool was = d.Doomed;
            d.e = e; d.last = Time.time; d.Stacks += n;
            d.Fate = fate; // the last necromancy hit decides: rise (most) or burst
            if (!was && d.Doomed) { AlchemyArt.Motes((Vector2)e.transform.position + new Vector2(0f, 0.8f), 8, Necro.Doom, 0.4f, 1.2f); GildedFx.Sparks((Vector2)e.transform.position + new Vector2(0f, 1.2f), 0, Necro.Violet); }
            return d;
        }

        internal void Clear() { Stacks = 0; if (mark != null) Destroy(mark.gameObject); Destroy(this); }

        float Top()
        {
            float top = 1.4f;
            try { foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>()) if (sr != null && sr.enabled) top = Mathf.Max(top, sr.bounds.max.y - e.transform.position.y); } catch (Exception) { }
            return Mathf.Min(top, 4f) + 0.15f;
        }

        void Update()
        {
            if (e == null) { if (mark != null) Destroy(mark.gameObject); Destroy(this); return; }
            if (e.health == null || e.health.CurrentHealthValue <= 0) { if (mark != null) Destroy(mark.gameObject); return; } // the death patch reads it first
            if (Time.time - last > 5f) { Clear(); return; }
            Vector2 at = e.transform.position;
            if (Doomed)
            {
                if (mark == null) { Sprite[] s = NecroArt.SkullMarks(); mark = TransmuteArt.Renderer("DoomMark", s[0], at); if (mark != null) UnityEngine.Object.Destroy(mark.gameObject, 30f); }
                if (mark != null)
                {
                    Sprite[] s = NecroArt.SkullMarks();
                    mark.sprite = s[(int)(Time.time * 6f) % 2];
                    mark.transform.position = AlchemyArt.SnapTo(at + new Vector2(0f, Top() + 0.08f * Mathf.Sin(Time.time * 4f)));
                    TransmuteArt.Sort(mark, at); mark.sortingOrder += 30;
                }
            }
            if (Time.time >= nextSmoke) { nextSmoke = Time.time + (Doomed ? 0.18f : 0.4f); AlchemyArt.Motes(at + new Vector2(UnityEngine.Random.Range(-0.3f, 0.3f), 0.5f), 1, Necro.Doom, 0.2f, 0.6f); }
        }

        void OnDestroy() { if (mark != null) Destroy(mark.gameObject); }
    }

    // A raised enemy: a ghost of itself on your side for a while (the game's Mind Control set-up), then it bursts.
    internal class Revenant : MonoBehaviour
    {
        internal Player Owner;
        internal float Until;
        internal bool Elite, Weak, Giant; // v2.4.60: a horde's (weak, fast) or Raise Dead's giant
        Enemy e;
        GhostSkin skin;
        SpriteRenderer helm, flame;
        float nextClaw;
        bool ready, ended;
        float nextGhost, nextHop;
        NumVarStatMod speed;
        readonly List<SpriteRenderer> body = new List<SpriteRenderer>();

        IEnumerator Start()
        {
            e = GetComponent<Enemy>();
            // fade up out of the ground while its own Start (and the mod's) runs
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>()) if (sr != null) { body.Add(sr); sr.color = new Color(Necro.GhostTint.r, Necro.GhostTint.g, Necro.GhostTint.b, 0f); }
            yield return null;
            yield return null;
            if (e == null) yield break;
            try
            {
                e.SetAffiliation(false); // what the game's Mind Control cloud does
                e.onlyTargetPlayers = false;
                if (e.cooldownManager != null) e.cooldownManager.ResetCooldowns();
                if (e.movement != null) { speed = new NumVarStatMod("HB_Revenant", 1.2f, 10, VarStatModType.Multiplicative, false); e.movement.moveSpeedStat.Modify(speed, true); }
                if (Elite && e.health != null) { e.health.healthStat.AddMod(new NumVarStatMod("HB_RevenantElite", 1.6f, 10, VarStatModType.Multiplicative, true)); }
                if (Weak && e.health != null)
                {
                    e.health.healthStat.AddMod(new NumVarStatMod("HB_RevenantWeak", 30f, 10, VarStatModType.Override, true));
                    e.health.CurrentHealthValue = 30;
                    if (speed != null && e.movement != null) { e.movement.moveSpeedStat.Modify(speed, false); speed = new NumVarStatMod("HB_Revenant", 1.5f, 10, VarStatModType.Multiplicative, false); e.movement.moveSpeedStat.Modify(speed, true); } // they rush
                    transform.localScale = transform.localScale * 0.9f;
                }
                if (Giant) Crown();
                // v2.4.62: its own summons would come back hostile (the Super Knight calls Knights): the dead don't summon
                if (e.availableEnemySkillsDict != null) foreach (string k in new List<string>(e.availableEnemySkillsDict.Keys)) if (k != null && k.IndexOf("Summon", StringComparison.OrdinalIgnoreCase) >= 0) e.availableEnemySkillsDict.Remove(k);
                // v2.4.62: its body becomes a ghost of itself (repainted frames on a spectral palette), not a tint
                skin = gameObject.AddComponent<GhostSkin>(); skin.Giant = Giant;
                // v2.4.61: a switched enemy kept its hunting radii (it gave up on far targets and stood idle): wide open,
                // always chasing
                Traverse tr = Traverse.Create(e);
                foreach (string f in new[] { "escapeRadius", "alertRadius", "maxAlertDistance" }) try { if (tr.Field(f).FieldExists()) tr.Field(f).SetValue(30f); } catch (Exception) { }
                try { if (tr.Field("forceChaseState").FieldExists()) tr.Field("forceChaseState").SetValue(true); } catch (Exception) { }
                ready = true;
                Plugin.Log.LogInfo("NECRO revenant: " + e.name + " rises (" + Mathf.RoundToInt(Until - Time.time) + "s)");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("NECRO revenant affiliation: " + ex.Message); End(false); yield break; }
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { Tint(Necro.GhostTint.a * t / 0.35f); yield return null; }
        }

        Color Ghost { get { return Giant ? new Color(0.66f, 0.96f, 0.86f, 0.92f) : Elite ? new Color(0.78f, 0.62f, 1f, Necro.GhostTint.a) : Weak ? new Color(0.55f, 0.95f, 0.75f, 0.7f) : Necro.GhostTint; } }
        // v2.4.62: a body part the ghost skin repaints already has its ghost colours: only a touch of tint and the see-through
        Color SkinnedGhost { get { return Giant ? new Color(1f, 1f, 1f, 0.95f) : Elite ? new Color(0.9f, 0.84f, 1f, 0.88f) : Weak ? new Color(1f, 1f, 1f, 0.72f) : new Color(1f, 1f, 1f, 0.86f); } }

        // The giant's dressing: its mini-boss bar hidden (it's yours), a spectral horned helm on its head, green fire behind.
        void Crown()
        {
            try { object bar = Traverse.Create(e).Field("healthBar").GetValue(); Component c = bar as Component; if (c != null) c.gameObject.SetActive(false); } catch (Exception) { }
            // v2.4.62: no floating helm any more: the ghost skin grows horns out of its own helm
            Sprite[] w = NecroArt.Wisps();
            flame = TransmuteArt.Renderer("RevenantFlame", w[0], transform.position);
            if (flame != null) { flame.transform.localScale = new Vector3(3.4f, 3.4f, 1f); flame.color = new Color(1f, 1f, 1f, 0.45f); UnityEngine.Object.Destroy(flame.gameObject, 30f); }
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, transform.position, 1.6f, Until - Time.time, Necro.Doom, transform, () => true, 3f, AlchemyArt.GSalt);
        }

        void LateUpdate()
        {
            if (!Giant || e == null) return;
            SpriteRenderer main = null;
            foreach (SpriteRenderer sr in body) if (sr != null && sr.enabled && sr.sprite != null && (main == null || sr.bounds.size.sqrMagnitude > main.bounds.size.sqrMagnitude)) main = sr;
            if (main == null) return;
            if (helm != null) { helm.transform.position = AlchemyArt.SnapTo(new Vector2(main.bounds.center.x, main.bounds.max.y - 1.15f)); helm.flipX = main.flipX; helm.sortingLayerID = main.sortingLayerID; helm.sortingOrder = main.sortingOrder + 2; }
            if (flame != null) { flame.sprite = NecroArt.Wisps()[(int)(Time.time / 0.09f) % NecroArt.WispFrames]; flame.transform.position = AlchemyArt.SnapTo(new Vector2(main.bounds.center.x, main.bounds.min.y + 0.4f)); flame.sortingLayerID = main.sortingLayerID; flame.sortingOrder = main.sortingOrder - 2; }
        }

        void Tint(float a)
        {
            Color g = Ghost, k = SkinnedGhost;
            float share = a / Mathf.Max(0.01f, g.a);
            foreach (SpriteRenderer sr in body)
            {
                if (sr == null) continue;
                if (skin != null && skin.Skinned(sr)) sr.color = new Color(k.r, k.g, k.b, k.a * share);
                else sr.color = new Color(g.r, g.g, g.b, a);
            }
        }

        void Update()
        {
            if (!ready || ended || e == null) return;
            if (Time.time >= Until || e.health == null) { End(true); return; }
            Tint(Ghost.a * (0.85f + 0.15f * Mathf.Sin(Time.time * 6f)));
            Claw();
            if (Time.time >= nextGhost && body.Count > 0)
            {
                nextGhost = Time.time + 0.14f;
                SpriteRenderer main = body[0];
                foreach (SpriteRenderer sr in body) if (sr != null && sr.enabled && sr.sprite != null && sr.bounds.size.sqrMagnitude > main.bounds.size.sqrMagnitude) main = sr;
                GildedFx.Ghost(main, new Color(Ghost.r, Ghost.g, Ghost.b, 0.35f), 0.3f);
                if (UnityEngine.Random.value < 0.5f) AlchemyArt.Motes((Vector2)transform.position + new Vector2(0f, 0.4f), 1, Necro.Ecto, 0.3f, 0.8f);
            }
            // far from any enemy: it drifts after them, the way the game's allies close in
            if (Time.time >= nextHop)
            {
                nextHop = Time.time + 2.5f;
                Enemy t = X.Nearest(transform.position, 30f);
                if (t != null && Vector2.Distance(t.transform.position, transform.position) > 8f)
                {
                    Vector2 land = (Vector2)t.transform.position + ((Vector2)transform.position - (Vector2)t.transform.position).normalized * 2.5f;
                    try { land = Entity.GetAvailableNearbyLocation(land, false, false); } catch (Exception) { }
                    AlchemyArt.Motes(transform.position, 6, Necro.Ecto, 0.3f, 1.2f);
                    transform.position = land;
                    AlchemyArt.Ripple(land, Necro.Ecto);
                }
            }
        }

        // v2.4.61: the grave's touch: every second a ghostly claw rakes the nearest enemy within reach (credited to you, a
        // necromancy hit: it Dooms). Its own attacks hit as the game's Mind Control allows; this makes sure it always hurts.
        static int clawLogs;
        void Claw()
        {
            if (Time.time < nextClaw) return;
            nextClaw = Time.time + (Giant ? 0.85f : 1f);
            Enemy t = X.Nearest(transform.position, Giant ? 2.8f : 1.8f);
            Player p = Owner != null ? Owner : Elites.Player0;
            if (t == null || p == null) return;
            if (clawLogs < 3) { clawLogs++; Necro.Verify("claw " + e.name + " -> " + t.name, t); }
            Vector2 at = (Vector2)t.transform.position + new Vector2(0f, 0.5f), me = (Vector2)transform.position + new Vector2(0f, 0.5f);
            float ang = Mathf.Atan2(at.y - me.y, at.x - me.x) * Mathf.Rad2Deg;
            int dmg = Giant ? 24 : Elite ? 14 : Weak ? 5 : 9;
            AlchemicalArcana.Hit(p, "AlchemicalXRaiseDead", t.transform.position, Giant ? 1.2f : 0.7f, AlchemicalArcana.Scaled(dmg), ElementType.Chaos, 0f, AlchemicalArcana.Fx.None);
            GildedFx.Slash(at, ang, Giant ? 0.5f : Weak ? 0.22f : 0.3f, UnityEngine.Random.value < 0.5f, Necro.Green);
            GildedFx.Sparks(at, Giant ? 1 : 0, Necro.Green, Giant ? 1.2f : 0.8f);
        }

        // Killed while risen: it bursts (the death patch calls this).
        internal void Fell() { if (!ended) { ended = true; Pop(); Necro.Risen.Remove(this); } }

        void Pop()
        {
            Vector2 at = transform.position;
            Player p = Owner != null ? Owner : Elites.Player0;
            if (p != null) Necro.Burst(p, "AlchemicalXRaiseDead", at, Giant ? 3f : Elite ? 2.2f : Weak ? 1.1f : 1.6f, Giant ? 44 : Elite ? 26 : Weak ? 8 : 16, Elite || Giant);
            if (helm != null) Destroy(helm.gameObject);
            if (flame != null) Destroy(flame.gameObject);
        }

        void End(bool burst)
        {
            if (ended) return;
            ended = true;
            Necro.Risen.Remove(this);
            if (burst) Pop();
            try { if (speed != null && e != null && e.movement != null) e.movement.moveSpeedStat.Modify(speed, false); } catch (Exception) { }
            try { if (GameController.allies != null) GameController.allies.Remove(gameObject); if (GameController.enemies != null) GameController.enemies.Remove(gameObject); } catch (Exception) { }
            Destroy(gameObject);
        }
    }

    // v2.4.62: who a Revenant's blows may land on. The game's Mind Control gives an ally the "EnemyOnly" skill category,
    // whose attacks hit enemies AND every "FFA" hurtbox, and every ally wears an FFA hurtbox: so the dead hit each other
    // (a horde tore itself apart). Attacks set up before the switch (the Super Knight's lunge box) still carry the
    // enemy list that hits you. So:
    //   - a Revenant's attack never lands on you, your summons, or another Revenant; on a real enemy it always may (its
    //     target list gets the enemies' hurtboxes if it was set up before the switch);
    //   - your side's attacks (you, your skeletons) never land on a Revenant.
    [HarmonyPatch(typeof(Attack), "CheckCollision")]
    static class RevenantCollisionPatch
    {
        [HarmonyPriority(Priority.First)]
        static bool Prefix(Attack __instance, Collider2D __0, ref bool __result)
        {
            if (Necro.Risen.Count == 0 || __instance == null || __0 == null) return true;
            try
            {
                AttackInfo info = __instance.atkInfo;
                Entity src = info != null ? info.entity : null;
                if (src == null) src = __instance.GetComponentInParent<Entity>();
                Entity target = __0.GetComponentInParent<Entity>();
                if (target == null || target == src) return true;
                bool srcDead = src != null && src.GetComponent<Revenant>() != null, targetDead = target.GetComponent<Revenant>() != null;
                if (srcDead)
                {
                    if (targetDead || !(target is Enemy)) { __result = false; return false; }
                    if (info != null && info.targetNames != null && !info.targetNames.Contains("EnemyHurtBox"))
                    {
                        List<string> l = new List<string>(info.targetNames); l.Add("EnemyHurtBox"); l.Add("EnemyFloorContact");
                        info.targetNames = l;
                    }
                    // v2.4.63: an enemy-category hit shows no damage numbers; a Revenant's does, so its blows read as yours
                    if (info != null) { info.showDamageNumber = true; info.showDamageEffect = true; }
                    if (hitLogs < 3) { hitLogs++; Necro.Verify("blow " + src.name + " -> " + target.name + " (" + (info != null ? info.skillCategory + "/" + info.skillID + ", " + info.damage + " dmg" : "no info") + ")", target as Enemy); }
                    return true;
                }
                if (targetDead)
                {
                    bool yours = src is Player || (src != null && !(src is Enemy)) || (info != null && info.skillCategory != null && info.skillCategory.StartsWith("Player"));
                    if (yours) { __result = false; return false; }
                }
            }
            catch (Exception) { }
            return true;
        }
        static int hitLogs;
    }

    // Every enemy death (the game's dead state), for Doom's resolution and the corpse record.
    [HarmonyPatch(typeof(Enemy.EnemyDeadState), "OnEnter")]
    static class NecroDeathPatch
    {
        static void Postfix(object __instance)
        {
            try
            {
                Enemy e = Traverse.Create(__instance).Field("parent").GetValue() as Enemy;
                if (e != null) { NecroStage.OnDeath(e); Necro.OnDeath(e); } // v2.4.69: the Ossuary's dead may come back
            }
            catch (Exception) { }
        }
    }
}

namespace WolHybridBosses
{
    // v2.4.60: necromancy's own page in Tomi's and Tomix's books (a skull), opened by the Necromancer. Registered like
    // Alchemy's (LegendAPI element), drawn by AlchemyPage / AlchemyBook beside it.
    internal static class NecroElement
    {
        internal static ElementType? Value;
        internal static bool Open { get { return Value.HasValue && AlchemyElement.PageReady && Necro.Open; } }
        internal static bool Is(ElementType el) { return Value.HasValue && el == Value.Value; }

        internal static void Register()
        {
            if (Value.HasValue) return;
            try { Value = RegisterWithLegendApi(); Plugin.Log.LogInfo("ARCANA Necromancy element registered (" + (int)Value.Value + ")" + (Necro.Open ? ", page open" : ", page closed until the Necromancer falls")); }
            catch (System.Exception ex) { Value = null; Plugin.Log.LogWarning("ARCANA Necromancy element not registered: " + ex.Message); }
        }

        // Only compiled when LegendAPI is loaded (callers check MantleRobe.LegendApiPresent first).
        static ElementType RegisterWithLegendApi()
        {
            LegendAPI.ElementInfo info = new LegendAPI.ElementInfo { name = "Necromancy", color = new Color(0.48f, 0.88f, 0.62f), weakTo = new System.Collections.Generic.List<ElementType>(), isSubElement = false, impactAudioID = "MageFireballRelease" };
            return LegendAPI.Elements.Register(info);
        }

        internal static void SetIcon()
        {
            if (!Value.HasValue) return;
            try
            {
                Sprite s = AlchemyBook.PageIcon(Value.Value);
                if (s == null) { Sprite[] sk = NecroArt.SkullMarks(); s = sk != null && sk.Length > 0 ? sk[0] : null; }
                if (s == null) return;
                System.Collections.IDictionary dict = HarmonyLib.Traverse.Create(typeof(LegendAPI.Elements)).Field("eleDict").GetValue() as System.Collections.IDictionary;
                if (dict == null || !dict.Contains(Value.Value)) return;
                object entry = dict[Value.Value];
                HarmonyLib.Traverse t = HarmonyLib.Traverse.Create(entry);
                t.Field("icon").SetValue(s); t.Field("iconInk").SetValue(s);
                dict[Value.Value] = entry;
            }
            catch (System.Exception ex) { Plugin.Log.LogWarning("ARCANA Necromancy page icon: " + ex.Message); }
        }
    }
}

namespace WolHybridBosses
{
    // v2.4.60: the Necromancer's Robe, in the wardrobe once you've beaten the Necromancer: its violet-black robe with the
    // torn hem, the bone crown and the skull on its back (RobeArt.Necromancer, worn by PrimordialRobeWearer). Your
    // Revenants last 40% longer, and any enemy you kill has a 15% chance to rise as one, Doomed or not.
    internal static class NecroRobe
    {
        internal const string OutfitID = "AlchemicalNecromancer";
        internal const string Name = "Necromancer's Robe";
        internal const float RevenantTime = 1.4f, RiseChance = 0.15f;
        internal static bool Unlocked { get { return Necro.Open; } }
        internal static bool Worn { get; private set; }

        internal static void TryRegister()
        {
            if (!MantleRobe.LegendApiPresent) return;
            try { Register(); Plugin.Log.LogInfo("ROBES registered " + Name); }
            catch (System.Exception ex) { Plugin.Log.LogWarning("ROBES: " + Name + " not registered: " + ex.Message); }
        }

        static void Register()
        {
            System.Collections.Generic.List<OutfitModStat> mods = new System.Collections.Generic.List<OutfitModStat> { new OutfitModStat(LegendAPI.Outfits.CustomModType, 0f, 0f, 0f, false) };
            LegendAPI.Outfits.Register(new LegendAPI.OutfitInfo
            {
                outfit = new Outfit(OutfitID, 0, mods, false, false),
                name = Name,
                unlockCondition = () => Unlocked,
                customMod = (player, on, outfitChange, stat) => { Worn = on; Plugin.Log.LogInfo("ROBES " + Name + (on ? " worn" : " taken off")); },
                customDesc = (showNumbers, stat) => RobeText.Lines(showNumbers, RobeText.Up("Revenant Duration", RevenantTime), RobeText.UpBy("Kills Rise", Mathf.RoundToInt(RiseChance * 100f) + "%")),
            });
        }
    }
}

namespace WolHybridBosses
{
    // v2.4.60: rotting at Tomix: in a run, sacrificing a necromancy arcana rots the kept one for the rest of the run, the
    // way an Alchemy arcana gilds one. Its hits leave Doom (so what it kills rises), and its art and icon turn a sickly
    // rotten green (the "Rot" ramp).
    internal static class NecroInfusion
    {
        static readonly System.Collections.Generic.HashSet<string> rotted = new System.Collections.Generic.HashSet<string>();
        internal static bool Any { get { return rotted.Count > 0; } }
        internal static bool Has(string skillID) { return skillID != null && rotted.Contains(skillID); }
        internal static void Rot(string skillID) { if (skillID != null && rotted.Add(skillID)) ExpansionProgress.Count("necro.rots"); }
        internal static void Clear() { if (rotted.Count > 0) { rotted.Clear(); Plugin.Log.LogInfo("INFUSION rot cleared (new run)"); } }
    }

    // A rotted arcana's icon (everywhere the game shows it), on the Rot ramp.
    [HarmonyLib.HarmonyPatch(typeof(IconManager), "GetSkillIcon")]
    static class NecroRotIconPatch
    {
        [HarmonyLib.HarmonyPriority(HarmonyLib.Priority.Last)]
        static void Postfix(string __0, ref Sprite __result)
        {
            if (__result == null || !NecroInfusion.Any || !NecroInfusion.Has(__0)) return;
            Sprite twin = RecolorEngine.Twin(__result, "Rot");
            if (twin != null) __result = twin;
        }
    }

    // A rotted arcana's attacks, recoloured rotten green (after any infusion's colours).
    [HarmonyLib.HarmonyPatch(typeof(Attack), "SetAttackInfo", new System.Type[] { typeof(string), typeof(string), typeof(int), typeof(bool) })]
    static class NecroRotAttackPatch
    {
        [HarmonyLib.HarmonyPriority(HarmonyLib.Priority.Last)]
        static void Postfix(Attack __instance, string __0, string __1)
        {
            if (!NecroInfusion.Any || __instance == null || __0 != "Player" || !NecroInfusion.Has(__1)) return;
            try { CouncilCorruption.PreviewRecolor(__instance, "Rot"); } catch (System.Exception) { }
        }
    }
}

namespace WolHybridBosses
{
    // v2.4.60: a soul left where an enemy died (while you hold Corpse Bloom or Raise Dead): a green flame bobbing over
    // the spot, guttering out after 20s; bursting or rising uses it up.
    internal class SoulWisp : MonoBehaviour
    {
        SpriteRenderer sr; Vector2 home; float born, seed; bool going;
        internal static SoulWisp Make(Vector2 at, bool big)
        {
            Sprite[] w = NecroArt.Wisps();
            SpriteRenderer r = TransmuteArt.Renderer("Soul", w[0], at + new Vector2(0f, 0.8f));
            if (r == null) return null;
            r.transform.localScale = new Vector3(big ? 1.6f : 1.1f, big ? 1.6f : 1.1f, 1f);
            UnityEngine.Object.Destroy(r.gameObject, 22f);
            SoulWisp s = r.gameObject.AddComponent<SoulWisp>();
            s.sr = r; s.home = at; s.born = Time.time; s.seed = UnityEngine.Random.value * 10f;
            AlchemyArt.Motes(at + new Vector2(0f, 0.6f), 5, Necro.Ecto, 0.3f, 1f);
            return s;
        }
        void Update()
        {
            if (sr == null || going) return;
            Sprite[] w = NecroArt.Wisps();
            sr.sprite = w[(int)((Time.time + seed) / 0.1f) % w.Length];
            sr.transform.position = AlchemyArt.SnapTo(home + new Vector2(0.15f * Mathf.Sin(Time.time * 1.7f + seed), 0.8f + 0.18f * Mathf.Sin(Time.time * 2.6f + seed)));
            TransmuteArt.Sort(sr, home); sr.sortingOrder += 5;
            float age = Time.time - born;
            if (age > 17f) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((20f - age) / 3f));
            if (UnityEngine.Random.value < 0.03f) AlchemyArt.Motes(sr.transform.position, 1, Necro.Ecto, 0.1f, 0.5f);
        }
        internal void Pop() { if (going) return; going = true; GildedFx.Sparks(transform.position, 0, Necro.Green, 0.9f); AlchemyArt.Motes(transform.position, 6, Necro.Ecto, 0.3f, 1.2f); Destroy(gameObject); }
        internal void Fade() { if (going) return; going = true; Destroy(gameObject); }
    }
}
