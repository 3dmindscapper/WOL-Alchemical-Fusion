using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v1.1.13: a dual-infused arcana's signature deals both of its elements. A hit carries one element (it decides the
    // target's elemental damage modifier and which status is rolled; AttackInfo.subElementType only picks the impact
    // sound), so each landed signature hit keeps FirstShare of its damage in the first element and is followed at once
    // by a hit of the rest in the second element: its own damage modifier and status, no knockback or hit-stun. The
    // total stays the signature's. Regular casts of the arcana keep alternating (Infusion.ApplyToAttack).
    internal static class DualSignature
    {
        internal const float FirstShare = 0.6f;

        struct Pair { public ElementType a, b; public float chance; public int level; }
        static readonly Dictionary<AttackInfo, Pair> marked = new Dictionary<AttackInfo, Pair>();
        static readonly Dictionary<int, float> lastFollowUp = new Dictionary<int, float>();
        static bool inFollowUp;
        static int logged;

        internal static void Mark(AttackInfo info, ElementType a, ElementType b)
        {
            if (info == null) return;
            if (marked.Count > 2048) marked.Clear();
            float chance = Mathf.Max(Mathf.Max(info.burnChance, info.slowChance), Mathf.Max(Mathf.Max(info.poisonChance, info.shockChance), Mathf.Max(info.freezeChance, info.chaosChance)));
            int level = Mathf.Max(1, Mathf.Max(Mathf.Max(info.burnLevel, info.slowLevel), Mathf.Max(info.poisonLevel, info.shockLevel)));
            marked[info] = new Pair { a = a, b = b, chance = Mathf.Max(chance, 0.15f), level = level };
        }

        internal static void Unmark(AttackInfo info) { if (info != null) marked.Remove(info); }

        internal static bool IsMarked(AttackInfo info) { return info != null && marked.ContainsKey(info); }

        internal struct State { public bool active; public int damage; public int health; }

        internal static void Before(Health h, AttackInfo info, ref State st)
        {
            st.active = false;
            if (inFollowUp || h == null || info == null || !marked.ContainsKey(info)) return;
            if (h.GetComponentInParent<Player>() != null) return; // never on the player
            st.active = true;
            st.damage = info.damage;
            st.health = h.CurrentHealthValue;
            info.damage = Mathf.Max(1, Mathf.RoundToInt(info.damage * FirstShare));
        }

        internal static void After(Health h, AttackInfo info, Entity attacker, bool killed, ref State st)
        {
            if (!st.active) return;
            info.damage = st.damage; // the info is reused for every hit of the signature
            if (killed || h == null || h.CurrentHealthValue >= st.health || h.CurrentHealthValue <= 0) return; // dodged / blocked, or already down
            int id = h.GetInstanceID();
            float last;
            if (lastFollowUp.TryGetValue(id, out last) && Time.time - last < 0.08f) return; // a flurry of hits in one frame: one follow-up
            lastFollowUp[id] = Time.time;
            if (lastFollowUp.Count > 512) lastFollowUp.Clear();
            Pair p = marked[info];
            try
            {
                AttackInfo f = new AttackInfo(info);
                f.damage = Mathf.Max(1, st.damage - Mathf.RoundToInt(st.damage * FirstShare));
                f.burnChance = f.slowChance = f.poisonChance = f.shockChance = f.freezeChance = f.chaosChance = 0f;
                if (Infusion.Name(p.b) == "Radiant") f.elementType = p.b;
                else Infusion.SetStatus(f, p.b, p.chance, p.level);
                f.knockbackMultiplier = 0f;
                f.knockbackVector = Vector2.zero;
                f.canHitStun = false;
                f.isCritical = false;
                inFollowUp = true;
                h.TakeDamage(f, attacker, true);
                if (logged++ < 4) Plugin.Log.LogInfo("INFUSION dual signature: " + info.skillID + " " + Infusion.Name(p.a) + " " + info.damage + " -> " + Infusion.Name(p.b) + " follow-up " + f.damage);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION dual signature follow-up failed: " + ex.Message); }
            finally { inFollowUp = false; }
        }
    }

    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class DualSignatureHitPatch
    {
        // Innermost of the damage-changing patches (the Grandmaster's Robe also scales and restores info.damage): our
        // prefix runs last and our postfix first, so each restores the value it saw.
        [HarmonyPriority(Priority.Last)]
        static void Prefix(Health __instance, AttackInfo __0, ref DualSignature.State __state) { DualSignature.Before(__instance, __0, ref __state); }
        [HarmonyPriority(Priority.First)]
        static void Postfix(Health __instance, AttackInfo __0, Entity __1, bool __result, ref DualSignature.State __state) { DualSignature.After(__instance, __0, __1, __result, ref __state); }
    }
}
