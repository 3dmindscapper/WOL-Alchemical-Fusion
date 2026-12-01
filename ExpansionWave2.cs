using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.37: the Alchemy element (LegendAPI's element system, as WoL Arcanos adds Radiant and Prism): its own page in
    // Tomi's and Tomix's books for the element-shifting arcana. Its page icon is BepInEx/plugins/<mod>/icons/AlchemyElement.png
    // if you add one, else the Babylon Scales card recoloured white-gold.
    internal static class AlchemyElement
    {
        internal static ElementType? Value;
        static readonly HashSet<string> Members = new HashSet<string>
        {
            "AlchemicalXTransmutation", "AlchemicalXElementTheft", "AlchemicalXGreatWork", "AlchemicalXDistillation", "AlchemicalXHomunculus", "AlchemicalXDecomposition", "AlchemicalXCitrine", "AlchemicalXRebisTether", // v2.4.43: alchemy, not Chaos
            "AlchemicalXEchoLastRun", // v2.4.49
        };

        // v2.4.38: neither LegendAPI nor the game draws a page for a new element (WoL Arcanos draws its own two).
        // v2.4.39: with Arcanos installed, Alchemy joins Arcanos' pages (AlchemyBook).
        // v2.4.40: without it, the mod draws the page itself (AlchemyPage). If neither works out these arcana stay on the
        // Chaos page (filed under a page-less element they'd vanish from the books).
        internal static bool PageReady;

        // v2.4.51: the page opens with your first win over the Primordial Alchemist ("you learned alchemy from the one
        // who invented it"). Until then its arcana are filed on the Chaos page, as they were before 2.4.37. Test: Alt+R
        // (every robe) opens it too, since test mode saves no wins.
        internal static bool Open { get { return Progress.GetInt("alchemist.wins") > 0 || Progress.GetBool("mantle.unlocked") || TestKeys.AllRobes; } }

        internal static bool IsMember(string id) { return id != null && (Members.Contains(id) || Array.IndexOf(ExpansionWave4.Ids, id) >= 0 || Array.IndexOf(ExpansionWave5.Ids, id) >= 0 || Array.IndexOf(ExpansionWave6.Ids, id) >= 0); }
        internal static bool JustOpened; // the first win over the Alchemist this session (its last words mention the page)
        internal static List<string> Revealed; // v2.4.52: the Alchemy arcana unlocked by that win, for the card after the epilogue

        // The element the book files one of these arcana under right now.
        internal static ElementType FileUnder(AlchemicalArcanaDef d)
        {
            if (d != null && Necro.IsMember(d.ID) && NecroElement.Open) return NecroElement.Value.Value; // v2.4.60: necromancy's own page
            return d != null && d.Alchemy && Value.HasValue && PageReady && Open ? Value.Value : ElementType.Chaos;
        }

        // The game's book lists arcana by each SkillState's element (SpellBookUI.LoadEleSkillDict): re-filed before each
        // listing, so the page appears the moment it opens. With Arcanos, Alchemy joins or leaves its element list too.
        internal static void Refile()
        {
            if (!Value.HasValue) return;
            Sync();
            try
            {
                if (GameController.playerScripts == null) return;
                foreach (Player p in GameController.playerScripts)
                {
                    if (p == null || p.skillsDict == null) continue;
                    foreach (Player.SkillState s in p.skillsDict.Values)
                    {
                        if (s == null || !IsMember(s.skillID)) continue;
                        ElementType want = FileUnder(AlchemicalArcana.Def(s.skillID));
                        if (s.element != want) s.element = want;
                    }
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA Alchemy refile: " + ex.Message); }
        }

        static bool? synced, necroSynced;
        internal static void Sync()
        {
            if (!Value.HasValue || !PageReady || !AlchemyBook.ArcanosPresent) return;
            bool open = Open;
            if (synced != open) { synced = open; AlchemyBook.SetInArcanos(Value.Value, open); }
            bool nopen = NecroElement.Open; // v2.4.60: necromancy's page too
            if (NecroElement.Value.HasValue && necroSynced != nopen) { necroSynced = nopen; AlchemyBook.SetInArcanos(NecroElement.Value.Value, nopen); }
        }

        internal static void Register()
        {
            if (Value.HasValue) return;
            foreach (AlchemicalArcanaDef d in AlchemicalArcana.All) if (IsMember(d.ID)) d.Alchemy = true; // v2.4.52: the fourth wave too
            try
            {
                Value = RegisterWithLegendApi();
                bool arcanos = AlchemyBook.ArcanosPresent;
                PageReady = arcanos ? AlchemyBook.ArcanosListFound() : true;
                Sync();
                Plugin.Log.LogInfo("ARCANA Alchemy element registered (" + (int)Value.Value + ")" + (!PageReady ? ", no page" : arcanos ? ", on WoL Arcanos' pages" : ", with its own page") + (Open ? ", page open" : ", page closed until the Primordial Alchemist falls"));
            }
            catch (Exception ex) { Value = null; PageReady = false; Plugin.Log.LogWarning("ARCANA Alchemy element not registered: " + ex.Message); }
        }

        // Only compiled when LegendAPI is loaded (callers check MantleRobe.LegendApiPresent first).
        static ElementType RegisterWithLegendApi()
        {
            LegendAPI.ElementInfo info = new LegendAPI.ElementInfo
            {
                name = "Alchemy", color = new Color(0.95f, 0.85f, 0.55f), weakTo = new List<ElementType>(), isSubElement = false,
                impactAudioID = "MageFireballRelease",
            };
            return LegendAPI.Elements.Register(info);
        }

        // Once the game's art is loaded: the page icon.
        internal static void SetIcon()
        {
            if (!Value.HasValue) return;
            try
            {
                Sprite s = AlchemyBook.PageIcon();
                if (s == null) { Sprite card = IconManager.GetSkillIcon("UseBabylonScales"); if (card != null) s = RecolorEngine.DualTwin(card, "Pure", "Rubedo") ?? card; }
                if (s == null) return;
                IDictionary dict = Traverse.Create(typeof(LegendAPI.Elements)).Field("eleDict").GetValue() as IDictionary;
                if (dict == null || !dict.Contains(Value.Value)) return;
                object entry = dict[Value.Value];
                Traverse t = Traverse.Create(entry);
                t.Field("icon").SetValue(s); t.Field("iconInk").SetValue(s);
                dict[Value.Value] = entry;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA Alchemy page icon: " + ex.Message); }
        }
    }

    // ---------- the second wave ----------
    internal static class ExpansionWave2
    {
        static AlchemicalArcanaDef XIcon(Func<Sprite> art, AlchemicalArcanaDef d) { d.IconFn = art; return d; }

        static bool EchoOf(string master) { AlchemicalArcanaDef g = AlchemicalArcana.Def("AlchemicalGhost" + master); return g != null && AlchemicalArcana.Unlocked(g); }

        internal static AlchemicalArcanaDef[] Defs()
        {
            return new[]
            {
                ExpansionArcana.D("XHeelDrop", "Heel Drop", ElementType.Fire, typeof(XHeelDropState), 13f, "SummonMeteorStrike", null,
                    () => Progress.GetBool("ghost.FireBoss") && PactModifiers.Best >= 12, "Beat Zeal Purified  ·  Pact 12", 12,
                    "Leap to an enemy and slam down while meteors rain around you.", "More meteors."),
                ExpansionArcana.D("XEmberWings", "Ember Wings", ElementType.Fire, typeof(XEmberWingsState), 12f, "ShootFireArc", "Fire",
                    () => EchoOf("FireBoss"), "Unlock Zeal's Echo", 0,
                    "Fire wings spread from your back for 2.4s, flinging flame feathers that home on enemies.", "Wings twice the size for 4s, quicker, ending in a ring of feathers and a blast of flame."),
                ExpansionArcana.D("XGlacierDash", "Glacier Dash", ElementType.Water, typeof(XGlacierDashState), 9f, "UseFrostSurf", null,
                    () => AlchemicalArcana.Beaten("IceBoss") && PactModifiers.Best >= 8, "Beat Freiya changed  ·  Pact 8", 8,
                    "Dash forward on a trail of ice that freezes enemies; icicles burst along it a moment later.", "A longer dash."),
                ExpansionArcana.D("XFrostFamiliars", "Frost Familiars", ElementType.Water, typeof(XFrostFamiliarsState), 18f, "SummonSnowman", "Ice",
                    () => ExpansionProgress.Get("bestiary.SummonerCoven") >= 1, "Win the Summoner Coven", 0,
                    "Two small frost wizards fight beside you for 12s.", "Three, for 16s."),
                ExpansionArcana.D("XWaterBarrage", "Water Barrage", ElementType.Water, typeof(XWaterBarrageState), 13f, "SummonBubbleBarrage", null,
                    () => Progress.GetBool("ghost.IceBoss") && PactModifiers.Best >= 13, "Beat Freiya Purified  ·  Pact 13", 13,
                    "Freiya's ultimate: a barrage of water, from you.", "A bigger barrage."),
                ExpansionArcana.D("XIceBulwark", "Ice Bulwark", ElementType.Water, typeof(XIceBulwarkState), 12f, "UseFrostBlock", null,
                    () => ExpansionProgress.Get("elite.Shielded") >= 10, "Slay 10 Shielded elites", 0,
                    "For 3s, enemy projectiles that reach you are turned back as yours.", "Lasts 5s."),
                XIcon(() => XLooks.Card("UseEarthCascade", "Earth", XLooks.Pillar(), -1, 3, "WallWave"), ExpansionArcana.D("XWallWave", "Wall Wave", ElementType.Earth, typeof(XWallWaveState), 10f, "UseEarthCascade", null,
                    () => AlchemicalArcana.Beaten("EarthBoss") && PactModifiers.Best >= 14, "Beat the Earth Master changed  ·  Pact 14", 14,
                    "Rows of Atlas' stone pillars rise and march forward from you, battering and staggering enemies.", "More rows, farther.")),
                XIcon(() => XLooks.SheetPlain(XLooks.CoffinSheet, "CoffinBlock", XLooks.CoffinPalette, 0, "Slate", true), ExpansionArcana.D("XCoffinVolley", "Coffin Volley", ElementType.Earth, typeof(XCoffinVolleyState), 9f, "UseThrowBoulder", "Earth",
                    () => ExpansionProgress.Get("bestiary.Gravewarden") >= 1, "Beat the Gravewarden", 0,
                    "Throws three Coffin Knight blocks that bounce through enemies.", "Five blocks.")),
                XIcon(() => XLooks.Card("SummonPoisonWave", "Earth", XLooks.Slime(), 6, 1, "HiveBrood"), ExpansionArcana.D("XHiveBrood", "Hive Brood", ElementType.Earth, typeof(XHiveBroodState), 11f, "SummonPoisonWave", null,
                    () => ExpansionProgress.Get("bestiary.HiveMother") >= 1, "Beat the Hive Mother", 0,
                    "Four tiny slimes crawl to enemies and burst into poison.", "Seven slimes.")),
                ExpansionArcana.D("XAirRail", "Air Rail", ElementType.Air, typeof(XAirRailState), 11f, "UseAeroRipple", null,
                    () => Progress.GetBool("ghost.AirBoss") && PactModifiers.Best >= 13, "Beat Shu Purified  ·  Pact 13", 13,
                    "Three cutting rails of wind shoot out across the room.", "Five rails, twice."),
                ExpansionArcana.D("XTwisterSlide", "Twister Slide", ElementType.Air, typeof(XTwisterSlideState), 9f, "UseTwister", null,
                    () => EchoOf("AirBoss"), "Unlock Shu's Echo", 0,
                    "Slide forward inside a twister that drags enemies along, then bursts.", "A longer slide."),
                ExpansionArcana.D("XPickpocket", "Pickpocket Gust", ElementType.Air, typeof(XPickpocketState), 14f, "UseWindDefense", null,
                    () => ExpansionProgress.Get("elite.Thief") >= 10, "Slay 10 Thief elites", 0,
                    "A gust pulls every coin and health drop in the room to you and slows enemies around you.", "Also buffets them."),
                ExpansionArcana.D("XCyclopsBeam", "Cyclops Beam", ElementType.Lightning, typeof(XCyclopsBeamState), 11f, "UsePiercingShock", null,
                    () => ExpansionProgress.Get("bestiary.EyeCourt") >= 1, "Win the Cyclops Eye Court", 0,
                    "Sweeps a crackling beam across the enemies in front of you.", "A wider, longer sweep."),
                ExpansionArcana.D("XChaosGrab", "Chaos Grab", ElementType.Chaos, typeof(XChaosGrabState), 12f, "UseChaosLunge", null,
                    () => AlchemicalArcana.SuraBeatenAt(12), "Beat Sura  ·  Pact 12", 0,
                    "Sura's coiling orbs seize enemies and drag them in.", "The same, and a chaos burst on you."),
                ExpansionArcana.D("XOuroborosCoil", "Ouroboros Coil", ElementType.Chaos, typeof(XOuroborosCoilState), 22f, "UseChaosMinion", null,
                    () => ExpansionProgress.Get("ouroboros.wins") >= 1, "Beat Ouroboros", 0,
                    "Two Council Masters' ghosts fight beside you at once.", "They stay for more attacks."),
                ExpansionArcana.D("XHomunculus", "Homunculus Mimic", ElementType.Chaos, typeof(XHomunculusState), 15f, "UseChaosMirror", "Pure",
                    () => ExpansionProgress.Get("bestiary.Homunculus") >= 1, "Beat the Homunculus", 0,
                    "For 6s every arcana you cast is mimicked a moment later: a burst of its element at your target.", "Lasts 10s."),
                ExpansionArcana.D("XEchoLastRun", "Echo of the Last Run", ElementType.Chaos, typeof(XEchoLastRunState), 20f, "UsePhantomKnights", "Pure",
                    () => ExpansionProgress.Get("echo.faced") >= 3, "Face the Echo of your last run 3 times", 0,
                    "Your last run's wizard fights beside you for 15s, in its robe and element.", "25s."),
                ExpansionArcana.D("XDistillation", "Distillation Flask", ElementType.Chaos, typeof(XDistillationState), 10f, "UseWaterBall", "Pure",
                    () => { AlchemyRelicDef v = AlchemyRelics.Def("AlchemicalMercuryVial"); return v != null && AlchemyRelics.Unlocked(v); }, "Unlock the Mercury Vial relic (Pact 6)", 0,
                    "Throws a flask that bursts in the element and status of each arcana you carry.", "A great flask: all six elements, a wider circle and a final blast."),
            };
        }
    }

    internal class XHeelDropState : XState { public XHeelDropState(FSM f, Player p) : base("AlchemicalXHeelDrop", f, p) { } }
    internal class XEmberWingsState : XState { public XEmberWingsState(FSM f, Player p) : base("AlchemicalXEmberWings", f, p) { } }
    internal class XGlacierDashState : XState { public XGlacierDashState(FSM f, Player p) : base("AlchemicalXGlacierDash", f, p) { } }
    internal class XFrostFamiliarsState : XState { public XFrostFamiliarsState(FSM f, Player p) : base("AlchemicalXFrostFamiliars", f, p) { } }
    internal class XWaterBarrageState : XState { public XWaterBarrageState(FSM f, Player p) : base("AlchemicalXWaterBarrage", f, p) { } }
    internal class XIceBulwarkState : XState { public XIceBulwarkState(FSM f, Player p) : base("AlchemicalXIceBulwark", f, p) { } }
    internal class XWallWaveState : XState { public XWallWaveState(FSM f, Player p) : base("AlchemicalXWallWave", f, p) { } }
    internal class XCoffinVolleyState : XState { public XCoffinVolleyState(FSM f, Player p) : base("AlchemicalXCoffinVolley", f, p) { } }
    internal class XHiveBroodState : XState { public XHiveBroodState(FSM f, Player p) : base("AlchemicalXHiveBrood", f, p) { } }
    internal class XAirRailState : XState { public XAirRailState(FSM f, Player p) : base("AlchemicalXAirRail", f, p) { } }
    internal class XTwisterSlideState : XState { public XTwisterSlideState(FSM f, Player p) : base("AlchemicalXTwisterSlide", f, p) { } }
    internal class XPickpocketState : XState { public XPickpocketState(FSM f, Player p) : base("AlchemicalXPickpocket", f, p) { } }
    internal class XCyclopsBeamState : XState { public XCyclopsBeamState(FSM f, Player p) : base("AlchemicalXCyclopsBeam", f, p) { } }
    internal class XThunderDuetState : XState { public XThunderDuetState(FSM f, Player p) : base("AlchemicalXThunderDuet", f, p) { } }
    internal class XChaosGrabState : XState { public XChaosGrabState(FSM f, Player p) : base("AlchemicalXChaosGrab", f, p) { } }
    internal class XOuroborosCoilState : XState { public XOuroborosCoilState(FSM f, Player p) : base("AlchemicalXOuroborosCoil", f, p) { } }
    internal class XHomunculusState : XState { public XHomunculusState(FSM f, Player p) : base("AlchemicalXHomunculus", f, p) { } }
    internal class XEchoLastRunState : XState { public XEchoLastRunState(FSM f, Player p) : base("AlchemicalXEchoLastRun", f, p) { } }
    internal class XDistillationState : XState { public XDistillationState(FSM f, Player p) : base("AlchemicalXDistillation", f, p) { } }

    internal static class X2
    {
        internal static float MimicUntil;

        internal static void Cast(string id, Player p, bool sig, Vector2 dir)
        {
            switch (id)
            {
                case "AlchemicalXHeelDrop": p.StartCoroutine(HeelDrop(p, id, sig, dir)); break;
                case "AlchemicalXEmberWings": p.StartCoroutine(Wings(p, id, sig)); break;
                case "AlchemicalXGlacierDash": p.StartCoroutine(Glacier(p, id, sig, dir)); break;
                case "AlchemicalXFrostFamiliars": for (int i = 0; i < (sig ? 3 : 2); i++) XAllies.Spawn(p, "Frost", -1, 0.6f, sig ? 16f : 12f, null, a => XAllies.Familiar(a, p, sig)); break;
                case "AlchemicalXWaterBarrage": CouncilEcho.Cast("IceBoss", p, "WaterBarrage", id, sig ? "Big:1.4" : null); break;
                case "AlchemicalXIceBulwark": p.StartCoroutine(Bulwark(p, id, sig)); break;
                case "AlchemicalXWallWave": p.StartCoroutine(WallWave(p, id, sig, dir)); break;
                case "AlchemicalXCoffinVolley": Coffins(p, id, sig, dir); break;
                case "AlchemicalXHiveBrood": Brood(p, id, sig); break;
                case "AlchemicalXAirRail": p.StartCoroutine(Rails(p, id, sig, dir)); break;
                case "AlchemicalXTwisterSlide": p.StartCoroutine(Twister(p, id, sig, dir)); break;
                case "AlchemicalXPickpocket": p.StartCoroutine(Pickpocket(p, id, sig)); break;
                case "AlchemicalXCyclopsBeam": p.StartCoroutine(Beam(p, id, sig, dir)); break;
                case "AlchemicalXThunderDuet": CouncilEcho.Cast("LightningBoss", p, "ThunderDrum", id, sig ? "Big:1.6" : null); CouncilEcho.Cast("LightningBoss", p, "ShockNet", id, sig ? "Orbs" : null); break;
                case "AlchemicalXChaosGrab": CouncilEcho.Cast("FinalBoss", p, "FinalBossChaosGrab", id, null); if (sig) X.Effect(ElementType.Chaos, p.transform.position); break;
                case "AlchemicalXOuroborosCoil": Coil(p, sig); break;
                case "AlchemicalXHomunculus": XMimic.Open(p, sig ? 10f : 6f); p.StartCoroutine(XMimic.Glow(p)); break;
                case "AlchemicalXEchoLastRun": EchoLastRun(p, sig); break;
                case "AlchemicalXDistillation": p.StartCoroutine(Flask(p, id, sig, dir)); break;
                default: X3.Cast(id, p, sig, dir); break; // v2.4.42: the third wave
            }
        }

        static int S(int d) { return AlchemicalArcana.Scaled(d); }

        // ---------- Fire ----------
        static IEnumerator HeelDrop(Player p, string id, bool sig, Vector2 dir)
        {
            yield return p.StartCoroutine(X.Leap(p, null, false, dir)); // the real jump (no ring: id null skips its hits)
            if (p == null) yield break;
            Vector2 at = p.transform.position;
            X.Hit(p, id, at, 2.2f, S(24), ElementType.Fire, 0.5f, AlchemicalArcana.Fx.Explosion);
            int n = sig ? 10 : 6;
            for (int i = 0; i < n; i++)
            {
                if (p == null) yield break;
                Vector2 spot = at + UnityEngine.Random.insideUnitCircle * 3.5f;
                try
                {
                    GameObject prefab = MeteorStrike.Prefab;
                    MeteorStrike ms = prefab != null ? Globals.ChaosInst<MeteorStrike>(prefab, null, (Vector3?)spot, null) : null;
                    if (ms != null)
                    {
                        ms.Initialize((Vector3)spot, sig, false);
                        Attack a = Traverse.Create(ms).Field("attack").GetValue() as Attack;
                        if (a != null) a.SetAttackInfo("Player", id, 1, sig);
                    }
                }
                catch (Exception ex) { Plugin.Log.LogWarning("X meteor: " + ex.Message); yield break; }
                yield return new WaitForSeconds(0.13f);
            }
        }

        // v2.4.43: rebuilt (it borrowed Zeal's dragon arcs and had no wings): fire wings spread from your back and flap,
        // flinging flame feathers that home on enemies. The signature's wings are twice the size and quicker, and end in
        // a ring of feathers bursting out and a blast of flame.
        static IEnumerator Wings(Player p, string id, bool sig)
        {
            float secs = sig ? 4f : 2.4f, end = Time.time + secs, gap = sig ? 0.16f : 0.24f;
            int scale = sig ? 2 : 1;
            AlchemyPalette pal = AlchemyArt.Flame;
            AlchemyArt.Loop(AlchemyArt.WingFramesFor(pal), p.transform, new Vector2(0f, 1.3f), secs, sig ? 0.07f : 0.09f, scale, -1); // v2.4.45: at your shoulders
            X.Emit("FlameGeiser", p.transform.position, null);
            AlchemyArt.Motes((Vector2)p.transform.position + new Vector2(0f, 0.8f), 10, pal, 0.6f, 2f);
            bool left = true;
            float next = 0f;
            while (p != null && Time.time < end)
            {
                if (Time.time >= next)
                {
                    next = Time.time + gap;
                    Vector2 tip = (Vector2)p.transform.position + new Vector2((left ? -1f : 1f) * 1.1f * scale, 1.3f + 0.6f * scale);
                    p.StartCoroutine(Feather(p, id, tip, new Vector2(left ? -1f : 1f, 0.7f), pal, sig));
                    left = !left;
                }
                if (UnityEngine.Random.value < 0.25f) AlchemyArt.Motes((Vector2)p.transform.position + new Vector2(0f, 0.8f), 1, pal, 0.7f * scale, 1.2f);
                yield return null;
            }
            if (sig && p != null)
            {
                Vector2 at = p.transform.position;
                for (int i = 0; i < 16; i++) p.StartCoroutine(Feather(p, id, at + new Vector2(0f, 0.6f), ArcanaCaster.Rotate(Vector2.right, i * 22.5f), pal, true));
                X.Emit("FlameGeiser", at, null);
                X.Hit(p, id, at, 2.6f, S(18), ElementType.Fire, 0.6f, AlchemicalArcana.Fx.Explosion);
                AlchemyArt.Nova(at, 2.6f, pal);
                X.Shake(0.4f);
            }
        }

        // A flame feather: flung out, then homing on the nearest enemy; it bursts on contact (or after 1.3s).
        static IEnumerator Feather(Player p, string id, Vector2 from, Vector2 launch, AlchemyPalette pal, bool sig)
        {
            SpriteRenderer sr = null;
            try { sr = new GameObject("HB_EmberFeather").AddComponent<SpriteRenderer>(); sr.sprite = AlchemyArt.FeatherFor(pal); } catch (Exception) { }
            Vector2 pos = from, vel = launch.normalized * 5f;
            float t0 = Time.time;
            Enemy target = null;
            while (p != null && Time.time - t0 < 1.3f)
            {
                if (!X.Alive(target)) target = X.Nearest(pos, 9f);
                if (target != null) vel = Vector2.Lerp(vel, ((Vector2)target.transform.position - pos).normalized * 11f, 6f * Time.deltaTime);
                pos += vel * Time.deltaTime;
                if (sr != null)
                {
                    sr.transform.position = AlchemyArt.SnapTo(pos);
                    sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
                    if (p.spriteRenderer != null) { sr.sortingLayerID = p.spriteRenderer.sortingLayerID; sr.sortingOrder = p.spriteRenderer.sortingOrder + 6; }
                }
                if (UnityEngine.Random.value < 0.35f) AlchemyArt.Motes(pos, 1, pal, 0.05f, 0.4f);
                if (target != null && Vector2.Distance(pos, target.transform.position) < 0.45f) break;
                yield return null;
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
            if (p == null) yield break;
            X.Hit(p, id, pos, 0.75f, S(sig ? 9 : 7), ElementType.Fire, 0.35f, AlchemicalArcana.Fx.None);
            X.Emit("FloorFlameBurstEffect", pos, null);
        }
        // ---------- Water ----------
        static IEnumerator Glacier(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = p.transform.position, to = X.Walled(from, from + dir * (sig ? 9f : 6.5f));
            float time = sig ? 0.32f : 0.25f, t0 = Time.time;
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(time + 0.2f, false); } catch (Exception) { }
            List<Vector2> trail = new List<Vector2>();
            float nextMark = 0f;
            while (p != null && Time.time - t0 < time)
            {
                Vector2 pos = Vector2.Lerp(from, to, (Time.time - t0) / time);
                p.transform.position = pos;
                if (Time.time >= nextMark) { nextMark = Time.time + 0.04f; trail.Add(pos); X.Emit("IceFloorBurst", pos, null); X.Hit(p, id, pos, 1.1f, S(8), ElementType.Ice, 0.45f, AlchemicalArcana.Fx.None); }
                yield return null;
            }
            if (p != null) p.transform.position = to;
            yield return new WaitForSeconds(0.45f);
            for (int i = 0; i < trail.Count && p != null; i += 2)
            {
                X.Emit("IcicleFloorBreakEffect", trail[i], null);
                X.Hit(p, id, trail[i], 1.3f, S(14), ElementType.Ice, 0.3f, AlchemicalArcana.Fx.None);
                yield return new WaitForSeconds(0.03f);
            }
        }

        static readonly HashSet<Projectile> turned = new HashSet<Projectile>();
        static AttackInfo playerTemplate;
        static AttackInfo PlayerTemplate()
        {
            if (playerTemplate != null) return playerTemplate;
            try { Attack a = Globals.ChaosInst<Attack>(Attack.CirclePrefab, null, Vector3.zero, null); if (a != null) { playerTemplate = a.SetAttackInfo("Player", "ShootFireball", 1, false); UnityEngine.Object.Destroy(a.gameObject); } } catch (Exception) { }
            return playerTemplate;
        }

        static IEnumerator Bulwark(Player p, string id, bool sig)
        {
            float end = Time.time + (sig ? 5f : 3f), nextFx = 0f;
            AttackInfo tpl = PlayerTemplate();
            while (p != null && Time.time < end)
            {
                Vector2 me = p.transform.position;
                if (Time.time >= nextFx) { nextFx = Time.time + 0.35f; X.Emit("IceFloorBurst", me + UnityEngine.Random.insideUnitCircle * 1.2f, null); X.Emit("SnowEmitter", me, null); }
                foreach (Projectile pr in UnityEngine.Object.FindObjectsOfType<Projectile>())
                {
                    if (pr == null || turned.Contains(pr) || !pr.gameObject.activeInHierarchy || Vector2.Distance(pr.transform.position, me) > 2.6f) continue;
                    AttackInfo info = pr.attackBox != null ? pr.attackBox.atkInfo : null;
                    if (info == null || Stance.Mine(info) || tpl == null) continue;
                    if (turned.Count > 512) turned.Clear();
                    turned.Add(pr);
                    info.targetNames = tpl.targetNames; info.skillCategory = tpl.skillCategory; info.entity = p; info.skillID = id;
                    pr.moveVector = -pr.moveVector;
                    pr.parentEntity = p;
                    X.Emit("ReflectEffect", pr.transform.position, null);
                }
                yield return new WaitForSeconds(0.05f);
            }
        }

        // ---------- Earth ----------
        // v2.4.38: Atlas' own Earth Pillars, rising in rows that march forward (their rise hits as yours); they stand a
        // moment, blocking enemies but never you, then shatter.
        static IEnumerator WallWave(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = p.transform.position, side = new Vector2(-dir.y, dir.x);
            int rows = sig ? 7 : 5;
            List<EarthPillar> raised = new List<EarthPillar>();
            p.StartCoroutine(PillarsSafe(p, raised, 3.2f));
            for (int r = 0; r < rows; r++)
            {
                if (p == null) yield break;
                Vector2 c = X.Walled(from, from + dir * (1.6f + 1.3f * r));
                for (int k = -1; k <= 1; k++)
                {
                    Vector2 at = c + side * k * 1.1f;
                    try
                    {
                        GameObject prefab = EarthPillar.Prefab;
                        EarthPillar ep = prefab != null ? Globals.ChaosInst<EarthPillar>(prefab, null, (Vector3?)at, null) : null;
                        if (ep == null) continue;
                        ep.useWarnAnim = false; ep.playAudio = k == 0; ep.autoDestroy = true; ep.destroyDelay = 1.4f; ep.spawnExplosionOnDestroy = true;
                        if (ep.attackBox != null) ep.attackBox.SetAttackInfo("Player", id, 1, sig);
                        raised.Add(ep);
                    }
                    catch (Exception ex) { Plugin.Log.LogWarning("X pillar: " + ex.Message); yield break; }
                }
                X.Emit("EarthWaveEffect", c, null);
                foreach (Enemy e in X.Around(c, 2.2f)) X.Stagger(e);
                yield return new WaitForSeconds(0.1f);
            }
        }

        // Your own pillars never block or trap you.
        static IEnumerator PillarsSafe(Player p, List<EarthPillar> pillars, float secs)
        {
            float end = Time.time + secs;
            while (p != null && Time.time < end)
            {
                Collider2D[] mine = p.GetComponentsInChildren<Collider2D>();
                foreach (EarthPillar ep in pillars)
                {
                    if (ep == null) continue;
                    foreach (Collider2D c in ep.GetComponentsInChildren<Collider2D>(true))
                        if (c != null && !c.isTrigger && c.enabled && c.gameObject.activeInHierarchy) foreach (Collider2D m in mine) if (m != null && m.enabled) Physics2D.IgnoreCollision(c, m, true);
                }
                yield return new WaitForFixedUpdate();
            }
        }
        static void Coffins(Player p, string id, bool sig, Vector2 dir)
        {
            int n = sig ? 5 : 3;
            List<Enemy> targets = X.Around(p.transform.position, 11f);
            for (int i = 0; i < n; i++)
            {
                Vector2 from = p.transform.position;
                Vector2 to = targets.Count > 0 ? (Vector2)targets[i % targets.Count].transform.position : from + ArcanaCaster.Rotate(dir, (i - (n - 1) * 0.5f) * 20f) * 6f;
                try
                {
                    GameObject prefab = ThrownCoffinBlock.Prefab;
                    ThrownCoffinBlock b = prefab != null ? Globals.ChaosInst<ThrownCoffinBlock>(prefab, null, (Vector3?)from, null) : null;
                    if (b == null) continue;
                    if (b.attack != null) b.attack.SetAttackInfo("Player", id, 1, sig);
                    b.baseFlightTime = 0.45f;
                    b.paletteIndexOverride = 3;
                    b.ThrowToTargetVector(to);
                    try { Traverse.Create(b).Field("targetPosition").SetValue(to); } catch (Exception) { }
                }
                catch (Exception ex) { Plugin.Log.LogWarning("X coffin: " + ex.Message); return; }
            }
        }

        static void Brood(Player p, string id, bool sig)
        {
            int n = sig ? 7 : 4;
            List<Enemy> targets = X.Around(p.transform.position, 12f);
            for (int i = 0; i < n; i++) p.StartCoroutine(Blob(p, id, targets.Count > 0 ? targets[i % targets.Count] : null, ArcanaCaster.Rotate(Vector2.right, i * 360f / n)));
        }

        // v2.4.38: tiny slimes (the blob's own sprite) crawling to enemies, then bursting into poison.
        static IEnumerator Blob(Player p, string id, Enemy target, Vector2 off)
        {
            Vector2 pos = (Vector2)p.transform.position + off * 0.7f;
            float end = Time.time + 4f;
            GameObject slime = null; SpriteRenderer sr = null; Sprite[] hopSprites = null;
            try
            {
                // v2.4.43: the blob's sprite decoded through its own palette (green), drawn plainly: its palette material
                // copied over drew it white.
                Sprite plain = XLooks.SheetPlain(XLooks.BlobSheet, "BlobMiniIdle", XLooks.BlobPalette, 0, "Slime") ?? AlchemyArt.SlimeSprite(); // v2.4.47: the mini blob itself (a drawn slime if it fails)
                Sprite hopFrame = XLooks.SheetPlain(XLooks.BlobSheet, "BlobMiniWindup", XLooks.BlobPalette, 0, "Slime") ?? plain;
                hopSprites = new[] { plain, hopFrame };
                if (plain != null)
                {
                    slime = new GameObject("HB_XSlime");
                    sr = slime.AddComponent<SpriteRenderer>();
                    sr.sprite = plain;
                    if (p.spriteRenderer != null) { sr.sortingLayerID = p.spriteRenderer.sortingLayerID; sr.sortingOrder = p.spriteRenderer.sortingOrder; }
                }
            }
            catch (Exception) { }
            float born = Time.time;
            while (p != null && Time.time < end)
            {
                if (!X.Alive(target)) target = X.Nearest(pos, 12f);
                Vector2 to = target != null ? (Vector2)target.transform.position : pos + off;
                Vector2 next = X.Walled(pos, Vector2.MoveTowards(pos, to, 3.6f * Time.deltaTime)); // they crawl: walls stop them
                if (sr != null)
                {
                    float hop = Mathf.Sin((Time.time - born) * 16f);
                    slime.transform.position = new Vector3(next.x, next.y + Mathf.Max(0f, hop) * 0.12f, 0f);
                    slime.transform.localScale = new Vector3(1f - 0.12f * hop, 1f + 0.12f * hop, 1f);
                    if (Mathf.Abs(next.x - pos.x) > 0.001f) sr.flipX = next.x < pos.x;
                    if (hopSprites != null) sr.sprite = hopSprites[hop > 0.2f ? 1 : 0]; // v2.4.47: it gathers itself, then hops
                }
                pos = next;
                if (target != null && Vector2.Distance(pos, to) < 0.6f) break;
                yield return null;
            }
            if (slime != null) UnityEngine.Object.Destroy(slime);
            if (p == null) yield break;
            X.Hit(p, id, pos, 1.6f, S(16), ElementType.Earth, 0.6f, AlchemicalArcana.Fx.None);
            X.Emit("BlobEffect", pos, new Color(0.55f, 0.85f, 0.3f));
            X.Emit("BubblePopEffect", pos, new Color(0.55f, 0.85f, 0.3f));
            p.StartCoroutine(AlchemicalFx.Pool(pos, 1.4f, "Earth", 2.5f));
            yield return new WaitForSeconds(1.2f);
            if (p != null) X.Hit(p, id, pos, 1.4f, S(6), ElementType.Earth, 0.5f, AlchemicalArcana.Fx.None);
        }
        // ---------- Air ----------
        static IEnumerator Rails(Player p, string id, bool sig, Vector2 dir)
        {
            int volleys = sig ? 2 : 1, rails = sig ? 5 : 3;
            for (int v = 0; v < volleys; v++)
            {
                Vector2 from = p != null ? (Vector2)p.transform.position : Vector2.zero;
                for (int step = 1; step <= 11; step++)
                {
                    if (p == null) yield break;
                    for (int r = 0; r < rails; r++)
                    {
                        Vector2 d = ArcanaCaster.Rotate(dir, (r - (rails - 1) * 0.5f) * 14f + v * 7f);
                        Vector2 at = from + d * step;
                        X.Emit(step % 2 == 0 ? "WindCuttingBallEffect" : "WindBallSmallEffect", at, null);
                        if (step % 2 == 0) X.Hit(p, id, at, 1.1f, S(8), ElementType.Air, 0.3f, AlchemicalArcana.Fx.None);
                    }
                    yield return new WaitForSeconds(0.025f);
                }
                yield return new WaitForSeconds(0.25f);
            }
        }

        static IEnumerator Twister(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 from = p.transform.position, to = X.Walled(from, from + dir * (sig ? 8f : 6f));
            float time = 0.4f, t0 = Time.time, nextFx = 0f;
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(time + 0.2f, false); } catch (Exception) { }
            List<Enemy> carried = new List<Enemy>();
            while (p != null && Time.time - t0 < time)
            {
                Vector2 pos = Vector2.Lerp(from, to, (Time.time - t0) / time);
                p.transform.position = pos;
                foreach (Enemy e in X.Around(pos, 1.8f)) if (!carried.Contains(e) && !(e is Boss)) carried.Add(e);
                foreach (Enemy e in carried) if (X.Alive(e)) { Vector2 ep = e.transform.position, np = X.Walled(ep, Vector2.MoveTowards(ep, pos + dir * 0.6f, 20f * Time.deltaTime)); e.transform.position = new Vector3(np.x, np.y, e.transform.position.z); }
                if (Time.time >= nextFx) { nextFx = Time.time + 0.05f; X.Emit("MiniTornadoEffect", pos, null); X.Emit("WindTwirlEffect", pos, null); }
                yield return null;
            }
            if (p == null) yield break;
            p.transform.position = to;
            X.Emit("WindBurstEffect", to, null); X.Emit("AirWaveShockwave", to, null);
            X.Hit(p, id, to, 2.2f, S(28), ElementType.Air, 0.4f, AlchemicalArcana.Fx.None);
        }

        static IEnumerator Pickpocket(Player p, string id, bool sig)
        {
            X.Emit("AirWaveShockwave", p.transform.position, null); X.Emit("WindBurstEffect", p.transform.position, null);
            NumVarStatMod slow = new NumVarStatMod("HB_XGust", 0.6f, 10, VarStatModType.Multiplicative, false);
            List<Enemy> slowed = new List<Enemy>();
            foreach (Enemy e in X.Around(p.transform.position, 4.5f)) if (e.movement != null) try { e.movement.moveSpeedStat.AddMod(slow); slowed.Add(e); } catch (Exception) { }
            if (sig) X.Hit(p, id, p.transform.position, 4.5f, S(18), ElementType.Air, 0.4f, AlchemicalArcana.Fx.None);
            float end = Time.time + 1.4f;
            while (p != null && Time.time < end)
            {
                Vector2 me = p.transform.position;
                foreach (PickupItem it in UnityEngine.Object.FindObjectsOfType<PickupItem>())
                {
                    if (it == null || !it.gameObject.activeInHierarchy) continue;
                    Vector2 ip = it.transform.position;
                    if (Vector2.Distance(ip, me) > 16f || Vector2.Distance(ip, me) < 0.3f) continue;
                    Vector2 np = Vector2.MoveTowards(ip, me, 14f * Time.deltaTime);
                    it.transform.position = new Vector3(np.x, np.y, it.transform.position.z);
                }
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            foreach (Enemy e in slowed) if (e != null && e.movement != null) try { e.movement.moveSpeedStat.Modify(slow, false); } catch (Exception) { }
        }

        // ---------- Lightning ----------
        // v2.4.45: redrawn (the game's lightning-hit particle sprayed along the whole line every frame): a crackling pixel
        // beam sweeps from a glowing ring at your hands, arcs flicking along it, a flare where it lands. The signature's
        // beam is twice as thick and sweeps wider and longer.
        static IEnumerator Beam(Player p, string id, bool sig, Vector2 dir)
        {
            float sweep = sig ? 40f : 28f, time = sig ? 1.5f : 1.1f, len = sig ? 11f : 9f, t0 = Time.time, nextHit = 0f, nextFlare = 0f;
            int thick = sig ? 2 : 1;
            AlchemyPalette pal = AlchemyArt.Spark;
            Sprite[] frames = AlchemyArt.BeamFrames(pal);
            X.Emit("LightningChargeEffect", p.transform.position, null);
            AlchemyArt.Circle(AlchemyArt.Design.Node, (Vector2)p.transform.position + new Vector2(0f, 0.6f), 0.6f, time + 0.3f, pal, p.transform, null, 6f, AlchemyArt.GBolt);
            yield return new WaitForSeconds(0.2f);
            List<SpriteRenderer> tiles = new List<SpriteRenderer>();
            try
            {
                while (p != null && Time.time - t0 < time)
                {
                    float k = (Time.time - t0) / time;
                    Vector2 from = (Vector2)p.transform.position + new Vector2(0f, 0.6f), d = ArcanaCaster.Rotate(dir, Mathf.Lerp(-sweep, sweep, k));
                    Vector2 end = X.Walled(from, from + d * len);
                    float reach = Vector2.Distance(from, end), tileLen = 16f / AlchemyArt.PPU;
                    int n = Mathf.Max(1, Mathf.CeilToInt(reach / tileLen));
                    while (tiles.Count < n) { SpriteRenderer sr = new GameObject("HB_CyclopsBeam").AddComponent<SpriteRenderer>(); tiles.Add(sr); }
                    float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    int frame = (int)(Time.time * 20f);
                    for (int i = 0; i < tiles.Count; i++)
                    {
                        SpriteRenderer sr = tiles[i];
                        if (sr == null) continue;
                        bool on = i < n && frames != null;
                        sr.gameObject.SetActive(on);
                        if (!on) continue;
                        sr.sprite = frames[(frame + i) % frames.Length];
                        sr.transform.position = from + d * (i * tileLen);
                        sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                        float part = i == n - 1 ? Mathf.Clamp01(reach / tileLen - i) : 1f;
                        sr.transform.localScale = new Vector3(part, thick, 1f);
                        if (p.spriteRenderer != null) { sr.sortingLayerID = p.spriteRenderer.sortingLayerID; sr.sortingOrder = p.spriteRenderer.sortingOrder + 6; }
                    }
                    if (Time.time >= nextFlare)
                    {
                        nextFlare = Time.time + 0.09f;
                        AlchemyArt.Motes(end, 2, pal, 0.25f, 1.6f);
                        AlchemyArt.Bolt(from + d * UnityEngine.Random.Range(0.5f, reach), angle + UnityEngine.Random.Range(-70f, 70f), 0, pal, false);
                        if (UnityEngine.Random.value < 0.35f) { AlchemyArt.Ripple(end, pal); X.Emit("LightningHitEffect", end, null); }
                    }
                    if (Time.time >= nextHit)
                    {
                        nextHit = Time.time + 0.1f;
                        for (float s = 2f; s <= reach; s += 2.5f) X.Hit(p, id, from + d * s, 1.1f, S(4), ElementType.Lightning, 0.2f, AlchemicalArcana.Fx.None);
                    }
                    yield return null;
                }
            }
            finally { foreach (SpriteRenderer sr in tiles) if (sr != null) UnityEngine.Object.Destroy(sr.gameObject); }
        }
        // ---------- Chaos ----------
        static readonly string[] Masters = { "FireBoss", "IceBoss", "EarthBoss", "AirBoss", "LightningBoss" };
        static void Coil(Player p, bool sig)
        {
            int a = UnityEngine.Random.Range(0, Masters.Length), b = (a + 1 + UnityEngine.Random.Range(0, Masters.Length - 1)) % Masters.Length;
            CouncilEcho.Echo(Masters[a], p, sig);
            CouncilEcho.Echo(Masters[b], p, sig);
        }

        // v2.4.38: your last run's wizard with its arcana (it cast the team-match AI's own spells before: Blizzard...).
        // No last run recorded: your current build.
        static void EchoLastRun(Player p, bool sig)
        {
            EchoRecord r = null;
            try { r = EchoRecorder.Last ?? EchoRecorder.Snapshot(); } catch (Exception) { }
            string prefix = "Flame"; int row = -1;
            List<ArcanaDef> defs = new List<ArcanaDef>();
            try
            {
                if (r != null)
                {
                    prefix = EchoRival.Prefix(r);
                    if (!string.IsNullOrEmpty(r.Outfit) && Outfit.OutfitList != null) foreach (Outfit o in Outfit.OutfitList) if (o != null && o.outfitID == r.Outfit) { row = o.outfitColorIndex; break; }
                    foreach (string sid in r.Standard) { ArcanaDef d = EchoRival.Def(sid); if (d != null) defs.Add(d); }
                    ArcanaDef basic = EchoRival.Def(r.Basic); if (basic != null) defs.Add(basic);
                }
                if (defs.Count == 0) foreach (ArcanaDef d in ArcanaCatalog.Pool(prefix)) { defs.Add(d); if (defs.Count == 3) break; }
            }
            catch (Exception) { }
            // v2.4.43: most player arcana have nothing an enemy can cast; the Echo is topped up with its element's own
            // (to four), and casts them at the nearest enemy itself (the team AI aimed its spells at you).
            List<ArcanaDef> castable = defs.FindAll(d => d != null && d.Castable);
            foreach (ArcanaDef d in XAllies.PoolFor(prefix, 6)) { if (castable.Count >= 4) break; if (!castable.Exists(x => x.SkillID == d.SkillID)) castable.Add(d); }
            XAllies.Spawn(p, prefix, row, 0.9f, sig ? 25f : 15f, "Again? Fine. Together this time.", a =>
            {
                XAllies.Marked.Add(a);
                p.StartCoroutine(XAllies.Drive(a, castable, sig ? 1.3f : 1.7f));
                Plugin.Log.LogInfo("X Echo of the Last Run: " + prefix + " casting " + castable.Count + " arcana");
            });
        }
        // v2.4.41: an alembic array where the flask lands, a node for each element of your build on its corners; arcs
        // run from the nodes into the middle as it bursts. v2.4.43: the flask is really thrown (your card's flask, spinning
        // in an arc) and shatters; the signature throws a great flask: all six elements, a wider circle, a final blast.
        static IEnumerator Flask(Player p, string id, bool sig, Vector2 dir)
        {
            Vector2 at = X.AimPoint(p, dir, 8f);
            List<ElementType> els = new List<ElementType>();
            if (sig) els.AddRange(new[] { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Chaos });
            else try { if (p.assignedSkills != null) foreach (Player.SkillState s in p.assignedSkills) if (s != null && !(s.skillID ?? "").StartsWith("Alchemical")) { ElementType e = Infusion.CurrentElement(s); if ((e == ElementType.Fire || e == ElementType.Water || e == ElementType.Earth || e == ElementType.Air || e == ElementType.Lightning || e == ElementType.Chaos) && !els.Contains(e)) els.Add(e); } } catch (Exception) { }
            if (els.Count == 0) els.AddRange(new[] { ElementType.Fire, ElementType.Water, ElementType.Earth });
            AlchemyPalette pal = AlchemyArt.Main;
            float R = sig ? 3.2f : 2f;
            yield return p.StartCoroutine(Throw(p, (Vector2)p.transform.position + new Vector2(0f, 0.6f), at, sig ? 2 : 1));
            if (p == null) yield break;
            X.Emit("GlassCircleBreakEffect", at, (Color)pal.Light);
            X.Emit("BubblePopEffect", at, new Color(0.95f, 0.85f, 0.55f));
            AlchemyArt.Ripple(at, pal);
            AlchemyArt.Motes(at, sig ? 18 : 10, pal, 0.4f, 2f);
            if (AlchemyArt.Circle(AlchemyArt.Design.Alembic, at, R, sig ? 1.3f : 0.9f, pal, null, null, sig ? 7f : 4f) == null) X.Warn(at, R, 0.4f, new Color(0.95f, 0.85f, 0.55f));
            List<Vector2> nodes = new List<Vector2>();
            float nr = R - 3f / AlchemyArt.PPU;
            for (int i = 0; i < els.Count; i++) nodes.Add(at + ArcanaCaster.Rotate(Vector2.right * nr, 90f + i * 360f / els.Count));
            yield return new WaitForSeconds(0.15f);
            if (p == null) yield break;
            for (int i = 0; i < els.Count; i++) AlchemyArt.Circle(AlchemyArt.Design.Node, nodes[i], sig ? 0.7f : 0.55f, 0.6f, AlchemyArt.Of(els[i]), null, null, 0f, AlchemyArt.GlyphOf(els[i]));
            yield return new WaitForSeconds(0.25f);
            if (p == null) yield break;
            for (int i = 0; i < els.Count; i++) AlchemyArt.Chain(nodes[i], at, AlchemyArt.Of(els[i]), true);
            foreach (ElementType el in els) { X.Hit(p, id, at, R, S(sig ? 14 : 12), el, 0.5f, AlchemicalArcana.Fx.Explosion); yield return new WaitForSeconds(0.07f); }
            if (sig && p != null) { AlchemyArt.Nova(at, R, pal); X.Hit(p, id, at, R, S(16), ElementType.Chaos, 0.3f, AlchemicalArcana.Fx.None); X.Shake(0.4f); }
        }

        // Your Distillation Flask card's flask, flying in an arc and tumbling (quarter turns, as pixel art spins).
        static IEnumerator Throw(Player p, Vector2 from, Vector2 to, int scale)
        {
            SpriteRenderer sr = null;
            try { Sprite s = AlchemyIconArt.Get("AlchemicalXDistillation"); if (s != null) { sr = new GameObject("HB_Flask").AddComponent<SpriteRenderer>(); sr.sprite = s; sr.transform.localScale = new Vector3(scale, scale, 1f); } } catch (Exception) { }
            float t = 0f, dur = scale > 1 ? 0.55f : 0.45f, h = scale > 1 ? 2.2f : 1.4f, nextSpin = 0f;
            int spin = 0;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                Vector2 pos = Vector2.Lerp(from, to, u) + Vector2.up * h * 4f * u * (1f - u);
                if (sr != null)
                {
                    sr.transform.position = AlchemyArt.SnapTo(pos);
                    if (Time.time >= nextSpin) { nextSpin = Time.time + 0.07f; spin = (spin + 1) % 4; sr.transform.rotation = Quaternion.Euler(0f, 0f, -90f * spin); }
                    if (p != null && p.spriteRenderer != null) { sr.sortingLayerID = p.spriteRenderer.sortingLayerID; sr.sortingOrder = p.spriteRenderer.sortingOrder + 8; }
                }
                if (UnityEngine.Random.value < 0.4f) AlchemyArt.Motes(pos, 1, AlchemyArt.Main, 0.05f, 0.3f);
                yield return null;
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }
    }

    // v2.4.38: Homunculus Mimic: when you cast an arcana (your character enters its state), the Homunculus' hand (an
    // invisible ally caster on you) casts the same arcana a moment later at half damage. Arcana enemies can't cast
    // (the mod's own, some Arcanos ones) are mimicked as a burst of their element instead.
    [HarmonyPatch(typeof(FSM), "ChangeState", new Type[] { typeof(string), typeof(bool) })]
    static class XMimicPatch
    {
        static void Postfix(FSM __instance, string __0)
        {
            if (Time.time >= X2.MimicUntil || __0 == null) return;
            try
            {
                Player p = Elites.Player0;
                if (p == null || p.fsm != __instance || p.skillsDict == null) return;
                object o; if (!((System.Collections.IDictionary)p.skillsDict).Contains(__0)) return;
                o = ((System.Collections.IDictionary)p.skillsDict)[__0];
                Player.SkillState s = o as Player.SkillState;
                if (s == null || s.isBasic || s.isDash || __0.StartsWith("Alchemical")) return;
                p.StartCoroutine(XMimic.Copy(p, s));
            }
            catch (Exception) { }
        }
    }

    // v2.4.43: the Homunculus' hand, seen: your Homunculus Mimic card's floating hand hovers behind your shoulder while
    // the mimic is open, and each of your arcana is cast again from it 0.35s later at half damage: the same arcana when
    // enemies can cast it, else one of its element's (always the same one for a given arcana). An invisible ally caster
    // rides on the hand to own the casts (its attacks are yours, so they hit enemies).
    internal static class XMimic
    {
        static Enemy hand;
        static SpriteRenderer look;
        static bool floating;
        static float side = -1f, flashUntil;

        internal static void Open(Player p, float secs)
        {
            X2.MimicUntil = Time.time + secs;
            AlchemyArt.Clap(p.transform.position, AlchemyArt.Main);
            AlchemyArt.Circle(AlchemyArt.Design.Vessel, p.transform.position, 1.5f, 0.9f, AlchemyArt.Main, null, null, 4f);
            Show(p);
            if (hand == null) XAllies.Spawn(p, "Chaos", -1, 0.5f, 600f, null, e => { hand = e; XAllies.MakeHand(e, p); });
        }

        static void Show(Player p)
        {
            try
            {
                if (look == null)
                {
                    Sprite s = AlchemyIconArt.Get("AlchemicalXHomunculus");
                    if (s == null) return;
                    look = new GameObject("HB_HomunculusHand").AddComponent<SpriteRenderer>();
                    look.sprite = s;
                }
                look.gameObject.SetActive(true);
                look.transform.position = AlchemyArt.SnapTo(Spot(p));
                AlchemyArt.Ripple(Spot(p), AlchemyArt.Main);
                AlchemyArt.Motes(Spot(p), 5, AlchemyArt.Main, 0.3f, 1.2f);
                if (!floating) p.StartCoroutine(Float(p));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("X mimic hand: " + ex.Message); }
        }

        // Behind your shoulder (the side away from where you face), bobbing; it brightens as it casts.
        static Vector2 Spot(Player p)
        {
            return (Vector2)p.transform.position + new Vector2(0.85f * side, 1.05f + Mathf.Sin(Time.time * 3.2f) * 0.08f);
        }

        static IEnumerator Float(Player p)
        {
            floating = true;
            while (p != null && look != null && Time.time < X2.MimicUntil)
            {
                float want = p.spriteRenderer != null && p.spriteRenderer.flipX ? 1f : -1f;
                side = Mathf.MoveTowards(side, want, Time.deltaTime * 4f);
                look.transform.position = AlchemyArt.SnapTo(Spot(p));
                look.flipX = side > 0f;
                if (p.spriteRenderer != null) { look.sortingLayerID = p.spriteRenderer.sortingLayerID; look.sortingOrder = p.spriteRenderer.sortingOrder + 3; }
                look.color = Time.time < flashUntil ? new Color(1f, 0.75f, 0.7f, 1f) : Color.white;
                yield return null;
            }
            if (look != null)
            {
                AlchemyArt.Motes(look.transform.position, 8, AlchemyArt.Main, 0.3f, 1.4f);
                AlchemyArt.Ripple(look.transform.position, AlchemyArt.Main);
                look.gameObject.SetActive(false);
            }
            floating = false;
        }

        // The hand crackles with alchemic arcs while the mimic is open.
        internal static IEnumerator Glow(Player p)
        {
            AlchemyPalette pal = AlchemyArt.Main;
            int k = 0;
            while (p != null && Time.time < X2.MimicUntil)
            {
                Vector2 at = Hand(p);
                AlchemyArt.Bolt(at + UnityEngine.Random.insideUnitCircle * 0.2f, UnityEngine.Random.Range(0f, 360f), 0, pal, false);
                if (k++ % 2 == 0) AlchemyArt.Motes(at, 1, pal, 0.2f, 0.8f);
                yield return new WaitForSeconds(0.22f);
            }
        }

        internal static Vector2 Hand(Player p)
        {
            if (look != null && look.gameObject.activeSelf) return look.transform.position;
            return (Vector2)p.transform.position + new Vector2(0.6f, 0.6f);
        }

        static readonly Dictionary<string, ArcanaDef> copies = new Dictionary<string, ArcanaDef>();

        // What the hand casts for one of your arcana: the arcana itself if enemies can cast it, else one of its element's.
        static ArcanaDef CopyOf(Player.SkillState s)
        {
            ArcanaDef d;
            if (copies.TryGetValue(s.skillID, out d)) return d;
            d = null;
            try
            {
                d = ArcanaCatalog.Get(s.skillID);
                if (d == null || !d.Castable)
                {
                    List<ArcanaDef> pool = XAllies.PoolFor(XAllies.PrefixOf(Infusion.CurrentElement(s)), 8);
                    d = pool.Count > 0 ? pool[Mathf.Abs(s.skillID.GetHashCode()) % pool.Count] : null;
                }
            }
            catch (Exception) { d = null; }
            copies[s.skillID] = d;
            return d;
        }

        internal static IEnumerator Copy(Player p, Player.SkillState s)
        {
            yield return new WaitForSeconds(0.35f);
            if (p == null || Time.time >= X2.MimicUntil + 0.4f) yield break;
            Vector2 from = Hand(p);
            Enemy target = X.Nearest(from, 10f);
            Vector2 aim = target != null ? (Vector2)target.transform.position : from + (p.spriteRenderer != null && p.spriteRenderer.flipX ? Vector2.left : Vector2.right) * 3f;
            ArcanaDef d = CopyOf(s);
            flashUntil = Time.time + 0.15f;
            AlchemyArt.Circle(AlchemyArt.Design.Node, from, 0.5f, 0.4f, AlchemyArt.Main, null, null, 0f, AlchemyArt.GMoon);
            AlchemyArt.Chain(from, aim, AlchemyArt.Main, false);
            if (d != null && hand != null)
            {
                try { hand.transform.position = from; Vector2 way = aim - from; ArcanaCaster.CastAll(hand, d, way.sqrMagnitude > 0.01f ? way.normalized : Vector2.right, from, false); Plugin.Log.LogInfo("X mimic: " + s.skillID + " copied as " + d.SkillID); yield break; } // v2.4.45: a direction (a position was taken for one)
                catch (Exception ex) { Plugin.Log.LogWarning("X mimic " + s.skillID + ": " + ex.Message); }
            }
            if (target != null) X.Hit(p, "AlchemicalXHomunculus", aim, 1.4f, AlchemicalArcana.Scaled(14), Infusion.CurrentElement(s), 0.35f, AlchemicalArcana.Fx.Explosion);
        }
    }
    // Echo of the Last Run and the Homunculus' hand: their own Contestant spells are refused (the team-match AI's
    // Blizzard, Tornado, Sword Throw and Fireball); they cast the arcana they were given.
    [HarmonyPatch(typeof(FSM), "ChangeState", new Type[] { typeof(string), typeof(bool) })]
    static class XAllySpellsPatch
    {
        static readonly HashSet<string> Own = new HashSet<string> { "Tornado", "SwordThrow", "Fireball", "FrostMageSummonBlizzard" };
        static bool Prefix(FSM __instance, ref string __0)
        {
            if (__0 == null || !Own.Contains(__0) || XAllies.Marked.Count == 0) return true;
            foreach (Enemy e in XAllies.Marked) if (e != null && e.fsm == __instance) { if (__instance.currentStateName == "Chase") return false; __0 = "Chase"; return true; }
            return true;
        }
    }

    // A friendly wizard (the game's own team-match AI, as Azoth's Mirror uses it): Frost Familiars, Echo of the Last Run,
    // and the Homunculus' hand.
    internal static class XAllies
    {
        internal static readonly List<Enemy> Marked = new List<Enemy>();   // cast given arcana, not their own spells
        static readonly HashSet<Enemy> weak = new HashSet<Enemy>();        // the hand: half damage
        internal static float DamageFor(Enemy owner) { return owner != null && weak.Contains(owner) ? 0.5f : 1f; }
        internal static bool Friendly(Enemy e) { return e != null && (Marked.Contains(e) || weak.Contains(e)); } // v2.4.43

        internal static string PrefixOf(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: return "Flame";
                case ElementType.Water: case ElementType.Ice: return "Frost";
                case ElementType.Air: return "Wind";
                case ElementType.Lightning: return "Lightning";
                case ElementType.Earth: return "Earth";
                default: return "Chaos";
            }
        }

        // Up to n arcana of an element that an enemy (or an ally) can cast.
        internal static List<ArcanaDef> PoolFor(string prefix, int n)
        {
            List<ArcanaDef> l = new List<ArcanaDef>();
            try { foreach (ArcanaDef d in ArcanaCatalog.Pool(prefix)) { if (d != null && d.Castable && !l.Exists(x => x.SkillID == d.SkillID)) l.Add(d); if (l.Count >= n) break; } } catch (Exception) { }
            return l;
        }

        // v2.4.43: casts its arcana at the nearest enemy every few seconds, in turn. v2.4.45: aimed by direction (a target
        // position was taken for a direction, and the caster's own aim fell back to you: the casts went wrong or at you).
        // An ally idling far from the fight blinks beside the nearest enemy (a ripple and sparks where it leaves and lands).
        // v2.4.49: each arcana is a cast state on the ally (ArcanaState, as rivals cast), entered only by Drive: it stops,
        // turns to the enemy, plays the player's animation for that arcana, winds up, casts, then runs on. It cast from
        // mid-run before, with no animation.
        static List<string> Arm(Enemy a, List<ArcanaDef> defs)
        {
            List<string> names = new List<string>();
            foreach (ArcanaDef d0 in defs)
            {
                string name = null;
                try
                {
                    ArcanaDef d = d0.Scaled(1f, 0.7f);
                    name = "AllyArcana" + d.SkillID;
                    if (a.fsm != null && !a.fsm.HasState(name) && EnemyArcana.GetPrefab(d) != null)
                    {
                        OwnerContext.Ensure(d.SkillID);
                        a.fsm.AddState(new ArcanaState(name, a.fsm, a, d, false));
                    }
                    if (a.fsm == null || !a.fsm.HasState(name)) name = null;
                }
                catch (Exception ex) { name = null; Plugin.Log.LogWarning("X ally arcana " + d0.SkillID + ": " + ex.Message); }
                names.Add(name); // null: cast directly, as before
            }
            return names;
        }

        // The states an ally may start a cast from: running after an enemy, idling, heading home.
        static bool Free(Enemy a)
        {
            string s = a.fsm != null ? a.fsm.currentStateName : null;
            return s == "Chase" || s == "Idle" || s == "GoBack";
        }

        static bool driveWarned;
        internal static IEnumerator Drive(Enemy a, List<ArcanaDef> defs, float gap)
        {
            if (defs == null || defs.Count == 0) yield break;
            int i = 0;
            float nextBlink = Time.time + 1.5f;
            yield return new WaitForSeconds(0.6f);
            List<string> states = a != null ? Arm(a, defs) : null;
            while (a != null && a.health != null && a.health.CurrentHealthValue > 0)
            {
                Vector2 me = a.transform.position;
                Enemy t = X.Nearest(me, 22f);
                if (t == null) { yield return new WaitForSeconds(0.3f); continue; }
                Vector2 there = t.transform.position;
                float dist = Vector2.Distance(me, there);
                if (dist > 7f)
                {
                    if (Time.time >= nextBlink)
                    {
                        nextBlink = Time.time + 2.5f;
                        Vector2 land = there + (me - there).normalized * 2.5f;
                        try { land = Entity.GetAvailableNearbyLocation(land, false, false); } catch (Exception) { }
                        AlchemyArt.Ripple(me, AlchemyArt.Main); AlchemyArt.Motes(me, 5, AlchemyArt.Main, 0.3f, 1.4f);
                        a.transform.position = land;
                        AlchemyArt.Ripple(land, AlchemyArt.Main); AlchemyArt.Motes(land, 5, AlchemyArt.Main, 0.3f, 1.4f);
                    }
                    yield return new WaitForSeconds(0.25f);
                    continue;
                }
                if (!Free(a)) { yield return new WaitForSeconds(0.1f); continue; } // mid-dash, swing, hurt: the next opening
                int k = i++ % defs.Count;
                string st = states != null && k < states.Count ? states[k] : null;
                try
                {
                    if (st != null) a.fsm.ChangeState(st, true);
                    else { Vector2 way = there - me; ArcanaCaster.CastAll(a, defs[k], way.sqrMagnitude > 0.01f ? way.normalized : Vector2.right, null, false); }
                }
                catch (Exception ex) { if (!driveWarned) { driveWarned = true; Plugin.Log.LogWarning("X ally cast: " + ex.Message); } }
                yield return new WaitForSeconds(gap + UnityEngine.Random.Range(0f, 0.6f));
            }
        }
        // v2.4.43: a Frost Familiar: an icy little wizard casting Frost arcana (it was a plain dark Contestant casting its own).
        internal static void Familiar(Enemy a, Player p, bool sig)
        {
            if (a == null || p == null) return;
            Marked.Add(a);
            try { string key = Infusion.RampKey(ElementType.Ice) ?? Infusion.RampKey(ElementType.Water); if (key != null) RecolorEngine.RecolorBody(a, key, false); } catch (Exception) { }
            a.element = ElementType.Water;
            List<ArcanaDef> frost = PoolFor("Frost", 4);
            p.StartCoroutine(Drive(a, frost, sig ? 1.8f : 2.4f));
            AlchemyArt.Motes(a.transform.position, 6, AlchemyArt.Of(ElementType.Ice), 0.4f, 1.4f);
        }

        internal static void Spawn(Player p, string prefix, int robeRow, float scale, float seconds, string line, Action<Enemy> setup = null)
        {
            if (p == null) return;
            Vector2 at = (Vector2)p.transform.position + UnityEngine.Random.insideUnitCircle.normalized * 1.6f;
            try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
            Enemy a = null;
            try { a = Enemy.Spawn("Contestant", at, null, false, true, false, false, false); } catch (Exception) { a = null; }
            if (a == null) return;
            Contestant ct = a as Contestant;
            if (ct != null) ct.targetEnemyGroup = true;
            ElementType el;
            if (ElementalGiants.TryGetElement(a, prefix, out el)) a.element = el;
            a.gameObject.AddComponent<BossEventEnemy>();
            if (line != null) ArcanosBridge.Fx("Teletransporte", at);
            p.StartCoroutine(Run(a, p, robeRow, scale, seconds, line, setup));
        }

        // The Homunculus' hand: invisible, untouchable, still, on you.
        internal static void MakeHand(Enemy e, Player p)
        {
            if (e == null) return;
            weak.Add(e); Marked.Add(e);
            try
            {
                if (e.health != null) { e.health.invulnerable = true; e.health.showDamageNumbers = false; }
                foreach (Renderer r in e.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = false;
                foreach (Collider2D c in e.GetComponentsInChildren<Collider2D>(true)) if (c != null && c.GetComponentInParent<Attack>() == null) c.enabled = false;
                foreach (Rigidbody2D rb in e.GetComponentsInChildren<Rigidbody2D>(true)) if (rb != null) rb.isKinematic = true;
                e.enabled = false; // no AI: it only casts what you cast
            }
            catch (Exception) { }
            if (p != null) p.StartCoroutine(Follow(e, p));
        }

        static IEnumerator Follow(Enemy e, Player p)
        {
            while (e != null && p != null && Time.time < X2.MimicUntil + 0.4f) { e.transform.position = XMimic.Hand(p); yield return null; }
            // v2.4.43: the hand's caster leaves with the mimic (it lived its own timer before, and could vanish mid-mimic)
            if (e != null)
            {
                Marked.Remove(e); weak.Remove(e);
                try { GameController.allies.Remove(e.gameObject); } catch (Exception) { }
                UnityEngine.Object.Destroy(e.gameObject);
            }        }

        static IEnumerator Run(Enemy a, Player p, int robeRow, float scale, float seconds, string line, Action<Enemy> setup)
        {
            yield return null;
            yield return null;
            if (a == null) yield break;
            try
            {
                if (a.targetGroup != GameController.enemies) Traverse.Create(a).Property("targetGroup").SetValue(GameController.enemies);
                Traverse.Create(a).Property("currentGroup").SetValue(GameController.allies);
                GameController.enemies.Remove(a.gameObject);
                if (!GameController.allies.Contains(a.gameObject)) GameController.allies.Add(a.gameObject);
                a.skillCategory = "EnemyOnly";
                a.onlyTargetPlayers = false;
                a.transform.localScale = a.transform.localScale * scale;
                if (robeRow >= 0) RivalLoadout.ApplyRobeColor(a, robeRow);
                float hp = Rivals.TierHP(RivalTier.Medium) * scale;
                a.health.healthStat.AddMod(new NumVarStatMod("HB_XAllyHP", hp, 10, VarStatModType.Override, true));
                a.health.CurrentHealthValue = Mathf.RoundToInt(hp);
                if (a.availableEnemySkillsDict != null) a.availableEnemySkillsDict.Remove("FrostMageSummonBlizzard");
                // v2.4.46: its chase gives up (back home to stand idle) when the target is beyond its duel radii: wide open
                Traverse tr = Traverse.Create(a);
                foreach (string f in new[] { "escapeRadius", "alertRadius", "maxAlertDistance" }) try { if (tr.Field(f).FieldExists()) tr.Field(f).SetValue(30f); } catch (Exception) { }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("X ally setup: " + ex.Message); }
            if (setup != null) try { setup(a); } catch (Exception ex) { Plugin.Log.LogWarning("X ally: " + ex.Message); }
            if (line != null) RivalSpeech.Say("Ally", line, new Color(0.85f, 0.95f, 1f), 2.5f);
            float end = Time.time + seconds;
            while (a != null && a.health != null && a.health.CurrentHealthValue > 0 && Time.time < end && p != null && !p.IsDead) yield return new WaitForSeconds(0.25f);
            if (a != null)
            {
                if (!weak.Contains(a)) ArcanosBridge.Fx("Teletransporte", a.transform.position);
                Marked.Remove(a); weak.Remove(a);
                try { GameController.allies.Remove(a.gameObject); } catch (Exception) { }
                UnityEngine.Object.Destroy(a.gameObject);
            }
            Marked.RemoveAll(x => x == null);
        }
    }

    // v2.4.38: art drawn in code: a game sprite (in its own palette) on its card, and the slime look for Hive Brood.
    internal static class XLooks
    {
        static readonly Dictionary<string, KeyValuePair<Sprite, Material>> looks = new Dictionary<string, KeyValuePair<Sprite, Material>>();

        internal static KeyValuePair<Sprite, Material> Of(string key, Func<GameObject> prefab)
        {
            KeyValuePair<Sprite, Material> l;
            if (looks.TryGetValue(key, out l) && l.Key != null) return l;
            l = new KeyValuePair<Sprite, Material>(null, null);
            try
            {
                GameObject pf = prefab();
                SpriteRenderer best = null;
                if (pf != null) foreach (SpriteRenderer s in pf.GetComponentsInChildren<SpriteRenderer>(true)) if (s != null && s.sprite != null && (best == null || s.sprite.rect.width * s.sprite.rect.height > best.sprite.rect.width * best.sprite.rect.height)) best = s;
                if (best != null) l = new KeyValuePair<Sprite, Material>(best.sprite, best.sharedMaterial);
            }
            catch (Exception) { }
            if (l.Key != null) looks[key] = l;
            return l;
        }

        internal static GameObject EnemyPrefab(string key)
        {
            try
            {
                IDictionary paths = Traverse.Create(typeof(Enemy)).Field("enemyPrefabPaths").GetValue() as IDictionary;
                if (paths == null) paths = Traverse.Create(typeof(Enemy)).Property("enemyPrefabPaths").GetValue() as IDictionary;
                if (paths == null) return null;
                foreach (DictionaryEntry kv in paths) if (kv.Key != null && kv.Key.ToString() == key && kv.Value != null) return ChaosBundle.Get(kv.Value.ToString());
            }
            catch (Exception) { }
            return null;
        }

        internal static Sprite Plain(KeyValuePair<Sprite, Material> look, int row, string ramp, string name, string palettePath = null, bool square = false) { return look.Key != null ? AlchemicalIcons.Decode(look.Key, look.Value, row, ramp, name, palettePath, square) : null; } // v2.4.43
        // v2.4.47: a sprite by name from one of the game's sheets (a prefab's biggest sprite was its round shadow: the
        // "white balls" and the coffin icon's ball), decoded through the sheet's palette.
        static readonly Dictionary<string, Sprite> named = new Dictionary<string, Sprite>();
        internal static Sprite SheetSprite(string sheetPath, string name)
        {
            Sprite s;
            string key = sheetPath + "/" + name;
            if (named.TryGetValue(key, out s) && s != null) return s;
            s = null;
            try { Sprite[] all = ChaosBundle.GetWithSubAssets<Sprite>(sheetPath); if (all != null) foreach (Sprite x in all) if (x != null && x.name == name) { s = x; break; } } catch (Exception) { }
            if (s == null) try { foreach (Sprite x in Resources.FindObjectsOfTypeAll<Sprite>()) if (x != null && x.name == name) { s = x; break; } } catch (Exception) { }
            if (s != null) named[key] = s;
            else Plugin.Log.LogWarning("X sprite " + name + " not found in " + sheetPath);
            return s;
        }

        internal static Sprite SheetPlain(string sheetPath, string name, string palettePath, int row, string ramp, bool square = false)
        {
            Sprite s = SheetSprite(sheetPath, name);
            return s != null ? AlchemicalIcons.Decode(s, null, row, ramp, name, palettePath, square) : null;
        }

        internal const string BlobSheet = "Assets/Sprites/Enemies/Blob.png", BlobPalette = "Assets/Sprites/Enemies/BlobColorIndex.png";
        internal const string CoffinSheet = "Assets/Sprites/Enemies/CoffinKnight.png", CoffinPalette = "Assets/Sprites/Enemies/CoffinKnightColorIndex.png";

        internal static KeyValuePair<Sprite, Material> Slime() { return Of("BlobMini", () => EnemyPrefab("BlobMini") ?? EnemyPrefab("Blob")); }
        internal static KeyValuePair<Sprite, Material> Coffin() { return Of("ThrownCoffinBlock", () => ThrownCoffinBlock.Prefab); }
        internal static KeyValuePair<Sprite, Material> Pillar() { return Of("EarthPillar", () => EarthPillar.Prefab); }

        internal static Sprite Card(string card, string ramp, KeyValuePair<Sprite, Material> look, int paletteRow, int copies, string name)
        {
            if (look.Key == null) return null;
            Sprite basis = null;
            try { basis = IconManager.GetSkillIcon(card); } catch (Exception) { }
            return basis != null ? AlchemicalIcons.OnCard(basis, ramp, look.Key, look.Value, paletteRow, copies, name) : null;
        }
    }
}