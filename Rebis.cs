using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.3.16: the Rebis, a rival-portal encounter (RivalMode.Rebis, Medium / Hard portals). In alchemy the Rebis is
    // the "double thing", Sol and Luna joined. Here: two rival wizards of opposite elements, Sol and Luna, bound by a
    // tether drawn between them in both elements' colours.
    //   - The bond: damage to one heals the other (60% of it), unless the other was also hit in the last 2.5s. The
    //     tether burns bright while the bond holds and fades while both are wounded: hit them together.
    //   - Torn apart: when one falls, the other fights on enraged (faster, casting faster, bigger).
    //   - Reward: a gold chest, and half the time a dual-version arcana of the pair's elements.
    internal static class Rebis
    {
        internal const float HealShare = 0.6f, Window = 2.5f;
        internal static readonly Color Colour = new Color(1f, 0.78f, 0.62f);

        // Opposite elements: Fire and Water, Earth and Wind, Thunder and Chaos.
        internal static string Opposite(string prefix)
        {
            switch (prefix)
            {
                case "Flame": return "Frost";
                case "Frost": return "Flame";
                case "Earth": return "Wind";
                case "Wind": return "Earth";
                case "Thunder": return "Chaos";
                case "Chaos": return "Thunder";
                case "Radiant": return "Chaos";
            }
            return ElementalGiants.Prefixes[UnityEngine.Random.Range(0, ElementalGiants.Prefixes.Length)];
        }

        internal static ElementType? ElementOf(string prefix)
        {
            switch (prefix)
            {
                case "Flame": return ElementType.Fire;
                case "Frost": return ElementType.Water;
                case "Earth": return ElementType.Earth;
                case "Wind": return ElementType.Air;
                case "Thunder": return ElementType.Lightning;
                case "Chaos": return ElementType.Chaos;
            }
            return null;
        }

        internal static string SolName(string prefix) { return "Sol, the Rebis' " + ElementalGiants.ElementColorName(prefix); }
        internal static string LunaName(string prefix) { return "Luna, the Rebis' " + ElementalGiants.ElementColorName(prefix); }

        static readonly string[] GreetLines =
        {
            "Two bodies, one will. Strike one of us and the other drinks it.",
            "Sol and Luna, joined in the Work. You'll have to break us together.",
            "Solve et coagula. You can't dissolve what's bound twice.",
        };
        static readonly string[] TornLines =
        {
            "You... separated us. I'll finish this for both of us!",
            "Half of me is gone. The other half is furious.",
            "The bond is broken. Now nothing holds me back.",
        };
        internal static string Greet() { return GreetLines[UnityEngine.Random.Range(0, GreetLines.Length)]; }
        internal static string Torn() { return TornLines[UnityEngine.Random.Range(0, TornLines.Length)]; }

        internal static void Bind(Enemy a, Enemy b)
        {
            if (a == null || b == null) return;
            RebisBond ba = a.gameObject.AddComponent<RebisBond>(), bb = b.gameObject.AddComponent<RebisBond>();
            ba.Self = a; ba.Partner = b; ba.Other = bb;
            bb.Self = b; bb.Partner = a; bb.Other = ba;
            ba.DrawsTether = true; // one tether between them, drawn by Sol
            Plugin.Log.LogInfo("REBIS bound: " + a.name + " <-> " + b.name);
        }

        // The survivor of a torn Rebis.
        internal static void Enrage(Enemy e, string title)
        {
            if (e == null || e.health == null || e.health.CurrentHealthValue <= 0) return;
            try { e.movement.moveSpeedStat.AddMod(new NumVarStatMod("HB_RebisRage", 1.25f, 10, VarStatModType.Multiplicative, false)); } catch (Exception) { }
            RivalMarker mk = e.GetComponent<RivalMarker>();
            if (mk != null) mk.GapMultiplier *= 0.7f;
            e.transform.localScale = e.transform.localScale * 1.12f;
            try { CameraController.ShakeCamera(1.5f, true); } catch (Exception) { }
            HitFlair.Spawn(e.transform.position, e.element, null);
            IntroUI.Show("The Rebis is torn apart", title + " fights on, enraged", Colour, null, 2.5f);
            RivalSpeech.Say(title, Torn(), ElementalGiants.ElementColor(mk != null ? mk.Prefix : "Flame"), 3f);
            Plugin.Log.LogInfo("REBIS torn: " + title + " enraged");
        }

        static bool Alive(Enemy e) { return e != null && e.health != null && e.health.CurrentHealthValue > 0; }

        // A Rebis half lost health: its partner drinks it, unless the partner was wounded too, just now.
        internal static void Wounded(RebisBond bond, int dealt)
        {
            if (bond == null || dealt <= 0) return;
            float now = Time.time;
            bond.LastHit = now;
            RebisBond other = bond.Other;
            if (other == null || !Alive(bond.Partner) || now - other.LastHit <= Window) return;
            int heal = Mathf.Max(1, Mathf.RoundToInt(dealt * HealShare));
            try { bond.Partner.health.RestoreHealth(heal, false, false, false, false); } catch (Exception) { return; }
            if (now >= other.NextFlair)
            {
                other.NextFlair = now + 0.35f;
                HitFlair.Spawn(bond.Partner.transform.position + new Vector3(0f, 0.6f, 0f), bond.Partner.element, null);
            }
            other.Pulse = 1f;
        }
    }

    internal class RebisBond : MonoBehaviour
    {
        public Enemy Self, Partner;
        public RebisBond Other;
        public bool DrawsTether;
        public float LastHit = -100f, NextFlair, Pulse;
        LineRenderer line;

        void Start()
        {
            if (!DrawsTether) return;
            try
            {
                GameObject go = new GameObject("HybridBosses_RebisTether");
                go.transform.SetParent(transform, false);
                line = go.AddComponent<LineRenderer>();
                line.material = new Material(Shader.Find("Sprites/Default"));
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.numCapVertices = 4;
                SpriteRenderer sr = Self != null ? Self.GetComponentInChildren<SpriteRenderer>() : null;
                if (sr != null) { line.sortingLayerID = sr.sortingLayerID; line.sortingOrder = sr.sortingOrder - 1; }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("REBIS tether failed: " + ex.Message); line = null; }
        }

        void LateUpdate()
        {
            Pulse = Mathf.MoveTowards(Pulse, 0f, Time.deltaTime * 2.5f);
            if (line == null) return;
            bool alive = Self != null && Partner != null && Self.health != null && Partner.health != null && Self.health.CurrentHealthValue > 0 && Partner.health.CurrentHealthValue > 0;
            line.enabled = alive;
            if (!alive) return;
            Vector3 up = new Vector3(0f, 0.7f, 0f);
            line.SetPosition(0, Self.transform.position + up);
            line.SetPosition(1, Partner.transform.position + up);
            // Bright while the bond heals; faded while both were hit within the window (the opening).
            float now = Time.time;
            bool open = Other != null && now - LastHit <= Rebis.Window && now - Other.LastHit <= Rebis.Window;
            float flicker = 0.85f + 0.15f * Mathf.Sin(now * 13f);
            float a = (open ? 0.25f : 0.85f) * flicker;
            float glow = Mathf.Max(Pulse, Other != null ? Other.Pulse : 0f);
            Color ca = ElementalGiants.ElementColor(Prefix(Self)), cb = ElementalGiants.ElementColor(Prefix(Partner));
            ca = Color.Lerp(ca, Color.white, glow * 0.6f); cb = Color.Lerp(cb, Color.white, glow * 0.6f);
            ca.a = a; cb.a = a;
            line.startColor = ca; line.endColor = cb;
            float w = (open ? 0.06f : 0.14f) + 0.05f * Mathf.Sin(now * 7f) + 0.1f * glow;
            line.startWidth = w; line.endWidth = w;
        }

        static string Prefix(Enemy e) { RivalMarker mk = e != null ? e.GetComponent<RivalMarker>() : null; return mk != null && mk.Prefix != null ? mk.Prefix : "Flame"; }
    }

    // Health lost by a Rebis half goes to the bond (after every other damage patch has settled the hit).
    [HarmonyPatch(typeof(Health), "TakeDamage")]
    static class RebisDamagePatch
    {
        static void Prefix(Health __instance, ref int __state)
        {
            __state = -1;
            try { if (__instance != null && __instance.GetComponentInParent<RebisBond>() != null) __state = __instance.CurrentHealthValue; } catch (Exception) { }
        }

        [HarmonyPriority(Priority.Last)]
        static void Postfix(Health __instance, int __state)
        {
            if (__state < 0 || __instance == null) return;
            try
            {
                int dealt = __state - __instance.CurrentHealthValue;
                if (dealt > 0) Rebis.Wounded(__instance.GetComponentInParent<RebisBond>(), dealt);
            }
            catch (Exception) { }
        }
    }
}
