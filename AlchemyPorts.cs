using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.51: the Alchemy arcana rebuilt for enemies: the Alchemist rival's kit, and the groundwork for an alchemy phase
    // for Azoth. The player's versions are written against the player (a Player caster, enemy targets, hits the player
    // owns), so these are separate, the way ArcanosArts rebuilds Arcanos' arcana.
    //   - Every one draws its pixel circle first: the circle tracing itself on the floor is the warning, and the hit
    //     lands once it's drawn (a dodge window, never a surprise).
    //   - Hits are the game's circle hitbox owned by the caster (EnemyArcana.ReOwn: an enemy's hit lands on you, an
    //     ally's on enemies), always with a base element (the Alchemy element's own value would break enemy damage).
    //   - Transmutation is the theme: the floor turns into an element, flasks burst into whatever they were distilled
    //     from, your projectiles are swallowed and come back as gold, and Projection gilds you.
    internal static class AlchemyPorts
    {
        internal const string Projection = "Projection", Decompose = "Decompose", Transmute = "Transmute", Flask = "Flask", Citrine = "Citrine", GreatWork = "GreatWork";
        internal const string ProjectionID = "AlchemicalXProjection";

        static ArcanaDef Make(string port, string id, Delivery del, ArcanaFamily fam, float windup, float cd, float min, float max, int prio)
        {
            ArcanaDef d = new ArcanaDef("Chaos", id, null, del, windup, cd, min, max, prio);
            d.AlchemyPort = port;
            d.Family = fam;
            return d;
        }

        internal static List<ArcanaDef> All()
        {
            return new List<ArcanaDef>
            {
                Make(Projection, ProjectionID, Delivery.Projectile, ArcanaFamily.Projectile, 0.45f, 8f, 0f, 7f, 6),
                Make(Decompose, "AlchemicalXDecomposition", Delivery.AtTarget, ArcanaFamily.Spell, 0.35f, 9f, 0f, 11f, 6),
                Make(Transmute, "AlchemicalXTransmutation", Delivery.AtTarget, ArcanaFamily.Spell, 0.5f, 11f, 0f, 10f, 5),
                Make(Flask, "AlchemicalXDistillation", Delivery.Projectile, ArcanaFamily.Projectile, 0.45f, 8f, 2f, 11f, 5),
                Make(Citrine, "AlchemicalXCitrine", Delivery.AtSelf, ArcanaFamily.Spell, 0.3f, 13f, 0f, 12f, 4),
                Make(GreatWork, "AlchemicalXGreatWork", Delivery.AtTarget, ArcanaFamily.Spell, 0.6f, 15f, 0f, 9f, 7),
            };
        }

        // An Alchemist rival's n arcana: the Great Work (its signature) and Projection always, the rest at random.
        internal static List<ArcanaDef> Kit(int n)
        {
            List<ArcanaDef> all = All(), kit = new List<ArcanaDef>();
            kit.Add(all.Find(d => d.AlchemyPort == GreatWork));
            kit.Add(all.Find(d => d.AlchemyPort == Projection));
            List<ArcanaDef> rest = all.FindAll(d => !kit.Contains(d));
            for (int i = rest.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); ArcanaDef t = rest[i]; rest[i] = rest[j]; rest[j] = t; }
            for (int i = 0; kit.Count < Mathf.Max(2, n) && i < rest.Count; i++) kit.Add(rest[i]);
            return kit;
        }

        internal static ArcanaDef SignatureOf(List<ArcanaDef> kit)
        {
            ArcanaDef g = kit.Find(d => d.AlchemyPort == GreatWork);
            return g ?? (kit.Count > 0 ? kit[kit.Count - 1] : null);
        }

        internal static string NameOf(ArcanaDef d) { return d.AlchemyPort == Projection ? "Projection" : IntroUI.SkillName(d.SkillID); }
        internal static Sprite IconOf(ArcanaDef d) { Sprite s = null; try { s = AlchemyIconArt.Get(d.SkillID); } catch (Exception) { } return s ?? IntroUI.SkillIcon(d.SkillID); }

        // The player's animation for each (CastAnims): hands to the floor for the circles, a throw for flasks and powder.
        internal static string CastAnim(string port)
        {
            if (NecroPorts.Is(port)) return NecroPorts.CastAnim(port);
            switch (port)
            {
                case Projection: return "Forehand";
                case Flask: return "Backhand";
                case Citrine: return "PBAoE";
                case GreatWork: return "GroundSlam|PBAoE";
                default: return "GroundSlam";
            }
        }

        // ---------- casting ----------

        internal static void Cast(Enemy caster, ArcanaDef def, Vector2 dir, bool empowered, bool log)
        {
            if (caster == null || def == null) return;
            bool sig = ArcanaCaster.SignatureCast; // only true while CastAll runs: read it now
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
            dir.Normalize();
            if (NecroPorts.Is(def.AlchemyPort)) { NecroPorts.Cast(caster, def, dir, empowered, sig); return; } // v2.4.59: the Necromancer's kit
            IEnumerator run = null;
            switch (def.AlchemyPort)
            {
                case Projection: run = Project(caster, dir, empowered, sig); break;
                case Decompose: run = Decomp(caster, sig); break;
                case Transmute: run = Transmutation(caster, dir, sig); break;
                case Flask: run = Flasks(caster, dir, empowered, sig); break;
                case Citrine: run = Absorb(caster, sig); break;
                case GreatWork: run = Work(caster, dir, sig); break;
            }
            if (run != null) caster.StartCoroutine(Guard(run));
            if (log && Plugin.DebugKeys.Value) Plugin.Log.LogInfo("ARCANA " + caster.GetType().Name + " cast " + def.SkillID + " [alchemy port" + (sig ? ", SIGNATURE" : empowered ? ", enhanced" : "") + "]");
        }

        static IEnumerator Guard(IEnumerator inner)
        {
            while (true)
            {
                object cur;
                try { if (!inner.MoveNext()) yield break; cur = inner.Current; }
                catch (Exception ex) { Plugin.Log.LogWarning("ARCANA alchemy port failed: " + ex.Message); yield break; }
                yield return cur;
            }
        }

        // ---------- who and where ----------

        static bool Alive(Enemy e) { return e != null && e.health != null && e.health.CurrentHealthValue > 0; }
        static Vector2 Origin(Enemy c) { return c.hurtBoxTransform != null ? (Vector2)c.hurtBoxTransform.position : (Vector2)c.transform.position; }
        static Vector2 Body(Transform t) { Entity e = t != null ? t.GetComponent<Entity>() : null; return e != null && e.hurtBoxTransform != null ? (Vector2)e.hurtBoxTransform.position : t != null ? (Vector2)t.position : Vector2.zero; }

        // Who it's casting at: the nearest player (an allied caster: the nearest enemy).
        static Transform Foe(Enemy c)
        {
            if (c == null) return null;
            if (XAllies.Friendly(c)) { Enemy e = X.Nearest(c.transform.position, 14f); return e != null ? e.transform : null; }
            Player best = null;
            float bd = float.MaxValue;
            if (GameController.playerScripts != null)
                foreach (Player p in GameController.playerScripts)
                {
                    if (p == null || p.IsDead) continue;
                    float d = (p.transform.position - c.transform.position).sqrMagnitude;
                    if (d < bd) { bd = d; best = p; }
                }
            return best != null ? best.transform : null;
        }

        static Vector2 FoeFeet(Enemy c, Vector2 dir) { Transform t = Foe(c); return t != null ? (Vector2)t.position : (Vector2)c.transform.position + dir * 4f; }

        static Vector2 AimAt(Enemy c, Vector2 dir)
        {
            Transform t = Foe(c);
            if (t == null) return dir;
            Vector2 to = Body(t) - Origin(c);
            return to.sqrMagnitude > 0.01f ? to.normalized : dir;
        }

        // Is one of the caster's foes inside this circle?
        static bool Near(Enemy c, Vector2 at, float r)
        {
            if (XAllies.Friendly(c)) return X.Around(at, r).Count > 0;
            if (GameController.playerScripts == null) return false;
            foreach (Player p in GameController.playerScripts)
            {
                if (p == null || p.IsDead) continue;
                Vector2 b = p.hurtBoxTransform != null ? (Vector2)p.hurtBoxTransform.position : (Vector2)p.transform.position;
                if ((b - at).sqrMagnitude <= (r + 0.35f) * (r + 0.35f)) return true;
            }
            return false;
        }

        // The transmuted element: each caster runs through the five base elements in turn, from a random start.
        static readonly ElementType[] Cycle = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning };
        static readonly ElementType[] Six = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Chaos };
        static readonly Dictionary<int, int> cycleAt = new Dictionary<int, int>();
        static ElementType NextElement(Enemy c)
        {
            int id = c.GetInstanceID(), i;
            if (!cycleAt.TryGetValue(id, out i)) i = UnityEngine.Random.Range(0, Cycle.Length);
            cycleAt[id] = i + 1;
            return Cycle[i % Cycle.Length];
        }

        static Color ColourOf(ElementType el) { Color32 m = AlchemyArt.Of(el).Light; return (Color)m; }

        // ---------- the hit ----------

        // The game's circle hitbox for one physics frame: a plain enemy attack re-owned by the caster (its targets, its
        // tier's damage), with this damage, a base element and its status.
        internal static void Hit(Enemy owner, Vector2 at, float radius, int damage, ElementType el, float status, bool fx)
        {
            GameObject prefab = Attack.CirclePrefab;
            if (prefab == null || owner == null) return;
            Attack atk = Globals.ChaosInst<Attack>(prefab, null, (Vector3)at, null);
            if (atk == null) return;
            atk.transform.localScale = Vector3.one;
            CircleCollider2D cc = atk.GetComponent<CircleCollider2D>();
            if (cc != null) { cc.isTrigger = true; cc.radius = radius; cc.offset = Vector2.zero; }
            AttackInfo info = null;
            try { info = atk.SetAttackInfo(Enemy.globalEnemySkillCategory, "NeutralKnightAttack", 1, false); } catch (Exception) { }
            if (info == null) { UnityEngine.Object.Destroy(atk.gameObject); return; }
            info.damage = Mathf.Max(1, AlchemicalArcana.Scaled(damage)); // set before ReOwn, which applies the tier once
            EnemyArcana.ReOwn(info, owner);
            info.elementType = el;
            info.burnChance = info.slowChance = info.poisonChance = info.shockChance = info.freezeChance = info.chaosChance = 0f;
            if (status > 0f) try { Infusion.SetStatus(info, el, status, 1); } catch (Exception) { }
            atk.EnableForOneFrame(true, false);
            UnityEngine.Object.Destroy(atk.gameObject, 0.5f);
            if (fx) try { AlchemicalFx.Impact(at, el, radius); } catch (Exception) { }
        }

        // ---------- sprites in flight (flasks, gold orbs) ----------

        static SpriteRenderer Flying(Sprite s, Vector2 at, int scale)
        {
            if (s == null) return null;
            SpriteRenderer sr = new GameObject("HB_AlchemyPortFx").AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.transform.position = AlchemyArt.SnapTo(at);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            Player p = Elites.Player0;
            if (p != null && p.spriteRenderer != null) { sr.sortingLayerID = p.spriteRenderer.sortingLayerID; sr.sortingOrder = p.spriteRenderer.sortingOrder + 8; }
            UnityEngine.Object.Destroy(sr.gameObject, 5f); // never left behind
            return sr;
        }

        static Sprite orb;
        // A 7x7 gold orb, lit from the top left.
        static Sprite Orb()
        {
            if (orb != null) return orb;
            AlchemyPalette g = AlchemyArt.Gold;
            string[] rows = { "..111..", ".12321.", "1234321", "1234441", "1223331", ".12221.", "..111.." }; // top row first
            Texture2D t = new Texture2D(7, 7, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32[] px = new Color32[49];
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 7; x++)
                {
                    char ch = rows[6 - y][x];
                    px[y * 7 + x] = ch == '.' ? new Color32(0, 0, 0, 0) : g.Tone(ch - '0');
                }
            t.SetPixels32(px);
            t.Apply(false);
            orb = Sprite.Create(t, new Rect(0, 0, 7, 7), new Vector2(0.5f, 0.5f), AlchemyArt.PPU);
            orb.name = "HB_GoldOrb";
            return orb;
        }

        // ---------- the arcana ----------

        // Projection: the Stone's powder thrown in a widening cone, in five puffs. What it touches is gilded: slowed and
        // glinting gold for a moment. The signature throws two cones and gilds for longer.
        static IEnumerator Project(Enemy c, Vector2 dir, bool empowered, bool sig)
        {
            Vector2 from = Origin(c), aim = AimAt(c, dir);
            AlchemyArt.Clap(c.transform.position, AlchemyArt.Gold, true);
            AlchemyArt.Circle(AlchemyArt.Design.Node, c.transform.position, 0.7f, 0.7f, AlchemyArt.Gold, c.transform, null, 3f, AlchemyArt.GSun);
            float[] fan = sig ? new[] { -24f, 24f } : empowered ? new[] { -12f, 12f } : new[] { 0f };
            Transform foe = Foe(c);
            Player victim = foe != null ? foe.GetComponent<Player>() : null;
            int hp0 = victim != null && victim.health != null ? victim.health.CurrentHealthValue : -1;
            bool landed = false;
            for (int k = 0; k < 5; k++)
            {
                if (!Alive(c)) yield break;
                foreach (float a in fan)
                {
                    Vector2 d = ArcanaCaster.Rotate(aim, a);
                    float dist = 0.9f + k * 1.1f, width = 0.45f + k * 0.22f;
                    Vector2 at = X.Walled(from, from + d * dist);
                    AlchemyArt.Motes(at, 4 + k, AlchemyArt.Gold, width, 0.5f);
                    AlchemyArt.Bolt(at, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + UnityEngine.Random.Range(-50f, 50f), k > 2 ? 1 : 0, AlchemyArt.Gold, false);
                    if (!landed && Near(c, at, width)) { landed = true; Hit(c, at, width + 0.2f, 18, ElementType.Neutral, 0f, false); }
                }
                yield return new WaitForSeconds(0.06f);
            }
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            // gilded only if the hit really landed (a dodge or an evade leaves you as you were)
            if (landed && victim != null && victim.health != null && victim.health.CurrentHealthValue < hp0) Gilded.Apply(victim, sig ? 3f : empowered ? 2.2f : 1.7f);
        }

        // Decomposition: a circle locks onto you and follows; then it stops, flares, and breaks down whatever is in it.
        // The signature marks two more spots beside you, breaking one after another.
        static IEnumerator Decomp(Enemy c, bool sig)
        {
            AlchemyPalette pal = AlchemyArt.Main;
            Transform foe = Foe(c);
            Vector2 at = foe != null ? (Vector2)foe.position : (Vector2)c.transform.position;
            AlchemyArt.Clap(c.transform.position, pal, true);
            AlchemyArray chase = AlchemyArt.Circle(AlchemyArt.Design.Sunder, at, 1.15f, 1.3f, pal, foe, null, 6f);
            for (float t = 0f; t < 0.95f; t += Time.deltaTime)
            {
                if (!Alive(c)) { if (chase != null) chase.End(); yield break; }
                if (foe != null) at = foe.position;
                yield return null;
            }
            if (chase != null) chase.End();
            List<Vector2> spots = new List<Vector2> { at };
            if (sig)
            {
                Vector2 side = ArcanaCaster.Rotate((at - (Vector2)c.transform.position).sqrMagnitude > 0.01f ? (at - (Vector2)c.transform.position).normalized : Vector2.right, 90f);
                spots.Add(X.Walled(at, at + side * 2f));
                spots.Add(X.Walled(at, at - side * 2f));
            }
            foreach (Vector2 s in spots)
            {
                AlchemyArt.Circle(AlchemyArt.Design.Sunder, s, 1.15f, 0.8f, pal, null, () => true, 12f);
                X.Warn(s, 1.15f, 0.45f, (Color)pal.Light);
            }
            yield return new WaitForSeconds(0.45f);
            foreach (Vector2 s in spots)
            {
                if (!Alive(c)) yield break;
                for (int r = 0; r < 6; r++)
                {
                    float a = (r * 60f + UnityEngine.Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                    AlchemyArt.Chain(s + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.2f, s, pal, true, 15f);
                }
                AlchemyArt.Motes(s, 10, pal, 0.4f, 1.8f);
                X.Emit("GlassCircleBreakEffect", s, (Color)pal.Light);
                Hit(c, s, 1.1f, 36, ElementType.Chaos, 0.2f, false);
                X.Shake(0.15f);
                yield return new WaitForSeconds(0.14f);
            }
        }

        // Transmutation Circle: a great circle traces itself under you; then the floor inside turns into an element and
        // keeps hurting (four pulses, with that element's status). The signature draws three, each a different element.
        static IEnumerator Transmutation(Enemy c, Vector2 dir, bool sig)
        {
            Vector2 center = FoeFeet(c, dir);
            List<Vector2> spots = new List<Vector2>();
            List<ElementType> els = new List<ElementType>();
            float R = sig ? 1.9f : 2.4f;
            if (sig) { float off = UnityEngine.Random.Range(0f, 120f); for (int i = 0; i < 3; i++) spots.Add(X.Walled(center, center + (Vector2)(Quaternion.Euler(0f, 0f, off + i * 120f) * Vector3.right * 2f))); }
            else spots.Add(center);
            foreach (Vector2 s in spots) els.Add(NextElement(c));
            AlchemyArt.Clap(c.transform.position, AlchemyArt.Main);
            for (int i = 0; i < spots.Count; i++)
            {
                AlchemyArt.Circle(AlchemyArt.Design.Hexad, spots[i], R, 2.8f, AlchemyArt.Of(els[i]), null, null, 5f, AlchemyArt.GlyphOf(els[i]));
                X.Warn(spots[i], R, 0.8f, ColourOf(els[i]));
            }
            yield return new WaitForSeconds(0.8f);
            for (int tick = 0; tick < 4; tick++)
            {
                if (!Alive(c)) yield break;
                for (int i = 0; i < spots.Count; i++)
                {
                    AlchemyArt.Ripple(spots[i], AlchemyArt.Of(els[i]));
                    AlchemyArt.Motes(spots[i], 5, AlchemyArt.Of(els[i]), R * 0.6f, 1.3f);
                    X.Effect(els[i], spots[i] + UnityEngine.Random.insideUnitCircle * R * 0.55f);
                    Hit(c, spots[i], R * 0.92f, 11, els[i], 0.3f, false);
                }
                yield return new WaitForSeconds(0.45f);
            }
        }

        // Distillation Flask: flasks thrown in arcs where you stand and around you, each landing on its own small circle
        // and shattering into the element it was distilled from. The signature throws five, larger.
        static IEnumerator Flasks(Enemy c, Vector2 dir, bool empowered, bool sig)
        {
            int n = sig ? 5 : empowered ? 4 : 3;
            Vector2 feet = FoeFeet(c, dir), from = Origin(c) + new Vector2(0f, 0.5f);
            AlchemyArt.Clap(c.transform.position, AlchemyArt.Main, true);
            for (int i = 0; i < n; i++)
            {
                if (!Alive(c)) yield break;
                Vector2 to = i == 0 ? feet : X.Walled(feet, feet + UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(1.4f, 2.6f));
                c.StartCoroutine(Guard(OneFlask(c, from, to, NextElement(c), sig)));
                yield return new WaitForSeconds(0.12f);
            }
        }

        static IEnumerator OneFlask(Enemy c, Vector2 from, Vector2 to, ElementType el, bool big)
        {
            AlchemyPalette pal = AlchemyArt.Of(el);
            float R = big ? 1.5f : 1.2f;
            AlchemyArt.Circle(AlchemyArt.Design.Alembic, to, R, 1f, pal, null, null, 2f, AlchemyArt.GlyphOf(el));
            Sprite s = null;
            try { s = AlchemyIconArt.Get("AlchemicalXDistillation"); } catch (Exception) { }
            SpriteRenderer sr = Flying(s, from, big ? 2 : 1);
            float t = 0f, dur = 0.6f, h = big ? 2f : 1.5f, nextSpin = 0f;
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
                }
                if (UnityEngine.Random.value < 0.4f) AlchemyArt.Motes(pos, 1, pal, 0.05f, 0.3f);
                yield return null;
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
            X.Emit("GlassCircleBreakEffect", to, (Color)pal.Light);
            X.Emit("BubblePopEffect", to, (Color)pal.Light);
            AlchemyArt.Ripple(to, pal);
            AlchemyArt.Motes(to, 8, pal, 0.4f, 1.8f);
            if (Alive(c)) Hit(c, to, R, 22, el, 0.45f, true);
        }

        // Citrine Absorption: a gold circle rises around the caster; your projectiles that enter it are swallowed (they
        // stream into it as gold). Then it throws back gold orbs that home in on you: two, plus one for each it ate.
        static IEnumerator Absorb(Enemy c, bool sig)
        {
            float dur = sig ? 3f : 2.2f, R = 2.6f;
            AlchemyArt.Circle(AlchemyArt.Design.Vessel, c.transform.position, R, dur + 0.3f, AlchemyArt.Gold, c.transform, null, 4f, AlchemyArt.GSun);
            AlchemyArt.Clap(c.transform.position, AlchemyArt.Gold);
            Rivals.DelayCasts(c, dur + 0.5f);
            int got = 0;
            float end = Time.time + dur, next = 0f;
            while (Time.time < end)
            {
                if (!Alive(c)) yield break;
                if (Time.time >= next) { next = Time.time + 0.08f; got += Swallow(c, R); }
                if (UnityEngine.Random.value < 0.2f) AlchemyArt.Motes((Vector2)c.transform.position + UnityEngine.Random.insideUnitCircle * R, 1, AlchemyArt.Gold, 0.1f, 0.8f);
                yield return null;
            }
            int orbs = Mathf.Min(sig ? 12 : 8, 2 + got + (sig ? 3 : 0));
            AlchemyArt.Nova(c.transform.position, 1.2f, AlchemyArt.Gold);
            for (int i = 0; i < orbs; i++)
            {
                if (!Alive(c)) yield break;
                c.StartCoroutine(Guard(GoldOrb(c, i, orbs)));
                yield return new WaitForSeconds(0.07f);
            }
        }

        static int Swallow(Enemy c, float R)
        {
            int n = 0;
            bool friendly = XAllies.Friendly(c);
            foreach (Projectile pr in UnityEngine.Object.FindObjectsOfType<Projectile>())
            {
                if (pr == null || !pr.gameObject.activeInHierarchy) continue;
                if (((Vector2)pr.transform.position - (Vector2)c.transform.position).sqrMagnitude > R * R) continue;
                Attack box = null;
                try { box = Traverse.Create(pr).Field("attackBox").GetValue<Attack>(); } catch (Exception) { }
                string cat = box != null && box.atkInfo != null ? box.atkInfo.skillCategory ?? "" : "";
                bool players = cat.Contains("Player");
                if (friendly == players) continue; // only its foes' projectiles
                AlchemyArt.Stream(pr.transform.position, c.transform, 3, AlchemyArt.Gold);
                try { Traverse.Create(pr).Method("RecycleProjectile").GetValue(); } catch (Exception) { }
                if (pr != null && pr.gameObject.activeInHierarchy) pr.gameObject.SetActive(false);
                n++;
            }
            return n;
        }

        static IEnumerator GoldOrb(Enemy c, int i, int n)
        {
            Vector2 pos = Origin(c);
            Vector2 vel = (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / Mathf.Max(1, n)) * Vector3.right) * 4f; // out first, then home in
            SpriteRenderer sr = Flying(Orb(), pos, 1);
            float t = 0f;
            while (t < 2.4f)
            {
                Transform f = Foe(c);
                Vector2 target = f != null ? Body(f) : pos + vel;
                Vector2 want = (target - pos).normalized * 7f;
                vel = Vector2.Lerp(vel, want, t < 0.3f ? 0.03f : 0.09f);
                Vector2 step = pos + vel * Time.deltaTime;
                if (Physics2D.Linecast(pos, step, LayerMask.GetMask("Wall"))) break;
                pos = step;
                if (sr != null) { sr.transform.position = AlchemyArt.SnapTo(pos); float k = 1f + 0.15f * Mathf.Sin((t + i) * 18f); sr.transform.localScale = new Vector3(k, k, 1f); }
                if (Near(c, pos, 0.4f)) { if (Alive(c)) Hit(c, pos, 0.55f, 12, ElementType.Neutral, 0f, false); break; }
                if (UnityEngine.Random.value < 0.3f) AlchemyArt.Motes(pos, 1, AlchemyArt.Gold, 0.05f, 0.4f);
                t += Time.deltaTime;
                yield return null;
            }
            AlchemyArt.Motes(pos, 4, AlchemyArt.Gold, 0.2f, 1.2f);
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        // The Great Work: a great array traces itself around you; on its ring the six elements appear one by one and
        // burst in turn (gaps between them to step through), then its heart bursts crimson. The signature works two rings,
        // inner then outer, and ends with a crimson blast across the whole array: get out before it's done.
        static IEnumerator Work(Enemy c, Vector2 dir, bool sig)
        {
            AlchemyPalette pal = AlchemyArt.Main;
            Vector2 center = FoeFeet(c, dir);
            float[] rings = sig ? new[] { 1.5f, 3.1f } : new[] { 2.3f };
            float outer = rings[rings.Length - 1] + 0.9f;
            AlchemyArt.Circle(AlchemyArt.Design.Hexad, center, outer, sig ? 4.6f : 3.2f, pal, null, null, 6f, AlchemyArt.GSun);
            AlchemyArt.Clap(c.transform.position, pal);
            X.Shake(0.2f);
            Rivals.DelayCasts(c, sig ? 3.5f : 2.4f);
            yield return new WaitForSeconds(0.35f);
            foreach (float r in rings)
            {
                float off = UnityEngine.Random.Range(0f, 60f);
                Vector2[] nodes = new Vector2[Six.Length];
                for (int i = 0; i < Six.Length; i++)
                {
                    nodes[i] = center + (Vector2)(Quaternion.Euler(0f, 0f, off + i * 60f) * Vector3.right * r);
                    AlchemyArt.Circle(AlchemyArt.Design.Node, nodes[i], 0.7f, 1.7f, AlchemyArt.Of(Six[i]), null, null, 0f, AlchemyArt.GlyphOf(Six[i]));
                    X.Warn(nodes[i], 0.95f, 0.45f + i * 0.17f, ColourOf(Six[i]));
                    yield return new WaitForSeconds(0.05f);
                }
                yield return new WaitForSeconds(0.2f);
                for (int i = 0; i < Six.Length; i++)
                {
                    if (!Alive(c)) yield break;
                    AlchemyArt.Chain(center, nodes[i], AlchemyArt.Of(Six[i]), true, 20f);
                    AlchemyArt.Motes(nodes[i], 6, AlchemyArt.Of(Six[i]), 0.3f, 1.6f);
                    Hit(c, nodes[i], 0.95f, 20, Six[i], 0.35f, true);
                    yield return new WaitForSeconds(0.17f);
                }
            }
            yield return new WaitForSeconds(0.3f);
            if (!Alive(c)) yield break;
            float heart = sig ? outer : 1.4f;
            AlchemyArt.Nova(center, heart, pal);
            X.Emit("GlassCircleBreakEffect", center, (Color)pal.Light);
            Hit(c, center, heart, sig ? 34 : 30, ElementType.Chaos, 0.2f, true);
            X.Shake(sig ? 0.5f : 0.3f);
        }
    }

    // v2.4.51: gilded by Projection: slowed and glinting gold for a moment (the Stone's powder, transmuting you).
    internal class Gilded : MonoBehaviour
    {
        Player p;
        float until, nextMote;
        bool on;
        Color orig;
        NumVarStatMod slow;
        static readonly Color Tint = new Color(1f, 0.84f, 0.4f, 1f);

        internal static void Apply(Player p, float seconds)
        {
            if (p == null) return;
            Gilded g = p.GetComponent<Gilded>() ?? p.gameObject.AddComponent<Gilded>();
            g.p = p;
            g.until = Mathf.Max(g.until, Time.time + seconds);
            g.On();
            AlchemyArt.Motes((Vector2)p.transform.position + new Vector2(0f, 0.5f), 12, AlchemyArt.Gold, 0.4f, 1.4f);
            AlchemyArt.Ripple(p.transform.position, AlchemyArt.Gold);
        }

        void On()
        {
            if (on || p == null) return;
            on = true;
            slow = new NumVarStatMod("HB_Gilded", 0.6f, 10, VarStatModType.Multiplicative, false);
            try { if (p.movement != null) p.movement.moveSpeedStat.Modify(slow, true); } catch (Exception) { }
            if (p.spriteRenderer != null) { orig = p.spriteRenderer.color; p.spriteRenderer.color = new Color(Tint.r, Tint.g, Tint.b, orig.a); }
        }

        void Off()
        {
            if (!on) return;
            on = false;
            try { if (p != null && p.movement != null && slow != null) p.movement.moveSpeedStat.Modify(slow, false); } catch (Exception) { }
            if (p != null && p.spriteRenderer != null) p.spriteRenderer.color = orig;
        }

        void Update()
        {
            if (p == null) { Destroy(this); return; }
            if (Time.time >= until || p.IsDead) { Off(); Destroy(this); return; }
            if (p.spriteRenderer != null && p.spriteRenderer.color != new Color(Tint.r, Tint.g, Tint.b, orig.a)) p.spriteRenderer.color = new Color(Tint.r, Tint.g, Tint.b, orig.a);
            if (Time.time >= nextMote) { nextMote = Time.time + 0.14f; AlchemyArt.Motes((Vector2)p.transform.position + new Vector2(0f, 0.5f), 1, AlchemyArt.Gold, 0.35f, 0.7f); }
        }

        void OnDestroy() { Off(); }
    }
}
