using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.91: the Radiance and Prism tiers' own Council bosses (CouncilSpecial.Seraph / PrismEye), each on a template
    // enemy drawn by us (LightBossArt.cs / PrismEyeArt.cs), each in the Master's room drawn as its stage. Alt+R / Alt+T
    // test them. Shared: beams (a line marked, then light along it), hits by checking the player against the shape and
    // landing a real hit on them (so dashes count), and a stagger after each cycle where hits land harder.
    internal static class LightFx
    {
        static Sprite px;
        static Sprite Pixel()
        {
            if (px != null) return px;
            Texture2D t = new Texture2D(1, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "HB_LightPixel" };
            t.SetPixels32(new[] { new Color32(255, 255, 255, 120), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 120) }); t.Apply(false, true);
            px = Sprite.Create(t, new Rect(0, 0, 1, 3), new Vector2(0f, 0.5f), AlchemyArt.PPU);
            return px;
        }

        // A line of light from a to b, thick, its colour, held for a while (fading at the end).
        internal static GameObject Line(Vector2 a, Vector2 b, float thick, Color c, float secs, int sortBoost = 40)
        {
            SpriteRenderer sr = TransmuteArt.Renderer("HB_LightBeam", Pixel(), a);
            if (sr == null) return null;
            Vector2 d = b - a;
            sr.transform.position = new Vector3(a.x, a.y, 0f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(d.magnitude * AlchemyArt.PPU, thick * AlchemyArt.PPU / 3f, 1f);
            sr.color = c; sr.sortingOrder += sortBoost;
            GildedFx.Spawn(Fade(sr, c, secs));
            return sr.gameObject;
        }
        static IEnumerator Fade(SpriteRenderer sr, Color c, float secs)
        {
            for (float t = 0f; t < secs && sr != null; t += Time.deltaTime) { float k = Mathf.Clamp01((secs - t) / 0.15f); sr.color = new Color(c.r, c.g, c.b, c.a * k); yield return null; }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        // A warning along a line: thin and faint.
        internal static void WarnLine(Vector2 a, Vector2 b, Color c, float secs) { Line(a, b, 0.12f, new Color(c.r, c.g, c.b, 0.55f), secs, 20); }

        static Vector2 Chest(Player p) { return (Vector2)p.transform.position + new Vector2(0f, 0.4f); }
        internal static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float l = ab.sqrMagnitude; float t = l > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / l) : 0f;
            return (p - (a + ab * t)).magnitude;
        }

        // A hit on the player if they're within reach of the segment.
        internal static void HitLine(Enemy owner, Vector2 a, Vector2 b, float half, int dmg, ElementType el, float status)
        {
            Player p = Elites.Player0; if (p == null || p.IsDead || owner == null) return;
            if (DistToSegment(Chest(p), a, b) <= half + 0.25f) AlchemyPorts.Hit(owner, Chest(p), 0.45f, dmg, el, status, false);
        }
        internal static void HitRing(Enemy owner, Vector2 c, float r, float band, int dmg, ElementType el, float status)
        {
            Player p = Elites.Player0; if (p == null || p.IsDead || owner == null) return;
            float d = (Chest(p) - c).magnitude; if (Mathf.Abs(d - r) <= band) AlchemyPorts.Hit(owner, Chest(p), 0.45f, dmg, el, status, false);
        }
    }

    // ================= the Dawn Seraph (Radiance) =================
    internal static class SeraphFight
    {
        internal static readonly Color Colour = new Color(1f, 0.9f, 0.6f);
        internal const string Title = "The Dawn Seraph";
        static readonly string[] Greet = { "Kneel, and be made bright.", "The Master yields its seat to the dawn.", "Look upon the light. Look until it hurts." };
        static readonly string[] Half = { "Wings, unfold!", "Let the sky itself judge you." };
        static readonly string[] Defeat = { "The light... dims... but it returns...", "Every dusk... has its dawn..." };
        static string Pick(string[] a) { return a[UnityEngine.Random.Range(0, a.Length)]; }
        internal static bool TierIsRadiance(int tier) { return RunTiers.KindOf(tier) == RunTiers.Kind.Radiance; }

        internal static IEnumerator Run(CouncilSpecialRunner r, Action<bool> done)
        {
            Vector3 at = r.SpawnAt;
            ArcanosBridge.Fx("Teletransporte", at);
            Enemy e = null;
            try { e = Enemy.Spawn("Lancer", at, null, false, true, false, false, true); } catch (Exception) { e = null; }
            if (e == null) { Plugin.Log.LogWarning("SERAPH could not spawn its body"); done(true); yield break; }
            e.gameObject.AddComponent<BossEventEnemy>(); e.gameObject.AddComponent<ChaosArmed>();
            VariantMark.Set(e, StageVariant.Radiant);
            DrawnSkin skin = e.gameObject.AddComponent<DrawnSkin>(); DrawnSkin.WearSeraph(skin); SchoolShift.Wear(skin, SchoolShift.For(r.Tier));
            yield return null; yield return null;
            if (e == null) { done(true); yield break; }
            e.transform.localScale = e.transform.localScale * 1.9f;
            int hp = 2600 + 520 * r.Tier;
            try { e.health.healthStat.AddMod(new NumVarStatMod("HB_SeraphHP", hp, 10, VarStatModType.Override, true)); e.health.CurrentHealthValue = hp; e.health.showDamageNumbers = true; e.dropLoot = false; e.escapeRadius = 60f; e.alertRadius = 60f; e.maxAlertDistance = 60f; } catch (Exception) { }
            BossBar.ShowFor(e, Title);
            IntroUI.Show(Title, "In the Master's place  ·  spears of sunlight, the judgement of the sky", Colour, null, 3.5f);
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Greet), Colour);
            SeraphKit kit = e.gameObject.AddComponent<SeraphKit>();
            while (CouncilSpecialRunner.Alive(e)) { if (CouncilSpecialRunner.PlayerDown()) { kit.StopAllCoroutines(); done(false); yield break; } yield return new WaitForSeconds(0.2f); }
            Vector3 fall = e != null ? e.transform.position : at;
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Defeat), Colour, 3.5f);
            for (int k = 0; k < 4; k++) { AlchemyArt.Motes((Vector2)fall + new Vector2(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(0.4f, 2.2f)), 14, AlchemyArt.Gold, 0.6f, 1.8f); yield return new WaitForSeconds(0.18f); }
            AlchemyArt.Nova(fall, 3.5f, AlchemyArt.Gold);
            if (e != null) { try { GameController.enemies.Remove(e.gameObject); } catch (Exception) { } UnityEngine.Object.Destroy(e.gameObject, 0.3f); }
            ExpansionProgress.Count("seraph.wins");
            IntroUI.Show("The Seraph falls", "The light settles on the Master's floor", Colour, null, 4f);
            done(true);
        }
        internal static void SayHalf() { RivalSpeech.Say(Title, Pick(Half), Colour, 3f); }
    }

    // Its kit, on top of its own lunges: sun spears falling in lines, crosses of judgement, rings of dawn; phase 2: a
    // rain of feathers and everything faster. After each cycle it kneels, wings folded: hits land harder.
    internal class SeraphKit : MonoBehaviour
    {
        internal static SeraphKit Current;
        internal bool Kneeling;
        Enemy host; bool phase2;
        static readonly Color Light = new Color(1f, 0.92f, 0.6f, 1f);
        const ElementType El = ElementType.Lightning; // Radiance strikes as light: Thunder's damage, its look

        void Start() { host = GetComponent<Enemy>(); Current = this; StartCoroutine(Cycles()); }
        void OnDestroy() { if (Current == this) Current = null; }
        static bool Alive(Enemy e) { return e != null && e.health != null && e.health.CurrentHealthValue > 0; }
        static Player Foe() { return Elites.Player0; }

        void Update()
        {
            if (!phase2 && Alive(host) && host.health.CurrentHealthValue <= host.health.healthStat.ModifiedValue * 0.5f)
            {
                phase2 = true; SeraphFight.SayHalf(); X.Shake(0.5f); AlchemyArt.Nova(transform.position, 4f, AlchemyArt.Gold);
                IntroUI.Show("The Seraph unfolds its wings", "The sky joins in", SeraphFight.Colour, null, 2.5f);
            }
        }

        IEnumerator Cycles()
        {
            yield return new WaitForSeconds(2f);
            while (Alive(host))
            {
                float gap = phase2 ? 0.6f : 1.1f;
                yield return StartCoroutine(SunSpears(phase2 ? 9 : 6));
                yield return new WaitForSeconds(gap);
                yield return StartCoroutine(Judgement(phase2 ? 2 : 1));
                yield return new WaitForSeconds(gap);
                yield return StartCoroutine(DawnRings(phase2 ? 3 : 2));
                if (phase2) { yield return new WaitForSeconds(gap); yield return StartCoroutine(FeatherRain(14)); }
                yield return new WaitForSeconds(1.2f);
                if (!Alive(host)) yield break;
                yield return StartCoroutine(Kneel(phase2 ? 2.6f : 3.4f));
            }
        }

        // Spears of sunlight falling from the sky along a line toward you, one after another.
        IEnumerator SunSpears(int n)
        {
            Player p = Foe(); if (p == null) yield break;
            Vector2 from = transform.position, to = p.transform.position, dir = (to - from).sqrMagnitude > 0.01f ? (to - from).normalized : Vector2.right;
            for (int k = 0; k < n; k++)
            {
                Vector2 s = X.Walled(from, from + dir * (1.6f + k * 1.3f));
                X.Warn(s, 0.9f, 0.7f, Light);
                GildedFx.Spawn(Spear(s, 0.7f));
                yield return new WaitForSeconds(0.12f);
            }
        }
        IEnumerator Spear(Vector2 at, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!Alive(host)) yield break;
            LightFx.Line(at + new Vector2(0f, 9f), at, 0.35f, Light, 0.25f);
            AlchemyArt.Nova(at, 1f, AlchemyArt.Gold);
            AlchemyPorts.Hit(host, at, 0.95f, 18, El, 0.15f, false);
        }

        // A cross of light centred on you: two lines marked, then burning along their length.
        IEnumerator Judgement(int n)
        {
            for (int k = 0; k < n; k++)
            {
                Player p = Foe(); if (p == null || !Alive(host)) yield break;
                Vector2 c = p.transform.position; float a = k % 2 == 0 ? 0f : 45f;
                Vector2 d1 = Quaternion.Euler(0, 0, a) * Vector2.right * 9f, d2 = Quaternion.Euler(0, 0, a + 90f) * Vector2.right * 9f;
                LightFx.WarnLine(c - d1, c + d1, Light, 0.9f); LightFx.WarnLine(c - d2, c + d2, Light, 0.9f);
                yield return new WaitForSeconds(0.9f);
                if (!Alive(host)) yield break;
                LightFx.Line(c - d1, c + d1, 0.7f, Light, 0.5f); LightFx.Line(c - d2, c + d2, 0.7f, Light, 0.5f);
                X.Shake(0.25f);
                LightFx.HitLine(host, c - d1, c + d1, 0.4f, 20, El, 0.2f);
                LightFx.HitLine(host, c - d2, c + d2, 0.4f, 20, El, 0.2f);
                yield return new WaitForSeconds(0.4f);
            }
        }

        // Rings of dawn: a ring of light rolling out from it; dash through the band, or outrun it.
        IEnumerator DawnRings(int n)
        {
            for (int k = 0; k < n; k++)
            {
                if (!Alive(host)) yield break;
                Vector2 c = transform.position;
                AlchemyArt.Ripple(c, AlchemyArt.Gold);
                float hitR = -9f;
                for (float r = 0.8f; r < 10f; r += 0.35f)
                {
                    int seg = Mathf.Max(10, Mathf.RoundToInt(r * 5f));
                    for (int s = 0; s < seg; s += 2) { float a = s * Mathf.PI * 2f / seg; GildedFx.Sparks(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, 1, AlchemyArt.Gold.Light, 0.4f); }
                    if (r - hitR >= 0.7f) { LightFx.HitRing(host, c, r, 0.45f, 14, El, 0.1f); hitR = r; }
                    yield return new WaitForSeconds(0.05f);
                }
                yield return new WaitForSeconds(0.35f);
            }
        }

        // Phase 2: feathers of light raining in a sweep across the room toward you.
        IEnumerator FeatherRain(int n)
        {
            Player p = Foe(); if (p == null) yield break;
            Vector2 c = p.transform.position;
            for (int k = 0; k < n; k++)
            {
                if (!Alive(host)) yield break;
                Vector2 s = X.Walled(c, c + UnityEngine.Random.insideUnitCircle * 5f);
                X.Warn(s, 0.7f, 0.6f, Light);
                GildedFx.Spawn(Spear(s, 0.6f));
                yield return new WaitForSeconds(0.09f);
            }
        }

        // Kneeling, wings folded: still, dim, and hits land harder.
        IEnumerator Kneel(float secs)
        {
            Kneeling = true;
            try { host.enabled = false; if (host.anim != null) host.anim.speed = 0f; if (host.movement != null) host.movement.EndMovement(); } catch (Exception) { }
            IntroUI.Show("The Seraph kneels", "Strike now", new Color(0.95f, 0.9f, 0.8f), null, 1.2f);
            SpriteRenderer[] rs = GetComponentsInChildren<SpriteRenderer>();
            for (float t = 0f; t < secs; t += 0.2f) { if (!Alive(host)) break; foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(0.8f, 0.78f, 0.72f, 1f); yield return new WaitForSeconds(0.2f); }
            foreach (SpriteRenderer r in rs) if (r != null) r.color = Color.white;
            try { host.enabled = true; if (host.anim != null) host.anim.speed = 1f; } catch (Exception) { }
            Kneeling = false;
            if (Alive(host)) { AlchemyArt.Nova(transform.position, 2.4f, AlchemyArt.Gold); AlchemyPorts.Hit(host, transform.position, 2f, 14, El, 0f, false); }
        }
    }

    // ================= the Prism Eye (Prism) =================
    internal static class PrismEyeFight
    {
        internal static readonly Color Colour = new Color(0.78f, 0.82f, 1f);
        internal const string Title = "The Prism Eye";
        static readonly string[] Greet = { "I SEE YOU. IN EVERY COLOUR.", "ONE LIGHT IN. SEVEN OUT.", "THE MASTER'S EYES WERE DIM. MINE ARE NOT." };
        static readonly string[] Half = { "SPLIT.", "EVERY SURFACE IS A MIRROR NOW." };
        static readonly string[] Defeat = { "...the light... scatters...", "...dark... at last..." };
        static string Pick(string[] a) { return a[UnityEngine.Random.Range(0, a.Length)]; }
        internal static bool TierIsPrism(int tier) { return RunTiers.KindOf(tier) == RunTiers.Kind.Prism; }

        internal static IEnumerator Run(CouncilSpecialRunner r, Action<bool> done)
        {
            Vector3 at = r.SpawnAt;
            ArcanosBridge.Fx("Teletransporte", at);
            Enemy e = null;
            GiantCyclops.Pending = true; // never swapped or made a Giant Cyclops itself
            try { e = Enemy.Spawn("Cyclops", at, null, false, true, false, false, true); } catch (Exception) { e = null; }
            GiantCyclops.Pending = false;
            if (e == null) { Plugin.Log.LogWarning("PRISM EYE could not spawn its body"); done(true); yield break; }
            e.gameObject.AddComponent<BossEventEnemy>(); e.gameObject.AddComponent<ChaosArmed>();
            VariantMark.Set(e, StageVariant.Prism);
            TrueSkin skin = e.gameObject.AddComponent<TrueSkin>();
            skin.SheetName = "Cyclops"; skin.Swap = null; skin.Name = "PrismEye"; skin.Repaint = PrismEyeArt.Repaint; SchoolShift.Wear(skin, SchoolShift.For(r.Tier));
            yield return null; yield return null;
            if (e == null) { done(true); yield break; }
            e.transform.localScale = e.transform.localScale * 2.2f;
            int hp = 2800 + 540 * r.Tier;
            try { e.health.healthStat.AddMod(new NumVarStatMod("HB_PrismEyeHP", hp, 10, VarStatModType.Override, true)); e.health.CurrentHealthValue = hp; e.health.showDamageNumbers = true; e.dropLoot = false; e.escapeRadius = 60f; e.alertRadius = 60f; e.maxAlertDistance = 60f; } catch (Exception) { }
            BossBar.ShowFor(e, Title);
            IntroUI.Show(Title, "In the Master's place  ·  one light in, seven out", Colour, null, 3.5f);
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Greet), Colour);
            PrismEyeKit kit = e.gameObject.AddComponent<PrismEyeKit>();
            while (CouncilSpecialRunner.Alive(e)) { if (CouncilSpecialRunner.PlayerDown()) { kit.Clear(); done(false); yield break; } yield return new WaitForSeconds(0.2f); }
            if (kit != null) kit.Clear();
            Vector3 fall = e != null ? e.transform.position : at;
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Defeat), Colour, 3.5f);
            for (int k = 0; k < 4; k++) { AlchemyArt.Motes((Vector2)fall + new Vector2(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(0.4f, 2.2f)), 14, X4.Silver, 0.6f, 1.8f); yield return new WaitForSeconds(0.18f); }
            if (e != null) { try { GameController.enemies.Remove(e.gameObject); } catch (Exception) { } UnityEngine.Object.Destroy(e.gameObject, 0.3f); }
            ExpansionProgress.Count("prismeye.wins");
            IntroUI.Show("The Prism Eye shatters", "Its colours scatter across the Master's floor", Colour, null, 4f);
            done(true);
        }
        internal static void SayHalf() { RivalSpeech.Say(Title, Pick(Half), Colour, 3f); }
    }

    // Its kit, on top of its own beam: prisms set round the room that split its light into fans of coloured beams, a
    // sweeping spectrum ray, shards that burst; each beam a different element in turn. After each cycle it cracks: hits
    // land harder.
    internal class PrismEyeKit : MonoBehaviour
    {
        internal static PrismEyeKit Current;
        internal bool Cracked;
        Enemy host; bool phase2; Vector2 home;
        readonly List<GameObject> fx = new List<GameObject>();
        static readonly Color[] Spectrum = { new Color(1f, 0.29f, 0.35f), new Color(1f, 0.6f, 0.23f), new Color(1f, 0.89f, 0.29f), new Color(0.35f, 0.88f, 0.44f), new Color(0.29f, 0.78f, 0.94f), new Color(0.42f, 0.49f, 1f), new Color(0.75f, 0.38f, 0.94f) };
        static readonly ElementType[] Els = { ElementType.Fire, ElementType.Fire, ElementType.Lightning, ElementType.Earth, ElementType.Water, ElementType.Air, ElementType.Chaos };
        static readonly ElementType[] Cycle = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning };
        int turn;

        void Start() { host = GetComponent<Enemy>(); home = transform.position; Current = this; StartCoroutine(Cycles()); }
        internal void Clear() { StopAllCoroutines(); foreach (GameObject g in fx) if (g != null) Destroy(g); fx.Clear(); Cracked = false; }
        void OnDestroy() { if (Current == this) Current = null; foreach (GameObject g in fx) if (g != null) Destroy(g); }
        static bool Alive(Enemy e) { return e != null && e.health != null && e.health.CurrentHealthValue > 0; }
        static Player Foe() { return Elites.Player0; }
        Vector2 Eye { get { return (Vector2)transform.position + new Vector2(0f, 2.4f); } }

        void Update()
        {
            if (!phase2 && Alive(host) && host.health.CurrentHealthValue <= host.health.healthStat.ModifiedValue * 0.5f)
            {
                phase2 = true; PrismEyeFight.SayHalf(); X.Shake(0.5f); AlchemyArt.Nova(transform.position, 4f, X4.Silver);
                IntroUI.Show("Its light splits further", "More prisms, faster rays", PrismEyeFight.Colour, null, 2.5f);
            }
        }

        IEnumerator Cycles()
        {
            yield return new WaitForSeconds(2f);
            while (Alive(host))
            {
                float gap = phase2 ? 0.6f : 1f;
                yield return StartCoroutine(Prisms(phase2 ? 4 : 3));
                yield return new WaitForSeconds(gap);
                yield return StartCoroutine(Sweep(phase2 ? 200f : 140f));
                yield return new WaitForSeconds(gap);
                yield return StartCoroutine(Shards(phase2 ? 10 : 7));
                yield return new WaitForSeconds(1.2f);
                if (!Alive(host)) yield break;
                yield return StartCoroutine(Crack(phase2 ? 2.6f : 3.4f));
            }
        }

        // Prisms set round the room: its eye fires into each, and each splits the light into a fan of coloured beams.
        IEnumerator Prisms(int n)
        {
            Player p = Foe(); if (p == null) yield break;
            List<Vector2> spots = new List<Vector2>();
            float a0 = UnityEngine.Random.Range(0f, 360f);
            for (int k = 0; k < n; k++) { float a = (a0 + k * 360f / n) * Mathf.Deg2Rad; spots.Add(X.Walled(home, home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 5.5f)); }
            List<SpriteRenderer> prisms = new List<SpriteRenderer>();
            foreach (Vector2 s in spots) { SpriteRenderer sr = TransmuteArt.Renderer("HB_Prism", PrismSprites.Prism(), s); if (sr != null) { fx.Add(sr.gameObject); prisms.Add(sr); } AlchemyArt.Motes(s, 6, X4.Silver, 0.4f, 0.8f); }
            yield return new WaitForSeconds(0.6f);
            foreach (Vector2 s in spots) LightFx.WarnLine(Eye, s, Color.white, 0.7f);
            yield return new WaitForSeconds(0.7f);
            int fan = phase2 ? 5 : 3;
            foreach (Vector2 s in spots)
            {
                if (!Alive(host)) break;
                LightFx.Line(Eye, s, 0.4f, Color.white, 0.3f);
                Player pl = Foe(); if (pl == null) break;
                Vector2 aim = ((Vector2)pl.transform.position - s).normalized; float baseA = Mathf.Atan2(aim.y, aim.x);
                for (int f = 0; f < fan; f++)
                {
                    float a = baseA + (f - (fan - 1) / 2f) * 0.32f; Vector2 end = X.Walled(s, s + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 10f);
                    LightFx.WarnLine(s, end, Spectrum[f % 7], 0.55f);
                    GildedFx.Spawn(Ray(s, end, f, 0.55f));
                }
                yield return new WaitForSeconds(0.25f);
            }
            yield return new WaitForSeconds(1f);
            foreach (SpriteRenderer sr in prisms) if (sr != null) { fx.Remove(sr.gameObject); Destroy(sr.gameObject); }
        }
        IEnumerator Ray(Vector2 a, Vector2 b, int colour, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!Alive(host)) yield break;
            Color c = Spectrum[colour % 7];
            LightFx.Line(a, b, 0.45f, c, 0.35f);
            LightFx.HitLine(host, a, b, 0.3f, 16, Els[colour % 7], 0.25f);
        }

        // A ray from its eye sweeping round through an arc, marked at its start; jump the line or stay behind it.
        IEnumerator Sweep(float arc)
        {
            Player p = Foe(); if (p == null) yield break;
            Vector2 to = (Vector2)p.transform.position - Eye;
            float a = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg - arc / 2f, dir = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            if (dir < 0) a += arc;
            Vector2 first = Eye + (Vector2)(Quaternion.Euler(0, 0, a) * Vector2.right * 11f);
            LightFx.WarnLine(Eye, first, Color.white, 0.8f);
            yield return new WaitForSeconds(0.8f);
            float lastHit = 0f;
            for (float t = 0f; t < arc; t += 4f)
            {
                if (!Alive(host)) yield break;
                float ang = a + dir * t;
                Vector2 end = X.Walled(Eye, Eye + (Vector2)(Quaternion.Euler(0, 0, ang) * Vector2.right * 11f));
                LightFx.Line(Eye, end, 0.4f, Spectrum[(int)(t / 12f) % 7], 0.09f);
                if (Time.time - lastHit >= 0.12f) { LightFx.HitLine(host, Eye, end, 0.3f, 14, Cycle[turn++ % Cycle.Length], 0.2f); lastHit = Time.time; }
                yield return new WaitForSeconds(phase2 ? 0.025f : 0.035f);
            }
        }

        // Shards flung out round it; they stop, glow, and burst, each in its own colour.
        IEnumerator Shards(int n)
        {
            List<Vector2> spots = new List<Vector2>();
            Player p = Foe();
            for (int k = 0; k < n; k++)
            {
                float a = k * Mathf.PI * 2f / n + UnityEngine.Random.Range(-0.2f, 0.2f);
                Vector2 s = X.Walled(home, home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(2.5f, 7f));
                if (k == 0 && p != null) s = p.transform.position;
                spots.Add(s);
                X.Warn(s, 1.1f, 1.1f, Spectrum[k % 7]);
                SpriteRenderer sr = TransmuteArt.Renderer("HB_PrismShard", PrismSprites.Shard(), s); if (sr != null) { sr.color = Spectrum[k % 7]; fx.Add(sr.gameObject); Destroy(sr.gameObject, 1.15f); }
            }
            yield return new WaitForSeconds(1.1f);
            for (int k = 0; k < spots.Count; k++)
            {
                if (!Alive(host)) yield break;
                GildedFx.Sparks(spots[k] + new Vector2(0f, 0.3f), 2, (Color32)Spectrum[k % 7], 1.2f);
                AlchemyPorts.Hit(host, spots[k], 1.1f, 16, Els[k % 7], 0.25f, false);
            }
            X.Shake(0.25f);
        }

        // Cracked: its crystal splits, it stands still and dim, and hits land harder.
        IEnumerator Crack(float secs)
        {
            Cracked = true;
            try { host.enabled = false; if (host.anim != null) host.anim.speed = 0f; if (host.movement != null) host.movement.EndMovement(); } catch (Exception) { }
            IntroUI.Show("The Prism Eye cracks", "Strike now", new Color(0.85f, 0.88f, 1f), null, 1.2f);
            SpriteRenderer[] rs = GetComponentsInChildren<SpriteRenderer>();
            for (float t = 0f; t < secs; t += 0.2f) { if (!Alive(host)) break; foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(0.7f, 0.72f, 0.82f, 1f); if (UnityEngine.Random.value < 0.4f) AlchemyArt.Motes((Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(0.4f, 2.6f)), 1, X4.Silver, 0.3f, 0.5f); yield return new WaitForSeconds(0.2f); }
            foreach (SpriteRenderer r in rs) if (r != null) r.color = Color.white;
            try { host.enabled = true; if (host.anim != null) host.anim.speed = 1f; } catch (Exception) { }
            Cracked = false;
            if (Alive(host)) { AlchemyArt.Nova(transform.position, 2.4f, X4.Silver); AlchemyPorts.Hit(host, transform.position, 2f, 14, Cycle[turn++ % Cycle.Length], 0f, false); }
        }
    }

    internal static class PrismSprites
    {
        static Sprite prism, shard;
        static Sprite Make(Color32[] px, int w, int h, string name)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.15f), AlchemyArt.PPU);
        }
        // a standing prism: a white-rimmed triangle of pale glass with a spectrum along its base
        internal static Sprite Prism()
        {
            if (prism != null) return prism;
            const int w = 15, h = 18; Color32[] px = new Color32[w * h];
            int[] spec = { 0xFF4A5A, 0xFF9A3A, 0xFFE24A, 0x5AE070, 0x4AC8F0, 0x6A7CFF, 0xC060F0 };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float half = (h - 1 - y) * 0.42f; float dx = Mathf.Abs(x + 0.5f - w / 2f);
                if (dx > half + 0.5f || y < 1) continue;
                Color32 c = dx > half - 0.6f || y == 1 ? new Color32(255, 255, 255, 255) : new Color32(150, 150, 220, 210);
                if (y <= 3 && y >= 2) { int s = spec[(x * 7 / w) % 7]; c = new Color32((byte)(s >> 16), (byte)(s >> 8), (byte)s, 255); }
                px[y * w + x] = c;
            }
            return prism = Make(px, w, h, "HB_Prism");
        }
        internal static Sprite Shard()
        {
            if (shard != null) return shard;
            const int w = 7, h = 12; Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float half = y < 4 ? y * 0.8f : (h - 1 - y) * 0.42f; float dx = Mathf.Abs(x + 0.5f - w / 2f);
                if (dx > half + 0.3f) continue;
                px[y * w + x] = dx < 0.8f ? new Color32(255, 255, 255, 255) : new Color32(220, 220, 255, 230);
            }
            return shard = Make(px, w, h, "HB_PrismShard");
        }
    }

    // While kneeling / cracked, hits land harder.
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class LightBossStaggerPatch
    {
        static void Prefix(Health __instance, AttackInfo __0, out int __state)
        {
            __state = -1;
            try
            {
                if (__0 == null || __instance == null) return;
                bool on = (SeraphKit.Current != null && SeraphKit.Current.Kneeling && __instance.gameObject == SeraphKit.Current.gameObject)
                       || (PrismEyeKit.Current != null && PrismEyeKit.Current.Cracked && __instance.gameObject == PrismEyeKit.Current.gameObject);
                if (!on) return;
                __state = __0.damage; __0.damage = Mathf.CeilToInt(__0.damage * 1.3f);
            }
            catch (Exception) { }
        }
        static void Postfix(AttackInfo __0, int __state) { if (__state >= 0 && __0 != null) __0.damage = __state; }
    }
}
