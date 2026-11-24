using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.20: Council arcana signatures that change the attack instead of repeating it (a repeat meant a second full
    // wind-up: the "delay" on every signature).
    //   Big:<x>   what the Master spawns is x times bigger (Freiya's greatsword, the Thunder Drum's waves)
    //   Blast     Zeal's fireballs are bigger and each ends in a big explosion
    //   Split     Freiya's water bombs burst into a ring of splashes when they land
    //   MegaBomb  one huge Poison Bomb that drags enemies into its poison, with stone bursts
    //   Volley    Sura's Chaos Wave comes again, twice
    //   Orbs      the Shock Net has twice the orbs (CouncilEcho.Tweak)
    //   Ascend    Sura's monster rises over you (CouncilEcho.Ascend)

    // A signature's spawned object: bigger, its mode remembered; its size is set back when it's put away (pools).
    internal class SigScaled : MonoBehaviour
    {
        public Vector3 Original;
        public Player Owner;
        public string SkillID, Mode;
        bool fired;

        internal bool Fire() { if (fired) return false; fired = true; return true; }

        // v2.4.21: if it goes away without landing (a fireball timing out), its blast or split still happens.
        void OnDisable()
        {
            try
            {
                // v2.4.23: queued for the next frame (creating explosions and hitboxes while an object is being turned
                // off crashed the game), and never while the scene is unloading.
                if (!fired && Owner != null && (Mode == "Blast" || Mode == "Split") && gameObject.scene.isLoaded)
                {
                    fired = true;
                    CouncilSignatures.Later(Owner, Mode, SkillID, transform.position);
                }
            }
            catch (Exception) { }
            transform.localScale = Original;
            Destroy(this);
        }
    }

    internal static class CouncilSignatures
    {
        // v2.4.23: every signature effect runs a frame later, outside the game's physics and deactivation callbacks (2.4.21
        // made them inside those and the game crashed on Fire Barrage's signature).
        internal static void Later(Player owner, string mode, string id, Vector2 at)
        {
            if (owner != null && owner.isActiveAndEnabled) owner.StartCoroutine(LaterRun(owner, mode, id, at));
        }

        static IEnumerator LaterRun(Player owner, string mode, string id, Vector2 at)
        {
            yield return null;
            if (owner == null) yield break;
            if (mode == "Blast") { try { Blast(owner, id, at); } catch (Exception ex) { Plugin.Log.LogWarning("ECHO blast: " + ex.Message); } }
            else if (mode == "Split") owner.StartCoroutine(Split(owner, id, at));
        }

        // Zeal's bigger fireballs: a big explosion where each lands.
        internal static void Blast(Player owner, string id, Vector2 at)
        {
            if (owner == null) return;
            // v2.4.21: a big explosion you can see: the game's explosion at three times its size, a ring of smaller ones.
            Boom(at, 3f);
            float turn = UnityEngine.Random.Range(0f, 180f);
            for (int i = 0; i < 2; i++) Boom(at + ArcanaCaster.Rotate(Vector2.right * 1.6f, turn + i * 180f), 1.4f); // v2.4.23: two, not four (a barrage is many fireballs)
            AlchemicalArcana.Hit(owner, id, at, 3.2f, AlchemicalArcana.Scaled(30), ElementType.Fire, 0.5f, AlchemicalArcana.Fx.Accent);
            try { CameraController.ShakeCamera(0.8f, true); } catch (Exception) { }
        }

        internal static void Boom(Vector2 at, float scale)
        {
            try
            {
                GameObject prefab = Explosion.Prefab;
                if (prefab == null) return;
                Explosion ex = Globals.ChaosInst<Explosion>(prefab, null, (Vector3)at, null);
                if (ex != null) ex.Explode(scale);
            }
            catch (Exception) { }
        }

        // Freiya's water bomb splits: a ring of splashes bursting out from where it lands.
        internal static IEnumerator Split(Player owner, string id, Vector2 at)
        {
            yield return new WaitForSeconds(0.15f);
            const int n = 6;
            float turn = UnityEngine.Random.Range(0f, 60f);
            for (int ring = 0; ring < 2; ring++)
            {
                for (int i = 0; i < n; i++)
                {
                    if (owner == null) yield break;
                    Vector2 spot = at + ArcanaCaster.Rotate(Vector2.right * (2f + 1.6f * ring), turn + i * 360f / n + ring * 30f);
                    AlchemicalArcana.Hit(owner, id, spot, 1.4f, AlchemicalArcana.Scaled(18), ElementType.Water, 0.4f, AlchemicalArcana.Fx.Explosion);
                }
                yield return new WaitForSeconds(0.18f);
            }
        }

        // The huge Poison Bomb: stone bursts, and every enemy near is dragged into the poison while it lasts.
        internal static IEnumerator MegaBomb(Player owner, string id, Vector2 at, float seconds)
        {
            yield return null; // v2.4.23: outside the landing callback
            if (owner == null) yield break;
            AlchemicalFx.Impact(at, ElementType.Earth, 3.2f);
            AlchemicalArcana.Hit(owner, id, at, 3.2f, AlchemicalArcana.Scaled(30), ElementType.Earth, 0.6f, AlchemicalArcana.Fx.None);
            try { CameraController.ShakeCamera(1f, true); } catch (Exception) { }
            float end = Time.time + Mathf.Clamp(seconds, 2f, 6f), nextFx = Time.time + 0.5f;
            while (Time.time < end && owner != null)
            {
                if (GameController.enemies != null)
                    foreach (GameObject go in GameController.enemies.ToArray())
                    {
                        if (go == null || !go.activeInHierarchy) continue;
                        Enemy e = go.GetComponent<Enemy>();
                        if (e == null || e is Boss || e.health == null || e.health.CurrentHealthValue <= 0) continue;
                        Vector2 pos = e.transform.position;
                        float d = Vector2.Distance(pos, at);
                        if (d > 8.5f || d < 0.5f) continue;
                        Vector2 next = Vector2.MoveTowards(pos, at, (3.2f + 3f * (1f - d / 8.5f)) * Time.deltaTime);
                        try { next = Globals.GetLinecastVector(pos, next, ChaosCollisions.layerAllWallAndObst); } catch (Exception) { }
                        e.transform.position = new Vector3(next.x, next.y, e.transform.position.z);
                    }
                if (Time.time >= nextFx)
                {
                    nextFx = Time.time + 0.6f;
                    AlchemicalFx.Impact(at + UnityEngine.Random.insideUnitCircle * 2.2f, ElementType.Earth, 1.4f);
                }
                yield return null;
            }
        }

        // Sura's Chaos Wave volley: the waves of a cast, recorded, then cast again twice.
        internal static readonly Dictionary<object, List<Vector2>> waves = new Dictionary<object, List<Vector2>>();
        internal static bool replaying;
        static MethodInfo createWave;

        internal static IEnumerator Volley(object state, List<Vector2> dirs)
        {
            if (createWave == null) createWave = AccessTools.Method(AccessTools.TypeByName("FinalBoss+FinalBossChaosWaveState"), "CreateChaosWave");
            if (createWave == null) yield break;
            for (int i = 0; i < 2; i++)
            {
                yield return new WaitForSeconds(0.4f);
                FriendlyCouncil owner = FriendlyOfState(state);
                if (owner == null) yield break; // she's gone: no waves without an owner (they'd be hostile)
                replaying = true;
                CouncilEcho.SwapIn(owner); // v2.4.22: the replayed waves are recognised as Sura's
                float turn = i == 0 ? 22f : -22f; // v2.4.21: each wave fanned out from the last
                try { foreach (Vector2 d in dirs) createWave.Invoke(state, new object[] { (Vector2)ArcanaCaster.Rotate(d, turn) }); }
                catch (Exception ex) { Plugin.Log.LogWarning("ECHO Chaos Wave volley: " + ex.Message); i = 2; }
                finally { replaying = false; CouncilEcho.SwapOut(); }
                try { CameraController.ShakeCamera(0.5f, true); } catch (Exception) { }
            }
        }

        internal static FriendlyCouncil FriendlyOfState(object state)
        {
            try
            {
                Component parent = Traverse.Create(state).Field("parent").GetValue() as Component;
                return parent != null ? parent.GetComponent<FriendlyCouncil>() : null;
            }
            catch (Exception) { return null; }
        }
    }

    [HarmonyPatch(typeof(Fireball), "PlayImpact")]
    static class CouncilSigBlastPatch
    {
        static void Postfix(Fireball __instance)
        {
            try
            {
                SigScaled s = __instance != null ? __instance.GetComponent<SigScaled>() : null;
                if (s != null && s.Mode == "Blast" && s.Fire()) CouncilSignatures.Later(s.Owner, "Blast", s.SkillID, __instance.transform.position);
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(WaterBomb), "OnLanding")]
    static class CouncilSigSplitPatch
    {
        static void Postfix(WaterBomb __instance)
        {
            try
            {
                SigScaled s = __instance != null ? __instance.GetComponent<SigScaled>() : null;
                if (s != null && s.Mode == "Split" && s.Owner != null && s.Fire()) CouncilSignatures.Later(s.Owner, "Split", s.SkillID, __instance.transform.position);
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(PoisonBomb), "OnLanding")]
    static class CouncilSigMegaBombPatch
    {
        static void Postfix(PoisonBomb __instance)
        {
            try
            {
                SigScaled s = __instance != null ? __instance.GetComponent<SigScaled>() : null;
                if (s == null || s.Mode != "MegaBomb" || s.Owner == null || !s.Fire()) return;
                float secs = 4f;
                try { secs = Traverse.Create(__instance).Field("poisonDuration").GetValue<float>(); } catch (Exception) { }
                s.Owner.StartCoroutine(CouncilSignatures.MegaBomb(s.Owner, s.SkillID, __instance.transform.position, secs));
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch]
    static class CouncilSigWaveRecordPatch
    {
        static MethodBase TargetMethod() { return AccessTools.Method(AccessTools.TypeByName("FinalBoss+FinalBossChaosWaveState"), "CreateChaosWave"); }
        static void Postfix(object __instance, Vector2 __0)
        {
            if (CouncilSignatures.replaying || !CouncilEcho.AnyActive) return;
            FriendlyCouncil fc = CouncilSignatures.FriendlyOfState(__instance);
            if (fc == null || fc.Mode != "Volley") return;
            List<Vector2> l;
            if (!CouncilSignatures.waves.TryGetValue(__instance, out l)) CouncilSignatures.waves[__instance] = l = new List<Vector2>();
            l.Add(__0);
        }
    }

    [HarmonyPatch]
    static class CouncilSigWaveVolleyPatch
    {
        static MethodBase TargetMethod() { return AccessTools.Method(AccessTools.TypeByName("FinalBoss+FinalBossChaosWaveState"), "ExecuteSkill"); }
        static void Postfix(object __instance)
        {
            List<Vector2> l;
            if (!CouncilSignatures.waves.TryGetValue(__instance, out l) || l.Count == 0) return;
            CouncilSignatures.waves.Remove(__instance);
            FriendlyCouncil fc = CouncilSignatures.FriendlyOfState(__instance);
            if (fc != null && fc.Owner != null) fc.Owner.StartCoroutine(CouncilSignatures.Volley(__instance, new List<Vector2>(l)));
        }
    }
}
