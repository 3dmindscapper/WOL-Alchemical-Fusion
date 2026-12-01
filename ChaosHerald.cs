using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.87: the Herald of Sura, the Chaos tier's own Council boss (the user's "alter the summoner sprite and make a
    // fight a little like a bullet hell, with portals and chaos magic"). A Council special: a tier that is Chaos ends with
    // it, in the Master's room drawn as the Chaos stage (Alt+E tests it).
    //   Body   a Summoner grown to a boss and drawn by us (HeraldArt: crystal crown, a great rose eye, nebula robes, a
    //          portal for a book); its own AI is stilled: it hovers, blinks through portals, and casts
    //   Kit    orbs of chaos light, in patterns to weave through:
    //            Spiral     three arms of orbs wheeling out from it
    //            Rings      rings of orbs bursting out, each turned half a step from the last
    //            Portals    rifts open round you and each fires a fan of orbs at you
    //            The lance  a line marked across the floor, then a stream of orbs racing down it
    //          Between cycles it kneels, spent, for a few seconds: hits land harder.
    //   Phase 2 at half health: its eye opens: patterns overlap, more portals, faster orbs
    internal static class HeraldFight
    {
        internal static readonly Color Colour = new Color(0.82f, 0.62f, 1f);
        internal const string Title = "The Herald of Sura";
        static readonly string[] Greet =
        {
            "The Master's chair is empty. Sura sent me to fill it.",
            "Every element breaks the same way. Let me show you.",
            "Dance, little wizard. The void is watching.",
        };
        static readonly string[] Half = { "Enough playing. LOOK at me.", "The eye opens. Run." };
        static readonly string[] Defeat = { "Sura... will... send... another...", "The rift... closes... for now..." };
        static string Pick(string[] a) { return a[UnityEngine.Random.Range(0, a.Length)]; }

        internal static bool TierIsChaos(int tier) { return RunTiers.KindOf(tier) == RunTiers.Kind.Chaos; }

        internal static IEnumerator Run(CouncilSpecialRunner r, Action<bool> done)
        {
            Vector3 at = r.SpawnAt;
            ArcanosBridge.Fx("Teletransporte", at);
            Enemy hb = null;
            try { hb = Enemy.Spawn("Summoner", at, null, false, true, false, false, true); } catch (Exception) { hb = null; }
            if (hb == null) { Plugin.Log.LogWarning("HERALD could not spawn its body"); done(true); yield break; }
            hb.gameObject.AddComponent<BossEventEnemy>();
            hb.gameObject.AddComponent<ChaosArmed>();
            VariantMark.Set(hb, StageVariant.Chaos);
            DrawnSkin skin = hb.gameObject.AddComponent<DrawnSkin>();
            DrawnSkin.WearHerald(skin);
            SchoolShift.Wear(skin, SchoolShift.For(r.Tier)); // v2.4.92: its tier's shift
            yield return null; yield return null;
            if (hb == null) { done(true); yield break; }
            hb.transform.localScale = hb.transform.localScale * 2.1f;
            int hp = 2400 + 500 * r.Tier;
            try
            {
                hb.health.healthStat.AddMod(new NumVarStatMod("HB_HeraldHP", hp, 10, VarStatModType.Override, true));
                hb.health.CurrentHealthValue = hp; hb.health.showDamageNumbers = true;
                hb.dropLoot = false;
            }
            catch (Exception) { }
            BossBar.ShowFor(hb, Title);
            IntroUI.Show(Title, "In the Master's place  ·  Sura's voice, Sura's rifts", Colour, null, 3.5f);
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Greet), Colour);
            HeraldKit kit = hb.gameObject.AddComponent<HeraldKit>();
            Plugin.Log.LogInfo("HERALD rises (HP " + hp + ")");
            while (CouncilSpecialRunner.Alive(hb))
            {
                if (CouncilSpecialRunner.PlayerDown()) { kit.Clear(); done(false); yield break; }
                yield return new WaitForSeconds(0.2f);
            }
            if (kit != null) kit.Clear();
            Vector3 fall = hb != null ? hb.transform.position : at;
            if (!BossDialog.Active) RivalSpeech.Say(Title, Pick(Defeat), Colour, 3.5f);
            X.Shake(0.5f);
            AlchemyPalette pal = AlchemyArt.Of(ElementType.Chaos);
            for (int k = 0; k < 4; k++) { AlchemyArt.Motes((Vector2)fall + new Vector2(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(0.5f, 2.2f)), 14, pal, 0.6f, 1.8f); yield return new WaitForSeconds(0.18f); }
            AlchemyArt.Nova(fall, 3.5f, pal);
            if (hb != null) { try { GameController.enemies.Remove(hb.gameObject); } catch (Exception) { } UnityEngine.Object.Destroy(hb.gameObject, 0.3f); }
            ExpansionProgress.Count("herald.wins");
            IntroUI.Show("The Herald fades", "Its rifts close one by one", Colour, null, 4f);
            Plugin.Log.LogInfo("HERALD defeated (tier " + r.Tier + ")");
            done(true);
        }

        internal static void SayHalf() { RivalSpeech.Say(Title, Pick(Half), Colour, 3f); }
    }

    internal class HeraldKit : MonoBehaviour
    {
        internal static HeraldKit Current;
        Enemy host;
        Vector2 home;
        bool phase2;
        internal bool Spent;
        internal const float SpentDamage = 1.3f;
        Animator anim;
        readonly List<Orb> orbs = new List<Orb>();
        readonly List<GameObject> fx = new List<GameObject>();
        AlchemyPalette pal;

        sealed class Orb { internal SpriteRenderer Sr; internal Vector2 Pos, Vel; internal float Until, Radius; internal int Damage; }

        void Start()
        {
            host = GetComponent<Enemy>(); home = transform.position; Current = this;
            anim = GetComponentInChildren<Animator>();
            pal = AlchemyArt.Of(ElementType.Chaos);
            try { host.enabled = false; if (host.movement != null) host.movement.EndMovement(); } catch (Exception) { } // its own AI stilled: the kit is its mind
            StartCoroutine(Cycles());
        }

        internal void Clear()
        {
            StopAllCoroutines();
            foreach (Orb o in orbs) if (o.Sr != null) Destroy(o.Sr.gameObject);
            orbs.Clear();
            foreach (GameObject g in fx) if (g != null) Destroy(g);
            fx.Clear();
            Spent = false;
        }
        void OnDestroy() { if (Current == this) Current = null; foreach (Orb o in orbs) if (o.Sr != null) Destroy(o.Sr.gameObject); foreach (GameObject g in fx) if (g != null) Destroy(g); }

        static bool Alive(Enemy e) { return e != null && e.health != null && e.health.CurrentHealthValue > 0; }
        static Player Foe() { return Elites.Player0; }
        Vector2 Eye { get { return (Vector2)transform.position + new Vector2(0f, 1.6f); } }

        void Pose(params string[] names)
        {
            if (anim == null) return;
            foreach (string n in names) { int h = Animator.StringToHash(n); if (anim.HasState(0, h)) { anim.Play(h, 0, 0f); return; } }
        }

        // ---------- the orbs ----------
        void Fire(Vector2 from, Vector2 dir, float speed, int damage = 12, float life = 6f, bool big = false)
        {
            if (orbs.Count > 260) return;
            SpriteRenderer sr = TransmuteArt.Renderer("HeraldOrb", big ? HeraldSprites.BigOrb() : HeraldSprites.Orb(), from);
            if (sr == null) return;
            sr.sortingOrder += 30;
            orbs.Add(new Orb { Sr = sr, Pos = from, Vel = dir.normalized * speed, Until = Time.time + life, Radius = big ? 0.42f : 0.26f, Damage = damage });
        }

        void Update()
        {
            if (host == null) return;
            if (!phase2 && Alive(host) && host.health.CurrentHealthValue <= host.health.healthStat.ModifiedValue * 0.5f)
            {
                phase2 = true;
                HeraldFight.SayHalf();
                X.Shake(0.5f);
                AlchemyArt.Nova(transform.position, 4f, pal);
                IntroUI.Show("The eye opens", "Its rifts multiply", HeraldFight.Colour, null, 2.5f);
            }
            Player p = Foe();
            Vector2 target = p != null ? (Vector2)p.transform.position + new Vector2(0f, 0.4f) : Vector2.zero;
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                Orb o = orbs[i];
                if (o.Sr == null) { orbs.RemoveAt(i); continue; }
                o.Pos += o.Vel * Time.deltaTime;
                o.Sr.transform.position = AlchemyArt.SnapTo(o.Pos);
                bool gone = Time.time >= o.Until || (o.Pos - home).sqrMagnitude > 400f;
                if (!gone && p != null && !p.IsDead && (o.Pos - target).sqrMagnitude < (o.Radius + 0.22f) * (o.Radius + 0.22f))
                {
                    AlchemyPorts.Hit(host, o.Pos, o.Radius + 0.15f, o.Damage, ElementType.Chaos, 0f, false); // a real hit: dashes and invulnerability count
                    gone = true;
                }
                if (gone) { Destroy(o.Sr.gameObject); orbs.RemoveAt(i); }
            }
        }

        // ---------- the cycles ----------
        IEnumerator Cycles()
        {
            yield return new WaitForSeconds(2.2f);
            int round = 0;
            while (Alive(host))
            {
                float gap = phase2 ? 0.6f : 1.1f;
                if (phase2) { StartCoroutine(Spiral(3.5f, 4)); yield return StartCoroutine(Portals(4)); }
                else yield return StartCoroutine(Spiral(3f, 3));
                yield return new WaitForSeconds(gap);
                yield return StartCoroutine(Blink());
                if (phase2) { StartCoroutine(Rings(5)); yield return StartCoroutine(Lances(3)); }
                else { yield return StartCoroutine(Portals(3)); yield return new WaitForSeconds(gap); yield return StartCoroutine(Rings(4)); }
                yield return new WaitForSeconds(gap);
                if (!phase2) yield return StartCoroutine(Lances(2));
                yield return new WaitForSeconds(phase2 ? 1.2f : 1.6f);
                if (!Alive(host)) yield break;
                yield return StartCoroutine(Kneel(phase2 ? 2.4f : 3.2f));
                yield return StartCoroutine(Blink());
                round++;
            }
        }

        // Three (four) arms of orbs wheeling out from it.
        IEnumerator Spiral(float secs, int arms)
        {
            Pose("Summon", "Cast");
            float a = UnityEngine.Random.Range(0f, 360f), dir = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            float step = phase2 ? 0.07f : 0.09f, speed = phase2 ? 4.6f : 3.8f;
            for (float t = 0f; t < secs; t += step)
            {
                if (!Alive(host)) yield break;
                for (int k = 0; k < arms; k++)
                {
                    float ang = (a + k * 360f / arms) * Mathf.Deg2Rad;
                    Fire(Eye, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), speed);
                }
                a += 11f * dir;
                yield return new WaitForSeconds(step);
            }
        }

        // Rings of orbs bursting out, each a half step turned from the last.
        IEnumerator Rings(int n)
        {
            int count = phase2 ? 22 : 18;
            for (int r = 0; r < n; r++)
            {
                if (!Alive(host)) yield break;
                Pose("Cast", "Summon");
                AlchemyArt.Ripple(transform.position, pal);
                float off = (r % 2) * 0.5f;
                for (int k = 0; k < count; k++) { float ang = (k + off) * Mathf.PI * 2f / count; Fire(Eye, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), phase2 ? 4f : 3.4f, 12, 6f, r == n - 1); }
                yield return new WaitForSeconds(phase2 ? 0.45f : 0.6f);
            }
        }

        // Rifts open round you; each, after a moment, fires fans of orbs at you.
        IEnumerator Portals(int n)
        {
            Player p = Foe(); if (p == null) yield break;
            Pose("Summon", "Cast");
            Vector2 c = p.transform.position;
            List<Vector2> spots = new List<Vector2>();
            float a0 = UnityEngine.Random.Range(0f, 360f);
            for (int k = 0; k < n; k++) { float ang = (a0 + k * 360f / n) * Mathf.Deg2Rad; spots.Add(X.Walled(c, c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 5.2f)); }
            List<SpriteRenderer> rifts = new List<SpriteRenderer>();
            foreach (Vector2 s in spots)
            {
                SpriteRenderer sr = TransmuteArt.Renderer("HeraldRift", HeraldSprites.Rift(0), s);
                if (sr != null) { fx.Add(sr.gameObject); rifts.Add(sr); }
                AlchemyArt.Motes(s, 6, pal, 0.4f, 0.8f);
            }
            float open = 0.9f;
            for (float t = 0f; t < open; t += Time.deltaTime) { Anim(rifts, t); foreach (SpriteRenderer sr in rifts) if (sr != null) sr.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, t / open); yield return null; }
            int volleys = phase2 ? 3 : 2;
            for (int v = 0; v < volleys; v++)
            {
                if (!Alive(host)) break;
                Player pl = Foe();
                for (int k = 0; k < spots.Count; k++)
                {
                    if (pl == null) break;
                    Vector2 aim = ((Vector2)pl.transform.position + new Vector2(0f, 0.4f) - spots[k]).normalized;
                    float baseAng = Mathf.Atan2(aim.y, aim.x);
                    int fan = phase2 ? 5 : 3;
                    for (int f = 0; f < fan; f++) { float ang = baseAng + (f - (fan - 1) / 2f) * 0.22f; Fire(spots[k], new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), phase2 ? 6f : 5f); }
                }
                for (float t = 0f; t < 0.55f; t += Time.deltaTime) { Anim(rifts, Time.time); yield return null; }
            }
            foreach (SpriteRenderer sr in rifts) if (sr != null) { fx.Remove(sr.gameObject); Destroy(sr.gameObject); }
        }
        void Anim(List<SpriteRenderer> rifts, float t) { int f = (int)(t / 0.1f) % HeraldSprites.RiftFrames; foreach (SpriteRenderer sr in rifts) if (sr != null) sr.sprite = HeraldSprites.Rift(f); }

        // A line marked across the floor toward you, then a stream of orbs racing down it.
        IEnumerator Lances(int n)
        {
            for (int l = 0; l < n; l++)
            {
                Player p = Foe(); if (p == null || !Alive(host)) yield break;
                Pose("Cast", "Summon");
                Vector2 from = Eye, dir = ((Vector2)p.transform.position + new Vector2(0f, 0.4f) - from).normalized;
                for (float d = 1f; d < 14f; d += 1.2f) X.Warn(from + dir * d, 0.45f, 0.7f, HeraldFight.Colour);
                yield return new WaitForSeconds(0.7f);
                for (int k = 0; k < 14; k++) { if (!Alive(host)) yield break; Fire(from, dir, 11f, 14, 2.5f, k % 4 == 0); yield return new WaitForSeconds(0.035f); }
                yield return new WaitForSeconds(phase2 ? 0.25f : 0.45f);
            }
        }

        // Through a portal to another spot of the room, never on top of you.
        IEnumerator Blink()
        {
            Player p = Foe(); if (p == null) yield break;
            Vector2 from = transform.position;
            AlchemyArt.Nova(from, 1.6f, pal);
            SpriteRenderer[] rs = GetComponentsInChildren<SpriteRenderer>();
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) { foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(1f, 1f, 1f, 1f - t / 0.25f); yield return null; }
            Vector2 to = from;
            for (int k = 0; k < 6; k++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector2 c = X.Walled(home, home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(2f, 6f));
                if ((c - (Vector2)p.transform.position).magnitude > 4f) { to = c; break; }
            }
            try { to = Entity.GetAvailableNearbyLocation(to, false, false); } catch (Exception) { }
            transform.position = new Vector3(to.x, to.y, transform.position.z);
            AlchemyArt.Nova(to, 1.6f, pal);
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) { foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(1f, 1f, 1f, t / 0.25f); yield return null; }
            foreach (SpriteRenderer r in rs) if (r != null) r.color = Color.white;
        }

        // Spent: it sinks, its eye dim, for a few seconds; hits land harder.
        IEnumerator Kneel(float secs)
        {
            Spent = true;
            Pose("Hurt", "Idle");
            IntroUI.Show("The Herald falters", "Strike now", new Color(0.85f, 0.8f, 0.95f), null, 1.2f);
            SpriteRenderer[] rs = GetComponentsInChildren<SpriteRenderer>();
            for (float t = 0f; t < secs; t += 0.2f)
            {
                if (!Alive(host)) break;
                foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(0.7f, 0.66f, 0.78f, 1f);
                if (UnityEngine.Random.value < 0.4f) AlchemyArt.Motes((Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-0.7f, 0.7f), UnityEngine.Random.Range(0.4f, 2f)), 1, pal, 0.3f, 0.5f);
                yield return new WaitForSeconds(0.2f);
            }
            foreach (SpriteRenderer r in rs) if (r != null) r.color = Color.white;
            Spent = false;
            // it rises with a burst: a ring to step out of
            if (Alive(host)) for (int k = 0; k < 16; k++) { float ang = k * Mathf.PI * 2f / 16f; Fire(Eye, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), 3f, 12, 5f, true); }
        }
    }

    // While it falters, hits on it land harder.
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class HeraldSpentDamagePatch
    {
        static void Prefix(Health __instance, AttackInfo __0, out int __state)
        {
            __state = -1;
            try
            {
                HeraldKit k = HeraldKit.Current;
                if (k == null || !k.Spent || __0 == null || __instance == null || __instance.gameObject != k.gameObject) return;
                __state = __0.damage; __0.damage = Mathf.CeilToInt(__0.damage * HeraldKit.SpentDamage);
            }
            catch (Exception) { }
        }
        static void Postfix(AttackInfo __0, int __state) { if (__state >= 0 && __0 != null) __0.damage = __state; }
    }

    // Its orbs and rifts, drawn in code.
    internal static class HeraldSprites
    {
        internal const int RiftFrames = 4;
        static Sprite orb, big; static Sprite[] rifts;
        static Sprite Make(Color32[] px, int w, int h, string name, Vector2 pivot)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, w, h), pivot, AlchemyArt.PPU);
        }
        static Color32 C(int v, byte a = 255) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, a); }
        // an orb of chaos light: a white core, violet body, a soft rose halo
        static Sprite Ball(int size, string name)
        {
            Color32[] px = new Color32[size * size];
            float c = size / 2f;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) / c;
                if (d > 1f) continue;
                px[y * size + x] = d < 0.3f ? C(0xFFF4FF) : d < 0.6f ? C(0xC8A0FF) : d < 0.82f ? C(0x9A5CF0) : C(0xFF6AD0, 150);
            }
            return Make(px, size, size, name, new Vector2(0.5f, 0.5f));
        }
        internal static Sprite Orb() { return orb ?? (orb = Ball(7, "HB_HeraldOrb")); }
        internal static Sprite BigOrb() { return big ?? (big = Ball(11, "HB_HeraldBigOrb")); }
        // a rift: an upright tear in the air, dark inside, a violet rim, rose sparks turning round it
        internal static Sprite Rift(int f)
        {
            if (rifts == null)
            {
                rifts = new Sprite[RiftFrames];
                const int w = 18, h = 28;
                for (int k = 0; k < RiftFrames; k++)
                {
                    Color32[] px = new Color32[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        float dx = (x + 0.5f - w / 2f) / (w / 2f - 1f), dy = (y + 0.5f - h / 2f) / (h / 2f - 1f);
                        float wob = 0.12f * Mathf.Sin(dy * 7f + k * 1.6f);
                        float d = Mathf.Sqrt((dx + wob) * (dx + wob) * 1.7f + dy * dy);
                        if (d > 1f) continue;
                        px[y * w + x] = d < 0.55f ? C(0x0A0612) : d < 0.72f ? C(0x3C1A6A) : d < 0.88f ? C(0x9A5CF0) : C(0xC8A0FF);
                    }
                    for (int s = 0; s < 3; s++)
                    {
                        float a = (k * 0.6f + s * 2.1f);
                        int sx = (int)(w / 2f + Mathf.Cos(a) * (w / 2f - 1)), sy = (int)(h / 2f + Mathf.Sin(a) * (h / 2f - 1));
                        if (sx >= 0 && sy >= 0 && sx < w && sy < h) px[sy * w + sx] = C(0xFF6AD0);
                    }
                    rifts[k] = Make(px, w, h, "HB_HeraldRift" + k, new Vector2(0.5f, 0.5f));
                }
            }
            return rifts[f % RiftFrames];
        }
    }
}
