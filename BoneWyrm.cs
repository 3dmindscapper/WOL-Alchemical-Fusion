using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.77: the Bone Wyrm Magus, the Ossuary's boss (EXPANSION_PLAN.md section 4). A Council special: on a tier whose
    // stage was the Ossuary it takes the Master's place in its own room (CouncilSpecials; Alt+W tests it).
    //   Body    a figure drawn by us (NecroArt.Wyrm, 96px, 11 frames): a skeletal dragon-mage hovering off the floor,
    //           wings beating; it casts with staff raised and jaws open on green fire, flinches, and dies into a heap
    //           of bones. Its host is a rival wizard (its AI, health, hitbox, intro and bar), hidden under the drawing.
    //   Kit     the Necromancer's spells (bone darts, grave hands, raised Skeleton Mages, the death knell), and its own:
    //             Grave-fire   a breath of green fire racing at you, every burst telegraphed
    //             Bone dragons skeletal serpents flung at you, weaving as they come
    //             The legion   green portals open round it: Grave Knights and Bone Mages climb out (four at most)
    //   Phase 2 at half health it rises higher and everything comes faster: two dragons, bigger legions.
    internal static class BoneWyrmFight
    {
        internal static readonly Color Colour = new Color(0.55f, 0.95f, 0.72f);
        internal const string Title = "The Bone Wyrm Magus";

        static readonly string[] Greet =
        {
            "The Master's seat is cold. I keep it colder.",
            "Earth, fire, water: every element ends in the same dirt. Kneel in it.",
            "I flew before your Council learned to crawl. I still fly. They don't.",
        };
        static readonly string[] Half =
        {
            "Enough. Rise, all of you. RISE.",
            "You've seen me walk. Now see me fly.",
        };
        static readonly string[] Defeat =
        {
            "Bones... remember... I will be... gathered...",
            "The grave keeps its own. It will keep me. For now.",
        };
        static string Pick(string[] a) { return a[UnityEngine.Random.Range(0, a.Length)]; }

        // Whether this tier's stages had the Ossuary.
        internal static bool TierHasOssuary(int tier)
        {
            for (int s = 0; s < ChaosRun.RegularStages; s++) if (ChaosRun.IsOssuary(tier, s)) return true;
            return false;
        }

        // v2.4.79: the host is Freiya herself (the Frost Master, spawned from her prefab as Ouroboros spawns Members): her AI
        // and moveset, her attacks in the Ossuary's grave-fire colours (its variant mark), her frames redrawn as the lich
        // (TrueSkin + WyrmLichArt), and the Wyrm's own spells on top. Like Ouroboros it never lets her own death run (a
        // Council member's death touches the room): at its last sliver it collapses into bones and is removed.
        internal static IEnumerator Run(CouncilSpecialRunner r, Action<bool> done)
        {
            Vector3 at = r.SpawnAt;
            Boss wyrm = null;
            try
            {
                GameObject prefab = ChaosBundle.Get(CouncilSpecials.PrefabPath("IceBoss"));
                if (prefab != null)
                {
                    try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
                    ArcanosBridge.Fx("Teletransporte", at);
                    GameObject go = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
                    wyrm = go.GetComponent<Boss>();
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("WYRM could not spawn its host: " + ex.Message); }
            if (wyrm == null) { done(true); yield break; }
            wyrm.gameObject.AddComponent<BossEventEnemy>();
            SchoolShift.Wear(wyrm.gameObject.AddComponent<TrueSkin>(), SchoolShift.For(r.Tier)); // the lich, drawn on her frames, from the first frame (v2.4.92: in its tier's shift)
            BoneWyrmKit kit = wyrm.gameObject.AddComponent<BoneWyrmKit>(); // its brain: necromancy only, never her ice
            kit.enabled = false;
            VariantMark.Set(wyrm, StageVariant.Necro);         // her attacks in grave-fire colours
            AlchemyArt.Nova(at, 3f, Necro.Doom);
            AlchemyArt.Motes(at, 16, Necro.Bone, 0.5f, 1.6f);
            yield return null; yield return null; // her Start (health, bar)
            if (wyrm == null) { done(true); yield break; }
            int hp = 2600 + 500 * r.Tier;
            try
            {
                wyrm.health.healthStat.AddMod(new NumVarStatMod("HB_WyrmHP", hp, 10, VarStatModType.Override, true));
                wyrm.health.CurrentHealthValue = hp; wyrm.health.invulnerable = false; wyrm.health.showDamageNumbers = true;
            }
            catch (Exception) { }
            try { if (wyrm.healthBar != null) wyrm.healthBar.SetName(Title); } catch (Exception) { }
            IntroUI.Show(Title, "In the Master's place  ·  it calls the dead and breathes grave-fire", Colour, null, 3.5f);
            try { wyrm.ExitIntro(); } catch (Exception) { }
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Greet), Colour);
            kit.enabled = true;
            Plugin.Log.LogInfo("WYRM rises on Freiya's frames (HP " + hp + ")");
            float nudge = Time.time + 5f;
            while (CouncilSpecialRunner.Alive(wyrm) && wyrm.health.HealthPercentage > 0.04f)
            {
                if (CouncilSpecialRunner.PlayerDown()) { kit.Unraise(); NecroPorts.Unraise(); done(false); yield break; }
                if (nudge > 0f && Time.time >= nudge)
                {
                    nudge = 0f; // if her intro waits on her own room, nudge her into the fight
                    try { if (wyrm.fsm != null && wyrm.fsm.currentStateName != null && wyrm.fsm.currentStateName.Contains("Intro")) { Traverse.Create(wyrm).Method("TransitionToNextState").GetValue(); Plugin.Log.LogInfo("WYRM nudged out of its intro"); } } catch (Exception) { }
                }
                yield return new WaitForSeconds(0.2f);
            }
            if (kit != null) { kit.Unraise(); kit.enabled = false; }
            NecroPorts.Unraise();
            Vector3 fall = wyrm != null ? wyrm.transform.position : at;
            if (wyrm != null)
            {
                try { wyrm.health.invulnerable = true; wyrm.enabled = false; } catch (Exception) { }
                try { if (wyrm.healthBar != null) UnityEngine.Object.Destroy(wyrm.healthBar.gameObject); } catch (Exception) { }
                try { GameController.enemies.Remove(wyrm.gameObject); } catch (Exception) { }
            }
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Defeat), Colour, 3.5f);
            X.Shake(0.5f);
            for (int k = 0; k < 4; k++)
            {
                AlchemyArt.Motes(fall + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(0f, 1.6f)), 14, Necro.Bone, 0.5f, 1.8f);
                AlchemyArt.Motes(fall + new Vector3(0f, 0.8f), 8, Necro.Ecto, 0.4f, 1.4f);
                yield return new WaitForSeconds(0.18f);
            }
            AlchemyArt.Nova(fall, 3.5f, Necro.Doom);
            if (wyrm != null) UnityEngine.Object.Destroy(wyrm.gameObject);
            ExpansionProgress.Count("wyrm.wins");
            string prize = NecromancerRival.Prize((Vector2)fall + new Vector2(0f, -1.5f));
            IntroUI.Show("The Bone Wyrm falls", "Its bones scatter across the Master's floor" + (prize != null ? "  ·  " + prize : ""), Colour, null, 4f);
            Plugin.Log.LogInfo("WYRM defeated (tier " + r.Tier + ")" + (prize != null ? ", prize " + prize : ""));
            done(true);
        }

        internal static void SayHalf() { RivalSpeech.Say(Title, Pick(Half), Colour, 3f); }
    }

    // Its own spells, on timers, every one telegraphed; faster in its second phase.
    // v2.4.80: its whole brain. Freiya's own attacks are refused (BoneWyrmNoIcePatch): she stands in her idle while this
    // casts necromancy only, in turn, with her casting poses, and steps through the grave to keep its distance.
    internal class BoneWyrmKit : MonoBehaviour
    {
        internal static BoneWyrmKit Current;
        internal FSM Fsm { get { return host != null ? host.fsm : null; } }
        Enemy host;
        Animator anim;
        float nextCast, poseUntil;
        int turn;
        bool phase2;
        readonly List<Enemy> legion = new List<Enemy>();
        List<ArcanaDef> necro;

        void Awake() { host = GetComponent<Enemy>(); Current = this; } // from its spawn: no laugh, no ice, even in the intro
        void Start()
        {
            anim = GetComponentInChildren<Animator>();
            necro = NecroPorts.Kit(4);
            nextCast = Time.time + 2f;
        }
        void OnDestroy() { if (Current == this) Current = null; }

        internal void Unraise()
        {
            foreach (Enemy e in legion) if (e != null) { AlchemyArt.Motes(e.transform.position, 8, Necro.Bone, 0.4f, 1.2f); try { GameController.enemies.Remove(e.gameObject); } catch (Exception) { } Destroy(e.gameObject); }
            legion.Clear();
        }

        static bool Alive(Enemy e) { return e != null && e.health != null && e.health.CurrentHealthValue > 0; }
        static Player Foe() { return Elites.Player0; }
        Vector2 Mouth { get { Player p = Foe(); float side = p != null && p.transform.position.x < transform.position.x ? -1f : 1f; return (Vector2)transform.position + new Vector2(side * 0.7f, 1.5f); } }

        // One of her casting poses, if her animator has it; back to standing afterwards.
        void Pose(float secs, params string[] names)
        {
            if (anim == null) return;
            foreach (string n in names)
            {
                int hsh = Animator.StringToHash(n);
                if (anim.HasState(0, hsh)) { anim.Play(hsh, 0, 0f); poseUntil = Time.time + secs; return; }
            }
        }
        string Face() { Player p = Foe(); if (p == null) return "Down"; Vector2 d = p.transform.position - transform.position; return Mathf.Abs(d.x) > Mathf.Abs(d.y) ? "Right" : d.y > 0f ? "Up" : "Down"; }

        void Cast(string port, bool sig)
        {
            ArcanaDef d = necro.Find(x => x.AlchemyPort == port);
            Player p = Foe(); if (d == null || p == null) return;
            Vector2 dir = ((Vector2)p.transform.position - (Vector2)transform.position).normalized;
            try { NecroPorts.Cast(host, d, dir, phase2, sig); } catch (Exception ex) { Plugin.Log.LogWarning("WYRM cast " + port + ": " + ex.Message); }
        }

        void Update()
        {
            if (!Alive(host) || Foe() == null) return;
            if (poseUntil > 0f && Time.time >= poseUntil) { poseUntil = 0f; Pose(0f, "Idle"); poseUntil = 0f; }
            if (!phase2 && host.health.CurrentHealthValue <= host.health.healthStat.ModifiedValue * 0.5f)
            {
                phase2 = true;
                BoneWyrmFight.SayHalf();
                X.Shake(0.4f);
                AlchemyArt.Nova(transform.position, 3.5f, Necro.Doom);
                Pose(1.2f, "Summon", "MultiCast", "Cast");
                StartCoroutine(Legion(3));
                IntroUI.Show("The Bone Wyrm unfurls", "Its dead come faster", BoneWyrmFight.Colour, null, 2.5f);
                nextCast = Time.time + 2f;
            }
            string st = ""; try { st = host.fsm != null ? host.fsm.currentStateName ?? "" : ""; } catch (Exception) { }
            if (st.Contains("Hurt") || st.Contains("Dead") || st.Contains("Frozen") || st.Contains("Intro")) return;
            if (Time.time < nextCast) return;
            float gap = phase2 ? 1.5f : 2.2f;
            nextCast = Time.time + gap;
            Player pl = Foe();
            float dist = Vector2.Distance(pl.transform.position, transform.position);
            if (turn % 3 == 2 && (dist < 3.5f || dist > 10f)) { StartCoroutine(GraveStep()); turn++; return; }
            switch (turn++ % 8)
            {
                case 0: Pose(0.6f, "Point" + Face(), "PointArm", "Cast"); Cast(NecroPorts.Darts, false); break;
                case 1: Pose(0.8f, "TwoHandCast" + Face(), "CrossArmCast", "Cast"); Cast(NecroPorts.Hands, phase2); break;
                case 2: Pose(1.1f, "RainbowCast" + Face(), "TwoHandCast" + Face(), "Cast"); StartCoroutine(Breath()); break;
                case 3: Pose(0.8f, "Point" + Face(), "Cast"); for (int i = 0; i < (phase2 ? 2 : 1); i++) StartCoroutine(Dragon(i * 0.5f, i % 2 == 0 ? 1f : -1f)); nextCast += 0.8f; break;
                case 4: Pose(0.6f, "Point" + Face(), "PointArm", "Cast"); Cast(NecroPorts.Darts, phase2); break;
                case 5: Pose(1.2f, "Summon", "MultiCast", "Cast"); StartCoroutine(Legion(phase2 ? 3 : 2)); nextCast += 1f; break;
                case 6: Pose(0.8f, "TwoHandCast" + Face(), "CrossArmCast", "Cast"); Cast(NecroPorts.Hands, false); break;
                default: Pose(1f, "CrossArmCast", "MultiCast", "Cast"); Cast(NecroPorts.Toll, phase2); nextCast += 1f; break;
            }
        }

        // Grave step: it sinks into green motes and rises again a fair distance from you.
        IEnumerator GraveStep()
        {
            Player p = Foe(); if (p == null) yield break;
            Vector2 from = transform.position;
            AlchemyArt.Motes(from + new Vector2(0f, 0.6f), 14, Necro.Ecto, 0.5f, 1.6f);
            AlchemyArt.Motes(from + new Vector2(0f, 0.6f), 8, Necro.Bone, 0.4f, 1.2f);
            SpriteRenderer[] rs = GetComponentsInChildren<SpriteRenderer>();
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) { foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(1f, 1f, 1f, 1f - t / 0.25f); yield return null; }
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector2 to = X.Walled(p.transform.position, (Vector2)p.transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6f);
            try { to = Entity.GetAvailableNearbyLocation(to, false, false); } catch (Exception) { }
            transform.position = new Vector3(to.x, to.y, transform.position.z);
            AlchemyArt.Motes(to + new Vector2(0f, 0.6f), 14, Necro.Ecto, 0.5f, 1.6f);
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) { foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(1f, 1f, 1f, t / 0.25f); yield return null; }
            foreach (SpriteRenderer r in rs) if (r != null) r.color = Color.white;
        }

        // Grave-fire: five bursts racing from its jaws toward you, each marked on the floor first.
        IEnumerator Breath()
        {
            Player p = Foe(); if (p == null) yield break;
            Vector2 from = transform.position, to = p.transform.position, dir = (to - from).sqrMagnitude > 0.01f ? (to - from).normalized : Vector2.right;
            List<Vector2> spots = new List<Vector2>();
            for (int k = 1; k <= 5; k++) spots.Add(X.Walled(from, from + dir * (1.4f * k + 0.6f)));
            foreach (Vector2 s in spots) X.Warn(s, 1.0f, 0.6f, Necro.Green);
            yield return new WaitForSeconds(0.6f);
            foreach (Vector2 s in spots)
            {
                if (!Alive(host)) yield break;
                AlchemyArt.Motes(s + new Vector2(0f, 0.3f), 8, Necro.Ecto, 0.5f, 1.8f);
                GildedFx.Sparks(s + new Vector2(0f, 0.5f), 1, Necro.Green, 1.2f);
                X.Emit("ChaosGeiser", s, Necro.Green);
                AlchemyPorts.Hit(host, s, 1.0f, 22, ElementType.Fire, 0.3f, false);
                yield return new WaitForSeconds(0.08f);
            }
        }

        // A skeletal dragon flung at you: a bone head and a trailing spine, weaving as it comes; touching it hurts.
        IEnumerator Dragon(float delay, float weave)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Player p = Foe(); if (p == null || !Alive(host)) yield break;
            Vector2 from = Mouth, target = p.transform.position;
            Vector2 dir = (target - from).sqrMagnitude > 0.01f ? (target - from).normalized : Vector2.right, side = new Vector2(-dir.y, dir.x);
            X.Warn(target, 1.2f, 0.7f, Necro.Green);
            const int segs = 7;
            SpriteRenderer head = TransmuteArt.Renderer("WyrmDragonHead", TransmuteArt.BoneDragonHeadSprite(), from);
            List<SpriteRenderer> body = new List<SpriteRenderer>();
            for (int i = 0; i < segs; i++) body.Add(TransmuteArt.Renderer("WyrmDragonSeg", TransmuteArt.BoneDragonSegmentSprite(), from));
            List<Vector2> trail = new List<Vector2>();
            bool hit = false;
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                if (head == null) break;
                float travel = t * 6.5f;
                Vector2 pos = from + dir * travel + side * Mathf.Sin(t * 7f) * 0.9f * weave;
                Vector2 prev = trail.Count > 0 ? trail[trail.Count - 1] : from;
                trail.Add(pos);
                Vector2 v = pos - prev; float ang = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
                head.transform.position = AlchemyArt.SnapTo(pos);
                head.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                head.flipY = v.x < 0f;
                TransmuteArt.Sort(head, pos - new Vector2(0f, 0.6f)); head.sortingOrder += 10;
                for (int i = 0; i < body.Count; i++)
                {
                    int idx = trail.Count - 1 - (i + 1) * 3;
                    if (body[i] == null) continue;
                    if (idx < 0) { body[i].enabled = false; continue; }
                    body[i].enabled = true;
                    Vector2 bp = trail[idx], bq = idx > 0 ? trail[idx - 1] : bp;
                    body[i].transform.position = AlchemyArt.SnapTo(bp);
                    body[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(bp.y - bq.y, bp.x - bq.x) * Mathf.Rad2Deg);
                    float sc = 1f - i * 0.07f; body[i].transform.localScale = new Vector3(sc, sc, 1f);
                    TransmuteArt.Sort(body[i], bp - new Vector2(0f, 0.6f)); body[i].sortingOrder += 9 - i;
                }
                if (UnityEngine.Random.value < 0.4f) AlchemyArt.Motes(pos, 1, Necro.Ecto, 0.2f, 0.6f);
                Player pl = Foe();
                if (!hit && pl != null && Vector2.Distance(pl.transform.position + new Vector3(0f, 0.4f), pos) < 0.8f)
                {
                    hit = true;
                    AlchemyPorts.Hit(host, pos, 0.8f, 18, ElementType.Chaos, 0f, false);
                    GildedFx.Sparks(pos, 1, Necro.BoneWhite);
                }
                if ((X.Walled(prev, pos) - pos).sqrMagnitude > 0.001f && t > 0.3f) break; // it shatters on a wall
                yield return null;
            }
            Vector2 end = trail.Count > 0 ? trail[trail.Count - 1] : from;
            AlchemyArt.Motes(end, 10, Necro.Bone, 0.5f, 1.4f);
            GildedFx.Sparks(end, 1, Necro.BoneWhite);
            if (head != null) Destroy(head.gameObject);
            foreach (SpriteRenderer b in body) if (b != null) Destroy(b.gameObject);
        }

        // The legion: green portals round it; Grave Knights and Bone Mages climb out (four alive at most).
        IEnumerator Legion(int n)
        {
            legion.RemoveAll(e => !Alive(e));
            if (legion.Count >= 4) yield break;
            Sprite[] portal = NecroArt.Portals();
            List<Vector2> spots = new List<Vector2>();
            for (int i = 0; i < n && legion.Count + spots.Count < 4; i++)
            {
                Vector2 s = (Vector2)transform.position + (Vector2)(Quaternion.Euler(0f, 0f, 30f + i * (300f / Mathf.Max(1, n))) * Vector3.right * 2.6f);
                try { s = Entity.GetAvailableNearbyLocation(s, false, false); } catch (Exception) { }
                spots.Add(s);
                GildedFx.Play(portal, 0, portal.Length, s, 0f, 0.09f, Color.white, 1.3f, false, 6);
            }
            yield return new WaitForSeconds(0.8f);
            foreach (Vector2 s in spots)
            {
                if (!Alive(host)) yield break;
                bool mage = UnityEngine.Random.value < 0.4f;
                Enemy e = null;
                try { e = Enemy.Spawn(mage ? "SkeletonMage" : "Knight", s, null, false, true, false, false, true); } catch (Exception) { e = null; }
                if (e == null) continue;
                e.gameObject.AddComponent<BossEventEnemy>();
                DrawnSkin d = e.gameObject.AddComponent<DrawnSkin>(); // the Ossuary's own: a Grave Knight or a Bone Mage
                if (mage) DrawnSkin.WearBoneMage(d);
                legion.Add(e);
                X.Emit("FloorCraterMed", s, null);
                AlchemyArt.Motes(s + new Vector2(0f, 0.4f), 10, Necro.Ecto, 0.4f, 1.5f);
                GildedFx.Sparks(s + new Vector2(0f, 0.6f), 1, Necro.Green);
            }
        }
    }

    // v2.4.80: the Wyrm never casts Freiya's ice: her next attack is refused (it stays standing while its kit casts), and
    // any state of hers it's sent to ("IceBoss...", her attacks and her blizzard ultimate) becomes her idle.
    [HarmonyPatch(typeof(Boss), "TransitionToNextState")]
    static class BoneWyrmNoIcePatch
    {
        static bool Prefix(Boss __instance)
        {
            BoneWyrmKit k = BoneWyrmKit.Current;
            if (k == null || __instance == null || __instance.gameObject != k.gameObject) return true;
            try { string st = __instance.fsm.currentStateName ?? ""; if (st != "Idle" && !st.Contains("Dead")) __instance.fsm.ChangeState("Idle", false); } catch (Exception) { }
            return false;
        }
    }

    [HarmonyPatch(typeof(FSM), "ChangeState", new Type[] { typeof(string), typeof(bool) })]
    static class BoneWyrmNoIceStatePatch
    {
        static void Prefix(FSM __instance, ref string __0)
        {
            BoneWyrmKit k = BoneWyrmKit.Current;
            if (k == null || __instance == null || __0 == null || __instance != k.Fsm) return;
            if (__0.StartsWith("IceBoss")) __0 = "Idle";
        }
    }

    // Nor laughs like her: her laugh (and her ice-form chime) stay silent while it's here.
    [HarmonyPatch(typeof(SoundManager), "PlayAudio", new Type[] { typeof(string), typeof(float), typeof(bool), typeof(float), typeof(float) })]
    static class BoneWyrmNoLaughPatch
    {
        internal static bool Muted(string n) { return BoneWyrmKit.Current != null && n != null && (n == "IceBossLaugh" || n == "IceForm"); }
        static bool Prefix(string __0) { return !Muted(__0); }
    }

    [HarmonyPatch(typeof(SoundManager), "PlayAudioWithDistance")]
    static class BoneWyrmNoLaughDistPatch
    {
        static bool Prefix(string __0) { return !BoneWyrmNoLaughPatch.Muted(__0); }
    }
}
