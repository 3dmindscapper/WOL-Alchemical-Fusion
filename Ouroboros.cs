using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.3.18: Ouroboros, the Council as one serpent (a CouncilSpecial, the third section's Council fight sometimes,
    // once the elements are free). The members, spawned from the game's own boss prefabs, one after another: each
    // coils away (vanishes) at the end of its share of health and the next steps in. The last two come at once, and
    // every 8s they swap elements (their attacks and colours), with a burst of both colours at each swap.
    internal static class OuroborosFight
    {
        internal const string Title = "Ouroboros";
        internal static readonly Color Colour = new Color(0.95f, 0.85f, 0.5f);
        const float SingleShare = 0.45f, PairShare = 0.4f, SwapSeconds = 8f;

        static readonly string[] Lines =
        {
            "We are one Council, wizard. Strike one of us and the next takes its place.",
            "The serpent eats its own tail. We never truly end.",
            "Fire, water, earth, wind, lightning... all of us, coiled together.",
        };

        internal static IEnumerator Run(CouncilSpecialRunner r, Action<bool> done)
        {
            string own = r.MemberId ?? "FireBoss";
            List<string> order = new List<string>(CouncilSpecials.Members);
            order.Remove(own);
            for (int i = order.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); string t = order[i]; order[i] = order[j]; order[j] = t; }
            order.Insert(0, own);
            Vector3 at = r.SpawnAt;
            IntroUI.Show(Title, "The Council as one serpent  ·  each member coils away and the next takes its place  ·  the last two come together, trading elements", Colour, null, 4f);
            RivalSpeech.Say("The Council", Lines[UnityEngine.Random.Range(0, Lines.Length)], Colour, 3.5f);
            yield return new WaitForSeconds(2.5f);

            // Three members one by one.
            for (int i = 0; i < 3; i++)
            {
                Boss m = null;
                yield return r.StartCoroutine(Spawn(order[i], at, SingleShare, b => m = b));
                if (m == null) continue;
                IntroUI.Show(Name(order[i]), "Coil " + (i + 1) + " of 4", ElementalGiants.ElementColor(CouncilSpecials.MemberPrefix(order[i])), null, 2f);
                bool lost = false;
                yield return r.StartCoroutine(UntilCoiled(m, () => lost = CouncilSpecialRunner.PlayerDown()));
                if (lost || CouncilSpecialRunner.PlayerDown()) { done(false); yield break; }
                yield return new WaitForSeconds(1f);
            }

            // The last two together, trading elements.
            Boss a = null, b2 = null;
            yield return r.StartCoroutine(Spawn(order[3], at + new Vector3(-3f, 0f, 0f), PairShare, x => a = x));
            yield return r.StartCoroutine(Spawn(order[4], at + new Vector3(3f, 0f, 0f), PairShare, x => b2 = x, hideBar: true));
            IntroUI.Show("The serpent's head and tail", Name(order[3]) + " and " + Name(order[4]) + "  ·  they trade elements every few seconds", Colour, null, 3f);
            OuroborosCoil ca = Mark(a, order[3]), cb = Mark(b2, order[4]);
            float nextSwap = Time.time + SwapSeconds;
            bool aDone = false, bDone = false;
            while (!aDone || !bDone)
            {
                if (CouncilSpecialRunner.PlayerDown()) { done(false); yield break; }
                if (!aDone && Coiled(a)) { aDone = true; Vanish(a); }
                if (!bDone && Coiled(b2)) { bDone = true; Vanish(b2); }
                if (Time.time >= nextSwap && !aDone && !bDone && ca != null && cb != null)
                {
                    nextSwap = Time.time + SwapSeconds;
                    ElementType ea = ca.Element; string pa = ca.Prefix;
                    ca.Set(cb.Element, cb.Prefix);
                    cb.Set(ea, pa);
                    try { CameraController.ShakeCamera(0.8f, true); } catch (Exception) { }
                }
                yield return new WaitForSeconds(0.2f);
            }
            RivalSpeech.Say("The Council", "The serpent lets go of its tail... well fought.", Colour, 3f);
            try { RivalRewards.SpawnChest((Vector2)at + new Vector2(2.5f, -1f), true, StageVariant.None); } catch (Exception) { }
            Plugin.Log.LogInfo("OUROBOROS defeated");
            done(true);
        }

        static string Name(string id)
        {
            switch (id)
            {
                case "FireBoss": return "The Flame Empress";
                case "IceBoss": return "The Frost Master";
                case "EarthBoss": return "The Earth Master";
                case "AirBoss": return "The Wind Master";
                case "LightningBoss": return "The Lightning Masters";
            }
            return id;
        }

        // A member from its prefab, at its share of a Council member's health, out of its intro.
        static IEnumerator Spawn(string id, Vector3 at, float share, Action<Boss> got, bool hideBar = false)
        {
            Boss b = null;
            try
            {
                GameObject prefab = ChaosBundle.Get(CouncilSpecials.PrefabPath(id));
                if (prefab != null)
                {
                    try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
                    ArcanosBridge.Fx("Teletransporte", at);
                    GameObject go = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
                    b = go.GetComponent<Boss>();
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("OUROBOROS could not spawn " + id + ": " + ex.Message); }
            if (b == null) { got(null); yield break; }
            b.gameObject.AddComponent<BossEventEnemy>();
            yield return null; // its Start (health, bar)
            yield return null;
            if (b == null) { got(null); yield break; }
            try
            {
                int hp = Mathf.Max(200, Mathf.RoundToInt(b.health.healthStat.CurrentValue * share));
                b.health.healthStat.AddMod(new NumVarStatMod("HB_OuroborosHP", hp, 10, VarStatModType.Override, true));
                b.health.CurrentHealthValue = hp;
                b.health.invulnerable = false;
                b.health.showDamageNumbers = true;
            }
            catch (Exception) { }
            if (hideBar) try { if (b.healthBar != null) b.healthBar.gameObject.SetActive(false); } catch (Exception) { }
            try { b.ExitIntro(); } catch (Exception) { }
            Plugin.Log.LogInfo("OUROBOROS " + id + " steps in (HP " + (b.health != null ? b.health.CurrentHealthValue : 0) + ")");
            got(b);
            // If its intro waits on its room, nudge it into the fight.
            yield return new WaitForSeconds(5f);
            try
            {
                if (b != null && b.fsm != null && b.fsm.currentStateName != null && b.fsm.currentStateName.Contains("Intro"))
                {
                    Traverse.Create(b).Method("TransitionToNextState").GetValue();
                    Plugin.Log.LogInfo("OUROBOROS nudged " + id + " out of its intro");
                }
            }
            catch (Exception) { }
        }

        // Coiled: down to its last sliver, or dead (a hit that overshot).
        static bool Coiled(Boss b)
        {
            if (b == null || b.health == null) return true;
            if (b.health.CurrentHealthValue <= 0) return true;
            if (b.fsm != null && b.fsm.currentStateName != null && b.fsm.currentStateName.Contains("Dead")) return true;
            return b.health.HealthPercentage <= 0.06f;
        }

        static IEnumerator UntilCoiled(Boss b, Func<bool> lost)
        {
            float guard = Time.time + 600f;
            while (!Coiled(b) && Time.time < guard) { if (lost()) yield break; yield return new WaitForSeconds(0.2f); }
            Vanish(b);
        }

        // It coils away: untouchable, a flash, gone (with its bar).
        static void Vanish(Boss b)
        {
            if (b == null) return;
            try { if (b.health != null) b.health.invulnerable = true; } catch (Exception) { }
            Vector3 p = b.transform.position;
            ArcanosBridge.Fx("Teletransporte", p);
            HitFlair.Spawn(p, b.element, null);
            try { if (b.healthBar != null) UnityEngine.Object.Destroy(b.healthBar.gameObject); } catch (Exception) { }
            try { GameController.enemies.Remove(b.gameObject); } catch (Exception) { }
            UnityEngine.Object.Destroy(b.gameObject, 0.05f);
        }

        static OuroborosCoil Mark(Boss b, string id)
        {
            if (b == null) return null;
            OuroborosCoil c = b.gameObject.AddComponent<OuroborosCoil>();
            c.Body = b;
            string prefix = CouncilSpecials.MemberPrefix(id);
            c.Set(ElementalNeutrals.ElementOf(prefix), prefix);
            return c;
        }
    }

    // A pair member's element: ElementalNeutral converts its attacks (VariantAttackPatch); its body takes the
    // element's ramp from its original palette each time it changes.
    internal class OuroborosCoil : MonoBehaviour
    {
        public Boss Body;
        public ElementType Element;
        public string Prefix;
        readonly Dictionary<Material, Texture> orig = new Dictionary<Material, Texture>();
        bool first = true;

        internal void Set(ElementType el, string prefix)
        {
            Element = el; Prefix = prefix;
            ElementalNeutral m = GetComponent<ElementalNeutral>() ?? gameObject.AddComponent<ElementalNeutral>();
            m.Element = el; m.Prefix = prefix;
            if (Body != null) Body.element = el;
            string key = Infusion.RampKey(el);
            if (!first && key != null && ElementRamps.Has(key))
            {
                foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == null || !RecolorEngine.PaletteSprite(sr)) continue;
                    Material mat = sr.material;
                    Texture o;
                    if (!orig.TryGetValue(mat, out o)) { o = mat.GetTexture("_Palette"); orig[mat] = o; }
                    Texture2D twin = RecolorEngine.PaletteTwin(o, key);
                    if (twin != null) mat.SetTexture("_Palette", twin);
                }
                // The swap: a burst of the new colour around it.
                Vector3 p = transform.position;
                for (int i = 0; i < 3; i++) HitFlair.Spawn(p + (Vector3)ArcanaCaster.Rotate(Vector2.right * 1.4f, i * 120f), el, null);
            }
            first = false;
        }
    }
}
