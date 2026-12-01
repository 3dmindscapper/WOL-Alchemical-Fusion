using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.95: each special stage has a hazard of its own, while you fight (enemies near you), every 7-11 seconds, always
    // marked first. They hit as the stage's enemies do (the nearest enemy is the hit's owner, so the Athanor's vents
    // transmute you and the Ossuary's hands come from the grave's side). StageHazards.Enabled turns them off.
    //   the Ossuary   grasping graves: bone hands burst up round you
    //   the Athanor   gold vents: a vent opens under you and spouts molten gold
    //   Chaos         a drifting rift: a tear in the air drifts after you for a while
    //   Radiance      sunbeams: a beam of light sweeps a line across the floor
    //   Prism         a mirror: a prism rises nearby and fires a ray of coloured light at you
    internal class StageHazards : MonoBehaviour
    {
        internal StageVariant Variant;
        float next;
        int turn;
        static readonly ElementType[] Cycle = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning };
        static readonly Color[] Spectrum = { new Color(1f, 0.29f, 0.35f), new Color(1f, 0.6f, 0.23f), new Color(1f, 0.89f, 0.29f), new Color(0.35f, 0.88f, 0.44f), new Color(0.29f, 0.78f, 0.94f), new Color(0.42f, 0.49f, 1f), new Color(0.75f, 0.38f, 0.94f) };

        internal static StageHazards Begin(StageVariant v)
        {
            if (!Plugin.StageHazardsOn.Value) return null;
            if (v != StageVariant.Necro && v != StageVariant.Athanor && v != StageVariant.Chaos && v != StageVariant.Radiant && v != StageVariant.Prism) return null;
            GameObject g = new GameObject("HB_StageHazards");
            StageHazards h = g.AddComponent<StageHazards>(); h.Variant = v; h.next = Time.time + 8f;
            return h;
        }

        static Player Foe() { return Elites.Player0; }
        static Enemy Owner(Vector2 near)
        {
            Enemy best = null; float bd = 14f * 14f;
            try
            {
                foreach (GameObject go in GameController.enemies)
                {
                    if (go == null) continue; Enemy e = go.GetComponent<Enemy>();
                    if (e == null || e.health == null || e.health.CurrentHealthValue <= 0) continue;
                    float d = ((Vector2)e.transform.position - near).sqrMagnitude; if (d < bd) { bd = d; best = e; }
                }
            }
            catch (Exception) { }
            return best;
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + UnityEngine.Random.Range(7f, 11f);
            Player p = Foe(); if (p == null || p.IsDead) return;
            if (UnityEngine.Object.FindObjectOfType<BossRoomEventHandler>() != null) return; // never in a Council room
            Enemy owner = Owner(p.transform.position);
            if (owner == null) return; // only while you fight
            switch (Variant)
            {
                case StageVariant.Necro: StartCoroutine(Graves(p.transform.position)); break;
                case StageVariant.Athanor: StartCoroutine(Vent(p.transform.position)); break;
                case StageVariant.Chaos: StartCoroutine(Rift(p)); break;
                case StageVariant.Radiant: StartCoroutine(Sunbeam(p.transform.position)); break;
                case StageVariant.Prism: StartCoroutine(Mirror(p)); break;
            }
        }

        IEnumerator Graves(Vector2 c)
        {
            List<Vector2> spots = new List<Vector2> { c };
            for (int k = 0; k < 2; k++) spots.Add(X.Walled(c, c + UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(1.4f, 2.6f)));
            foreach (Vector2 s in spots) X.Warn(s, 0.8f, 1f, Necro.Green);
            yield return new WaitForSeconds(1f);
            foreach (Vector2 s in spots)
            {
                Enemy o = Owner(s); if (o == null) yield break;
                AlchemyArt.Spike(s, 14, 0.9f, Necro.Bone);
                AlchemyArt.Motes(s, 5, Necro.Doom, 0.3f, 1f);
                AlchemyPorts.Hit(o, s, 0.8f, 12, ElementType.Earth, 0.1f, false);
            }
        }

        IEnumerator Vent(Vector2 c)
        {
            Vector2 s = X.Walled(c, c + UnityEngine.Random.insideUnitCircle * 1.2f);
            X.Warn(s, 1.2f, 1.1f, AthanorCurse.GoldTint);
            AlchemyArt.Motes(s, 6, AlchemyArt.Gold, 0.4f, 0.6f);
            yield return new WaitForSeconds(1.1f);
            Enemy o = Owner(s); if (o == null) yield break;
            X.Emit("ChaosGeiser", s, AthanorCurse.GoldTint);
            AlchemyArt.Nova(s, 1.2f, AlchemyArt.Gold);
            AlchemyPorts.Hit(o, s, 1.2f, 14, ElementType.Fire, 0.15f, false);
        }

        IEnumerator Rift(Player p)
        {
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector2 pos = X.Walled(p.transform.position, (Vector2)p.transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6f);
            SpriteRenderer sr = TransmuteArt.Renderer("HB_HazardRift", HeraldSprites.Rift(0), pos);
            if (sr == null) yield break;
            float lastHit = 0f;
            for (float t = 0f; t < 5.5f; t += Time.deltaTime)
            {
                if (sr == null || p == null) break;
                sr.sprite = HeraldSprites.Rift((int)(t / 0.1f));
                sr.transform.localScale = Vector3.one * Mathf.Min(1f, t / 0.5f) * Mathf.Clamp01((5.5f - t) / 0.4f);
                Vector2 to = (Vector2)p.transform.position + new Vector2(0f, 0.4f) - pos;
                pos += to.normalized * Mathf.Min(to.magnitude, 1.6f * Time.deltaTime);
                sr.transform.position = AlchemyArt.SnapTo(pos);
                if (to.magnitude < 0.7f && Time.time - lastHit > 1f) { Enemy o = Owner(pos); if (o != null) AlchemyPorts.Hit(o, (Vector2)p.transform.position + new Vector2(0f, 0.4f), 0.5f, 12, ElementType.Chaos, 0.1f, false); lastHit = Time.time; }
                yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
        }

        IEnumerator Sunbeam(Vector2 c)
        {
            float ang = UnityEngine.Random.Range(0f, 180f) * Mathf.Deg2Rad;
            Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 9f;
            Color light = new Color(1f, 0.92f, 0.6f, 1f);
            LightFx.WarnLine(c - d, c + d, light, 1f);
            yield return new WaitForSeconds(1f);
            Enemy o = Owner(c); if (o == null) yield break;
            LightFx.Line(c - d, c + d, 0.6f, light, 0.45f);
            LightFx.HitLine(o, c - d, c + d, 0.35f, 14, ElementType.Lightning, 0.15f);
        }

        IEnumerator Mirror(Player p)
        {
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector2 s = X.Walled(p.transform.position, (Vector2)p.transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.5f);
            SpriteRenderer sr = TransmuteArt.Renderer("HB_HazardPrism", PrismSprites.Prism(), s);
            yield return new WaitForSeconds(0.7f);
            if (p == null) { if (sr != null) Destroy(sr.gameObject); yield break; }
            Vector2 aim = ((Vector2)p.transform.position + new Vector2(0f, 0.4f) - s).normalized;
            Vector2 end = X.Walled(s, s + aim * 11f);
            Color c = Spectrum[turn % 7];
            LightFx.WarnLine(s, end, c, 0.6f);
            yield return new WaitForSeconds(0.6f);
            Enemy o = Owner(s);
            if (o != null) { LightFx.Line(s, end, 0.45f, c, 0.35f); LightFx.HitLine(o, s, end, 0.3f, 13, Cycle[turn % Cycle.Length], 0.2f); }
            turn++;
            yield return new WaitForSeconds(0.5f);
            if (sr != null) Destroy(sr.gameObject);
        }
    }
}
