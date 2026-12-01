using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.8 / v2.4.9: a Council Master on your side, performing its own attacks (its real boss prefab and states).
    //   Echo (visible): the Master appears beside you, pale, and performs its signature attack (and a second one as your
    //     signature). Council arcana (hidden): the Master is invisible and glued to you, so the attack comes from you.
    // Making its code fight for you:
    //   - while its own code runs (its Update / FixedUpdate / LateUpdate), GameController.players and .enemies are
    //     swapped, so everything it aims at "the player" aims at the nearest enemy instead;
    //   - every attack info it sets (they load under its boss skill category, from its pools) is re-owned as yours: your
    //     targets, your ownership, 60% of its damage; and nothing of its can hurt you;
    //   - no ultimates (they move the boss across the arena and the camera with it); objects it leaves (the Wind
    //     Master's vortex) go when it does.
    internal class FriendlyCouncil : MonoBehaviour
    {
        public Player Owner;
        public string Master, SkillID;
        public bool Hidden;
        public readonly HashSet<string> Allowed = new HashSet<string>(); // v2.4.12: the states it may enter
        public bool Done;                                                // it tried to go elsewhere: its turn is over
        public readonly HashSet<string> Transit = new HashSet<string>(); // v2.4.17: a step on the way into an allowed attack (Thunder Drum's dash)
        public bool Retired;
        public float Share = 0.5f;                                       // v2.4.19: its share of the Master's damage
        public bool ShowPartner;                                         // v2.4.18: its partner stays visible (Thunder Drum: she is the drum)
        public string Mode;                                              // v2.4.20: the cast's mode ("Big:1.9", "Blast", "Split", "MegaBomb", "Volley", "Orbs", "Ascend")
        public float Big = 1f;                                           // v2.4.20: what it spawns is this much bigger
        public readonly List<Transform> Keep = new List<Transform>();    // v2.4.20: pieces kept visible while it's hidden (Sura's monster)
        public GameObject Monster;                                       // v2.4.21: Sura's chaos monster over you (Ascension; unused since 2.4.28)
        public bool ShowBody;                                            // v2.4.28: a cast that shows the Master as a ghost (Sura's Ascension)
        public int Thrown;                                               // v2.4.21: bombs thrown this cast (the giant Poison Bomb is one)
        public GameObject FirstBomb;                                     // v2.4.25: the giant Poison Bomb (any other is removed)
        Boss boss;

        // v2.4.12: hidden every frame after the animator has run (an animation can turn its sprites back on).
        void Update()
        {
            CouncilEcho.DrainMarks(); // v2.4.26
            // v2.4.31: never one of the game's bosses: the camera centres on the players AND every boss (GameController.bosses),
            // so it followed Zeal around (and dragged it with Shu before).
            try { if (GameController.bosses != null && GameController.bosses.Contains(gameObject)) GameController.bosses.Remove(gameObject); } catch (Exception) { }
        }

        void LateUpdate()
        {
            CouncilEcho.DrainMarks();
            if (!Hidden) return;
            if (boss == null) boss = GetComponent<Boss>();
            if (boss == null) return;
            CouncilEcho.HideBody(boss);
            if (Owner != null && !Retired) transform.position = Owner.transform.position + (ShowBody ? CouncilEcho.BodyOffset : Vector3.zero);
        }

        // v2.4.14: none of its colliders (or its Lightning partner's) ever collide with yours, so nothing of its body
        // can shove, carry or launch you; walls still stop it.
        void FixedUpdate()
        {
            if (Owner == null) return;
            if (boss == null) boss = GetComponent<Boss>();
            try
            {
                Collider2D[] mine = Owner.GetComponentsInChildren<Collider2D>();
                IgnoreAll(GetComponentsInChildren<Collider2D>(), mine);
                Component partner = boss != null ? CouncilEcho.Partner(boss) : null;
                if (partner != null) IgnoreAll(partner.GetComponentsInChildren<Collider2D>(), mine);
                // v2.4.30: Sura's chaos spirit around you dragged you down: its animation turns its collider back on.
                if (Monster != null)
                {
                    foreach (Collider2D c in Monster.GetComponentsInChildren<Collider2D>(true)) if (c != null) { if (c.enabled && c.gameObject.activeInHierarchy) foreach (Collider2D m in mine) if (m != null && m.enabled) Physics2D.IgnoreCollision(c, m, true); c.enabled = false; }
                    foreach (Rigidbody2D rb in Monster.GetComponentsInChildren<Rigidbody2D>(true)) if (rb != null) { rb.velocity = Vector2.zero; rb.isKinematic = true; }
                }
                if (Hidden) foreach (Rigidbody2D rb in GetComponentsInChildren<Rigidbody2D>()) if (rb != null) rb.velocity = Vector2.zero;
            }
            catch (Exception) { }
        }

        static void IgnoreAll(Collider2D[] theirs, Collider2D[] mine)
        {
            foreach (Collider2D a in theirs)
            {
                if (a == null || !a.enabled || !a.gameObject.activeInHierarchy) continue;
                foreach (Collider2D c in mine)
                    if (c != null && c.enabled && c.gameObject.activeInHierarchy) Physics2D.IgnoreCollision(a, c, true);
            }
        }
    }

    // Echo (the visible Master, which moves itself): Normal / Signature. Cast (from you, the Master hidden on you):
    // v2.4.10 attacks where the Master stays put (Cast / CastSig), named after what they are, with their card art.
    internal sealed class CouncilAttack { public string Master, Normal, Signature, NormalName, SignatureName, Cast, CastSig, CastName, CastSigName, Card; }

    internal static class CouncilEcho
    {
        internal static readonly CouncilAttack[] Attacks =
        {
            new CouncilAttack { Master = "FireBoss", Normal = "DragonLine", NormalName = "Dragon Line", Signature = "FireBarrage", SignatureName = "Fire Barrage", Cast = "DragonLine", CastName = "Dragon Line", CastSig = "DragonLine", CastSigName = "longer Dragon Line with twice the fire arcs", Card = "ShootFireArc" }, // v2.4.11: ported (CouncilPorts)
            // v2.4.19: the Ice arcana is Freiya's ice greatsword (Aqua Beam stays in her Echo).
            new CouncilAttack { Master = "IceBoss", Normal = "AquaBeam", NormalName = "Aqua Beam", Signature = "WaterBomb", SignatureName = "Water Bomb", Cast = "IceSword", CastName = "Ice Greatsword", CastSig = "IceSword,IceSword", CastSigName = "two greatsword slashes", Card = "SummonIceSword" },
            new CouncilAttack { Master = "EarthBoss", Normal = "LeapAttack", NormalName = "Leap Attack", Signature = "EarthPillar", SignatureName = "Earth Pillar", Cast = "EarthPillar", CastName = "Earth Pillar", CastSig = "EarthClap", CastSigName = "Earth Clap", Card = "UseEarthDrill" },
            new CouncilAttack { Master = "AirBoss", Normal = "GaleBlast", NormalName = "Gale Blast", Signature = "WindArrowBall", SignatureName = "Wind Arrows", Cast = "GaleBlast", CastName = "Gale Blast", CastSig = "GaleBlast,GaleBlast", CastSigName = "two Gale Blasts", Card = "UseVortexWave" }, // v2.4.19: Wind Arrows is its own arcana
            new CouncilAttack { Master = "LightningBoss", Normal = "SkyJavelin", NormalName = "Sky Javelin", Signature = "ShockNet", SignatureName = "Shock Net", Cast = "ShockNet", CastName = "Shock Net", CastSig = "ThunderDrum", CastSigName = "Thunder Drum", Card = "SummonLightningStorm" },
            // v2.4.19: Sura (her final-room prefab): her Chaos ultimates.
            new CouncilAttack { Master = "FinalBoss", Normal = "FinalBossChaosBeam", NormalName = "Chaos Beam", Signature = "FinalBossChaosBall", SignatureName = "Chaos Ball", Cast = "FinalBossChaosWave", CastName = "Chaos Wave", CastSig = "FinalBossChaosWave,FinalBossChaosBall", CastSigName = "Chaos Wave, then her Chaos Ball", Card = "UseChaosEraser" },
        };
        internal static CouncilAttack For(string master) { foreach (CouncilAttack a in Attacks) if (a.Master == master) return a; return null; }

        // v2.4.19: toned down: a cast deals half the Master's damage, an Echo (several attacks) 40%.
        const float CastShare = 0.5f, EchoShare = 0.4f;

        internal static string[] Steps(string s) { return string.IsNullOrEmpty(s) ? new string[0] : s.Split(','); }
        static readonly List<FriendlyCouncil> active = new List<FriendlyCouncil>();

        internal static bool AnyActive { get { active.RemoveAll(f => f == null); return active.Count > 0; } }
        internal static readonly Dictionary<int, FriendlyCouncil> fsms = new Dictionary<int, FriendlyCouncil>(); // boss object id
        internal static readonly HashSet<string> refusedLog = new HashSet<string>();
        internal static readonly HashSet<string> enteredLog = new HashSet<string>(); // v2.4.16: diagnosis
        internal static readonly HashSet<string> hitLog = new HashSet<string>();     // v2.4.28: diagnosis
        internal static bool InFriendlyCode { get { return depth > 0; } }

        // The Echo: the whole Master fighting beside you for a while. v2.4.11: three of its attacks in a row (four or
        // five as your signature), so it's a summon, not a single spell.
        internal static void Echo(string master, Player p, bool signature)
        {
            CouncilAttack a = For(master);
            if (p == null || a == null) return;
            List<string> list = new List<string>();
            List<string> pool = new List<string>();
            foreach (string e in signature ? new[] { a.Normal, a.Signature, a.Cast, a.CastSig, a.Normal } : new[] { a.Normal, a.Signature, a.Cast }) pool.AddRange(Steps(e));
            foreach (string s in pool)
                if (!string.IsNullOrEmpty(s) && (list.Count == 0 || list[list.Count - 1] != s) && (signature || !list.Contains(s))) list.Add(s);
            p.StartCoroutine(Run(master, p, list.ToArray(), false, "AlchemicalGhost" + master));
        }

        // A Council arcana: the Master, hidden, glued to you. Its attack (its second one as your signature).
        internal static void Cast(string master, Player p, bool signature, string skillID)
        {
            CouncilAttack a = For(master);
            if (p == null || a == null) return;
            Cast(master, p, signature ? a.CastSig : a.Cast, skillID);
        }

        // v2.4.19: any of the Master's attacks, in order ("IceSword,IceSword"), hidden on you.
        internal static void Cast(string master, Player p, string steps, string skillID) { Cast(master, p, steps, skillID, null); }

        // v2.4.20: with a mode (a signature that changes the attack instead of repeating it: repeating meant a second
        // full wind-up, the delay you felt).
        internal static void Cast(string master, Player p, string steps, string skillID, string mode)
        {
            string[] list = Steps(steps);
            if (p == null || list.Length == 0) return;
            p.StartCoroutine(Run(master, p, list, true, skillID, mode));
        }

        static IEnumerator Run(string master, Player p, string[] wanted, bool hidden, string skillID) { return Run(master, p, wanted, hidden, skillID, null); }

        static IEnumerator Run(string master, Player p, string[] wanted, bool hidden, string skillID, string mode)
        {
            Vector2 target = AlchemicalArcana.Aim(p, 10f);
            Vector2 at = hidden ? (Vector2)p.transform.position : (Vector2)p.transform.position + ((target - (Vector2)p.transform.position).normalized * -1.5f) + new Vector2(0f, 0.5f);
            if (!hidden) try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
            Boss b = null; FriendlyCouncil fc = null;
            try
            {
                Prewarm(); // v2.4.27: the template exists before any of its code runs
                GameObject prefab = ChaosBundle.Get(CouncilSpecials.PrefabPath(master));
                Breadcrumb.Note(master + " spawning" + (hidden ? " (cast)" : " (echo)"));
                if (prefab != null)
                {
                    GameObject go = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
                    Breadcrumb.Note(master + " instantiated");
                    b = go.GetComponent<Boss>();
                    if (b != null)
                    {
                        fc = go.AddComponent<FriendlyCouncil>(); fc.Owner = p; fc.Master = master; fc.Hidden = hidden; fc.SkillID = skillID; fc.Share = hidden ? CastShare : EchoShare;
                        // v2.4.21: a cast hides the Lightning twins' partner too (only the Echo shows them).
                        SetMode(fc, mode);
                        fsms[go.GetInstanceID()] = fc;
                        go.AddComponent<BossEventEnemy>();
                        active.Add(fc);
                        if (hidden) HideBody(b);
                    }
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ECHO could not summon " + master + ": " + ex.Message); }
            if (b == null) yield break;
            if (!hidden) ArcanosBridge.Fx("Teletransporte", at);
            Breadcrumb.Note(master + " set up");
            yield return null; // its Start (health, bar, FSM)
            Breadcrumb.Note(master + " frame 1");
            yield return null;
            Breadcrumb.Note(master + " frame 2");
            if (b == null) yield break;
            MakeFriendly(b);
            Breadcrumb.Note(master + " friendly");
            try { b.ExitIntro(); } catch (Exception) { }
            Breadcrumb.Note(master + " intro over");
            if (fc.Mode == "Ascend") Barrier(b, fc); // v2.4.29: her giant chaos spirit around you
            foreach (string w in wanted) { string s = Find(b, w); if (s != null) fc.Allowed.Add(s); }
            foreach (string w in wanted)
            {
                if (b == null || p == null) break;
                fc.Done = false;
                string state = Find(b, w);
                if (state == null) { Plugin.Log.LogWarning("ECHO " + master + ": no state like " + w); continue; }
                // v2.4.14: the attack's OnEnter (where most of them pick their target spot) runs with the target lists
                // swapped too; called from here it ran unswapped and aimed at you.
                if (!hidden) Close(b, p); // v2.4.31: blinks next to its target instead of walking there
                Breadcrumb.Note(master + " starting " + state);
                CouncilEcho.SwapIn(fc);
                try { b.fsm.ChangeState(state, true); }
                catch (Exception ex) { Plugin.Log.LogWarning("ECHO " + master + " " + state + ": " + ex.Message); continue; }
                finally { CouncilEcho.SwapOut(); }
                Breadcrumb.Note(master + " started " + state);
                if (!hidden && b.anim != null && Mathf.Approximately(b.anim.speed, 1f)) b.anim.speed = 1.3f; // v2.4.31: a quicker Echo
                Rooted(b, hidden); // v2.4.15: a visible Echo attacks from 8 units instead of running all the way
                Tweak(b, fc);
                if (!hidden) yield return null; // v2.4.11: a breath between its attacks
                Plugin.Log.LogInfo("ECHO " + master + " performs " + state + (hidden ? " (from you)" : ""));
                float start = Time.time;
                int frames = 0;
                while (b != null && Time.time - start < (hidden ? 6f : 3.2f)) // v2.4.31: an Echo's attack gets 3.2s at most
                {
                    if (frames++ < 3) Breadcrumb.Note(master + " attack frame " + frames);
                    if (hidden) { HideBody(b); Rooted(b); if (p != null) b.transform.position = p.transform.position + (fc.ShowBody ? BodyOffset : Vector3.zero); if (fc.ShowPartner) Ghostly(b, true); if (fc.ShowBody) Ghostly(b); } else Ghostly(b);
                    CouncilSpawnWatch.Tick(b, fc); // v2.4.25: its bombs and fireballs, marked as its own (no method patches)
                    string cur = b.fsm != null ? b.fsm.currentStateName ?? "" : "";
                    if ((cur != state && !fc.Transit.Contains(cur)) || fc.Done) break; // v2.4.10: gone the moment its attack ends (it chained more attacks before)
                    // v2.4.14: an Echo that strays far from you (a dash or chase toward a far target) ends its turn.
                    if (!hidden && p != null && Vector2.Distance(b.transform.position, p.transform.position) > 22f) { Plugin.Log.LogInfo("ECHO " + master + " strayed too far; it leaves"); break; }
                    yield return null;
                }
            }
            Vanish(b);
        }

        static string Find(Boss b, string want)
        {
            IDictionary states = null;
            try { states = Traverse.Create(b.fsm).Field("states").GetValue() as IDictionary; } catch (Exception) { }
            if (states == null) return null;
            foreach (object k in states.Keys) { string n = k as string; if (n != null && n.IndexOf(want, StringComparison.OrdinalIgnoreCase) >= 0) return n; }
            List<string> all = new List<string>(); foreach (object k in states.Keys) all.Add(k as string);
            Plugin.Log.LogInfo("ECHO states: " + string.Join(", ", all.ToArray()));
            return null;
        }

        // v2.4.14: a hidden Master (glued to you) never chases: Gale Blast ran after its target forever, re-glued every
        // frame, and never fired. Its chase radius becomes huge, so it counts as already there and attacks at once.
        static void Rooted(Boss b, bool hidden = true)
        {
            try
            {
                IDictionary states = Traverse.Create(b.fsm).Field("states").GetValue() as IDictionary;
                string cur = b.fsm.currentStateName;
                object st = states != null && cur != null && states.Contains(cur) ? states[cur] : null;
                if (st == null) return;
                Traverse t = Traverse.Create(st);
                if (t.Field("chaseRadius").FieldExists()) t.Field("chaseRadius").SetValue(999f); // v2.4.31: an Echo doesn't walk up either (it blinks close first: Close)
                // v2.4.21: no lunge when hidden (the greatsword lunged it toward the target while it was glued back to you
                // every frame: the sword snapped back and forth, a jerk on screen). Both ends of the lunge are where you are.
                if (hidden && t.Field("startLocation").FieldExists() && t.Field("targetLocation").FieldExists())
                {
                    FriendlyCouncil fc = b.GetComponent<FriendlyCouncil>();
                    if (fc != null && fc.Owner != null) { Vector2 at = fc.Owner.transform.position; t.Field("startLocation").SetValue(at); t.Field("targetLocation").SetValue(at); }
                }
            }
            catch (Exception) { }
        }

        // v2.4.20: a cast's mode.
        // v2.4.28: where a shown body floats while it casts from you: just behind and above.
        internal static readonly Vector3 BodyOffset = new Vector3(0f, 1.1f, 0f);

        static void SetMode(FriendlyCouncil fc, string mode)
        {
            fc.Mode = mode;
            if (mode == null) return;
            if (mode.StartsWith("Big:")) { float f; if (float.TryParse(mode.Substring(4), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) fc.Big = f; }
            else if (mode == "Blast") fc.Big = 1.5f;
            else if (mode == "MegaBomb") fc.Big = 2.3f;
            else if (mode == "Split") fc.Big = 1.25f;
        }

        // v2.4.31: an Echo blinks to about 3 units from the nearest enemy (within 16 of you) when it's more than 5 away,
        // so it attacks at once instead of walking or chasing there.
        static void Close(Boss b, Player p)
        {
            try
            {
                if (b == null || p == null || GameController.enemies == null) return;
                Enemy best = null; float bd = 16f * 16f;
                foreach (GameObject go in GameController.enemies)
                {
                    if (go == null || !go.activeInHierarchy) continue;
                    Enemy e = go.GetComponent<Enemy>();
                    if (e == null || e.GetComponent<FriendlyCouncil>() != null || e.health == null || e.health.CurrentHealthValue <= 0) continue;
                    float d = ((Vector2)(e.transform.position - p.transform.position)).sqrMagnitude;
                    if (d < bd) { bd = d; best = e; }
                }
                if (best == null) return;
                Vector2 target = best.transform.position, me = b.transform.position;
                if (Vector2.Distance(me, target) <= 5f) return;
                Vector2 dir = me - target;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                Vector2 spot = target + dir.normalized * 3f;
                try { spot = Entity.GetAvailableNearbyLocation(spot, false, false); } catch (Exception) { }
                ArcanosBridge.Fx("Teletransporte", me);
                b.transform.position = spot;
                ArcanosBridge.Fx("Teletransporte", spot);
            }
            catch (Exception) { }
        }

        // v2.4.29: Sura's giant chaos spirit (the ChaosBarrier of her Chaos Shield: a huge hooded figure with her inside),
        // around you. It stays up while the health it's given has a shield: the hidden Sura's own (she can't be hurt).
        static void Barrier(Boss b, FriendlyCouncil fc)
        {
            try
            {
                FinalBoss fb = b as FinalBoss;
                GameObject prefab = ChaosBarrier.Prefab;
                if (fb == null || prefab == null || fc.Owner == null || b.health == null) { Plugin.Log.LogWarning("ECHO Sura: no chaos spirit"); return; }
                b.health.CurrentShieldValue = 99999;
                ChaosBarrier cb = Globals.ChaosInst<ChaosBarrier>(prefab, null, (Vector3?)fc.Owner.transform.position, null);
                if (cb == null) return;
                cb.Initialize(fc.Owner.transform, b.health, fb);
                foreach (Collider2D c in cb.GetComponentsInChildren<Collider2D>(true)) if (c != null) c.enabled = false; // a sight, not a target
                fc.Monster = cb.gameObject;
                Plugin.Log.LogInfo("ECHO Sura's chaos spirit rises around you");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ECHO Sura spirit: " + ex.Message); }
        }

        // v2.4.20: the attack's own numbers, set once it has started: twice the Shock Net orbs; one Poison Bomb, not a
        // scatter (it's the huge one).
        static void Tweak(Boss b, FriendlyCouncil fc)
        {
            if (fc.Mode == null) return;
            try
            {
                IDictionary states = Traverse.Create(b.fsm).Field("states").GetValue() as IDictionary;
                string cur = b.fsm.currentStateName;
                object st = states != null && cur != null && states.Contains(cur) ? states[cur] : null;
                if (st == null) return;
                Traverse t = Traverse.Create(st);
                if (fc.Mode == "Orbs" && t.Field("orbCount").FieldExists()) t.Field("orbCount").SetValue(t.Field("orbCount").GetValue<int>() * 2);
                if (fc.Mode == "MegaBomb" && t.Field("maxSpawnCount").FieldExists()) t.Field("maxSpawnCount").SetValue(1);
            }
            catch (Exception) { }
        }

        // v2.4.20: a signature's bigger attack: the object it spawned (its projectile, bomb, wave or sword), scaled once,
        // set back when it's put away (pooled objects are reused).
        static void ScaleUp(Attack atk, FriendlyCouncil fc)
        {
            Component root = (Component)atk.GetComponentInParent<Projectile>() ?? (Component)atk.GetComponentInParent<ThrownItem>() ?? (Component)atk.GetComponentInParent<Wave>() ?? (Component)atk.GetComponentInParent<IceSword>()
                ?? (Component)atk.GetComponentInParent<ShockBurstOrb>() ?? (Component)atk.GetComponentInParent<ShockBox>() ?? (Component)atk.GetComponentInParent<LightningChain>() ?? atk;
            Mark(root, fc);
        }

        // v2.4.21: also called straight from the attack's own spawn methods (CouncilSignatures), which is surer than
        // waiting for its attack info.
        internal static void Mark(Component root, FriendlyCouncil fc)
        {
            if (root == null || fc == null || root.GetComponent<Entity>() != null || root.GetComponent<SigScaled>() != null) return;
            SigScaled s = root.gameObject.AddComponent<SigScaled>();
            s.Original = root.transform.localScale; s.Owner = fc.Owner; s.SkillID = fc.SkillID; s.Mode = fc.Mode;
            root.transform.localScale = root.transform.localScale * fc.Big;
            if (fc.Mode == "MegaBomb") { Traverse ar = Traverse.Create(root).Field("attackRadius"); if (ar.FieldExists()) ar.SetValue(ar.GetValue<float>() * fc.Big); }
        }

        static void MakeFriendly(Boss b)
        {
            try
            {
                if (b.health != null) { b.health.invulnerable = true; b.health.showDamageNumbers = false; }
                if (b.healthBar != null) UnityEngine.Object.Destroy(b.healthBar.gameObject);
                GameController.enemies.Remove(b.gameObject);
                try { if (GameController.bosses != null) GameController.bosses.Remove(b.gameObject); } catch (Exception) { } // v2.4.31: not followed by the camera
                // v2.4.12: its own target list is a reference it keeps (to the players): point it at the enemies. (2.4.9
                // dropped this, and every Master aimed at you.)
                try { Traverse.Create(b).Property("targetGroup").SetValue(GameController.enemies); } catch (Exception) { }
                try { Traverse.Create(b).Field("targetGroup").SetValue(GameController.enemies); } catch (Exception) { }
                try { Traverse.Create(b).Property("currentGroup").SetValue(GameController.allies); } catch (Exception) { }
                b.onlyTargetPlayers = false;
                // v2.4.14: its body never touches you (FriendlyCouncil ignores every collider pair with yours, each
                // physics step, since the Lightning Master turns its colliders back on mid-attack). A visible Echo
                // keeps its walls (2.4.13 made it non-solid and kinematic: it slid off the map); only the hidden one,
                // glued on you, loses its body.
                bool hidden = b.GetComponent<FriendlyCouncil>() != null && b.GetComponent<FriendlyCouncil>().Hidden;
                foreach (Collider2D c in b.GetComponentsInChildren<Collider2D>(true))
                {
                    if (c == null || c.GetComponentInParent<Attack>() != null) continue;
                    if (c.name.IndexOf("Hurt", StringComparison.OrdinalIgnoreCase) >= 0 || (hidden && !c.isTrigger)) c.enabled = false;
                }
                if (hidden) foreach (Rigidbody2D rb in b.GetComponentsInChildren<Rigidbody2D>(true)) if (rb != null) { rb.velocity = Vector2.zero; rb.isKinematic = true; }
                b.transform.localScale = b.transform.localScale * 0.85f;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ECHO friendly setup: " + ex.Message); }
        }

        // v2.4.10: every sprite of the Master that isn't part of an attack (its body, cape, shadow, accessories).
        // v2.4.18: every renderer, not just sprites (the Wind Master's hair and wind are particles), and its particles
        // stop emitting. Its attacks stay visible; so does its Lightning partner while she is the drum (Thunder Drum).
        internal static void HideBody(Boss b)
        {
            if (b == null) return;
            FriendlyCouncil fc = b.GetComponent<FriendlyCouncil>();
            if (fc != null && fc.ShowBody && !fc.Retired) return; // v2.4.28: Ascension: Sura stays seen (as a ghost)
            Component partner = fc != null && fc.ShowPartner && !fc.Retired ? Partner(b) : null;
            List<Transform> keep = new List<Transform>();
            if (partner != null) keep.Add(partner.transform);
            if (fc != null && !fc.Retired) keep.AddRange(fc.Keep); // v2.4.20: Sura's monster
            foreach (Component piece in Pieces(b)) HideTree(piece.gameObject, null);
            HideTree(b.gameObject, keep);
        }

        static bool Kept(Transform t, List<Transform> keep)
        {
            if (keep == null) return false;
            foreach (Transform k in keep) if (k != null && t.IsChildOf(k)) return true;
            return false;
        }

        static void HideTree(GameObject root, List<Transform> keep)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled) continue;
                if (Kept(r.transform, keep)) continue;
                if (r.GetComponentInParent<Attack>() != null || r.GetComponentInParent<Projectile>() != null) continue;
                r.enabled = false;
            }
            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps == null || !ps.isPlaying) continue;
                if (Kept(ps.transform, keep)) continue;
                if (ps.GetComponentInParent<Attack>() != null || ps.GetComponentInParent<Projectile>() != null) continue;
                ps.Stop(true);
            }
        }

        // v2.4.19: an Echo is a ghost, not the Master: every body sprite (its partner and detached pieces too) pale
        // blue-white, about half see-through, with a slow flicker. Its attacks keep their own colours.
        static void Ghostly(Boss b) { Ghostly(b, false); }

        // partnerOnly: a hidden cast whose partner shows (the Lightning twins' drum and chain): only she is drawn, as a ghost.
        static void Ghostly(Boss b, bool partnerOnly)
        {
            // v2.4.30: less see-through (about 75%), and no outline (the boss sprite's border).
            float a = 0.74f + 0.06f * Mathf.Sin(Time.time * 6f) + 0.02f * Mathf.Sin(Time.time * 23f);
            Color ghost = new Color(0.78f, 0.92f, 1f, a);
            List<Component> roots = new List<Component>();
            if (!partnerOnly) roots.Add(b);
            Component partner = Partner(b);
            if (partner != null) roots.Add(partner);
            if (!partnerOnly) roots.AddRange(Pieces(b));
            foreach (Component root in roots)
                foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (sr == null || sr.GetComponentInParent<Attack>() != null || sr.GetComponentInParent<Projectile>() != null) continue;
                    sr.color = ghost;
                    try
                    {
                        Material mat = sr.material;
                        if (mat.HasProperty("_Color")) mat.SetColor("_Color", ghost);
                        if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", Color.clear);
                        if (mat.HasProperty("_OutlineColor2")) mat.SetColor("_OutlineColor2", Color.clear);
                        if (mat.HasProperty("_OutlineSize")) mat.SetFloat("_OutlineSize", 0f);
                    }
                    catch (Exception) { }
                }
        }

        static void Vanish(Boss b)
        {
            if (b == null) return;
            FriendlyCouncil fc = b.GetComponent<FriendlyCouncil>();
            if (fc != null && fc.Retired) return;
            if (fc != null && !fc.Hidden) ArcanosBridge.Fx("Teletransporte", b.transform.position);
            try { GameController.enemies.Remove(b.gameObject); } catch (Exception) { }
            // v2.4.17: the pieces that follow it but aren't its children (the Wind Master's wind ball, its ready effect).
            foreach (Component piece in Pieces(b)) try { piece.gameObject.SetActive(false); UnityEngine.Object.Destroy(piece.gameObject); } catch (Exception) { }
            // v2.4.13: the Lightning twins' second Master, its orbs, the Earth Master's pillars.
            try { Component girl = Partner(b); if (girl != null) UnityEngine.Object.Destroy(girl.gameObject); } catch (Exception) { }
            try { if (!RealBoss<LightningBoss>(b)) foreach (MetalOrb o in UnityEngine.Object.FindObjectsOfType<MetalOrb>()) if (o != null) UnityEngine.Object.Destroy(o.gameObject); } catch (Exception) { }
            try { if (!RealBoss<EarthBoss>(b)) foreach (EarthPillar ep in UnityEngine.Object.FindObjectsOfType<EarthPillar>()) if (ep != null) UnityEngine.Object.Destroy(ep.gameObject, 0.3f); } catch (Exception) { }
            // What it leaves behind: the Wind Master's vortex (if no real Wind Master is fighting).
            try
            {
                bool realAir = false;
                foreach (AirBoss ab in UnityEngine.Object.FindObjectsOfType<AirBoss>()) if (ab != null && ab != b && ab.GetComponent<FriendlyCouncil>() == null) realAir = true;
                if (!realAir) foreach (AirBossVortex v in UnityEngine.Object.FindObjectsOfType<AirBossVortex>()) if (v != null) UnityEngine.Object.Destroy(v.gameObject);
            }
            catch (Exception) { }
            // v2.4.15: it lingers, invisible and inert, for a while before it goes. What it already set going (Gale
            // Blast's arrows come after a delay) is still recognised as yours; destroyed at once, those came out as
            // plain boss attacks that hit you (a charged wind arrow catches and spins you: the "vortex" pull).
            try
            {
                if (fc != null) { fc.Retired = true; fc.Hidden = true; }
                HideBody(b);
                foreach (Collider2D c in b.GetComponentsInChildren<Collider2D>(true)) if (c != null && c.GetComponentInParent<Attack>() == null) c.enabled = false;
                foreach (Rigidbody2D rb in b.GetComponentsInChildren<Rigidbody2D>(true)) if (rb != null) { rb.velocity = Vector2.zero; rb.isKinematic = true; }
                if (b.movement != null) b.movement.enabled = false;
                b.enabled = false;
            }
            catch (Exception) { }
            // v2.4.29: her chaos spirit shatters (its own Break) as she goes.
            if (fc != null && fc.Monster != null) { try { Traverse.Create(fc.Monster.GetComponent<ChaosBarrier>()).Method("BreakShield").GetValue(); } catch (Exception) { } UnityEngine.Object.Destroy(fc.Monster, 1.5f); }
            UnityEngine.Object.Destroy(b.gameObject, 8f);
        }

        static readonly string[] PieceFields = { "airBallAnim", "readyEffect" };
        static List<Component> Pieces(Boss b)
        {
            List<Component> list = new List<Component>();
            if (b == null) return list;
            foreach (string f in PieceFields)
                try { Traverse tr = Traverse.Create(b).Field(f); Component c = tr.FieldExists() ? tr.GetValue() as Component : null; if (c != null) list.Add(c); } catch (Exception) { }
            return list;
        }

        internal static Component Partner(Boss b)
        {
            LightningBoss lb = b as LightningBoss;
            if (lb == null) return null;
            try { return Traverse.Create(lb).Field("lightningGirl").GetValue() as Component; } catch (Exception) { return null; }
        }


        // A real (enemy) Master of this kind is in the scene (then its leftovers aren't ours to clear).
        internal static bool RealBoss<T>(Boss except) where T : Boss
        {
            foreach (T x in UnityEngine.Object.FindObjectsOfType<T>()) if (x != null && x != except && x.GetComponent<FriendlyCouncil>() == null) return true;
            return false;
        }

        // v2.4.20: a friendly Master of this kind whose given attacks include one of these words.
        internal static bool FriendlyAllows<T>(params string[] words) where T : Boss
        {
            foreach (FriendlyCouncil f in active)
            {
                if (f == null || f.Retired || f.GetComponent<T>() == null) continue;
                foreach (string s in f.Allowed) foreach (string w in words) if (s.Contains(w)) return true;
                // v2.4.25: not set up yet means it's appearing: those are its arena-intro pillars, cleared too.
            }
            return false;
        }

        internal static bool FriendlyOf<T>() where T : Boss
        {
            foreach (FriendlyCouncil f in active) if (f != null && f.GetComponent<T>() != null) return true;
            return false;
        }

        // ---------- its attacks are yours ----------
        static AttackInfo template;
        // v2.4.27: THE crash of 2.4.22-2.4.26. Building the template sets up a player attack, which runs ReOwn; since
        // 2.4.22 Source claims every attack set up while a summoned Master's code runs, so that ReOwn built the template
        // again, and again: endless recursion, a stack overflow (the game's "access violation"), on the first Council
        // cast of each session. Now: never re-entered, built before a Master appears (Prewarm), and ReOwn never touches
        // player attacks or runs inside itself.
        static bool building;
        internal static void Prewarm() { Template(); }
        internal static AttackInfo PlayerTemplate() { return Template(); } // v2.4.43: allied casters' attacks become yours
        static AttackInfo Template()
        {
            if (template != null || building) return template;
            building = true;
            try { Attack a = Globals.ChaosInst<Attack>(Attack.CirclePrefab, null, Vector3.zero, null); if (a != null) { template = a.SetAttackInfo("Player", "ShootFireball", 1, false); UnityEngine.Object.Destroy(a.gameObject); } }
            catch (Exception) { }
            finally { building = false; }
            return template;
        }

        static readonly HashSet<AttackInfo> owned = new HashSet<AttackInfo>();
        internal static bool Owned(AttackInfo i) { return i != null && owned.Contains(i); }

        // v2.4.22: an attack is a summoned Master's only through a real link. (Before, any attack under the enemies'
        // skill category counted, and every enemy shares that one category: while a Master was out you took no damage
        // from anything, and enemy attacks near it became yours.)
        //   1. its owner is the summoned Master;
        //   2. it was set up while the summoned Master's own code was running (its states, its partner's code);
        //   3. it sits on an object created while that code ran (FriendlyTag), or under the Master or its partner;
        //   4. its projectile names the Master (or its partner) as parent (Gale Blast's delayed arrows).
        internal static FriendlyCouncil Source(Attack atk, AttackInfo info)
        {
            if (info == null || !AnyActive) return null;
            if (info.entity != null) { FriendlyCouncil f = info.entity.GetComponent<FriendlyCouncil>(); if (f != null) return f; }
            if (Current != null) return Current;
            if (atk == null) return null;
            FriendlyTag tag = atk.GetComponentInParent<FriendlyTag>();
            if (tag != null && tag.Fc != null) return tag.Fc;
            FriendlyCouncil made = Created(atk); // v2.4.28: created while its code ran
            if (made != null) return made;
            FriendlyCouncil named = ByName(atk, info); // v2.4.29: named after it
            if (named != null) return named;
            Projectile pr = atk.GetComponentInParent<Projectile>();
            foreach (FriendlyCouncil f in active)
            {
                if (f == null) continue;
                if (atk.transform.IsChildOf(f.transform)) return f;
                Boss b = f.GetComponent<Boss>();
                Component partner = b != null ? Partner(b) : null;
                if (partner != null && atk.transform.IsChildOf(partner.transform)) return f;
                if (pr != null)
                {
                    if (pr.parentEntity != null && (pr.parentEntity.gameObject == f.gameObject || (partner != null && pr.parentEntity.gameObject == partner.gameObject))) return f;
                    if (pr.parentObject != null && (pr.parentObject == f.gameObject || (partner != null && pr.parentObject == partner.gameObject))) return f;
                }
            }
            return null;
        }

        // v2.4.28: what a summoned Master's code created (attack and its root object), by instance id.
        static readonly Dictionary<int, FriendlyCouncil> created = new Dictionary<int, FriendlyCouncil>();
        internal static void NoteCreated(Attack atk, FriendlyCouncil fc)
        {
            if (created.Count > 4000) { List<int> dead = new List<int>(); foreach (KeyValuePair<int, FriendlyCouncil> kv in created) if (kv.Value == null) dead.Add(kv.Key); foreach (int k in dead) created.Remove(k); if (created.Count > 4000) created.Clear(); }
            created[atk.GetInstanceID()] = fc;
            Component root = FriendlyTag.RootOf(atk);
            if (root != null) created[root.GetInstanceID()] = fc;
        }
        static FriendlyCouncil Created(Attack atk)
        {
            FriendlyCouncil f;
            if (created.TryGetValue(atk.GetInstanceID(), out f) && f != null) return f;
            Component root = FriendlyTag.RootOf(atk);
            if (root != null && created.TryGetValue(root.GetInstanceID(), out f) && f != null) return f;
            return null;
        }

        // v2.4.29: a Master's attacks carry its name in their skill ID ("FinalBossChaosBall", "FireBossFireBarrage"), even
        // the pieces its projectiles make later (Sura's Chaos Ball and Chaos Wave hit you in 2.4.28, owner "nobody"). One
        // named after an active summoned Master is its own, unless a real Master of that kind (or Sura, who borrows every
        // Master's attacks) is around: then whichever of the two it's closer to.
        static int realFrame = -1;
        static readonly List<Boss> reals = new List<Boss>();
        static FriendlyCouncil ByName(Attack atk, AttackInfo info)
        {
            string id = info.skillID;
            if (string.IsNullOrEmpty(id)) return null;
            foreach (FriendlyCouncil f in active)
            {
                if (f == null || string.IsNullOrEmpty(f.Master) || !id.StartsWith(f.Master, StringComparison.Ordinal)) continue;
                if (realFrame != Time.frameCount)
                {
                    realFrame = Time.frameCount;
                    reals.Clear();
                    foreach (Boss x in UnityEngine.Object.FindObjectsOfType<Boss>()) if (x != null && x.GetComponent<FriendlyCouncil>() == null) reals.Add(x);
                }
                bool rival = false; float nearest = float.MaxValue;
                foreach (Boss r in reals)
                {
                    if (r == null || (r.GetType().Name != f.Master && !(r is FinalBoss))) continue;
                    rival = true;
                    if (atk != null) nearest = Mathf.Min(nearest, Vector2.Distance(atk.transform.position, r.transform.position));
                }
                if (!rival) return f;
                if (atk != null && Vector2.Distance(atk.transform.position, f.transform.position) < nearest) return f;
            }
            return null;
        }

        // The summoned Master whose code is running right now (null outside it).
        static readonly List<FriendlyCouncil> running = new List<FriendlyCouncil>();
        internal static FriendlyCouncil Current { get { return running.Count > 0 ? running[running.Count - 1] : null; } }
        static readonly List<KeyValuePair<Attack, FriendlyCouncil>> pendingMarks = new List<KeyValuePair<Attack, FriendlyCouncil>>();
        static int drainedFrame = -1;

        // v2.4.26: the queued marks (bigger signature attacks, the own-attack tag), once per frame, outside any spawn.
        internal static void DrainMarks()
        {
            if (drainedFrame == Time.frameCount || pendingMarks.Count == 0) return;
            drainedFrame = Time.frameCount;
            KeyValuePair<Attack, FriendlyCouncil>[] list = pendingMarks.ToArray();
            pendingMarks.Clear();
            foreach (KeyValuePair<Attack, FriendlyCouncil> kv in list)
            {
                Attack atk = kv.Key; FriendlyCouncil fc = kv.Value;
                if (atk == null || fc == null || !atk.gameObject.activeInHierarchy) continue;
                if (Mathf.Abs(fc.Big - 1f) > 0.01f) try { ScaleUp(atk, fc); } catch (Exception) { } // v2.4.21: smaller too (Shrink Box)
                try { FriendlyTag.On(FriendlyTag.RootOf(atk), fc); } catch (Exception) { } // v2.4.22: a later re-setup stays its own
            }
        }

        static bool reowning;
        internal static void ReOwn(Attack atk)
        {
            if (reowning || building) return; // v2.4.27: never inside itself or while the template is built
            AttackInfo info = atk != null ? atk.atkInfo : null;
            if (info == null || (info.skillCategory != null && info.skillCategory.StartsWith("Player"))) return; // already a player attack
            FriendlyCouncil fc = Source(atk, info);
            if (fc == null || fc.Owner == null || owned.Contains(info)) return;
            reowning = true;
            try { ReOwnInner(atk, info, fc); }
            finally { reowning = false; }
        }

        static void ReOwnInner(Attack atk, AttackInfo info, FriendlyCouncil fc)
        {
            AttackInfo t = Template();
            if (t == null) return;
            if (owned.Count > 2048) owned.Clear();
            owned.Add(info);
            info.targetNames = t.targetNames;
            info.skillCategory = t.skillCategory;
            info.entity = fc.Owner;
            info.skillID = fc.SkillID;
            info.damage = Mathf.Max(1, Mathf.RoundToInt(info.damage * fc.Share));
            info.showDamageNumber = t.showDamageNumber; info.showDamageEffect = t.showDamageEffect; // v2.4.30: your numbers show (a boss attack's are hidden)
            // v2.4.26: no component is added here: this runs while the game is still building the attack (inside its
            // spawn), and adding one then crashed the game (2.4.22-2.4.25). Queued, added next frame (DrainMarks).
            if (pendingMarks.Count < 512) pendingMarks.Add(new KeyValuePair<Attack, FriendlyCouncil>(atk, fc));
        }

        // ---------- the target swap ----------
        static FieldInfo enemiesField, playersField;
        static int depth;
        internal static void SwapIn() { SwapIn(null); }
        internal static void SwapIn(FriendlyCouncil fc) { running.Add(fc); if (depth++ == 0) Swap(); }
        internal static void SwapOut() { if (running.Count > 0) running.RemoveAt(running.Count - 1); if (depth > 0 && --depth == 0) Swap(); }
        static void Swap()
        {
            if (enemiesField == null) { enemiesField = AccessTools.Field(typeof(GameController), "enemies"); playersField = AccessTools.Field(typeof(GameController), "players"); }
            if (enemiesField == null || playersField == null || enemiesField.FieldType != playersField.FieldType) return;
            object e = enemiesField.GetValue(null);
            enemiesField.SetValue(null, playersField.GetValue(null));
            playersField.SetValue(null, e);
        }
    }

    // While a summoned Master's own code runs, it sees the enemies where the players are.
    [HarmonyPatch]
    static class CouncilEchoSwapPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            HashSet<MethodBase> seen = new HashSet<MethodBase>();
            foreach (Type t in new[] { typeof(FireBoss), typeof(IceBoss), typeof(EarthBoss), typeof(AirBoss), typeof(LightningBoss), typeof(FinalBoss), typeof(Boss), typeof(Enemy), typeof(Entity) })
                foreach (string n in new[] { "Update", "FixedUpdate", "LateUpdate" })
                {
                    MethodInfo m = QuietLog.Declared(t, n);
                    if (m != null && !m.IsAbstract && seen.Add(m)) yield return m;
                }
        }

        static void Prefix(Component __instance, ref bool __state)
        {
            __state = false;
            if (!CouncilEcho.AnyActive || __instance == null) return;
            FriendlyCouncil fc = __instance.GetComponent<FriendlyCouncil>();
            if (fc == null) return;
            __state = true;
            CouncilEcho.SwapIn(fc);
        }

        static Exception Finalizer(bool __state, Exception __exception)
        {
            if (__state) CouncilEcho.SwapOut();
            return __exception;
        }
    }

    [HarmonyPatch(typeof(Attack), "SetAttackInfo", new Type[] { typeof(string), typeof(string), typeof(int), typeof(bool) })]
    static class CouncilEchoAttackPatch
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Attack __instance) { try { CouncilEcho.ReOwn(__instance); } catch (Exception) { } }
    }

    // Safety net: nothing a summoned Master makes hurts you.
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class CouncilEchoNoFriendlyFire
    {
        [HarmonyPriority(Priority.First)]
        static bool Prefix(Health __instance, AttackInfo __0)
        {
            try
            {
                if (__0 == null || __instance == null || !CouncilEcho.AnyActive) return true;
                if (__instance.GetComponentInParent<Player>() == null)
                {
                    // v2.4.30: diagnosis: a summoned Master's first hit on each boss.
                    if (CouncilEcho.Owned(__0))
                    {
                        Boss boss = __instance.GetComponentInParent<Boss>();
                        if (boss != null && boss.GetComponent<FriendlyCouncil>() == null && CouncilEcho.hitLog.Add("boss|" + __0.skillID + "|" + boss.GetType().Name))
                            Plugin.Log.LogInfo("ECHO " + __0.skillID + " hit " + boss.GetType().Name + " for " + __0.damage + (__instance.invulnerable ? " (it was invulnerable)" : ""));
                    }
                    return true;
                }
                if (CouncilEcho.Owned(__0)) return false;
                if (__0.entity != null && __0.entity.GetComponent<FriendlyCouncil>() != null) return false;
                if (CouncilEcho.Source(null, __0) != null) return false;
                // v2.4.28: diagnosis: what hit you while a Master was out (one line per kind of attack).
                if (CouncilEcho.hitLog.Add((__0.skillID ?? "?") + "|" + (__0.entity != null ? __0.entity.GetType().Name : "none")))
                    Plugin.Log.LogInfo("ECHO you were hit while a Master was out: " + (__0.skillID ?? "?") + " (" + (__0.skillCategory ?? "?") + ", from " + (__0.entity != null ? __0.entity.GetType().Name + " " + __0.entity.name : "nobody") + ")");
            }
            catch (Exception) { }
            return true;
        }
    }

    // v2.4.10: a summoned Master never picks its next attack (it performs the one it was given, then leaves).
    [HarmonyPatch(typeof(Boss), "TransitionToNextState")]
    static class CouncilEchoNoChainPatch
    {
        static bool Prefix(Boss __instance) { return __instance == null || !CouncilEcho.AnyActive || __instance.GetComponent<FriendlyCouncil>() == null; }
    }

    // v2.4.12: a summoned Master only enters the states it was given (its vortex, its recovery and its next move are
    // refused, and its turn ends there).
    [HarmonyPatch(typeof(FSM), "ChangeState", new Type[] { typeof(string), typeof(bool) })]
    static class CouncilEchoStateGuard
    {
        static bool Prefix(FSM __instance, string __0)
        {
            if (!CouncilEcho.AnyActive || __instance == null || __0 == null) return true;
            foreach (FriendlyCouncil fc in CouncilEcho.fsms.Values)
            {
                if (fc == null) continue;
                Entity e = fc.GetComponent<Entity>();
                if (e == null || e.fsm != __instance) continue;
                if (CouncilEcho.enteredLog.Add(fc.Master + ">" + __0)) Plugin.Log.LogInfo("ECHO " + fc.Master + " enters " + __0 + (fc.Allowed.Count == 0 ? " (before its attacks)" : ""));
                if (fc.Allowed.Count == 0) continue;
                if (fc.Allowed.Contains(__0) || __0.Contains("Dead")) return true;
                // v2.4.17: a dash that leads into an allowed attack (Thunder Drum dashes into place first).
                try
                {
                    Traverse ds = Traverse.Create(e).Field("dashState");
                    object dash = ds.FieldExists() ? ds.GetValue() : null;
                    string queued = dash != null ? Traverse.Create(dash).Field("queuedStateName").GetValue<string>() : null;
                    if (queued != null && fc.Allowed.Contains(queued)) { fc.Transit.Add(__0); return true; }
                }
                catch (Exception) { }
                // v2.4.13: a step of the same attack (a name sharing the attack's own) is allowed too.
                foreach (string a in fc.Allowed) if (__0.StartsWith(a, StringComparison.Ordinal) || a.StartsWith(__0, StringComparison.Ordinal)) return true;
                if (CouncilEcho.refusedLog.Add(__0)) Plugin.Log.LogInfo("ECHO refused " + __0 + " (its turn ends)");
                fc.Done = true;
                return false;
            }
            return true;
        }
    }

    // Its wind-ups and recoveries are quicker (a boss takes its time; a summon shouldn't).
    [HarmonyPatch]
    static class CouncilEchoTimingPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            Type bss = AccessTools.TypeByName("Boss+BossSkillState"), ess = AccessTools.TypeByName("Enemy+SkillState");
            foreach (Type t in new[] { bss, ess })
                if (t != null)
                    foreach (string n in new[] { "get_StdWindupTime", "get_StdExitTime" })
                    {
                        MethodInfo m = QuietLog.Declared(t, n);
                        if (m != null) yield return m;
                    }
        }

        static void Postfix(object __instance, ref float __result)
        {
            if (!CouncilEcho.AnyActive) return;
            try
            {
                Component parent = Traverse.Create(__instance).Field("parent").GetValue() as Component;
                FriendlyCouncil fc = parent != null ? parent.GetComponent<FriendlyCouncil>() : null;
                if (fc != null) __result *= fc.Hidden ? 0.15f : 0.15f; // v2.4.20: a cast fires almost at once (v2.4.31: an Echo too)
            }
            catch (Exception) { }
        }
    }

    // No camera moves while a summoned Master's code runs (it pulled the camera along with it).
    [HarmonyPatch]
    static class CouncilEchoCameraGuard
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo m in typeof(CameraController).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                if (m.Name == "OverrideAndMoveCameraToLocation" || m.Name == "OverrideAndMoveToLocation") yield return m;
        }
        static bool Prefix() { return !CouncilEcho.InFriendlyCode; }
    }

    // Its hits never touch you, knockback included (a point-blank burst around the hidden Master on you blasted you away).
    [HarmonyPatch(typeof(Attack), "CheckCollision")]
    static class CouncilEchoCollisionGuard
    {
        [HarmonyPriority(Priority.First)]
        static bool Prefix(Attack __instance, Collider2D __0, ref bool __result)
        {
            if (!CouncilEcho.AnyActive || __instance == null || __0 == null) return true;
            AttackInfo info = __instance.atkInfo;
            if (info == null) return true;
            if (!CouncilEcho.Owned(info) && CouncilEcho.Source(__instance, info) == null && (info.entity == null || info.entity.GetComponent<FriendlyCouncil>() == null)) return true;
            if (__0.GetComponentInParent<Player>() == null) return true;
            __result = false;
            return false;
        }
    }

    // v2.4.16: the Wind Master's vortex pull is a GravityEffector (the only thing in the game that pulls bodies). While a
    // friendly Wind Master is out (or lingering) and no real one is fighting you, no gravity field pulls you, whatever
    // object it's on.
    [HarmonyPatch(typeof(GravityEffector), "FixedUpdate")]
    static class CouncilEchoNoPullPatch
    {
        static bool logged;
        static void Prefix(GravityEffector __instance)
        {
            if (__instance == null) return;
            bool mine = __instance.GetComponentInParent<PlayerVortex>() != null; // v2.4.35: your Fire Cyclone
            if (!mine && !CouncilEcho.AnyActive) return;
            try
            {
                if (!mine && (!CouncilEcho.FriendlyOf<AirBoss>() || CouncilEcho.RealBoss<AirBoss>(null))) return;
                List<Rigidbody2D> list = Traverse.Create(__instance).Field("rbList").GetValue() as List<Rigidbody2D>;
                if (list == null) return;
                int n = list.RemoveAll(rb => rb != null && rb.GetComponentInParent<Player>() != null);
                if (n > 0 && !logged) { logged = true; Plugin.Log.LogInfo("ECHO gravity pull on you blocked (" + __instance.transform.root.name + ")"); }
            }
            catch (Exception) { }
        }
    }

    // v2.4.13: what a summoned Master spawns can't trap or drag you: its vortex is cleared at once, its pillars aren't
    // solid (their hits still land on enemies), its Lightning partner isn't solid.
    [HarmonyPatch]
    static class CouncilEchoLeftoversPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type t in new[] { typeof(AirBossVortex), typeof(EarthPillar) })
                foreach (string n in new[] { "Start", "OnEnable" })
                {
                    MethodInfo m = QuietLog.Declared(t, n);
                    if (m != null) yield return m;
                }
        }

        static void Postfix(Component __instance)
        {
            if (__instance == null || !CouncilEcho.AnyActive) return;
            try
            {
                if (__instance is AirBossVortex)
                {
                    if (CouncilEcho.FriendlyOf<AirBoss>() && !CouncilEcho.RealBoss<AirBoss>(null)) { UnityEngine.Object.Destroy(__instance.gameObject); Plugin.Log.LogInfo("ECHO vortex cleared"); }
                    return;
                }
                if (CouncilEcho.FriendlyOf<EarthBoss>() && !CouncilEcho.RealBoss<EarthBoss>(null) && !CouncilEcho.FriendlyAllows<EarthBoss>("Pillar", "Clap"))
                {
                    // v2.4.20: pillars nobody asked for (Poison Bomb raised them) are cleared at once.
                    UnityEngine.Object.Destroy(__instance.gameObject);
                    return;
                }
                if (CouncilEcho.FriendlyOf<EarthBoss>() && !CouncilEcho.RealBoss<EarthBoss>(null))
                    foreach (Collider2D c in __instance.GetComponentsInChildren<Collider2D>(true)) if (c != null && !c.isTrigger) c.enabled = false;
            }
            catch (Exception) { }
        }
    }
}