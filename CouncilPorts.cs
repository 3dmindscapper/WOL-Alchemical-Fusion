using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.11: Council attacks rebuilt as true player arcana (the boss's pieces, owned by you), where the live-boss
    // version can't work because the attack moves its caster.
    //   Freiya's Dragon Line: you dash toward the nearest enemy (10 units, stopped by walls), leaving her fire trail (the
    //     Fire Wall wave) and throwing her fans of Fire Arcs as you go. Signature: a longer dash, twice the fans.
    internal static class CouncilPorts
    {
        internal const string DragonLineID = "AlchemicalCouncilFireBoss";

        // dir: the way you aimed the cast (v2.4.12: it dashed toward the nearest enemy).
        internal static void DragonLine(Player p, bool signature, Vector2 dir)
        {
            if (p != null) p.StartCoroutine(DragonLineRun(p, signature, dir));
        }

        static IEnumerator DragonLineRun(Player p, bool sig, Vector2 dir)
        {
            Vector2 start = p.transform.position;
            if (dir.sqrMagnitude < 0.01f) { Vector2 aim = AlchemicalArcana.Aim(p, 12f); dir = aim - start; }
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.right;
            float dist = sig ? 14f : 10f;
            Vector2 end = start + dir * dist;
            try { end = Globals.GetLinecastVector(start, end, ChaosCollisions.layerAllWallAndObst); } catch (Exception) { }
            float travel = Vector2.Distance(start, end);
            float time = Mathf.Max(0.15f, travel / 30f);
            try { if (p.health != null) p.health.SetInvulnerabilityDuration(time + 0.2f, false); } catch (Exception) { }
            Wave trail = FireTrail(p, sig ? 18 : 12);
            try { CameraController.ShakeCamera(0.6f, true); } catch (Exception) { }
            int fans = sig ? 8 : 4, fired = 0;
            float t0 = Time.time;
            while (p != null && !p.IsDead)
            {
                float k = Mathf.Clamp01((Time.time - t0) / time);
                Vector2 pos = Vector2.Lerp(start, end, k);
                p.transform.position = pos;
                int due = Mathf.Min(fans, Mathf.FloorToInt(k * fans) + 1);
                while (fired < due) { FireArcs(p, pos, dir, (fired & 1) == 0, sig); fired++; }
                if (k >= 1f) break;
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            if (trail != null) UnityEngine.Object.Destroy(trail.gameObject, 2f);
        }

        // v2.4.37: the same fan for another arcana (Ember Wings), under its own ID.
        internal static void FireArcsFrom(Player p, Vector2 at, Vector2 dir, bool positive, bool sig, string skillID)
        {
            string keep = arcID; arcID = skillID;
            try { FireArcs(p, at, dir, positive, sig); } finally { arcID = keep; }
        }
        static string arcID = DragonLineID;

        // Her fan: five Fire Arcs from your spot, curving out to one side (alternating), as the boss throws them.
        static void FireArcs(Player p, Vector2 at, Vector2 dir, bool positive, bool sig)
        {
            GameObject prefab = null;
            try { prefab = FireArc.Prefab; } catch (Exception) { }
            if (prefab == null) return;
            float sign = positive ? -0.25f : 0.25f;
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    Projectile proj = Projectile.CreateProjectile(p, prefab, (Vector3)(at + dir * (0.4f * i)), Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg), null);
                    FireArc fa = proj as FireArc;
                    if (fa == null) continue;
                    AttackInfo info = fa.attackBox != null ? fa.attackBox.SetAttackInfo("Player", "ShootFireArc", 1, sig) : null;
                    if (info != null) { info.skillID = arcID; try { Infusion.ApplyToAttack(fa.attackBox); } catch (Exception) { } }
                    fa.positiveApproach = positive;
                    fa.targetVector = dir;
                    if (fa.attackBox != null) fa.attackBox.knockbackOverwriteVector = dir;
                    fa.arcRange = 5f + i * sign;
                    fa.moveSpeed = 12f + (positive ? i : 4 - i) * 2f;
                    // v2.4.12: launched as the player's own Dragon Arc launches it (the boss's "recycle" is its pool's reset).
                    fa.flyTime = 0.75f;
                    fa.moveVector = dir;
                    fa.RefreshFlightTime();
                }
                catch (Exception ex) { Plugin.Log.LogWarning("DRAGON LINE arc: " + ex.Message); return; }
            }
        }

        // v2.4.35: the same trail on any object (the Fire Cyclone), spread over its life.
        internal static Wave FireTrailOn(Transform follow, int count, float rate)
        {
            try
            {
                GameObject prefab = FireWall.Prefab;
                if (prefab == null || follow == null) return null;
                FireWall w = Globals.ChaosInst<FireWall>(prefab, null, (Vector3?)follow.position, null);
                if (w == null) return null;
                w.SetSkillData("Player", "SummonFireWall", 1, false, false);
                w.wavePoolSize = count; w.maxWaveCount = count; w.spawnRate = rate; w.destroyDelay = 0.125f; w.spawnTransform = follow;
                return w;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("FIRE trail: " + ex.Message); return null; }
        }

        // Her trail: the Fire Wall wave following you (yours: the player's Fire Wall stats).
        static Wave FireTrail(Player p, int count)
        {
            try
            {
                GameObject prefab = FireWall.Prefab;
                if (prefab == null) return null;
                FireWall w = Globals.ChaosInst<FireWall>(prefab, null, (Vector3?)p.transform.position, null);
                if (w == null) return null;
                w.SetSkillData("Player", "SummonFireWall", 1, false, false);
                w.wavePoolSize = count;
                w.maxWaveCount = count;
                w.spawnRate = 0.03f;
                w.destroyDelay = 0.125f;
                w.spawnTransform = p.transform;
                return w;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("DRAGON LINE trail: " + ex.Message); return null; }
        }
    }
}
