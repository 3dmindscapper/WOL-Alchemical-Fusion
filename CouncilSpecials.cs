using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.3.18: two fights that take a Council member's place in its own room: the Shade and Ouroboros.
    // The member is still spawned by the room (BossRoomEventHandler.BossIntro) and stays its official boss: it is
    // hidden and frozen the moment it exists (as Sura is for the final champions), our fight runs, and when it's won
    // the member is put into its Dead state, so the room's own Update plays the outro, the chest and the exit.
    // The member's dialogue is skipped (playBossDialog off): the fight has its own cards and lines.
    internal enum CouncilSpecial { None, Shade, Ouroboros, BoneWyrm, Golem, Herald, Seraph, PrismEye } // v2.4.91: Radiance's and Prism's // v2.4.87: the Chaos tier's boss // v2.4.83: the Athanor's boss // v2.4.77: the Ossuary's boss

    internal static class CouncilSpecials
    {
        internal static CouncilSpecial ForceNext = CouncilSpecial.None; // test keys (Alt+S, Alt+U)
        internal static BossRoomEventHandler Claimed;

        internal static bool PureBegun
        {
            get
            {
                try { foreach (string id in InfusionUnlocks.UnlockedIds) if (InfusionUnlocks.IsPureUnlocked(id)) return true; } catch (Exception) { }
                return false;
            }
        }

        // Which special fight (if any) this Council room holds. Never with a variant / infused member, never in boss rush.
        internal static CouncilSpecial Pick(int tier)
        {
            if (ForceNext != CouncilSpecial.None) { CouncilSpecial f = ForceNext; ForceNext = CouncilSpecial.None; return f; }
            if (Level.isBossRushMode) return GameModes.AlchemicalRush ? GameModes.RushCouncil() : CouncilSpecial.None; // v2.4.1
            if (BoneWyrmFight.TierHasOssuary(tier)) return CouncilSpecial.BoneWyrm; // v2.4.77: a tier that had the Ossuary ends with its boss
            if (GolemFight.TierHasAthanor(tier)) return CouncilSpecial.Golem;       // v2.4.83: and the Athanor with its own
            if (HeraldFight.TierIsChaos(tier)) return CouncilSpecial.Herald;        // v2.4.87: and the Chaos tier with the Herald of Sura
            if (SeraphFight.TierIsRadiance(tier)) return CouncilSpecial.Seraph;     // v2.4.91
            if (PrismEyeFight.TierIsPrism(tier)) return CouncilSpecial.PrismEye;    // v2.4.91
            if (CouncilCorruption.CouncilVariant(tier) != StageVariant.None) return CouncilSpecial.None;
            float hard = GameModes.HardScale; // v2.4.1: Hard Work
            if (tier == 2 && InfusedStages.Unlocked && (PactModifiers.OuroborosBound || UnityEngine.Random.value < Plugin.OuroborosChance.Value * hard)) return CouncilSpecial.Ouroboros; // v2.4.3: Pact, Ouroboros Bound
            if (PureBegun && UnityEngine.Random.value < Plugin.ShadeChance.Value * hard) return CouncilSpecial.Shade;
            return CouncilSpecial.None;
        }

        internal static string PrefixOf(ElementType? el)
        {
            if (!el.HasValue) return "Flame";
            switch (el.Value)
            {
                case ElementType.Fire: return "Flame";
                case ElementType.Water: case ElementType.Ice: return "Frost";
                case ElementType.Earth: return "Earth";
                case ElementType.Air: return "Wind";
                default: return "Thunder";
            }
        }

        // The five members, by the room's boss ID, and the prefab each room loads.
        internal static readonly string[] Members = { "FireBoss", "IceBoss", "EarthBoss", "AirBoss", "LightningBoss" };
        internal static string PrefabPath(string id) { return "Assets/Prefabs/Bosses/" + id + ".prefab"; }
        internal static string MemberPrefix(string id) { return PrefixOf(CouncilCorruption.OwnElement(id)); }
    }

    // Before the Council variant patch (higher priority): a special fight claims the room, and the variant setup skips it.
    [HarmonyPatch(typeof(BossRoomEventHandler), "Start")]
    static class CouncilSpecialStartPatch
    {
        [HarmonyPriority(Priority.High)]
        static void Postfix(BossRoomEventHandler __instance)
        {
            try
            {
                CouncilSpecials.Claimed = null;
                if (__instance is FinalBossRoomEventHandler) return;
                CouncilSpecial s = CouncilSpecials.Pick(GameController.tierCount);
                if (s == CouncilSpecial.None) return;
                CouncilSpecials.Claimed = __instance;
                try { Traverse.Create(__instance).Field("playBossDialog").SetValue(false); } catch (Exception) { }
                CouncilSpecialRunner r = __instance.gameObject.AddComponent<CouncilSpecialRunner>();
                r.Room = __instance;
                r.Kind = s;
                Plugin.Log.LogInfo("COUNCIL special fight: " + s + " (tier " + GameController.tierCount + ")");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("COUNCIL special setup failed: " + ex.Message); }
        }
    }

    internal class CouncilSpecialRunner : MonoBehaviour
    {
        public BossRoomEventHandler Room;
        public CouncilSpecial Kind;
        Boss member;
        bool started, finished;

        internal string MemberId { get { try { return Traverse.Create(Room).Field("bossID").GetValue<string>(); } catch (Exception) { return null; } } }
        internal Vector3 SpawnAt { get { try { return Traverse.Create(Room).Field("bossSpawnPosition").GetValue<Vector3>(); } catch (Exception) { return transform.position; } } }
        internal int Tier { get { return Mathf.Max(0, GameController.tierCount); } }

        void Update()
        {
            if (Room == null || finished) return;
            Traverse tr = Traverse.Create(Room);
            Boss b = tr.Field("boss").GetValue() as Boss;
            if (b != null) { member = b; Hide(b); }
            if (started || b == null || !tr.Field("bossSpawned").GetValue<bool>()) return;
            started = true;
            StartCoroutine(Run());
        }

        // Every frame until the fight is won: its intro states and its bar's FadeIn turn things back on.
        static void Hide(Boss b)
        {
            b.enabled = false;
            if (b.health != null) { b.health.invulnerable = true; b.health.showDamageNumbers = false; }
            foreach (Renderer r in b.GetComponentsInChildren<Renderer>(true)) if (r.enabled) r.enabled = false;
            foreach (Collider2D c in b.GetComponentsInChildren<Collider2D>(true)) if (c.enabled) c.enabled = false;
            try { if (b.healthBar != null && b.healthBar.gameObject.activeSelf) b.healthBar.gameObject.SetActive(false); } catch (Exception) { }
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(0.4f);
            StageVariant arena = Kind == CouncilSpecial.BoneWyrm ? StageVariant.Necro : Kind == CouncilSpecial.Golem ? StageVariant.Athanor : Kind == CouncilSpecial.Herald ? StageVariant.Chaos : Kind == CouncilSpecial.Seraph ? StageVariant.Radiant : Kind == CouncilSpecial.PrismEye ? StageVariant.Prism : StageVariant.None;
            if (arena != StageVariant.None) StartCoroutine(DrawArena(arena)); // v2.4.84: the arena drawn as the boss's stage
            bool won = false;
            // v2.4.92: our bosses speak in the game's dialog box first, as the Masters do (their shift remarked on)
            string shift = SchoolShift.For(Tier);
            if (BossLines.Speaks(Kind))
            {
                BossDialog.Active = true;
                yield return StartCoroutine(BossDialog.Play(Room, ShiftedTitle(Kind, shift), BossPortraits.Boss(Kind, shift, null, false), BossLines.Intro(Kind, shift)));
            }
            if (Kind == CouncilSpecial.Shade) yield return StartCoroutine(ShadeFight.Run(this, ok => won = ok));
            else if (Kind == CouncilSpecial.BoneWyrm) yield return StartCoroutine(BoneWyrmFight.Run(this, ok => won = ok)); // v2.4.77
            else if (Kind == CouncilSpecial.Golem) yield return StartCoroutine(GolemFight.Run(this, ok => won = ok));       // v2.4.83
            else if (Kind == CouncilSpecial.Herald) yield return StartCoroutine(HeraldFight.Run(this, ok => won = ok));     // v2.4.87
            else if (Kind == CouncilSpecial.Seraph) yield return StartCoroutine(SeraphFight.Run(this, ok => won = ok));     // v2.4.91
            else if (Kind == CouncilSpecial.PrismEye) yield return StartCoroutine(PrismEyeFight.Run(this, ok => won = ok)); // v2.4.91
            else yield return StartCoroutine(OuroborosFight.Run(this, ok => won = ok));
            if (!won) { BossDialog.Active = false; yield break; } // the player fell: the room handles that
            if (BossLines.Speaks(Kind)) { yield return new WaitForSeconds(0.8f); yield return StartCoroutine(BossDialog.Play(Room, ShiftedTitle(Kind, shift), BossPortraits.Boss(Kind, shift, null, false), BossLines.Parting(Kind, shift))); }
            BossDialog.Active = false;
            finished = true;
            if (Kind == CouncilSpecial.Shade || Kind == CouncilSpecial.Ouroboros) ExpansionProgress.Count(Kind == CouncilSpecial.Shade ? "shade.wins" : "ouroboros.wins"); // v2.4.35 (the Wyrm counts its own)
            yield return new WaitForSeconds(1.2f);
            if (member != null)
            {
                Plugin.Log.LogInfo("COUNCIL special fight won: the member's victory goes to the room");
                try { if (member.health != null) member.health.invulnerable = false; member.fsm.ChangeState("Dead", false); }
                catch (Exception ex) { Plugin.Log.LogWarning("COUNCIL special: could not finish the member: " + ex.Message); }
                // v2.3.19: the room declares the victory on its Dead state, then (BossOutro) waits for the member to leave
                // the scene, which its own (frozen) outro would do. It leaves now: the room opens its chest and exit.
                Traverse tr = Traverse.Create(Room);
                float until = Time.time + 4f;
                while (Room != null && Time.time < until && !tr.Field("bossDefeated").GetValue<bool>()) yield return null;
                yield return new WaitForSeconds(0.5f);
                if (member != null)
                {
                    try { if (member.healthBar != null) Destroy(member.healthBar.gameObject); } catch (Exception) { }
                    try { GameController.enemies.Remove(member.gameObject); } catch (Exception) { }
                    Destroy(member.gameObject);
                }
                Plugin.Log.LogInfo("COUNCIL special: victory " + (Room != null && tr.Field("bossDefeated").GetValue<bool>() ? "declared, the member leaves (chest and exit next)" : "NOT declared"));
            }
            Bounties.Report(BountyKind.Rival, null);
        }

        // v2.4.84: the Council arena of a replaced element drawn as its stage (the crypt, the Athanor's marble and brass), its
        // lights to match; after the scene change's own revert (as the Corrupted Council does).
        IEnumerator DrawArena(StageVariant v)
        {
            while (Time.timeSinceLevelLoad < 1.7f) yield return null;
            try { ChaosStages.Apply(true, v); Plugin.Log.LogInfo("COUNCIL arena drawn as " + v); } catch (Exception ex) { Plugin.Log.LogWarning("COUNCIL arena: " + ex.Message); }
        }

        internal static string ShiftedTitle(CouncilSpecial k, string shift) { string t = BossLines.Title(k); return shift == null || t == null ? t : t.Replace("The ", "The " + SchoolShift.Adjective(shift) + " "); }

        internal static bool PlayerDown() { Player p = Elites.Player0; return p == null || p.IsDead; }
        internal static bool Alive(Enemy e) { return e != null && e.health != null && e.health.CurrentHealthValue > 0; }
    }

    // ---------- the Shade ----------
    // A hollow wizard, the member's echo: a rival (Hard) of the member's element, dark violet and half transparent,
    // trailing after-images. Every few seconds a purple poison pool (the game's PoisonCircle) opens under you; standing
    // in one suspends your infused versions (Infusion.Drained) until a moment after you step out.
    internal static class ShadeFight
    {
        internal static readonly Color Colour = new Color(0.62f, 0.55f, 0.85f);
        internal const float Alpha = 0.55f;

        static readonly string[] GreetLines =
        {
            "I studied under them too. I just never got to stop.",
            "The Master is resting. You'll have to make do with what's left of me.",
            "Your arcana are so bright. Let me take some of that colour off your hands.",
        };
        static readonly string[] DefeatLines =
        {
            "Finally... I can fade properly.",
            "Tell the Master I tried to keep its seat warm.",
            "Colour suits you. Keep it.",
        };

        internal static IEnumerator Run(CouncilSpecialRunner r, Action<bool> done)
        {
            string id = r.MemberId;
            string prefix = CouncilSpecials.MemberPrefix(id);
            Vector3 at = r.SpawnAt;
            ArcanosBridge.Fx("Teletransporte", at);
            Enemy shade = Rivals.Spawn(at, prefix, RivalTier.Hard);
            if (shade == null) { done(true); yield break; }
            RivalMarker mk = shade.GetComponent<RivalMarker>();
            if (mk != null) mk.NoChest = true;
            yield return null; // Start + hostile setup
            yield return null;
            if (shade == null) { done(true); yield break; }
            Look(shade);
            try { Color ec = ElementalGiants.ElementColor(prefix); Color32 e32 = ec; RobeArt.Dress(shade, RobeArt.ShadeFor(prefix, (e32.r << 16) | (e32.g << 8) | e32.b)); } catch (Exception) { } // v2.4.48: its own torn robe
            shade.gameObject.AddComponent<ShadeTrail>();
            string title = "The Shade of the " + ElementalGiants.ElementColorName(prefix) + " Master";
            yield return r.StartCoroutine(Rivals.Intro(shade, title, "In the Master's place  ·  its pools drain your infusions while you stand in them"));
            RivalSpeech.Say(title, GreetLines[UnityEngine.Random.Range(0, GreetLines.Length)], Colour);
            ShadePools pools = shade.gameObject.AddComponent<ShadePools>();
            pools.Owner = shade;
            while (CouncilSpecialRunner.Alive(shade))
            {
                if (CouncilSpecialRunner.PlayerDown()) { done(false); yield break; }
                yield return new WaitForSeconds(0.25f);
            }
            RivalSpeech.Say(title, DefeatLines[UnityEngine.Random.Range(0, DefeatLines.Length)], Colour, 3f);
            // Its reward besides the member's chest: a fused or dual arcana of the member's element.
            Vector2 drop = (Vector2)at + new Vector2(0f, -1.5f);
            ElementType el = ElementalNeutrals.ElementOf(prefix);
            string raw = Infusion.Name(el);
            if (UnityEngine.Random.value < 0.4f)
            {
                List<ElementType> others = new List<ElementType> { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning };
                others.RemoveAll(o => Infusion.Name(o) == Infusion.Name(el));
                raw += "+" + Infusion.Name(others[UnityEngine.Random.Range(0, others.Count)]);
            }
            DropVersion(drop, raw, prefix);
            done(true);
        }

        // An unlocked arcana you don't hold, not of the version's own element, carrying the version.
        // A version name: one element (not notPrefix's), or a dual of two different ones.
        internal static string RandomVersion(string notPrefix, bool dual)
        {
            List<ElementType> els = new List<ElementType> { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning };
            if (notPrefix != null) els.RemoveAll(x => x == ElementalNeutrals.ElementOf(notPrefix));
            ElementType a = els[UnityEngine.Random.Range(0, els.Count)];
            if (!dual) return Infusion.Name(a);
            els.Remove(a);
            return Infusion.Name(a) + "+" + Infusion.Name(els[UnityEngine.Random.Range(0, els.Count)]);
        }

        internal static string DropVersion(Vector2 at, string raw, string notPrefix)
        {
            HashSet<string> held = TomiInfusion.HeldIds();
            List<string> ids = new List<string>();
            foreach (ArcanaDef d in ArcanaCatalog.Pool("Chaos"))
                if (d.Port == ArcanosPort.None && !d.Basic && d.Element != notPrefix && !held.Contains(d.SkillID) && ArcanosBridge.Unlocked(d.SkillID) && !ids.Contains(d.SkillID)) ids.Add(d.SkillID);
            if (ids.Count == 0) return null;
            string id = ids[UnityEngine.Random.Range(0, ids.Count)];
            if (raw.Contains("+")) { string[] p = raw.Split('+'); if (p[0] == p[1]) raw = p[0]; }
            Infusion.SetPendingRaw(id, raw);
            try { LootManager.DropSkill(at, 1, id, 0f, 0f, null, false, false); } catch (Exception) { return null; }
            Plugin.Log.LogInfo("VERSION reward: " + id + " (" + raw + ")");
            return id;
        }

        // Dark violet, half transparent: its palette on a dark ramp, its sprites faded through their colour.
        internal static void Look(Enemy e)
        {
            RecolorEngine.RecolorBody(e, "Chaos~Pure", false);
            foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null) continue;
                Color c = sr.color; c.a = Alpha; sr.color = c;
                try { if (sr.sharedMaterial != null && sr.material.HasProperty("_Color")) { Color m = sr.material.GetColor("_Color"); m.a = Alpha; sr.material.SetColor("_Color", m); } } catch (Exception) { }
                try { if (sr.material.HasProperty("_OutlineColor")) sr.material.SetColor("_OutlineColor", new Color(0.45f, 0.3f, 0.7f, 0.6f)); } catch (Exception) { }
            }
        }
    }

    // Faint violet after-images while it moves.
    internal class ShadeTrail : MonoBehaviour
    {
        Enemy enemy;
        Vector3 last;
        float next;

        void Start() { enemy = GetComponent<Enemy>(); last = transform.position; }

        void Update()
        {
            if (enemy == null || enemy.health == null || enemy.health.CurrentHealthValue <= 0) return;
            if (Time.time < next || (transform.position - last).sqrMagnitude < 0.0004f) { last = transform.position; return; }
            next = Time.time + 0.12f;
            last = transform.position;
            SpriteRenderer src = enemy.spriteRenderer;
            if (src == null || src.sprite == null) return;
            GameObject go = new GameObject("HB_ShadeAfterImage");
            go.transform.position = src.transform.position;
            go.transform.rotation = src.transform.rotation;
            go.transform.localScale = src.transform.lossyScale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = src.sprite;
            sr.flipX = src.flipX;
            sr.sortingLayerID = src.sortingLayerID;
            sr.sortingOrder = src.sortingOrder - 1;
            Color tint = new Color(0.55f, 0.45f, 0.85f, 0.32f);
            sr.color = tint;
            EliteGhost.UsePalette(sr, src, tint);
            go.AddComponent<FadeOut>().Seconds = 0.45f;
        }
    }

    // The pools: the game's purple poison circle, opened under the player every few seconds (a casting circle first),
    // lasting 6s. While the player stands in one, Infusion.Drained (and for 1.5s after stepping out).
    internal class ShadePools : MonoBehaviour
    {
        public Enemy Owner;
        const float Radius = 2.2f, Life = 6f, Warn = 0.8f;
        struct Pool { public Vector2 at; public float until; public PoisonCircle fx; }
        readonly List<Pool> pools = new List<Pool>();
        float nextPool, drainUntil;
        bool wasDrained;
        static bool told;

        void Start() { nextPool = Time.time + 2.5f; }

        void Update()
        {
            float now = Time.time;
            bool alive = Owner != null && Owner.health != null && Owner.health.CurrentHealthValue > 0;
            Player p = Elites.Player0;
            if (alive && p != null && now >= nextPool && pools.Count < 4)
            {
                nextPool = now + UnityEngine.Random.Range(3.5f, 5f);
                StartCoroutine(Open((Vector2)p.transform.position + UnityEngine.Random.insideUnitCircle * 1.2f));
            }
            for (int i = pools.Count - 1; i >= 0; i--)
                if (now >= pools[i].until || !alive) { Close(pools[i]); pools.RemoveAt(i); }
            bool inside = false;
            if (p != null) foreach (Pool pl in pools) if (Vector2.Distance(p.transform.position, pl.at) <= Radius) { inside = true; break; }
            if (inside) drainUntil = now + 1.5f;
            SetDrained(alive && now < drainUntil, p);
        }

        void SetDrained(bool on, Player p)
        {
            if (on == wasDrained) return;
            wasDrained = on;
            Infusion.Drained = on;
            if (on && !told) { told = true; IntroUI.Show("Your arcana fade", "The Shade's pool drains your infusions  ·  step out to get them back", ShadeFight.Colour, null, 2.5f); }
            if (p != null) try { HitFlair.Spawn(p.transform.position + new Vector3(0f, 0.6f, 0f), on ? ElementType.Chaos : ElementType.Neutral, null); } catch (Exception) { }
            if (on && p != null) StartCoroutine(Fade(p));
            Plugin.Log.LogInfo("SHADE drain " + (on ? "on" : "off"));
            RefreshIcons(p);
        }

        // While drained: a faint violet tint pulses on the player (its sprite colour), back to white after.
        IEnumerator Fade(Player p)
        {
            SpriteRenderer sr = p != null ? p.spriteRenderer : null;
            if (sr == null) yield break;
            while (wasDrained && sr != null)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
                sr.color = Color.Lerp(Color.white, new Color(0.7f, 0.55f, 0.95f), 0.35f + 0.25f * k);
                yield return null;
            }
            if (sr != null) sr.color = Color.white;
        }

        static void RefreshIcons(Player p)
        {
            if (p == null || p.assignedSkills == null) return;
            foreach (Player.SkillState s in p.assignedSkills) if (s != null) try { p.AnnounceSkillChanged(s); } catch (Exception) { }
        }

        IEnumerator Open(Vector2 at)
        {
            try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
            try { CastingCirclePool.Spawn("Draw", (Vector3)at, false, null, false, true, Warn, Radius * 2f, Radius * 2f, (Color?)CastingCircle.enemyColor, 0f); } catch (Exception) { }
            yield return new WaitForSeconds(Warn);
            PoisonCircle fx = null;
            try
            {
                GameObject prefab = PoisonCircle.Prefab;
                if (prefab != null)
                {
                    GameObject go = Instantiate(prefab, at, Quaternion.identity);
                    fx = go.GetComponent<PoisonCircle>();
                    if (fx != null) fx.Play(at, Radius, PoisonType.Purple);
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("SHADE pool failed: " + ex.Message); }
            pools.Add(new Pool { at = at, until = Time.time + Life, fx = fx });
            if (fx != null) StartCoroutine(PlayNextFrame(fx, at)); // v2.3.19: its own Start reset it when played at once
        }

        static IEnumerator PlayNextFrame(PoisonCircle fx, Vector2 at)
        {
            yield return null;
            yield return null;
            if (fx != null) try { fx.Play(at, Radius, PoisonType.Purple); } catch (Exception) { }
        }

        static void Close(Pool p)
        {
            if (p.fx == null) return;
            try { p.fx.Stop(); } catch (Exception) { }
            try { Destroy(p.fx.gameObject, 2f); } catch (Exception) { }
        }

        void OnDestroy()
        {
            foreach (Pool p in pools) Close(p);
            pools.Clear();
            if (wasDrained) { Infusion.Drained = false; RefreshIcons(Elites.Player0); }
            ClearTint();
        }

        static void ClearTint() { Player p = Elites.Player0; if (p != null && p.spriteRenderer != null) p.spriteRenderer.color = Color.white; }

        void OnDisable() { if (wasDrained) { wasDrained = false; Infusion.Drained = false; RefreshIcons(Elites.Player0); } ClearTint(); }
    }

    // v2.3.19: the drain on hits. An infused arcana's attack info was converted once (element, status, +10%) and is
    // reused, so suspending the version alone changed nothing. While drained, a player hit from an arcana that has a
    // version lands plain: its own element, no status, no infusion bonus (Pure: its element kept, no status). Low
    // priority on the way in (after the Pure / dual patches set the hit), high on the way out.
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class ShadeDrainHitPatch
    {
        internal struct Saved { public bool on; public AttackInfo info; public ElementType el; public int dmg; public float burn, slow, poison, shock, freeze, chaos; }

        [HarmonyPriority(Priority.Low)]
        static void Prefix(Health __instance, AttackInfo __0, ref Saved __state)
        {
            __state = default(Saved);
            if (!Infusion.Drained || __0 == null || !(__0.entity is Player) || __instance == null || __instance.GetComponentInParent<Player>() != null) return;
            try
            {
                string id = __0.skillID;
                bool pure, versioned;
                Infusion.Drained = false;
                try { ElementType x; pure = Infusion.IsPure(id); versioned = pure || Infusion.TryGet(id, out x); }
                finally { Infusion.Drained = true; }
                if (!versioned) return;
                __state = new Saved { on = true, info = __0, el = __0.elementType, dmg = __0.damage, burn = __0.burnChance, slow = __0.slowChance, poison = __0.poisonChance, shock = __0.shockChance, freeze = __0.freezeChance, chaos = __0.chaosChance };
                __0.burnChance = __0.slowChance = __0.poisonChance = __0.shockChance = __0.freezeChance = __0.chaosChance = 0f;
                if (!pure)
                {
                    Player p = __0.entity as Player;
                    Player.SkillState s = null;
                    try { if (p != null && p.skillsDict != null && id != null && p.skillsDict.ContainsKey(id)) s = p.skillsDict[id]; } catch (Exception) { }
                    __0.elementType = s != null ? s.element : ElementType.Neutral;
                    __0.damage = Mathf.Max(1, Mathf.RoundToInt(__0.damage / Infusion.DamageBonus));
                }
            }
            catch (Exception) { }
        }

        [HarmonyPriority(Priority.High)]
        static void Postfix(ref Saved __state)
        {
            if (!__state.on || __state.info == null) return;
            AttackInfo i = __state.info;
            i.elementType = __state.el; i.damage = __state.dmg;
            i.burnChance = __state.burn; i.slowChance = __state.slow; i.poisonChance = __state.poison; i.shockChance = __state.shock; i.freezeChance = __state.freeze; i.chaosChance = __state.chaos;
        }
    }
}