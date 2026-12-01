using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.3: the mod's own arcana, real player arcana registered through LegendAPI's skill module (as WoL Arcanos
    // adds its own). Each is a Player.SkillState subclass; its hits are the game's circle hitbox, set up from a vanilla
    // player arcana (so they target enemies and count as yours), then given this arcana's ID, damage and element, and
    // passed through the infusion like any arcana (so its versions apply). Icons are drawn in code, unless
    // BepInEx/plugins/<this mod>/icons/<ID>.png exists.
    //   Azoth's Mirror (beat Azoth): a small clone of you that echoes each arcana you cast as a smaller burst of its element.
    //   Council arcana (a win over the Master in a changed fight + a best Pact level): its attacks, from you.
    //   Echoes (beat the Master Purified, best Pact 8): its ghost fights beside you. Sura's: beat Sura at Pact 5 / 10 / 15.
    internal sealed class AlchemicalArcanaDef
    {
        public string ID, Name, Desc, Signature;
        public int PactLevel;           // 0: unlocked another way (Unlock)
        public Func<bool> Unlock;
        public Type State;
        public float Cooldown;
        public ElementType Element = ElementType.Neutral;
        public string IconA, IconB;     // ramp keys for the generated icon
        public string Master;           // a Council ghost's member ID ("FireBoss")
        public string Card;             // v2.4.9: a Council arcana's card art (a vanilla arcana's icon)
        public string SpellName, CastSteps, SigSteps; // v2.4.19: a Council arcana's attack (its name, its states in order, as your signature)
        public string CastMode, SigMode;              // v2.4.20: how the cast / signature changes the attack (CouncilSignatures)
        public string How;              // v2.4.19: how it unlocks (the rewards gallery)
        public string CardRamp;         // v2.4.35: the card art recoloured onto this ramp
        public bool Alchemy;            // v2.4.37: an element-shifting arcana (v2.4.38: white and crimson art; its own page once that exists)
        public Func<Sprite> IconFn;     // v2.4.38: art drawn in code (a sprite on its card)
    }

    internal static class AlchemicalArcana
    {
        // v2.4.35: the core arcana plus the expansion (ExpansionArcana).
        internal static readonly AlchemicalArcanaDef[] All = Join(CoreDefs(), ExpansionArcana.Defs);
        static AlchemicalArcanaDef[] Join(AlchemicalArcanaDef[] a, AlchemicalArcanaDef[] b) { List<AlchemicalArcanaDef> l = new List<AlchemicalArcanaDef>(a); l.AddRange(b); return l.ToArray(); }

        static AlchemicalArcanaDef[] CoreDefs() { return new AlchemicalArcanaDef[]
        {
            // v2.4.9: the Council arcana: you cast a Master's own attack (hidden on you). v2.4.19: each needs a win over that
            // Master in a changed Council fight (corrupted, radiant, prismatic, infused or purified) and a best Pact level.
            // v2.4.20: signatures change the attack (bigger, a blast, a split...) instead of repeating it.
            Council("FireBoss", ElementType.Fire, 4, typeof(CouncilFireState), null, null, null),
            Council("IceBoss", ElementType.Water, 7, typeof(CouncilIceState), "IceSword", "Big:2.1", "An even bigger greatsword."),
            Council("EarthBoss", ElementType.Earth, 10, typeof(CouncilEarthState), null, null, null),
            Council("AirBoss", ElementType.Air, 14, typeof(CouncilAirState), "GaleBlast", "Big:1.6", "A bigger Gale Blast."),
            Council("LightningBoss", ElementType.Lightning, 18, typeof(CouncilLightningState), "ShockNet", "Orbs", "Twice the orbs."),
            // v2.4.19: more of the Masters' attacks that no player arcana matches.
            Spell("FireBoss", "FireBarrage", "Fire Barrage", "FireBarrage", "FireBarrage", "Blast", "Bigger fireballs, each ending in a big explosion.", "UseFireBombard", ElementType.Fire, 6, typeof(CouncilFireBarrageState)),
            Spell("IceBoss", "WaterBomb", "Water Bomb", "WaterBomb", "WaterBomb", "Split", "Its bombs split into rings of splashes.", "UseWaterBall", ElementType.Water, 9, typeof(CouncilWaterBombState)),
            Spell("EarthBoss", "PoisonBomb", "Poison Bomb", "PoisonBomb", "PoisonBomb", "MegaBomb", "One massive bomb that drags enemies into its poison.", "UsePoisonBolas", ElementType.Earth, 12, typeof(CouncilPoisonBombState)),
            Spell("AirBoss", "WindArrows", "Wind Arrows", "WindArrowBall", "WindArrowBall", "Big:1.5", "Bigger arrows.", "UseWindSeekers", ElementType.Air, 16, typeof(CouncilWindArrowsState)),
            // v2.4.20: the Lightning twins: the drum on its own, and their other attacks (the partner takes part, as a ghost).
            Spell("LightningBoss", "ThunderDrum", "Thunder Drum", "ThunderDrum", "ThunderDrum", "Big:1.6", "Bigger thunder waves.", "SummonThunderWave", ElementType.Lightning, 18, typeof(CouncilThunderDrumState)),
            Spell("LightningBoss", "ShockBlender", "Shock Blender", "ShockBlender", "ShockBlender", "Big:1.5", "Bigger orbs.", "UseShockNova", ElementType.Lightning, 19, typeof(CouncilShockBlenderState)),
            CastMode(Spell("LightningBoss", "ShrinkBox", "Shrink Box", "ShrinkBox", "ShrinkBox", "Big:1.0", "A full-size box.", "UseMagSphere", ElementType.Lightning, 20, typeof(CouncilShrinkBoxState)), "Big:0.75"), // v2.4.21: smaller
            Spell("LightningBoss", "ChainSpin", "Chain Spin", "ChainSpin", "ChainSpin", "Big:1.4", "A bigger chain.", "UseShockWhip", ElementType.Lightning, 20, typeof(CouncilChainSpinState)),
            // v2.4.19: Sura's: beat Sura herself (not a champion) at Pact 5 or more.
            SuraSpell(),
            SuraAscension(),
            new AlchemicalArcanaDef { ID = "AlchemicalAzothMirror", Name = "Azoth's Mirror", State = typeof(AzothMirrorState), Unlock = () => Philosopher.Defeated, Element = ElementType.Chaos, Cooldown = 18f, IconA = "Rubedo", IconB = "Pure", How = "Beat Azoth",
                Desc = "A small clone of you for 12s. Each arcana you cast, it echoes as a smaller burst of that arcana's element, versions included.", Signature = "The clone stays 20s." },
            Ghost("FireBoss", "Echo of the Flame Empress", "Fire", ElementType.Fire, "a line of flame toward the enemy", typeof(GhostFireState)),
            Ghost("IceBoss", "Echo of the Frost Master", "Water", ElementType.Water, "a ring of frost around the enemy", typeof(GhostIceState)),
            Ghost("EarthBoss", "Echo of the Earth Master", "Earth", ElementType.Earth, "three crushing slams on the enemy", typeof(GhostEarthState)),
            Ghost("AirBoss", "Echo of the Wind Master", "Wind", ElementType.Air, "a gale spiralling out from the enemy", typeof(GhostAirState)),
            Ghost("LightningBoss", "Echo of the Lightning Masters", "Thunder", ElementType.Lightning, "four strikes around the enemy", typeof(GhostLightningState)),
            SuraGhost(),
        }; }

        // v2.4.19: progress behind the unlocks.
        internal const int EchoPact = 8, SuraSpellPact = 5, SuraEchoPact = 10;
        internal static bool Beaten(string master) { return Progress.GetBool("council." + master) || Progress.GetBool("ghost." + master); }
        internal static bool SuraBeatenAt(int pact) { return Progress.GetInt("sura.wins") > 0 && Progress.GetInt("sura.bestpact") >= pact; }

        static AlchemicalArcanaDef Council(string master, ElementType el, int pact, Type state, string sig, string sigMode, string sigText)
        {
            CouncilAttack a = CouncilEcho.For(master);
            if (sig == null) { sig = a.CastSig; sigText = (a.Cast == a.CastSig ? "A " : "Its ") + a.CastSigName + (a.Cast == a.CastSig ? "." : " instead."); }
            return Spell(master, null, a.CastName, a.Cast, sig, sigMode, sigText, a.Card, el, pact, state);
        }

        static AlchemicalArcanaDef Spell(string master, string suffix, string name, string cast, string sig, string sigMode, string sigText, string card, ElementType el, int pact, Type state)
        {
            string m = master;
            int lv = pact;
            return new AlchemicalArcanaDef
            {
                ID = "AlchemicalCouncil" + master + (suffix ?? ""), Name = name, SpellName = name, CastSteps = cast, SigSteps = sig, SigMode = sigMode, State = state, Master = master, Element = el,
                Cooldown = 10f, PactLevel = pact, Card = card, // v2.4.19: 7s -> 10s
                Unlock = () => (Beaten(m) && PactModifiers.Best >= lv) || TestKeys.AllRobes,
                How = "Beat it changed  ·  Pact " + pact,
                Desc = "Cast the Master's " + name + ".", Signature = sigText,
            };
        }

        static AlchemicalArcanaDef CastMode(AlchemicalArcanaDef d, string mode) { d.CastMode = mode; return d; }

        static AlchemicalArcanaDef SuraSpell()
        {
            CouncilAttack a = CouncilEcho.For("FinalBoss");
            return new AlchemicalArcanaDef
            {
                ID = "AlchemicalCouncilFinalBoss", Name = a.CastName, SpellName = a.CastName, CastSteps = a.Cast, SigSteps = a.Cast, SigMode = "Volley", State = typeof(CouncilSuraState), Master = "FinalBoss",
                Element = ElementType.Chaos, Cooldown = 12f, Card = a.Card, Unlock = () => SuraBeatenAt(SuraSpellPact) || TestKeys.AllRobes, How = "Beat Sura  ·  Pact " + SuraSpellPact,
                Desc = "Cast Sura's " + a.CastName + ".", Signature = "Three waves in quick succession.",
            };
        }

        // v2.4.20: Sura's final form: her chaos monster rises over you while she unleashes her super attacks.
        internal const int SuraAscendPact = 15;
        static AlchemicalArcanaDef SuraAscension()
        {
            return new AlchemicalArcanaDef
            {
                ID = "AlchemicalCouncilFinalBossAscension", Name = "Chaos Ascension", SpellName = "Chaos Ascension", State = typeof(CouncilSuraAscendState), Master = "FinalBoss", Element = ElementType.Chaos,
                CastSteps = "FinalBossChaosBeam,FinalBossChaosWave", CastMode = "Ascend", SigSteps = "FinalBossChaosBall,FinalBossChaosBeam,FinalBossChaosWave", SigMode = "Ascend", // v2.4.29: her chaos attacks, inside her chaos spirit
                Cooldown = 24f, Card = "UseChaosMinion", Unlock = () => SuraBeatenAt(SuraAscendPact) || TestKeys.AllRobes, How = "Beat Sura  ·  Pact " + SuraAscendPact,
                Desc = "Sura's giant chaos spirit rises around you while she unleashes her Chaos Beam and Chaos Wave.", Signature = "Her Chaos Ball first.",
            };
        }

        static AlchemicalArcanaDef Ghost(string master, string name, string ramp, ElementType el, string what, Type state)
        {
            string m = master;
            return new AlchemicalArcanaDef
            {
                ID = "AlchemicalGhost" + master, Name = name, State = state, Master = master, Element = el, Cooldown = 15f, IconA = ramp, // v2.4.19: 20s -> 32s; v2.4.30: 15s
                Unlock = () => (Progress.GetBool("ghost." + m) && PactModifiers.Best >= EchoPact) || TestKeys.AllRobes,
                How = "Beat it Purified  ·  Pact " + EchoPact,
                Desc = "The Master's ghost fights beside you for a while: its " + CouncilEcho.For(master).NormalName + ", " + CouncilEcho.For(master).SignatureName + " and more.", Signature = "It stays for more attacks.",
            };
        }

        static AlchemicalArcanaDef SuraGhost()
        {
            return new AlchemicalArcanaDef
            {
                ID = "AlchemicalGhostFinalBoss", Name = "Echo of Sura", State = typeof(GhostSuraState), Master = "FinalBoss", Element = ElementType.Chaos, Cooldown = 15f, IconA = "Chaos", // v2.4.30: 15s like every Echo
                Unlock = () => SuraBeatenAt(SuraEchoPact) || TestKeys.AllRobes, How = "Beat Sura  ·  Pact " + SuraEchoPact,
                Desc = "Sura's ghost fights beside you for a while: her Chaos Beam, Chaos Ball and more.", Signature = "She stays for more attacks.",
            };
        }
        internal static AlchemicalArcanaDef Def(string id) { foreach (AlchemicalArcanaDef d in All) if (d.ID == id) return d; return null; }
        internal static bool Hidden(AlchemicalArcanaDef d) { return d != null && ((d.Alchemy && !AlchemyElement.Open) || (Necro.IsMember(d.ID) && !Necro.Open)); } // v2.4.52; v2.4.59: necromancy waits for the Necromancer
        internal static bool Unlocked(AlchemicalArcanaDef d)
        {
            if (d == null) return false;
            // v2.4.52: the Alchemy arcana don't exist for you until the Primordial Alchemist falls: not in the books, the
            // drops, the shops or the statue's page (LegendAPI rerolls drops whose unlock condition is false)
            if (Hidden(d)) return false;
            if (d.Unlock != null) return d.Unlock();
            return PactModifiers.Best >= d.PactLevel || TestKeys.AllRobes;
        }

        internal static void TryRegister()
        {
            if (!MantleRobe.LegendApiPresent) return;
            AlchemyElement.Register(); // v2.4.37: the Alchemy element (its own spellbook page), before the arcana filed under it
            NecroElement.Register();   // v2.4.60: and necromancy's
            int n = 0;
            foreach (AlchemicalArcanaDef d in All)
            {
                if (d.Alchemy && AlchemyElement.PageReady && AlchemyElement.Value.HasValue) d.Element = AlchemyElement.Value.Value;
                if (Necro.IsMember(d.ID) && AlchemyElement.PageReady && NecroElement.Value.HasValue) d.Element = NecroElement.Value.Value;
                try { Register(d); n++; }
                catch (Exception ex) { Plugin.Log.LogWarning("ARCANA " + d.Name + " not registered: " + ex.Message); }
            }
            Plugin.Log.LogInfo("ARCANA alchemical arcana registered (" + n + ")");
        }

        static void Register(AlchemicalArcanaDef d)
        {
            AlchemicalArcanaDef def = d;
            LegendAPI.SkillStatsLevel[] levels = new LegendAPI.SkillStatsLevel[6];
            for (int i = 0; i < levels.Length; i++)
                levels[i] = new LegendAPI.SkillStatsLevel { elementType = d.Element, subElementType = ElementType.Neutral, showDamageNumber = true, showDamageEffect = true, damage = 20, cooldown = d.Cooldown, criticalHitChance = 0.05f, criticalDamageModifier = 1.5f, knockbackMultiplier = 1f, canHitStun = true, hitStunDurationModifier = 1f, overdriveDamageMultiplier = 1f, overdriveProgressMultiplier = 1f, extraStats = new Dictionary<string, object>() };
            LegendAPI.SkillStatsInfo stats = new LegendAPI.SkillStatsInfo { ID = d.ID, targetNames = new[] { "EnemyHurtBox", "DestructibleHurtBox" }, levelInfos = levels };
            LegendAPI.SkillInfo info = new LegendAPI.SkillInfo
            {
                ID = d.ID, displayName = d.Name, description = d.Desc, enhancedDescription = d.Signature, tier = 2, stateType = d.State,
                skillStats = stats, unlockCondition = () => Unlocked(def), priceMultiplier = 1,
            };
            LegendAPI.Skills.Register(info);
        }

        // ---------- hits ----------

        // A player hit: the circle hitbox set up from a vanilla arcana (enemy targets, your ownership), then this
        // arcana's ID, damage and element, and its infusion version.
        internal enum Fx { Explosion, Accent, None }

        internal static void Hit(Player p, string skillID, Vector2 at, float radius, int damage, ElementType el, float statusChance) { Hit(p, skillID, at, radius, damage, el, statusChance, Fx.Explosion); }

        internal static void Hit(Player p, string skillID, Vector2 at, float radius, int damage, ElementType el, float statusChance, Fx fx)
        {
            GameObject prefab = Attack.CirclePrefab;
            if (prefab == null || p == null) return;
            Attack atk = Globals.ChaosInst<Attack>(prefab, null, (Vector3)at, null);
            if (atk == null) return;
            atk.transform.localScale = Vector3.one;
            bool gentle = Gentle(skillID);
            if (gentle) radius *= 1.2f; // v2.4.57: the transmutation and gilded arcana reach a little farther
            CircleCollider2D cc = atk.GetComponent<CircleCollider2D>();
            if (cc != null) { cc.isTrigger = true; cc.radius = radius; cc.offset = Vector2.zero; }
            AttackInfo info = null;
            try { info = atk.SetAttackInfo("Player", "ShootFireball", 1, false); } catch (Exception) { }
            if (info == null) { UnityEngine.Object.Destroy(atk.gameObject); return; }
            info.skillID = skillID;
            info.damage = Mathf.Max(1, damage);
            info.burnChance = info.slowChance = info.poisonChance = info.shockChance = info.freezeChance = info.chaosChance = 0f;
            Infusion.SetStatus(info, el, statusChance, 1);
            if (gentle) info.knockbackMultiplier *= 0.3f; // ...and barely push enemies away (they're held, dragged, circled)
            try { Infusion.ApplyToAttack(atk); } catch (Exception) { } // this arcana's own version (fused / dual / Pure)
            atk.EnableForOneFrame(true, false);
            UnityEngine.Object.Destroy(atk.gameObject, 0.5f);
            if (fx == Fx.Explosion) AlchemicalFx.Impact(at, info.elementType, radius); // v2.4.7: the game's own explosion and element effects, recoloured
            else if (fx == Fx.Accent) try { InfusionAccents.ImpactAt(Infusion.RampKey(info.elementType), at); } catch (Exception) { }
        }

        // v2.4.57: the transmutation and gilded arcana (wider hits, little knockback)
        static bool Gentle(string id) { return id != null && (Aurified.Arcana.Contains(id) || Array.IndexOf(ExpansionWave4.Ids, id) >= 0 || Necro.IsMember(id)); }

        internal static int Scaled(int baseDamage) { return Mathf.RoundToInt(baseDamage * (1f + 0.15f * Mathf.Max(0, GameController.tierCount))); }

        internal static Vector2 Aim(Player p, float range)
        {
            Enemy best = null; float bd = range * range;
            if (GameController.enemies != null)
                foreach (GameObject go in GameController.enemies)
                {
                    if (go == null || !go.activeInHierarchy) continue;
                    Enemy e = go.GetComponent<Enemy>();
                    if (e == null || e.health == null || e.health.CurrentHealthValue <= 0) continue;
                    float d = ((Vector2)(e.transform.position - p.transform.position)).sqrMagnitude;
                    if (d < bd) { bd = d; best = e; }
                }
            if (best != null) return best.transform.position;
            Vector2 dir = p.spriteRenderer != null && p.spriteRenderer.flipX ? Vector2.left : Vector2.right;
            return (Vector2)p.transform.position + dir * 3f;
        }

        internal static readonly ElementType[] Base = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Chaos };

        internal static ElementType LastElement(Player p)
        {
            string k = Infusion.RecentKey;
            ElementType? el = ElementOfKey(k);
            if (el.HasValue) return el.Value;
            return Base[UnityEngine.Random.Range(0, Base.Length)];
        }

        internal static ElementType? ElementOfKey(string k)
        {
            if (string.IsNullOrEmpty(k)) return null;
            int cut = k.IndexOfAny(new[] { '+', '~' });
            if (k.StartsWith("Pure~") || k.StartsWith("Rubedo~")) k = k.Substring(k.IndexOf('~') + 1);
            else if (cut > 0) k = k.Substring(0, cut);
            switch (k)
            {
                case "Fire": return ElementType.Fire;
                case "Water": return ElementType.Water;
                case "Ice": return ElementType.Ice;
                case "Earth": return ElementType.Earth;
                case "Wind": return ElementType.Air;
                case "Thunder": return ElementType.Lightning;
                case "Chaos": return ElementType.Chaos;
            }
            return null;
        }

        internal static Coroutine Run(Player p, IEnumerator r) { return p != null ? p.StartCoroutine(r) : null; }

        // ---------- icons ----------
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, float> tried = new Dictionary<string, float>();

        internal static Sprite Icon(AlchemicalArcanaDef d)
        {
            Sprite s;
            if (icons.TryGetValue(d.ID, out s)) return s;
            float last; if (tried.TryGetValue(d.ID, out last) && Time.unscaledTime - last < 2f) return null; // v2.4.6: retries throttled
            tried[d.ID] = Time.unscaledTime;
            s = IconOverride.Get(d.ID);
            if (s == null) s = AlchemyIconArt.Get(d.ID); // v2.4.42: hand-placed pixel art for the expansion arcana
            if (s == null && d.IconFn != null) try { s = d.IconFn(); } catch (Exception) { } // v2.4.38
            if (s == null && d.Card != null) try { s = IconManager.GetSkillIcon(d.Card); if (s != null && s == Placeholder()) s = null; if (s != null && d.Alchemy) s = RecolorEngine.DualTwin(s, "Pure", "Rubedo") ?? s; else if (s != null && d.CardRamp != null) s = RecolorEngine.Twin(s, d.CardRamp) ?? s; } catch (Exception) { } // v2.4.9: the matching card (v2.4.35: recoloured)
            // v2.4.37: a card the game has no art for came back as its placeholder: the element's own card instead.
            if (s == null && d.Card != null) try { Sprite basis = IconManager.GetSkillIcon(ElementCard(d)); if (basis != null && basis != Placeholder()) { string ramp = d.CardRamp ?? Infusion.RampKey(d.Element); s = ramp != null ? (RecolorEngine.Twin(basis, ramp) ?? basis) : basis; Plugin.Log.LogInfo("ARCANA " + d.ID + ": no art for " + d.Card + ", using " + ElementCard(d)); } } catch (Exception) { }
            if (s == null && d.ID == "AlchemicalAzothMirror")
            {
                // v2.4.8: your wizard, in your robe's colours, on an arcana card (its box left out).
                try
                {
                    Player p = Elites.Player0; int row = p != null && p.equippedOutfit != null ? p.equippedOutfit.outfitColorIndex : 0;
                    Sprite wiz = IntroUI.RobeIcon(row), card = IconManager.GetSkillIcon("UsePhantomKnights");
                    if (wiz != null && card != null) s = AlchemicalIcons.Overlay(card, "Rubedo", wiz, d.ID);
                }
                catch (Exception) { }
            }
            if (s == null)
            {
                try
                {
                    Sprite basis = IconManager.GetSkillIcon(d.Master != null ? MasterIconSource(d.Master) : BaseIcon(d.ID)); // v2.4.8: a different card each
                    if (basis != null)
                    {
                        if (d.Master != null) s = AlchemicalIcons.Ghost(basis, d.IconA, d.Master);
                        else s = d.IconB != null ? RecolorEngine.DualTwin(basis, d.IconA, d.IconB) : RecolorEngine.Twin(basis, d.IconA);
                        if (s == null) s = RecolorEngine.Twin(basis, d.IconA) ?? basis;
                    }
                }
                catch (Exception ex) { Plugin.Log.LogWarning("ARCANA icon " + d.ID + " failed: " + ex.Message); }
            }
            if (s != null) icons[d.ID] = s; // v2.4.6: try again later if the game wasn't ready
            return s;
        }

        static Sprite placeholder;
        static Sprite Placeholder() { if (placeholder == null) try { placeholder = IconManager.GetSkillIcon("HybridBossesNoSuchSkill"); } catch (Exception) { } return placeholder; }

        static string ElementCard(AlchemicalArcanaDef d)
        {
            if (d.Alchemy) return "UseBabylonScales";
            switch (d.Element)
            {
                case ElementType.Fire: return "ShootFireball";
                case ElementType.Water: case ElementType.Ice: return "UseAquaBeam";
                case ElementType.Earth: return "UseEarthDrill";
                case ElementType.Air: return "UseWindFalcon";
                case ElementType.Lightning: return "UseLightningWard";
                default: return "UseChaosBall";
            }
        }

        static string BaseIcon(string id)
        {
            switch (id)
            {
                default: return "UsePhantomKnights";
            }
        }

        static string MasterIconSource(string master)
        {
            switch (master)
            {
                case "FireBoss": return "ShootFireball";
                case "IceBoss": return "UseAquaBeam";
                case "EarthBoss": return "UseEarthDrill";
                case "AirBoss": return "UseWindFalcon";
                case "FinalBoss": return "UseChaosBall";
                default: return "UseLightningWard";
            }
        }
    }

    // ---------- the states ----------

    internal abstract class AlchemicalState : Player.SkillState
    {
        // v2.4.6: runs before the base constructor (a field initializer): the game files every arcana under its element
        // in Player.elementSkillDict while building it, and an element missing there threw mid-way through setting up
        // the wizard (2.4.3: the "Neutral" arcana froze the player). Every element ours use gets its list first.
        readonly bool keysReady = EnsureElementKeys();
        static bool EnsureElementKeys()
        {
            try
            {
                if (Player.elementSkillDict == null) return false;
                foreach (ElementType el in new[] { ElementType.Neutral, ElementType.Chaos, ElementType.Fire, ElementType.Water, ElementType.Ice, ElementType.Earth, ElementType.Air, ElementType.Lightning })
                    if (!Player.elementSkillDict.ContainsKey(el)) Player.elementSkillDict[el] = new List<string>();
                if (AlchemyElement.Value.HasValue && !Player.elementSkillDict.ContainsKey(AlchemyElement.Value.Value)) Player.elementSkillDict[AlchemyElement.Value.Value] = new List<string>(); // v2.4.37
                if (NecroElement.Value.HasValue && !Player.elementSkillDict.ContainsKey(NecroElement.Value.Value)) Player.elementSkillDict[NecroElement.Value.Value] = new List<string>(); // v2.4.60
            }
            catch (Exception) { }
            return true;
        }

        protected AlchemicalState(string id, FSM fsm, Player p) : base(id, fsm, p)
        {
            hasSignatureVariant = true;
            if (AlchemyElement.IsMember(id)) element = AlchemyElement.FileUnder(AlchemicalArcana.Def(id)); // v2.4.51: Chaos until the Alchemy page opens
            try { empoweredStat.SetInitialBaseValue(true); } catch (Exception) { }
            SetAnimTimes(0.15f, 0.2f, 0.3f, 0.6f, 0.8f, 1f);
            RefreshUnlock(this); // v2.4.10: listed in Tomi's / Tomix's book once its condition holds
        }

        // The spellbook lists an arcana by its isUnlocked / signatureUnlocked flags (the game sets them when one is first
        // picked up, which test mode doesn't save): ours follow their unlock condition instead.
        internal static void RefreshUnlock(Player.SkillState s)
        {
            if (s == null || s.skillID == null) return;
            AlchemicalArcanaDef d = AlchemicalArcana.Def(s.skillID);
            if (d == null) return;
            // v2.4.32: both ways: test sessions (everything unlocked) set the game's own flags, which could stick; ours always
            // follow their real condition.
            bool on = AlchemicalArcana.Unlocked(d);
            if (on) { s.isUnlocked = true; s.signatureUnlocked = true; }
            else if (!Plugin.TestMode || AlchemicalArcana.Hidden(d)) { s.isUnlocked = false; s.signatureUnlocked = false; } // test mode keeps what your testing opened (v2.4.52: never an Alchemy arcana before the Alchemist falls)
        }

        public override void ExecuteSkill()
        {
            base.ExecuteSkill();
            try { Cast(parent, isUltimate); }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA " + skillID + " cast failed: " + ex.Message); }
        }

        protected abstract void Cast(Player p, bool signature);
    }

    // v2.4.9: the Council arcana: the Master's attack, from you.
    internal abstract class CouncilCastState : AlchemicalState
    {
        readonly string master;
        protected CouncilCastState(string master, FSM fsm, Player p) : base("AlchemicalCouncil" + master, fsm, p) { this.master = master; }
        // v2.4.19: its own attack from its definition (so a Master can have several arcana).
        protected override void Cast(Player p, bool sig)
        {
            AlchemicalArcanaDef d = AlchemicalArcana.Def(skillID);
            if (d != null && d.CastSteps != null) CouncilEcho.Cast(master, p, sig ? d.SigSteps : d.CastSteps, skillID, sig ? d.SigMode : d.CastMode);
            else CouncilEcho.Cast(master, p, sig, skillID);
        }
        protected CouncilCastState(string master, string id, FSM fsm, Player p) : base(id, fsm, p) { this.master = master; }
    }
    internal class CouncilFireState : CouncilCastState
    {
        public CouncilFireState(FSM fsm, Player p) : base("FireBoss", fsm, p) { }
        protected override void Cast(Player p, bool sig) { CouncilPorts.DragonLine(p, sig, inputVector); } // v2.4.11: a true player dash (v2.4.12: where you aim)
    }
    internal class CouncilIceState : CouncilCastState { public CouncilIceState(FSM fsm, Player p) : base("IceBoss", fsm, p) { } }
    internal class CouncilEarthState : CouncilCastState { public CouncilEarthState(FSM fsm, Player p) : base("EarthBoss", fsm, p) { } }
    internal class CouncilAirState : CouncilCastState { public CouncilAirState(FSM fsm, Player p) : base("AirBoss", fsm, p) { } }
    internal class CouncilLightningState : CouncilCastState { public CouncilLightningState(FSM fsm, Player p) : base("LightningBoss", fsm, p) { } }
    // v2.4.19: more Council attacks, and Sura's.
    internal class CouncilFireBarrageState : CouncilCastState { public CouncilFireBarrageState(FSM fsm, Player p) : base("FireBoss", "AlchemicalCouncilFireBossFireBarrage", fsm, p) { } }
    internal class CouncilWaterBombState : CouncilCastState { public CouncilWaterBombState(FSM fsm, Player p) : base("IceBoss", "AlchemicalCouncilIceBossWaterBomb", fsm, p) { } }
    internal class CouncilPoisonBombState : CouncilCastState { public CouncilPoisonBombState(FSM fsm, Player p) : base("EarthBoss", "AlchemicalCouncilEarthBossPoisonBomb", fsm, p) { } }
    internal class CouncilWindArrowsState : CouncilCastState { public CouncilWindArrowsState(FSM fsm, Player p) : base("AirBoss", "AlchemicalCouncilAirBossWindArrows", fsm, p) { } }
    internal class CouncilThunderDrumState : CouncilCastState { public CouncilThunderDrumState(FSM fsm, Player p) : base("LightningBoss", "AlchemicalCouncilLightningBossThunderDrum", fsm, p) { } }
    internal class CouncilShockBlenderState : CouncilCastState { public CouncilShockBlenderState(FSM fsm, Player p) : base("LightningBoss", "AlchemicalCouncilLightningBossShockBlender", fsm, p) { } }
    internal class CouncilShrinkBoxState : CouncilCastState { public CouncilShrinkBoxState(FSM fsm, Player p) : base("LightningBoss", "AlchemicalCouncilLightningBossShrinkBox", fsm, p) { } }
    internal class CouncilChainSpinState : CouncilCastState { public CouncilChainSpinState(FSM fsm, Player p) : base("LightningBoss", "AlchemicalCouncilLightningBossChainSpin", fsm, p) { } }
    // v2.4.20: Sura's casts open with a chaos burst at your feet.
    internal class CouncilSuraState : CouncilCastState
    {
        public CouncilSuraState(FSM fsm, Player p) : base("FinalBoss", fsm, p) { }
        protected CouncilSuraState(string id, FSM fsm, Player p) : base("FinalBoss", id, fsm, p) { }
        protected override void Cast(Player p, bool sig)
        {
            try { ChaosBurst.Spawn(p.transform.position); } catch (Exception) { } // v2.4.21: no portal
            base.Cast(p, sig);
        }
    }
    internal class CouncilSuraAscendState : CouncilSuraState { public CouncilSuraAscendState(FSM fsm, Player p) : base("AlchemicalCouncilFinalBossAscension", fsm, p) { } }

    internal class AzothMirrorState : AlchemicalState
    {
        public AzothMirrorState(FSM fsm, Player p) : base("AlchemicalAzothMirror", fsm, p) { }
        protected override void Cast(Player p, bool sig) { FriendlyWizard.Summon(p, sig ? 20f : 12f); } // v2.4.7: a teammate wizard
    }

    // ---------- Azoth's Mirror: the clone ----------
    internal class AzothMirror : MonoBehaviour
    {
        internal static AzothMirror Current;
        Player owner;
        SpriteRenderer sr;
        float until, nextEcho;

        internal static void Summon(Player p, float seconds)
        {
            if (p == null) return;
            if (Current != null) { Current.until = Time.time + seconds; return; }
            GameObject go = new GameObject("HB_AzothMirror");
            AzothMirror m = go.AddComponent<AzothMirror>();
            m.owner = p;
            m.until = Time.time + seconds;
            m.sr = go.AddComponent<SpriteRenderer>();
            SpriteRenderer src = p.spriteRenderer;
            if (src != null)
            {
                try { m.sr.sharedMaterial = new Material(src.material); } catch (Exception) { }
                m.sr.sortingLayerID = src.sortingLayerID;
                m.sr.sortingOrder = src.sortingOrder - 1;
            }
            go.transform.position = p.transform.position + new Vector3(-1.2f, 0.3f, 0f);
            Current = m;
            ArcanosBridge.Fx("Teletransporte", go.transform.position);
            HitFlair.Spawn(go.transform.position, ElementType.Fire, null);
            Plugin.Log.LogInfo("ARCANA Azoth's Mirror: clone for " + seconds + "s");
        }

        void LateUpdate()
        {
            if (owner == null || owner.IsDead || Time.time >= until) { Vanish(); return; }
            SpriteRenderer src = owner.spriteRenderer;
            if (src != null) { sr.sprite = src.sprite; sr.flipX = src.flipX; }
            transform.localScale = owner.transform.lossyScale * 0.65f;
            Vector3 dir = owner.transform.position - transform.position;
            Vector3 want = owner.transform.position + new Vector3(dir.x > 0f ? -1.2f : 1.2f, 0.3f, 0f);
            transform.position = Vector3.Lerp(transform.position, want, Time.deltaTime * 6f);
            float a = 0.7f + 0.15f * Mathf.Sin(Time.time * 5f);
            Color c = new Color(1f, 0.92f, 0.85f, a);
            sr.color = c;
            try { if (sr.sharedMaterial != null && sr.sharedMaterial.HasProperty("_Color")) sr.sharedMaterial.SetColor("_Color", c); } catch (Exception) { }
        }

        // The player cast an arcana: the clone echoes it as a smaller burst of that arcana's element on the nearest enemy.
        internal static void Echo(Player p, Player.SkillState s)
        {
            AzothMirror m = Current;
            if (m == null || p == null || s == null || s.isBasic || s.isDash || Time.time < m.nextEcho) return;
            if (s.skillID != null && s.skillID.StartsWith("Alchemical")) return;
            m.nextEcho = Time.time + 0.35f;
            ElementType el = Infusion.IsPure(s.skillID) ? AlchemicalArcana.Base[UnityEngine.Random.Range(0, AlchemicalArcana.Base.Length)] : Infusion.CurrentElement(s);
            Vector2 target = AlchemicalArcana.Aim(p, 9f);
            AlchemicalArcana.Hit(p, "AlchemicalAzothMirror", target, 1.6f, AlchemicalArcana.Scaled(15), el, 0.3f);
        }

        void Vanish()
        {
            ArcanosBridge.Fx("Teletransporte", transform.position);
            if (Current == this) Current = null;
            Destroy(gameObject);
        }
    }

    [HarmonyPatch(typeof(Player.SkillState), "ExecuteSkill")]
    static class AzothMirrorEchoPatch
    {
        static void Postfix(Player.SkillState __instance)
        {
            if (AzothMirror.Current == null) return;
            try { AzothMirror.Echo(__instance.parent, __instance); } catch (Exception) { }
        }
    }

    // ---------- Echoes of the Council: the ghosts ----------
    internal abstract class GhostState : AlchemicalState
    {
        protected GhostState(string master, FSM fsm, Player p) : base("AlchemicalGhost" + master, fsm, p) { Master = master; }
        protected readonly string Master;
        // v2.4.8: the Master itself, on your side, performing its own attacks (more of them as a signature).
        protected override void Cast(Player p, bool sig) { CouncilEcho.Echo(Master, p, sig); }
    }

    internal class GhostFireState : GhostState { public GhostFireState(FSM fsm, Player p) : base("FireBoss", fsm, p) { } }
    internal class GhostIceState : GhostState { public GhostIceState(FSM fsm, Player p) : base("IceBoss", fsm, p) { } }
    internal class GhostEarthState : GhostState { public GhostEarthState(FSM fsm, Player p) : base("EarthBoss", fsm, p) { } }
    internal class GhostAirState : GhostState { public GhostAirState(FSM fsm, Player p) : base("AirBoss", fsm, p) { } }
    internal class GhostLightningState : GhostState { public GhostLightningState(FSM fsm, Player p) : base("LightningBoss", fsm, p) { } }
    internal class GhostSuraState : GhostState { public GhostSuraState(FSM fsm, Player p) : base("FinalBoss", fsm, p) { } } // v2.4.19
    // A Master's ghost: its own body sprite (from its prefab, with its own palette material) faded, rising and fading.
    internal class CouncilGhost : MonoBehaviour
    {
        static readonly Dictionary<string, KeyValuePair<Sprite, Material>> looks = new Dictionary<string, KeyValuePair<Sprite, Material>>();
        SpriteRenderer sr;
        float born, life;

        internal static KeyValuePair<Sprite, Material> Look(string master)
        {
            KeyValuePair<Sprite, Material> l;
            if (looks.TryGetValue(master, out l)) return l;
            l = new KeyValuePair<Sprite, Material>(null, null);
            try
            {
                GameObject prefab = ChaosBundle.Get(CouncilSpecials.PrefabPath(master));
                SpriteRenderer src = null;
                if (prefab != null) foreach (SpriteRenderer s in prefab.GetComponentsInChildren<SpriteRenderer>(true)) if (s != null && s.sprite != null && (src == null || s.sprite.rect.width * s.sprite.rect.height > src.sprite.rect.width * src.sprite.rect.height)) src = s;
                if (src != null) l = new KeyValuePair<Sprite, Material>(src.sprite, src.sharedMaterial != null ? new Material(src.sharedMaterial) : null);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("GHOST look " + master + " failed: " + ex.Message); }
            looks[master] = l;
            return l;
        }

        internal static void Show(string master, Vector2 at, float seconds)
        {
            KeyValuePair<Sprite, Material> l = Look(master);
            if (l.Key == null) return;
            GameObject go = new GameObject("HB_CouncilGhost_" + master);
            go.transform.position = at;
            CouncilGhost g = go.AddComponent<CouncilGhost>();
            g.sr = go.AddComponent<SpriteRenderer>();
            g.sr.sprite = l.Key;
            if (l.Value != null) g.sr.sharedMaterial = new Material(l.Value);
            Player p = Elites.Player0;
            if (p != null && p.spriteRenderer != null) { g.sr.sortingLayerID = p.spriteRenderer.sortingLayerID; g.sr.sortingOrder = p.spriteRenderer.sortingOrder + 1; }
            g.born = Time.time; g.life = seconds;
            ArcanosBridge.Fx("Teletransporte", at);
        }

        void LateUpdate()
        {
            float t = (Time.time - born) / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            float a = t < 0.15f ? t / 0.15f : t > 0.75f ? (1f - t) / 0.25f : 1f;
            Color c = new Color(0.85f, 0.95f, 1f, 0.55f * a);
            sr.color = c;
            try { if (sr.sharedMaterial != null && sr.sharedMaterial.HasProperty("_Color")) sr.sharedMaterial.SetColor("_Color", c); } catch (Exception) { }
            transform.position += new Vector3(0f, Time.deltaTime * 0.25f, 0f);
        }
    }

    // The arcana's icons (generated, or your override PNG). A prefix, so the game never looks for art it doesn't have;
    // the infusion's icon recolour (a postfix) still applies.
    [HarmonyPatch(typeof(IconManager), "GetSkillIcon")]
    static class AlchemicalArcanaIconPatch
    {
        static bool inside;
        static bool Prefix(string __0, ref Sprite __result)
        {
            if (inside || __0 == null || !__0.StartsWith("Alchemical")) return true;
            AlchemicalArcanaDef d = AlchemicalArcana.Def(__0);
            if (d == null) return true;
            inside = true;
            try { Sprite s = AlchemicalArcana.Icon(d); if (s != null) { __result = s; return false; } }
            finally { inside = false; }
            return true;
        }
    }

    // v2.4.19: beating a Master in any changed Council fight (corrupted, radiant, prismatic, infused, purified) counts
    // toward its Council arcana; in its Purified form, toward its Echo too. Whatever that newly unlocks is announced.
    [HarmonyPatch(typeof(BossRoomEventHandler), "BossOutro")]
    static class CouncilGhostUnlockPatch
    {
        static void Prefix(BossRoomEventHandler __instance)
        {
            try
            {
                if (__instance is FinalBossRoomEventHandler || CouncilCorruption.Room != __instance) return;
                string id = Traverse.Create(__instance).Field("bossID").GetValue<string>();
                if (string.IsNullOrEmpty(id)) return;
                List<AlchemicalArcanaDef> before = AlchemicalUnlocks.Locked();
                Progress.SetBool("council." + id, true);
                bool purified = !CouncilCorruption.Infused.HasValue && CouncilCorruption.Variant == StageVariant.Pure;
                if (purified) Progress.SetBool("ghost." + id, true);
                AlchemicalUnlocks.Announce(before, purified ? "Beaten in its Purified form, the Master lends you its power" : "Beaten in a changed form, the Master lends you its power");
                Plugin.Log.LogInfo("ARCANA council win recorded: " + id + (purified ? " (purified)" : ""));
            }
            catch (Exception) { }
        }
    }

    // v2.4.19: beating Sura herself (not a champion) records the best Pact level she was beaten at.
    [HarmonyPatch(typeof(FinalBossRoomEventHandler), "BossOutro")]
    static class SuraUnlockPatch
    {
        static void Prefix()
        {
            try
            {
                if (FinalRun.ChampionPrefix != null || FinalRun.Alchemist || FinalRun.Philosopher || FinalRun.Citrinitas || Level.isBossRushMode) return;
                List<AlchemicalArcanaDef> before = AlchemicalUnlocks.Locked();
                Progress.AddInt("sura.wins", 1);
                if (PactModifiers.Level > Progress.GetInt("sura.bestpact")) Progress.SetInt("sura.bestpact", PactModifiers.Level);
                AlchemicalUnlocks.Announce(before, "Sura's power answers you");
                Plugin.Log.LogInfo("ARCANA Sura beaten at Pact " + PactModifiers.Level);
            }
            catch (Exception) { }
        }
    }

    internal static class AlchemicalUnlocks
    {
        internal static List<AlchemicalArcanaDef> Locked()
        {
            List<AlchemicalArcanaDef> l = new List<AlchemicalArcanaDef>();
            foreach (AlchemicalArcanaDef d in AlchemicalArcana.All) if (!AlchemicalArcana.Unlocked(d)) l.Add(d);
            return l;
        }

        internal static void Announce(List<AlchemicalArcanaDef> before, string why)
        {
            List<string> now = new List<string>();
            foreach (AlchemicalArcanaDef d in before) if (AlchemicalArcana.Unlocked(d)) now.Add(d.Name);
            if (now.Count == 0) return;
            IntroUI.Show("Arcana unlocked: " + string.Join(", ", now.ToArray()), why, new Color(0.85f, 0.95f, 1f), null, 4.5f);
            Plugin.Log.LogInfo("ARCANA unlocked: " + string.Join(", ", now.ToArray()));
        }
    }
    // v2.4.4: errors in LegendAPI's loading of these arcana's stats are logged (and kept from breaking the player's
    // skill loading) instead of failing silently.
    [HarmonyPatch]
    static class LegendSkillLoadGuard
    {
        static bool Prepare() { return MantleRobe.LegendApiPresent && AccessTools.TypeByName("LegendAPI.Skills") != null; }
        static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            Type t = AccessTools.TypeByName("LegendAPI.Skills");
            if (t == null) yield break;
            foreach (string n in new[] { "LoadSkillData", "CatalogToStats", "CatalogToDict" })
            {
                System.Reflection.MethodInfo m = QuietLog.Declared(t, n);
                if (m != null) yield return m;
            }
        }
        static int logged;
        static Exception Finalizer(Exception __exception, System.Reflection.MethodBase __originalMethod)
        {
            if (__exception == null) return null;
            if (logged++ < 5) Plugin.Log.LogError("ARCANA LegendAPI " + (__originalMethod != null ? __originalMethod.Name : "?") + " failed: " + __exception);
            return null;
        }
    }

    // v2.4.6: if building one of the mod's arcana still fails, the failure stays inside that arcana: the wizard's own
    // setup (the rest of its states, movement included) carries on.
    // Applied on its own (Plugin, after PatchAll), so a failure here can never stop the other patches.
    static class AlchemicalStateCtorGuard
    {
        internal static void Apply(Harmony h)
        {
            try
            {
                System.Reflection.ConstructorInfo c = AccessTools.Constructor(typeof(Player.SkillState), new Type[] { typeof(string), typeof(FSM), typeof(Player) });
                if (c == null) { Plugin.Log.LogWarning("ARCANA guard: skill state constructor not found"); return; }
                h.Patch(c, finalizer: new HarmonyMethod(AccessTools.Method(typeof(AlchemicalStateCtorGuard), "Finalizer")));
                Plugin.Log.LogInfo("ARCANA guard on");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA guard not applied: " + ex.Message); }
        }

        static int logged;
        static Exception Finalizer(string __0, Exception __exception)
        {
            if (__exception == null || __0 == null || !__0.StartsWith("Alchemical")) return __exception;
            if (logged++ < 5) Plugin.Log.LogError("ARCANA " + __0 + " could not be built (kept from breaking the wizard): " + __exception);
            return null;
        }
    }

    [HarmonyPatch(typeof(SpellBookUI), "LoadEleSkillDict")]
    static class AlchemicalArcanaBookPatch
    {
        static void Prefix(Player __0)
        {
            try
            {
                if (__0 == null || __0.skillsDict == null) return;
                foreach (object o in __0.skillsDict.Values) { AlchemicalState s = o as AlchemicalState; if (s != null) AlchemicalState.RefreshUnlock(s); }
            }
            catch (Exception) { }
        }
    }
}