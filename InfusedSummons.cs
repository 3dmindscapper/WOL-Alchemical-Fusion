using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.3.15: two effects of infused / Pure arcana the recolour still missed.
    //   - Bodies an arcana summons (Phantom Brigade's knights: a PhantomKnight entity drawn with the enemy palette
    //     shader). The attack recolour never touches entities, so they stayed purple. Each knight is instantiated per
    //     cast, so its own palette is recoloured once, for good.
    //   - ChaosBurst, the dark puff many Chaos arcana spawn (the knights' arrival, Chaos dashes, Chaos weapons): the
    //     game instantiates it directly, not from the effect pool. Near an infused cast, the prefab's particles take
    //     the element just for the copy being made, then go back.
    internal static class InfusedSummons
    {
        // The look of an arcana's current version: Pure / Rubedo, a dual "A+B", a single element; null if plain.
        internal static string LookKey(string skillID)
        {
            if (string.IsNullOrEmpty(skillID) || !Infusion.Any) return null;
            if (Infusion.IsPure(skillID)) return PhilosophersRobe.Worn ? "Rubedo" : "Pure";
            ElementType a, b;
            if (!Infusion.TryGet(skillID, out a)) return null;
            string ka = Infusion.RampKey(a);
            if (ka == null) return null;
            if (Infusion.TryGetSecond(skillID, out b))
            {
                string kb = Infusion.RampKey(b);
                if (kb != null && kb != ka && ElementRamps.Has(ka + "+" + kb)) return ka + "+" + kb;
            }
            return ka;
        }

        static int logged;

        internal static void Summoned(Entity e, string skillID)
        {
            string key = LookKey(skillID);
            if (e == null || key == null) return;
            int parts = RecolorEngine.RecolorBody(e, key, false);
            if (logged++ < 6) Plugin.Log.LogInfo("INFUSION summon " + e.GetType().Name + " (" + skillID + ") -> " + key + ", " + parts + " part(s)");
        }
    }

    [HarmonyPatch(typeof(PhantomKnight), "Start")]
    static class InfusedPhantomKnightPatch
    {
        static void Postfix(PhantomKnight __instance)
        {
            try { if (__instance != null && __instance.skillCategory == "Player") InfusedSummons.Summoned(__instance, __instance.skillID); }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION summon recolour failed: " + ex.Message); }
        }
    }

    // Both ChaosBurst.Spawn overloads instantiate ChaosBurst.Prefab at the spot.
    [HarmonyPatch]
    static class InfusedChaosBurstPatch
    {
        static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            foreach (System.Reflection.MethodInfo m in typeof(ChaosBurst).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static))
                if (m.Name == "Spawn") yield return m;
        }

        struct Saved { public ParticleSystem ps; public ParticleSystem.MinMaxGradient start; }
        static bool logged;

        static void Prefix(Vector2 __0, out List<Saved> __state)
        {
            __state = null;
            try
            {
                if (InfusionAccents.Playing) return;
                string key = InfusedFx.KeyNear(__0);
                if (key == null) return;
                GameObject prefab = ChaosBurst.Prefab;
                if (prefab == null) return;
                __state = new List<Saved>();
                foreach (ParticleSystem ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (ps == null) continue;
                    ParticleSystem.MainModule main = ps.main;
                    __state.Add(new Saved { ps = ps, start = main.startColor });
                    main.startColor = RecolorEngine.Map(main.startColor, key);
                }
                InfusedFx.Retexture(prefab.transform, key);
                if (!logged) { logged = true; Plugin.Log.LogInfo("INFUSION chaos burst -> " + key + " (" + __state.Count + " particle system(s))"); }
            }
            catch (Exception) { }
        }

        static void Postfix(List<Saved> __state)
        {
            if (__state == null) return;
            try
            {
                foreach (Saved s in __state) if (s.ps != null) { ParticleSystem.MainModule main = s.ps.main; main.startColor = s.start; }
                GameObject prefab = ChaosBurst.Prefab;
                if (prefab != null) InfusedFx.Retexture(prefab.transform, null);
            }
            catch (Exception) { }
        }
    }

    // v2.4.2: a projectile that recalculates its damage swaps in a fresh attack info (Falconry's signature falcon does
    // it right after setup), and the recolour, bound to the old info, dropped itself: the signature was never coloured
    // (nor infused). The fresh info goes through the infusion again (once per info, so nothing stacks).
    [HarmonyPatch]
    static class InfusedProjectileRecalcPatch
    {
        static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            foreach (Type t in new[] { typeof(Projectile), typeof(WindFalcon) })
            {
                System.Reflection.MethodInfo m = QuietLog.Declared(t, "UpdateCalculatedDamage");
                if (m != null) yield return m;
            }
        }

        static void Postfix(Projectile __instance)
        {
            try
            {
                Attack a = __instance != null ? __instance.attackBox : null;
                if (a == null || a.atkInfo == null || !(a.atkInfo.entity is Player)) return;
                if (!Infusion.Any || Infusion.Drained) return;
                Infusion.ApplyToAttack(a);
            }
            catch (Exception) { }
        }
    }
}