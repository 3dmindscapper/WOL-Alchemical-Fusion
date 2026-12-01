using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.83: the Philosopher's Golem, the Athanor's boss (EXPANSION_PLAN.md section 3). A Council special: on a tier that
    // had the Athanor it takes the Master's place in its room (Alt+Q tests it). The user's direction: "start with the golem
    // enemy look and make it an area-denial focused fight".
    //   Body    the game's giant golem (SuperMovingStatue: its AI, its slam), scaled up, drawn by us as a golem of
    //           white marble mended with gold (PhilosopherGolemArt, v2.4.84)
    //   Kit     everything it does leaves the floor dangerous, and every hit transmutes you (the Athanor's curse):
    //             Molten gold   globs lobbed round you; each leaves a pool of molten gold for 9s that burns and gilds
    //             The grid      transmutation circles over the floor in a checker round you: one half erupts, then the other
    //             Salt lanes    lines of salt crystals burst out from it and stand for a few seconds, cutting the room up
    //   Phase 2 at half health: the flood: a ring of molten gold rises round the edge of the room and closes in, wave on
    //           wave, while everything else comes faster
    internal static class GolemFight
    {
        internal static readonly Color Colour = new Color(1f, 0.86f, 0.5f);
        internal const string Title = "The Philosopher's Golem";

        static readonly string[] Greet =
        {
            "THE WORK. IS. NOT. FINISHED.",
            "LEAD. SILVER. GOLD. YOU.",
            "I GUARD THE FURNACE. THE FURNACE GUARDS ME.",
        };
        static readonly string[] Half =
        {
            "MELT.",
            "THE FLOOR IS GOLD NOW. SO ARE YOU.",
        };
        static readonly string[] Defeat =
        {
            "...the... work... continues...",
            "...ash... to... lead...",
        };
        static string Pick(string[] a) { return a[UnityEngine.Random.Range(0, a.Length)]; }

        internal static bool TierHasAthanor(int tier)
        {
            for (int s = 0; s < ChaosRun.RegularStages; s++) if (AthanorStage.IsAthanor(tier, s)) return true;
            return false;
        }

        internal static IEnumerator Run(CouncilSpecialRunner r, Action<bool> done)
        {
            Vector3 at = r.SpawnAt;
            ArcanosBridge.Fx("Teletransporte", at);
            Enemy g = null;
            foreach (string key in new[] { "SuperMovingStatue", "MovingStatue" })
            {
                try { g = Enemy.Spawn(key, at, null, false, true, false, false, true); } catch (Exception) { g = null; }
                if (g != null) break;
            }
            if (g == null) { Plugin.Log.LogWarning("GOLEM could not spawn its body"); done(true); yield break; }
            g.gameObject.AddComponent<BossEventEnemy>();
            g.gameObject.AddComponent<ChaosArmed>();            // never armed as a stage enemy
            VariantMark.Set(g, StageVariant.Athanor);           // its every hit transmutes you
            AlchemyArt.Nova(at, 3f, AlchemyArt.Gold);
            yield return null; yield return null;               // its Start
            if (g == null) { done(true); yield break; }
            g.transform.localScale = g.transform.localScale * 1.35f;
            int hp = 2800 + 550 * r.Tier;
            try
            {
                g.health.healthStat.AddMod(new NumVarStatMod("HB_GolemHP", hp, 10, VarStatModType.Override, true));
                g.health.CurrentHealthValue = hp; g.health.showDamageNumbers = true;
                g.dropLoot = false;
            }
            catch (Exception) { }
            GolemLook.NextTheme = SchoolShift.For(r.Tier); // v2.4.92: its tier's shift
            g.gameObject.AddComponent<GolemLook>();
            BossBar.ShowFor(g, Title);
            IntroUI.Show(Title, "In the Master's place  ·  it turns the floor to gold", Colour, null, 3.5f);
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Greet), Colour);
            GolemKit kit = g.gameObject.AddComponent<GolemKit>();
            Plugin.Log.LogInfo("GOLEM rises (HP " + hp + ", " + g.GetType().Name + ")");
            while (CouncilSpecialRunner.Alive(g))
            {
                if (CouncilSpecialRunner.PlayerDown()) { kit.Clear(); done(false); yield break; }
                yield return new WaitForSeconds(0.25f);
            }
            if (kit != null) kit.Clear();
            Vector3 fall = g != null ? g.transform.position : at;
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Defeat), Colour, 3.5f);
            X.Shake(0.6f);
            for (int k = 0; k < 4; k++)
            {
                AlchemyArt.Motes((Vector2)fall + new Vector2(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(0f, 2f)), 14, AlchemyArt.Gold, 0.6f, 1.8f);
                yield return new WaitForSeconds(0.18f);
            }
            AlchemyArt.Nova(fall, 3.5f, AlchemyArt.Gold);
            ExpansionProgress.Count("golem.wins");
            string prize = AlchemistRival.Prize((Vector2)fall + new Vector2(0f, -1.5f));
            IntroUI.Show("The Golem crumbles", "Its gold runs cold across the Master's floor" + (prize != null ? "  ·  " + prize : ""), Colour, null, 4f);
            Plugin.Log.LogInfo("GOLEM defeated (tier " + r.Tier + ")" + (prize != null ? ", prize " + prize : ""));
            done(true);
        }

        internal static void SayHalf() { RivalSpeech.Say(Title, Pick(Half), Colour, 3f); }
    }

    // v2.4.84: its look: the golem drawn as the Philosopher's Golem on its own frames (PhilosopherGolemArt, worn by
    // TrueSkin), a gold outline that throbs, gold motes; in its stone phase the same frames cooled to dull grey.
    internal class GolemLook : MonoBehaviour
    {
        internal static string NextTheme; string theme;
        readonly List<Material> mats = new List<Material>(); float nextMats;
        Enemy e; float next; TrueSkin skin; bool cooled;
        internal bool Cooled
        {
            get { return cooled; }
            set
            {
                if (value == cooled || skin == null) return;
                cooled = value;
                skin.Repaint = value ? (Func<Color32[], int, int, int, Color32[]>)PhilosopherGolemArt.RepaintCooled : PhilosopherGolemArt.Repaint;
                skin.Name = value ? "PhilosopherGolemCooled" : "PhilosopherGolem";
                if (!value) SchoolShift.Wear(skin, theme); // its shift returns as it wakes
            }
        }
        void Awake()
        {
            e = GetComponent<Enemy>();
            string sheet = "SuperGolem";
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true)) if (sr != null && sr.sprite != null && sr.sprite.texture != null && (sr.sprite.texture.name == "SuperGolem" || sr.sprite.texture.name == "Golem")) { sheet = sr.sprite.texture.name; break; }
            skin = gameObject.AddComponent<TrueSkin>();
            skin.SheetName = sheet; skin.Repaint = PhilosopherGolemArt.Repaint; skin.Name = "PhilosopherGolem";
            skin.Swap = null;
            theme = NextTheme; NextTheme = null; SchoolShift.Wear(skin, theme);
        }
        void LateUpdate()
        {
            if (e == null) return;
            float k = cooled ? 0.35f : 0.75f + 0.25f * Mathf.Sin(Time.time * 3f);
            Color o = cooled ? new Color(0.35f, 0.35f, 0.38f, 1f) : new Color(1f * k, 0.8f * k, 0.32f * k, 1f);
            if (Time.time >= nextMats) { nextMats = Time.time + 1.5f; mats.Clear(); foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>()) if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_OutlineColor")) mats.Add(r.material); } // v2.4.95: cached
            foreach (Material m in mats)
            {
                if (m == null) continue;
                m.SetColor("_OutlineColor", o);
                if (m.HasProperty("_OutlineColor2")) m.SetColor("_OutlineColor2", o * 0.6f);
            }
            if (!cooled && Time.time >= next) { next = Time.time + 0.25f; AlchemyArt.Motes((Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-0.8f, 0.8f), 0.6f + UnityEngine.Random.value * 1.4f), 1, AlchemyArt.Gold, 0.3f, 0.8f); }
        }
    }

    // v2.4.84: the fight runs in sequences: molten gold, the grid, salt lanes (and the flood in phase 2), its own slams
    // between them raining molten gold from above; then it cools to stone for a few seconds: it stands still, can't hurt
    // you, and takes more damage, the window to combo it. Faster and shorter windows in phase 2.
    internal class GolemKit : MonoBehaviour
    {
        internal static GolemKit Current;
        Enemy host;
        GolemLook look;
        bool phase2;
        float floodR = 8.5f;
        Vector2 home;
        string lastState = "";
        float nextRain;
        internal bool Stone;
        internal const float StoneDamage = 1.35f;
        readonly List<GameObject> zones = new List<GameObject>();

        void Start()
        {
            host = GetComponent<Enemy>(); look = GetComponent<GolemLook>(); home = transform.position; Current = this;
            try { host.escapeRadius = 60f; host.alertRadius = 60f; host.maxAlertDistance = 60f; } catch (Exception) { } // a boss never walks back to its post
            StartCoroutine(Sequences());
        }

        internal void Clear()
        {
            StopAllCoroutines();
            SetStone(false);
            foreach (GameObject z in zones) if (z != null) Destroy(z);
            zones.Clear();
        }
        void OnDestroy() { if (Current == this) Current = null; foreach (GameObject z in zones) if (z != null) Destroy(z); }

        static bool Alive(Enemy e) { return e != null && e.health != null && e.health.CurrentHealthValue > 0; }
        static Player Foe() { return Elites.Player0; }

        void Update()
        {
            if (!Alive(host) || Foe() == null) return;
            if (!phase2 && host.health.CurrentHealthValue <= host.health.healthStat.ModifiedValue * 0.5f)
            {
                phase2 = true;
                GolemFight.SayHalf();
                X.Shake(0.5f);
                AlchemyArt.Nova(transform.position, 4f, AlchemyArt.Gold);
                IntroUI.Show("The furnace overflows", "Molten gold rises round the room", GolemFight.Colour, null, 2.5f);
            }
            // its own slam: molten gold rains from above round you
            string st = ""; try { st = host.fsm != null ? host.fsm.currentStateName ?? "" : ""; } catch (Exception) { }
            if (!Stone && st.Contains("Slam") && !lastState.Contains("Slam") && Time.time >= nextRain) { nextRain = Time.time + 2f; StartCoroutine(GoldRain(phase2 ? 12 : 8)); }
            lastState = st;
        }

        IEnumerator Sequences()
        {
            yield return new WaitForSeconds(2f);
            int round = 0;
            while (Alive(host))
            {
                float gap = phase2 ? 1.3f : 2f;
                yield return StartCoroutine(MoltenGold(phase2 ? 5 : 3));
                yield return new WaitForSeconds(gap);
                yield return StartCoroutine(Grid());
                yield return new WaitForSeconds(gap);
                yield return StartCoroutine(Lanes(phase2 ? 8 : 4));
                if (phase2 && round % 2 == 0) { yield return new WaitForSeconds(gap * 0.6f); StartCoroutine(Flood(floodR)); floodR = Mathf.Max(6f, floodR - 1f); }
                yield return new WaitForSeconds(phase2 ? 1.2f : 1.8f); // let the last of it land
                if (!Alive(host)) yield break;
                yield return StartCoroutine(StonePhase(phase2 ? 3.2f : 4.5f));
                round++;
                yield return new WaitForSeconds(phase2 ? 0.8f : 1.2f);
            }
        }

        // ---------- the stone phase: it cools to stone, the window to combo it ----------
        IEnumerator StonePhase(float secs)
        {
            SetStone(true);
            AlchemyArt.Motes((Vector2)transform.position + new Vector2(0f, 1.5f), 18, X4.Silver, 0.7f, 1.2f);
            X.Shake(0.25f);
            IntroUI.Show("It cools to stone", "Strike now", new Color(0.8f, 0.82f, 0.88f), null, 1.2f);
            for (float t = 0f; t < secs; t += 0.25f)
            {
                if (!Alive(host)) { SetStone(false); yield break; }
                if (UnityEngine.Random.value < 0.4f) AlchemyArt.Motes((Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(0.3f, 2.4f)), 1, X4.Silver, 0.3f, 0.4f);
                // the last second: gold showing through its cracks again, a warning
                if (secs - t < 1f && look != null) look.Cooled = Mathf.Repeat(t * 4f, 1f) < 0.5f;
                yield return new WaitForSeconds(0.25f);
            }
            SetStone(false);
            AlchemyArt.Nova(transform.position, 2.5f, AlchemyArt.Gold);
            AlchemyPorts.Hit(host, transform.position, 2f, 14, ElementType.Earth, 0f, false); // its gold flares back: don't stand on it
            X.Shake(0.3f);
        }

        void SetStone(bool on)
        {
            if (Stone == on && (look == null || look.Cooled == on)) return;
            Stone = on;
            if (look != null) look.Cooled = on;
            if (host == null) return;
            try
            {
                host.enabled = !on;                                  // its AI and attacks stop
                if (host.anim != null) host.anim.speed = on ? 0f : 1f; // frozen mid-pose
                if (on && host.movement != null) host.movement.EndMovement();
            }
            catch (Exception) { }
        }

        // ---------- the slam: molten gold raining from above round you ----------
        IEnumerator GoldRain(int n)
        {
            Player p = Foe(); if (p == null) yield break;
            Vector2 c = p.transform.position;
            for (int i = 0; i < n; i++)
            {
                Vector2 s = i == 0 ? c : X.Walled(c, c + UnityEngine.Random.insideUnitCircle * 5.5f);
                StartCoroutine(Drop(s, 1.1f + i * 0.08f));
            }
            yield break;
        }

        // One drop: marked on the floor, it falls from high above and splashes, leaving a small pool for a moment.
        IEnumerator Drop(Vector2 at, float delay)
        {
            X.Warn(at, 0.9f, delay, AthanorCurse.GoldTint);
            Sprite d = GolemArt.DropSprite();
            SpriteRenderer sr = TransmuteArt.Renderer("GolemGoldDrop", d, at + new Vector2(0f, 9f));
            if (sr != null) { zones.Add(sr.gameObject); sr.sortingOrder += 40; }
            for (float t = 0f; t < delay; t += Time.deltaTime)
            {
                if (sr != null) { float k = t / delay; sr.transform.position = AlchemyArt.SnapTo(at + new Vector2(0f, 9f * (1f - k * k))); }
                yield return null;
            }
            if (sr != null) { zones.Remove(sr.gameObject); Destroy(sr.gameObject); }
            if (!Alive(host)) yield break;
            AlchemyArt.Motes(at + new Vector2(0f, 0.2f), 6, AlchemyArt.Gold, 0.5f, 1.2f);
            AlchemyPorts.Hit(host, at, 0.9f, 16, ElementType.Fire, 0.15f, false);
            StartCoroutine(Pool(at, 0.9f, 3.5f));
        }

        // ---------- molten gold: globs lobbed round you, each leaving a pool ----------
        IEnumerator MoltenGold(int n)
        {
            Player p = Foe(); if (p == null) yield break;
            List<Vector2> spots = new List<Vector2>();
            Vector2 c = p.transform.position;
            spots.Add(c);
            for (int i = 1; i < n; i++) spots.Add(X.Walled(c, c + UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(1.6f, 3.4f)));
            foreach (Vector2 s in spots) X.Warn(s, 1.2f, 0.9f, AthanorCurse.GoldTint);
            AlchemyArt.Motes((Vector2)transform.position + new Vector2(0f, 2f), 12, AlchemyArt.Gold, 0.5f, 2f);
            yield return new WaitForSeconds(0.9f);
            foreach (Vector2 s in spots)
            {
                if (!Alive(host)) yield break;
                AlchemyArt.Nova(s, 1.2f, AlchemyArt.Gold);
                AlchemyPorts.Hit(host, s, 1.2f, 20, ElementType.Fire, 0.2f, false);
                StartCoroutine(Pool(s, 1.5f, 9f));
                yield return new WaitForSeconds(0.06f);
            }
        }

        // A pool of molten gold: it burns (and so transmutes) whoever stands in it, then cools away.
        IEnumerator Pool(Vector2 at, float R, float secs)
        {
            Sprite[] f = GolemArt.Pools();
            SpriteRenderer sr = TransmuteArt.Renderer("GolemGoldPool", f[0], at);
            if (sr == null) yield break;
            zones.Add(sr.gameObject);
            float sc = R * 2f / (GolemArt.PoolW / AlchemyArt.PPU);
            sr.transform.localScale = new Vector3(sc, sc, 1f);
            sr.sortingOrder = -31990; // on the floor, under everyone
            float nextBurn = 0.5f;
            for (float t = 0f; t < secs && sr != null; t += Time.deltaTime)
            {
                if (!Alive(host)) break;
                sr.sprite = f[(int)(t / 0.22f) % GolemArt.PoolFrames];
                float fadeIn = Mathf.Min(1f, t / 0.2f), fadeOut = Mathf.Clamp01((secs - t) / 0.8f);
                sr.color = new Color(1f, 1f, 1f, fadeIn * fadeOut);
                if (t >= nextBurn && fadeOut > 0.5f)
                {
                    nextBurn = t + 0.6f;
                    AlchemyPorts.Hit(host, at, R * 0.85f, 7, ElementType.Fire, 0.1f, false);
                    if (UnityEngine.Random.value < 0.5f) AlchemyArt.Motes(at + UnityEngine.Random.insideUnitCircle * R * 0.6f, 2, AlchemyArt.Gold, 0.2f, 0.9f);
                }
                yield return null;
            }
            if (sr != null) { zones.Remove(sr.gameObject); Destroy(sr.gameObject); }
        }

        // ---------- the grid: a checker of circles round you, one half then the other ----------
        IEnumerator Grid()
        {
            Player p = Foe(); if (p == null) yield break;
            const float cell = 2.6f;
            Vector2 c = p.transform.position;
            int ox = Mathf.RoundToInt(c.x / cell), oy = Mathf.RoundToInt(c.y / cell);
            for (int half = 0; half < 2; half++)
            {
                List<Vector2> spots = new List<Vector2>();
                for (int gy = -3; gy <= 3; gy++) for (int gx = -3; gx <= 3; gx++)
                {
                    if (((gx + gy) & 1) != half) continue;
                    Vector2 s = new Vector2((ox + gx) * cell, (oy + gy) * cell);
                    if ((s - c).magnitude > 7.5f) continue;
                    spots.Add(s);
                }
                foreach (Vector2 s in spots) { X.Warn(s, 1.25f, 1.2f, AthanorCurse.GoldTint); AlchemyArt.Circle(AlchemyArt.Design.Squared, s, 1.2f, 1.3f, AlchemyArt.Gold, null, null, 5f, AlchemyArt.GSalt); }
                yield return new WaitForSeconds(1.2f);
                if (!Alive(host)) yield break;
                foreach (Vector2 s in spots)
                {
                    AlchemyPorts.Hit(host, s, 1.25f, 18, ElementType.Earth, 0.15f, false);
                    GildedFx.Sparks(s + new Vector2(0f, 0.3f), 1, AlchemyArt.Gold.Light, 1f);
                }
                X.Shake(0.2f);
                yield return new WaitForSeconds(0.35f);
            }
        }

        // ---------- salt lanes: lines of salt crystals bursting out from it, standing a moment ----------
        IEnumerator Lanes(int n)
        {
            Vector2 from = transform.position;
            float a0 = UnityEngine.Random.Range(0f, 360f);
            List<Vector2> spots = new List<Vector2>();
            for (int k = 0; k < n; k++)
            {
                float a = (a0 + k * 360f / n) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 end = X.Walled(from, from + dir * 9.5f);
                float len = (end - from).magnitude;
                for (float d = 1.6f; d <= len; d += 1.1f) spots.Add(from + dir * d);
            }
            foreach (Vector2 s in spots) X.Warn(s, 0.55f, 0.85f, new Color(0.92f, 0.94f, 1f));
            yield return new WaitForSeconds(0.85f);
            if (!Alive(host)) yield break;
            foreach (Vector2 s in spots) AlchemyArt.Spike(s, 14 + UnityEngine.Random.Range(0, 6), 3f, X4.Silver);
            X.Shake(0.3f);
            for (float t = 0f; t < 3f; t += 0.5f)
            {
                if (!Alive(host)) yield break;
                foreach (Vector2 s in spots) AlchemyPorts.Hit(host, s, 0.55f, t == 0f ? 16 : 6, ElementType.Earth, 0f, false);
                yield return new WaitForSeconds(0.5f);
            }
        }

        // ---------- the flood (phase 2): a ring of molten gold round the room's edge ----------
        IEnumerator Flood(float R)
        {
            int n = Mathf.RoundToInt(2f * Mathf.PI * R / 2.2f);
            List<Vector2> spots = new List<Vector2>();
            for (int k = 0; k < n; k++)
            {
                float a = k * Mathf.PI * 2f / n;
                Vector2 s = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R;
                spots.Add(s);
                // and a second ring beyond it, so the edge is solid
                spots.Add(home + new Vector2(Mathf.Cos(a + 0.12f), Mathf.Sin(a + 0.12f)) * (R + 2.2f));
            }
            foreach (Vector2 s in spots) X.Warn(s, 1.3f, 1.4f, AthanorCurse.GoldTint);
            yield return new WaitForSeconds(1.4f);
            if (!Alive(host)) yield break;
            foreach (Vector2 s in spots) { AlchemyPorts.Hit(host, s, 1.3f, 14, ElementType.Fire, 0.1f, false); StartCoroutine(Pool(s, 1.5f, 11f)); }
            X.Shake(0.4f);
        }
    }

    // Its stone phase: hits on it land harder (the window to combo).
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class GolemStoneDamagePatch
    {
        static void Prefix(Health __instance, AttackInfo __0, out int __state)
        {
            __state = -1;
            try
            {
                GolemKit k = GolemKit.Current;
                if (k == null || !k.Stone || __0 == null || __instance == null || __instance.gameObject != k.gameObject) return;
                __state = __0.damage; __0.damage = Mathf.CeilToInt(__0.damage * GolemKit.StoneDamage);
            }
            catch (Exception) { }
        }
        static void Postfix(AttackInfo __0, int __state) { if (__state >= 0 && __0 != null) __0.damage = __state; }
    }

    // The golem's pools of molten gold, drawn in code: a flat puddle with a bright rim, a hot core and bubbles (3 frames).
    internal static class GolemArt
    {
        internal const int PoolW = 48, PoolH = 24, PoolFrames = 3;
        static Sprite drop;
        internal static Sprite DropSprite()
        {
            if (drop != null) return drop;
            const int w = 7, h = 12;
            int[] ramp = { 0x8A5A16, 0xE09A2A, 0xFFC850, 0xFFF4C8 };
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                // a teardrop, round at the bottom (y = 0 is the bottom row here), pointed at the top
                float cx = 3f, r = y < 4 ? 3.2f : 3.2f * (1f - (y - 3) / 9f);
                float dx = x + 0.5f - 0.5f - cx, dy = y < 4 ? y + 0.5f - 3.2f : 0f;
                if (dx * dx + dy * dy > r * r) continue;
                int t = dx < -1f && y >= 2 && y <= 5 ? 3 : dx > 1.5f || y == 0 ? 0 : y > 7 ? 1 : 2;
                int c = ramp[t];
                px[y * w + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
            }
            Texture2D tx = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_GolemDrop" };
            tx.SetPixels32(px); tx.Apply(false, true);
            drop = Sprite.Create(tx, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), AlchemyArt.PPU);
            return drop;
        }

        static Sprite[] pools;
        internal static Sprite[] Pools()
        {
            if (pools != null) return pools;
            int[] ramp = { 0x6A3A0C, 0xA8641A, 0xE09A2A, 0xFFC850, 0xFFE89A, 0xFFF8DC };
            pools = new Sprite[PoolFrames];
            for (int f = 0; f < PoolFrames; f++)
            {
                Color32[] px = new Color32[PoolW * PoolH];
                for (int y = 0; y < PoolH; y++) for (int x = 0; x < PoolW; x++)
                {
                    float dx = (x + 0.5f - PoolW / 2f) / (PoolW / 2f), dy = (y + 0.5f - PoolH / 2f) / (PoolH / 2f);
                    float wob = 0.06f * Mathf.Sin(Mathf.Atan2(dy, dx) * 5f + f * 2.1f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy) - wob;
                    if (r > 1f) continue;
                    int tone;
                    if (r > 0.9f) tone = 1;                              // the cooling crust at the edge
                    else if (r > 0.8f) tone = 3;                         // the bright rim
                    else tone = r < 0.35f ? 4 : 2 + ((x + y + f) % 5 == 0 ? 1 : 0); // the hot core
                    if (dy > 0.2f && r < 0.8f) tone = Math.Max(1, tone - 1); // its far side darker (y is up here: lower half nearer)
                    int c = ramp[tone];
                    px[y * PoolW + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)(r > 0.9f ? 200 : 235));
                }
                // bubbles
                for (int k = 0; k < 4; k++)
                {
                    int bx = 10 + (k * 37 + f * 11) % 28, by = 6 + (k * 23 + f * 7) % 12;
                    int c = ramp[5];
                    if (px[by * PoolW + bx].a > 0) px[by * PoolW + bx] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                    if (bx + 1 < PoolW && px[by * PoolW + bx + 1].a > 0) px[by * PoolW + bx + 1] = new Color32(0xE0, 0x9A, 0x2A, 255);
                }
                Texture2D t = new Texture2D(PoolW, PoolH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HB_GolemPool" + f };
                t.SetPixels32(px); t.Apply(false, true);
                pools[f] = Sprite.Create(t, new Rect(0, 0, PoolW, PoolH), new Vector2(0.5f, 0.5f), AlchemyArt.PPU);
            }
            return pools;
        }
    }
}
