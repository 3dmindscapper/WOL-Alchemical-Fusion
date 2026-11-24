using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v1.1.4: effects an infused arcana draws apart from its attack. Many arcana (a fire dash's flames, hit sparks,
    // lightning lines, much of WoL Arcanos' look) emit the game's pooled ParticleEffects instead of carrying their
    // visuals under the Attack, so recolouring the attack missed them (a Water-infused fire dash still threw orange
    // flames). Infused casts are noted with where they are; an effect emitted near one (or near the player right
    // after one) takes that element: its particle texture on the ramp and its start colour mapped.
    internal static class InfusedFx
    {
        struct Cast { public Transform t; public Vector3 at; public string key; public float time; }
        static readonly List<Cast> casts = new List<Cast>();
        static float lastCast = -100f;
        static string lastKey;

        const float PlayerWindow = 0.6f, AttackWindow = 1.4f, PlayerRange = 3f, AttackRange = 3.2f; // v2.3.4: 3.2 (a portal beside its beam)

        internal static void Note(Attack atk, string key)
        {
            if (!ElementRamps.Has(key)) return;
            float now = Time.time;
            lastCast = now; lastKey = key;
            casts.RemoveAll(c => now - c.time > AttackWindow);
            if (casts.Count > 24) casts.RemoveAt(0);
            Transform t = atk != null ? atk.transform : null;
            casts.Add(new Cast { t = t, at = t != null ? t.position : Vector3.zero, key = key, time = now });
        }

        // The element an effect at this spot should take, or null.
        internal static string KeyNear(Vector3 pos)
        {
            float now = Time.time;
            if (now - lastCast > AttackWindow) return null;
            Vector2 p = pos;
            if (now - lastCast <= PlayerWindow)
            {
                Player pl = Elites.Player0;
                if (pl != null && Vector2.Distance(pl.transform.position, p) <= PlayerRange) return lastKey;
            }
            for (int i = casts.Count - 1; i >= 0; i--)
            {
                Cast c = casts[i];
                if (now - c.time > AttackWindow) continue;
                Vector3 at = c.t != null ? c.t.position : c.at;
                if (Vector2.Distance(at, p) <= AttackRange) return c.key;
            }
            return null;
        }

        // A pooled effect's own look before we touched it: its particle texture and colour over lifetime, put back on
        // its next use that isn't an infused one (enemies share the pools).
        class Orig { public Texture tex; public bool col; public ParticleSystem.MinMaxGradient grad; }
        static readonly Dictionary<ParticleSystem, Orig> orig = new Dictionary<ParticleSystem, Orig>();

        // key null: restore. Returns whether a texture was recoloured.
        internal static bool Retexture(Component root, string key)
        {
            bool any = false;
            if (root == null) return false;
            if (orig.Count > 2048) orig.Clear();
            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystemRenderer r = ps != null ? ps.GetComponent<ParticleSystemRenderer>() : null;
                if (r == null || r.sharedMaterial == null) continue;
                Orig o;
                if (key == null)
                {
                    if (orig.TryGetValue(ps, out o))
                    {
                        r.material.mainTexture = o.tex;
                        if (o.col) { ParticleSystem.ColorOverLifetimeModule m = ps.colorOverLifetime; m.color = o.grad; }
                        orig.Remove(ps);
                    }
                    continue;
                }
                if (!orig.TryGetValue(ps, out o))
                {
                    o = new Orig { tex = r.sharedMaterial.mainTexture, col = ps.colorOverLifetime.enabled };
                    if (o.col) o.grad = ps.colorOverLifetime.color;
                    orig[ps] = o;
                }
                Texture2D twin = RecolorEngine.AtlasTwin(o.tex as Texture2D, key);
                if (twin != null) { r.material.mainTexture = twin; any = true; }
                if (o.col) { ParticleSystem.ColorOverLifetimeModule m = ps.colorOverLifetime; m.color = RecolorEngine.Map(o.grad, key); }
            }
            return any;
        }

        // A representative colour of a particle colour setting (gradients: their middle).
        internal static Color ColourOf(ParticleSystem.MinMaxGradient g)
        {
            try
            {
                switch (g.mode)
                {
                    case ParticleSystemGradientMode.Gradient: return g.gradient.Evaluate(0.5f);
                    case ParticleSystemGradientMode.TwoGradients: return g.gradientMax.Evaluate(0.5f);
                    case ParticleSystemGradientMode.TwoColors: return g.colorMax;
                    default: return g.color;
                }
            }
            catch (Exception) { return Color.white; }
        }

        static int logged;

        // The game's pooled effects (ParticleEffect.Emit / Play): recolour near an infused cast, restore otherwise.
        // Emit reloads the effect's saved settings first, so the start colour goes in through its own override.
        internal static void Before(ParticleEffect fx, Vector3? pos, ref ParticleSystemOverride ov)
        {
            try
            {
                if (fx == null || InfusionAccents.Playing) return;
                string key = KeyNear(pos ?? fx.transform.position);
                Retexture(fx, key);
                if (key == null) return;
                ParticleSystemOverride o = ov == null ? new ParticleSystemOverride() : new ParticleSystemOverride(ov);
                if (!o.startColor.HasValue)
                {
                    ParticleSystem ps = Traverse.Create(fx).Field("effectEmitter").GetValue<ParticleSystem>();
                    Color c = ps != null ? ColourOf(ps.main.startColor) : Color.white;
                    o.startColor = (Color32)ElementRamps.Map(key, c);
                }
                ov = o;
                if (logged++ < 6) Plugin.Log.LogInfo("INFUSION effect " + fx.name + " -> " + key);
            }
            catch (Exception) { }
        }
    }

    // v1.1.5: element accents. Besides recolouring an infused arcana's own look, its cast and its hits play a small effect
    // of the new element from the game's own pools (a splash for Water, a flame burst for Fire, an icicle break for Ice,
    // sparks for Thunder...), falling back to the mod's own element burst (HitFlair) if a pool item is missing.
    internal static class InfusionAccents
    {
        internal static bool Playing; // our own accent: InfusedFx leaves it alone

        static readonly Dictionary<string, string> CastFx = new Dictionary<string, string>
        {
            { "Fire", "FlameCircleBurstEmitter" }, { "Water", "WaterHitSmallEffect" }, { "Ice", "IceFloorBurst" }, { "Earth", "FloorCraterSmall" },
            { "Thunder", "LightningStart" }, { "Wind", "WindTwirlSmallEffect" }, { "Chaos", "ChaosChargeEffect" },
        };
        static readonly Dictionary<string, string> HitFx = new Dictionary<string, string>
        {
            { "Fire", "FlameCircleBurstEmitter" }, { "Water", "WaterHitSmallEffect" }, { "Ice", "IcicleBreakEffect" }, { "Earth", "FloorCraterSmall" },
            { "Thunder", "LightningHitEffect" }, { "Wind", "WindWallHitEffect" }, { "Chaos", "ChaosLightningBurst" },
        };

        // Which element each infused attack info carries (a dual's pick per cast), for its hits.
        static readonly Dictionary<AttackInfo, string> infoKey = new Dictionary<AttackInfo, string>();
        static readonly Dictionary<string, float> lastCast = new Dictionary<string, float>();
        static readonly Dictionary<int, float> lastHit = new Dictionary<int, float>();
        static float lastAnyHit = -100f;
        static readonly HashSet<string> logged = new HashSet<string>();

        internal static void Cast(Attack atk, string key)
        {
            if (atk == null || atk.atkInfo == null || key == null || !Plugin.InfusionEnabled.Value) return;
            if (infoKey.Count > 4096) infoKey.Clear();
            infoKey[atk.atkInfo] = key;
            string skill = atk.atkInfo.skillID ?? "";
            float last;
            if (lastCast.TryGetValue(skill, out last) && Time.time - last < 0.6f) return; // multi-hit / multi-shot casts: once
            lastCast[skill] = Time.time;
            Player p = Elites.Player0;
            Play(CastFx, key, atk.transform.position, p != null ? p.spriteRenderer : null);
        }

        static readonly string[] PureCycle = { "Fire", "Water", "Ice", "Earth", "Thunder", "Wind", "Chaos" };
        static int pureTurn;

        // v2.0.0: a Pure hit's accent is the element it struck with (set just before the hit lands).
        internal static void SetHitKey(AttackInfo info, string key)
        {
            if (info == null || key == null) return;
            if (infoKey.Count > 4096) infoKey.Clear();
            infoKey[info] = key;
        }

        internal static void Hit(AttackInfo info, Health target)
        {
            string key;
            if (info == null || target == null || !infoKey.TryGetValue(info, out key)) return;
            int id = target.GetInstanceID();
            float last, now = Time.time;
            if (now - lastAnyHit < 0.05f || (lastHit.TryGetValue(id, out last) && now - last < 0.25f)) return;
            lastAnyHit = now; lastHit[id] = now;
            if (lastHit.Count > 512) lastHit.Clear();
            Entity en = target.GetComponentInParent<Entity>();
            Vector3 at = en != null && en.hurtBoxTransform != null ? en.hurtBoxTransform.position : target.transform.position;
            Play(HitFx, key, at, en != null ? en.spriteRenderer : null);
        }

        // v2.4.7: the element's hit accent at a spot (the mod's own arcana use the game's effects for their impacts).
        internal static void ImpactAt(string key, Vector3 at) { if (key != null) Play(HitFx, key, at, null); }
        internal static void CastAt(string key, Vector3 at) { if (key != null) Play(CastFx, key, at, null); }

        static void Play(Dictionary<string, string> table, string key, Vector3 at, SpriteRenderer over)
        {
            // v2.0.0: a Pure arcana's cast cycles through every element's accent (its hits use the element they struck with).
            if (key != null && (key.StartsWith("Pure") || key.StartsWith("Rubedo")))
            {
                pureTurn = (pureTurn + 1) % PureCycle.Length;
                Play(table, PureCycle[pureTurn], at, over);
                // v2.2.0: Rubedo (the Philosopher's Robe): a red-gold flare around it, the robe's empowerment.
                if (key.StartsWith("Rubedo")) { HitFlair.Spawn(at, ElementType.Fire, over); HitFlair.Spawn(at + new Vector3(0f, 0.3f, 0f), ElementType.Fire, over); }
                return;
            }
            // v1.1.13: a dual signature ("A+B"): both elements' accents, side by side.
            int plus = key != null ? key.IndexOf('+') : -1;
            if (plus >= 0)
            {
                Play(table, key.Substring(0, plus), at + new Vector3(-0.35f, 0f, 0f), over);
                Play(table, key.Substring(plus + 1), at + new Vector3(0.35f, 0f, 0f), over);
                return;
            }
            string name;
            bool played = false;
            if (table.TryGetValue(key, out name))
            {
                Playing = true;
                try
                {
                    ParticleEffect fx = PoolManager.GetPoolItem<ParticleEffect>(name);
                    if (fx != null) { fx.Emit(null, at, null, null, 0f, null, null); played = true; }
                }
                catch (Exception ex) { if (logged.Add(name + "!")) Plugin.Log.LogWarning("INFUSION accent " + name + " failed: " + ex.Message); }
                finally { Playing = false; }
                if (played && logged.Add(name)) Plugin.Log.LogInfo("INFUSION accent " + key + " -> " + name);
            }
            if (!played) HitFlair.Spawn(at, ElementOf(key), over); // Radiant / Prism / Pure, or a missing pool item
        }

        static ElementType ElementOf(string key)
        {
            switch (key)
            {
                case "Fire": return ElementType.Fire;
                case "Water": return ElementType.Water;
                case "Ice": return ElementType.Ice;
                case "Earth": return ElementType.Earth;
                case "Thunder": return ElementType.Lightning;
                case "Wind": return ElementType.Air;
                case "Chaos": return ElementType.Chaos;
            }
            ElementType? ra = ArcanosBridge.ElementFor(StageVariant.Radiant);
            return key == "Radiant" && ra.HasValue ? ra.Value : ElementType.Neutral;
        }
    }

    // An infused attack's landed hit on anything that isn't the player: its element's hit accent.
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class InfusionHitAccentPatch
    {
        static void Prefix(Health __instance, ref int __state)
        {
            __state = -1;
            try { if (__instance != null && __instance.GetComponentInParent<Player>() == null) __state = __instance.CurrentHealthValue; } catch (Exception) { }
        }

        static void Postfix(Health __instance, AttackInfo __0, bool __result, int __state)
        {
            try
            {
                if (__state < 0 || __0 == null) return;
                if (!__result && __instance.CurrentHealthValue >= __state) return; // no damage landed
                InfusionAccents.Hit(__0, __instance);
            }
            catch (Exception) { }
        }
    }

    // v2.3.4: the game's pooled sprite animations (AnimEffect: a Chaos arcana's portal, water bursts, the teleport flash)
    // near an infused cast take its element too: frame-by-frame twins (RecolorSprites) and, for palette-shaded frames, a
    // recoloured palette. Undone the next time the effect plays without one (enemies share the pool).
    [HarmonyPatch(typeof(AnimEffect), "Play")]
    static class InfusedAnimEffectPatch
    {
        static readonly Dictionary<Material, Texture> palettes = new Dictionary<Material, Texture>();
        static int logged;

        static void Prefix(AnimEffect __instance, Vector3 __0)
        {
            try
            {
                if (__instance == null || InfusionAccents.Playing) return;
                string key = InfusedFx.KeyNear(__0);
                GameObject go = __instance.gameObject;
                RecolorSprites rs = go.GetComponent<RecolorSprites>();
                if (key == null)
                {
                    if (rs != null) { rs.Restore(); UnityEngine.Object.Destroy(rs); }
                    foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        if (sr == null || !RecolorEngine.PaletteSprite(sr)) continue;
                        Material m = sr.material; Texture orig;
                        if (palettes.TryGetValue(m, out orig)) { m.SetTexture("_Palette", orig); palettes.Remove(m); }
                    }
                    return;
                }
                RecolorSprites.Attach(go, key, null);
                foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == null || !RecolorEngine.PaletteSprite(sr)) continue;
                    Material m = sr.material;
                    Texture orig;
                    if (!palettes.TryGetValue(m, out orig)) { orig = m.GetTexture("_Palette"); if (palettes.Count > 512) palettes.Clear(); palettes[m] = orig; }
                    Texture2D twin = RecolorEngine.PaletteTwin(orig, key);
                    if (twin != null) m.SetTexture("_Palette", twin);
                }
                if (logged++ < 6)
                {
                    // v2.3.6: how each piece is drawn (a black piece that stays black is likely a special shader / material).
                    List<string> parts = new List<string>();
                    foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>(true))
                        if (sr != null) parts.Add(sr.name + "[" + (sr.sprite != null ? sr.sprite.name : "-") + ", " + (sr.sharedMaterial != null && sr.sharedMaterial.shader != null ? sr.sharedMaterial.shader.name : "-") + (RecolorEngine.PaletteSprite(sr) ? ", palette" : "") + (sr.sprite != null && RecolorEngine.IsTwin(sr.sprite) ? ", twinned" : "") + "]");
                    foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                        if (r != null && !(r is SpriteRenderer)) parts.Add(r.GetType().Name + " " + r.name + "[" + (r.sharedMaterial != null && r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "-") + "]");
                    Plugin.Log.LogInfo("INFUSION anim effect " + go.name + " -> " + key + ": " + string.Join("; ", parts.ToArray()));
                }
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(ParticleEffect), "Emit")]
    static class InfusedFxEmitPatch
    {
        static void Prefix(ParticleEffect __instance, Vector3? __1, ref ParticleSystemOverride __2) { InfusedFx.Before(__instance, __1, ref __2); }
    }

    [HarmonyPatch(typeof(ParticleEffect), "Play")]
    static class InfusedFxPlayPatch
    {
        static void Prefix(ParticleEffect __instance, Vector3? __1, ref ParticleSystemOverride __2) { InfusedFx.Before(__instance, __1, ref __2); }
    }
}
