using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.3.18: Citrinitas, the Yellowing: the dawn of the Great Work as a champion in the final room (FinalRun.Citrinitas,
    // once the elements are free). A gold and white herald (a Final rival, every element's arcana) that adapts:
    //   - Every element you hit it with twice is absorbed: a pulse, a card, an orb of that element's colour joins the
    //     ring circling it, its body takes a touch of that colour, and that element deals 60% less to it from then on.
    //     It also gains an arcana of that element.
    //   - Pure arcana strike with the target's weakest element, so they keep finding the ones it hasn't absorbed.
    //   - With five absorbed it turns white-gold and sheds the oldest one every 20s (that element hurts again).
    internal static class Citrinitas
    {
        internal const string Name = "Citrinitas, the Yellowing";
        internal const string Short = "Citrinitas";
        internal static readonly Color Colour = new Color(1f, 0.85f, 0.35f);
        internal const float Resist = 0.4f; // damage kept from an absorbed element
        internal const int HitsToAbsorb = 2, Full = 5;

        internal static readonly List<string> IntroLines = new List<string>
        {
            "The night is over, little wizard. I am what comes after the black and the white.",
            "Show me your elements. I will learn every one of them.",
            "Strike me with fire and I will drink the fire. Strike me with all of them... if you can.",
        };

        internal static readonly string[] Last =
        {
            "So the dawn passes too...",
            "You changed faster than I could learn. That is the whole of alchemy.",
            "Go on, then. The red is waiting for you.",
        };

        internal static void Setup(Enemy e)
        {
            if (e == null) return;
            RecolorEngine.RecolorBody(e, "Radiant~Pure", false);
            try { WhiteAura.Attach(e.transform, e.spriteRenderer != null ? e.spriteRenderer.material : null, new Color(1.6f, 1.35f, 0.6f, 0.55f)); } catch (Exception) { }
            RobeArt.Dress(e, RobeArt.Citrinitas); // v2.4.48: its own robe (citrine gold, a gem, a halo)
            CitrinitasCore core = e.gameObject.GetComponent<CitrinitasCore>() ?? e.gameObject.AddComponent<CitrinitasCore>();
            core.Owner = e;
            Plugin.Log.LogInfo("CITRINITAS ready");
        }

        // The win: counted, and the epilogue ending name.
        internal static void Rewards()
        {
            Progress.AddInt("citrinitas.wins", 1);
            int wins = Progress.GetInt("citrinitas.wins");
            Plugin.Log.LogInfo("CITRINITAS defeated (" + wins + " win(s))");
        }
    }

    internal class CitrinitasCore : MonoBehaviour
    {
        public Enemy Owner;
        readonly List<string> absorbed = new List<string>();          // element names, oldest first
        readonly Dictionary<string, int> hits = new Dictionary<string, int>();
        readonly List<Transform> orbs = new List<Transform>();
        float nextShed;
        bool white;
        static Sprite orbSprite;

        internal bool Absorbed(string element) { return element != null && absorbed.Contains(element); }

        // A hit landed with this element (from the damage patch).
        internal void Struck(ElementType el)
        {
            string n = Infusion.Name(el);
            if (n == "Ice") n = "Water";
            if (!Known(n) || absorbed.Contains(n) || absorbed.Count >= Citrinitas.Full) return;
            int c; hits.TryGetValue(n, out c); hits[n] = ++c;
            if (c >= Citrinitas.HitsToAbsorb) Absorb(n, el);
        }

        static bool Known(string n) { return n == "Fire" || n == "Water" || n == "Earth" || n == "Wind" || n == "Thunder" || n == "Chaos"; }

        void Absorb(string n, ElementType el)
        {
            absorbed.Add(n);
            hits.Remove(n);
            Color c = ColourOf(n);
            AddOrb(c);
            Retint();
            HitFlair.Spawn(Owner.transform.position, el, null);
            HitFlair.Spawn(Owner.transform.position + new Vector3(0f, 0.8f, 0f), el, null);
            try { CameraController.ShakeCamera(1f, true); } catch (Exception) { }
            IntroUI.Show(Citrinitas.Short + " adapts: " + n, n + " deals " + Mathf.RoundToInt((1f - Citrinitas.Resist) * 100f) + "% less to it now  ·  " + absorbed.Count + " of " + Citrinitas.Full + " absorbed", c, null, 2f);
            GainArcana(n);
            Plugin.Log.LogInfo("CITRINITAS absorbed " + n + " (" + absorbed.Count + ")");
            if (absorbed.Count >= Citrinitas.Full && !white)
            {
                white = true;
                nextShed = Time.time + 20f;
                RecolorEngine.RecolorBody(Owner, "Pure~Radiant", false);
                IntroUI.Show(Citrinitas.Short + " shines white-gold", "Full of every element  ·  it sheds one every 20s", Color.white, null, 2.5f);
                RivalSpeech.Say(Citrinitas.Short, "I am full of the dawn. Let some of it fall.", Citrinitas.Colour, 3f);
            }
        }

        void GainArcana(string n)
        {
            string prefix = n == "Fire" ? "Flame" : n == "Water" ? "Frost" : n == "Chaos" ? "Chaos" : n;
            try
            {
                List<ArcanaDef> pool = ArcanaCatalog.Pool(prefix);
                pool.RemoveAll(d => d.Family == ArcanaFamily.Melee || d.Family == ArcanaFamily.Minion || d.Family == ArcanaFamily.Seeker || d.Family == ArcanaFamily.Ward || d.Family == ArcanaFamily.Dash);
                RivalMarker mk = Owner.GetComponent<RivalMarker>();
                if (mk != null) pool.RemoveAll(d => mk.Arcana.Exists(a => a.SkillID == d.SkillID));
                if (pool.Count == 0) return;
                List<ArcanaDef> pick = Rivals.PickVaried(pool, 1, false);
                EnemyArcana.Give(Owner, pick, mk != null ? Rivals.TierCooldown(mk.Tier) * mk.Bonus.Cooldown : 1f, mk != null ? Rivals.TierWindup(mk.Tier) : 1f);
                if (mk != null) mk.Arcana.AddRange(pick);
            }
            catch (Exception) { }
        }

        void Update()
        {
            if (Owner == null || Owner.health == null || Owner.health.CurrentHealthValue <= 0) { foreach (Transform t in orbs) if (t != null) Destroy(t.gameObject); orbs.Clear(); return; }
            // The ring: one orb per absorbed element, circling, bobbing, a spark of its element now and then.
            float now = Time.time;
            for (int i = 0; i < orbs.Count; i++)
            {
                if (orbs[i] == null) continue;
                float ang = now * 90f + i * 360f / Mathf.Max(1, orbs.Count);
                Vector2 off = ArcanaCaster.Rotate(new Vector2(1.6f, 0f), ang);
                orbs[i].position = Owner.transform.position + new Vector3(off.x, 0.7f + off.y * 0.45f + 0.08f * Mathf.Sin(now * 4f + i), 0f);
                float s = 0.9f + 0.15f * Mathf.Sin(now * 6f + i);
                orbs[i].localScale = new Vector3(s, s, 1f);
            }
            if (white && absorbed.Count > 0 && now >= nextShed)
            {
                nextShed = now + 20f;
                string n = absorbed[0];
                absorbed.RemoveAt(0);
                if (orbs.Count > 0) { if (orbs[0] != null) Destroy(orbs[0].gameObject); orbs.RemoveAt(0); }
                IntroUI.Show(Citrinitas.Short + " sheds " + n, n + " hurts it fully again", ColourOf(n), null, 2f);
                Plugin.Log.LogInfo("CITRINITAS shed " + n);
            }
        }

        void Retint()
        {
            if (white || absorbed.Count == 0) return;
            string key = "Radiant~" + RampOf(absorbed[absorbed.Count - 1]);
            if (ElementRamps.Has(key)) RecolorEngine.RecolorBody(Owner, key, false);
        }

        static string RampOf(string n) { return n; } // the ramps are named after the elements ("Fire", "Water"...)

        static Color ColourOf(string n)
        {
            ElementType? el = InfusionUnlocks.FromName(n);
            return el.HasValue ? Infusion.ColorOf(el.Value) : Color.white;
        }

        // A soft round glow (drawn here, no game art needed), tinted per element.
        void AddOrb(Color c)
        {
            if (orbSprite == null)
            {
                const int size = 32;
                Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                Color32[] px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - d);
                        float core = d < 0.35f ? 1f : Mathf.Clamp01(1f - (d - 0.35f) / 0.65f);
                        byte v = (byte)(200 + 55 * core);
                        px[y * size + x] = new Color32(v, v, v, (byte)(255 * Mathf.Pow(a, 1.6f)));
                    }
                t.SetPixels32(px);
                t.Apply(false);
                orbSprite = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 48f);
            }
            GameObject go = new GameObject("HB_CitrinitasOrb");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = orbSprite;
            sr.color = new Color(c.r, c.g, c.b, 0.95f);
            SpriteRenderer body = Owner.spriteRenderer;
            if (body != null) { sr.sortingLayerID = body.sortingLayerID; sr.sortingOrder = body.sortingOrder + 2; }
            go.transform.position = Owner.transform.position;
            orbs.Add(go.transform);
            StartCoroutine(Sparks(go.transform, c));
        }

        IEnumerator Sparks(Transform orb, Color c)
        {
            ElementType? el = null;
            foreach (string n in absorbed) if (ColourOf(n) == c) el = InfusionUnlocks.FromName(n);
            while (orb != null)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(1.2f, 2.2f));
                if (orb != null && el.HasValue) HitFlair.Spawn(orb.position, el.Value, null);
            }
        }

        void OnDestroy() { foreach (Transform t in orbs) if (t != null) Destroy(t.gameObject); orbs.Clear(); }
    }

    // A player's hit on Citrinitas: an absorbed element deals 40%; every hit teaches it (after the Pure / Grandmaster
    // patches have set the hit's element and damage: low priority on the way in, high on the way out).
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class CitrinitasHitPatch
    {
        struct State { public bool active; public int damage; public AttackInfo info; }

        [HarmonyPriority(Priority.Low)]
        static void Prefix(Health __instance, AttackInfo __0, ref State __state)
        {
            __state = default(State);
            try
            {
                if (__instance == null || __0 == null) return;
                CitrinitasCore core = __instance.GetComponentInParent<CitrinitasCore>();
                if (core == null || !(__0.entity is Player)) return;
                ElementType el = __0.elementType;
                string n = Infusion.Name(el); if (n == "Ice") n = "Water";
                if (core.Absorbed(n))
                {
                    __state.active = true; __state.damage = __0.damage; __state.info = __0;
                    __0.damage = Mathf.Max(1, Mathf.RoundToInt(__0.damage * Citrinitas.Resist));
                }
                core.Struck(el);
            }
            catch (Exception) { }
        }

        [HarmonyPriority(Priority.High)]
        static void Postfix(ref State __state) { if (__state.active && __state.info != null) __state.info.damage = __state.damage; }
    }
}
