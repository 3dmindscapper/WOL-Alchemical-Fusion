using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.3.16: the Homunculus, a special mini-boss (MinibossFight.Homunculus, in the giant swap pool). The alchemists'
    // artificial little man, grown from what you carry: a small rival wizard with your equipped arcana (their infusions
    // included), your robe and your relics, taken the moment it appears (EchoRecorder.Snapshot, the Echo's pipeline).
    // At half health it divides: two lesser copies (smaller, Easy) appear and shield it (untouchable, shimmering)
    // until both fall. It drops the mini-boss chest like the other special fights.
    internal static class Homunculus
    {
        internal const string Title = "The Homunculus";
        internal const float Scale = 0.8f, LesserScale = 0.75f;
        internal static readonly Color Colour = new Color(0.85f, 0.95f, 0.8f);

        static readonly string[] GreetLines =
        {
            "Grown in a flask from everything you carry. Shall we see who carries it better?",
            "Little, yes. But I learned every arcana you know.",
            "The alchemists wanted a perfect wizard. They got a copy of you. Let's find out if that's the same thing.",
        };
        static readonly string[] DivideLines =
        {
            "Solve! One flask, two of me.",
            "Divide and multiply. That's alchemy.",
            "You cut me, I split. Simple.",
        };

        internal static string Greet() { return GreetLines[UnityEngine.Random.Range(0, GreetLines.Length)]; }
        internal static string DivideLine() { return DivideLines[UnityEngine.Random.Range(0, DivideLines.Length)]; }

        internal static string Subtitle(RivalMarker mk)
        {
            return "Mini-boss  ·  a small copy of you" + (mk != null && mk.Echo != null ? ": your arcana, robe and relics" : "") + "  ·  it divides at half health";
        }

        static RivalTier TierNow { get { return GameController.tierCount >= 2 || GameController.loopCount >= 1 ? RivalTier.Hard : RivalTier.Medium; } }

        // The game just spawned a Contestant in the giant's place: a rival made from your loadout, before its Start.
        internal static void Prepare(Enemy e)
        {
            EchoRecord record = null;
            try { record = EchoRecorder.Snapshot(); } catch (Exception) { }
            string prefix = record != null ? EchoRival.Prefix(record) : Rivals.StagePrefixOrRandom();
            RivalMarker mk = Rivals.Adopt(e, prefix, TierNow);
            mk.Echo = record;
            mk.NoChest = true; // the room's mini-boss chest instead
            RobeArt.Dress(e, RobeArt.Homunculus); // v2.4.48: grown in a flask
            Plugin.Log.LogInfo("HOMUNCULUS grown from your loadout: " + (record != null ? record.Arcana.Count + " arcana, robe " + record.Outfit : "none (a " + prefix + " rival instead)") + ", " + mk.Tier);
        }

        internal static Enemy Lesser(Vector2 at, RivalMarker parent)
        {
            try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
            Enemy l = Rivals.Spawn(at, parent != null ? parent.Prefix : Rivals.StagePrefixOrRandom(), RivalTier.Easy);
            if (l == null) return null;
            RivalMarker mk = l.GetComponent<RivalMarker>();
            if (mk != null) { mk.Echo = parent != null ? parent.Echo : null; mk.NoChest = true; }
            l.gameObject.AddComponent<BossEventEnemy>();
            RobeArt.Dress(l, RobeArt.Homunculus); // v2.4.48
            ArcanosBridge.Fx("Teletransporte", at);
            return l;
        }

        // v2.3.17 (toned down in v2.4.1): besides the room's mini-boss chest and its gold, the arcana it was growing:
        // infused with another element, 20% of the time a dual.
        internal static System.Collections.IEnumerator Rewards(Vector2 at)
        {
            yield return new WaitForSeconds(1.2f); // after the room's own chest
            if (!Plugin.InfusionEnabled.Value) yield break;
            Vector2 card = at + new Vector2(-2.2f, 0.5f);
            try { card = Entity.GetAvailableNearbyLocation(card, false, false); } catch (Exception) { }
            string raw = ShadeFight.RandomVersion(null, UnityEngine.Random.value < 0.2f);
            string id = ShadeFight.DropVersion(card, raw, null);
            if (id != null) IntroUI.Show("The Homunculus breaks its flask", "The arcana it was growing: " + InfusionUnlocks.Label(raw) + " " + IntroUI.SkillName(id), Colour, null, 3f);
            Plugin.Log.LogInfo("HOMUNCULUS reward: " + (id ?? "none") + " (" + raw + ")");
        }
        // While shielded: its outline shimmers pale green; back to what it was afterwards.
        static readonly Dictionary<Material, Color> outlines = new Dictionary<Material, Color>();

        internal static void Shimmer(Enemy e, bool on)
        {
            if (e == null) return;
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 9f);
            foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>())
            {
                if (sr == null) continue;
                Material m = sr.material;
                if (m == null || !m.HasProperty("_OutlineColor")) continue;
                if (on)
                {
                    if (!outlines.ContainsKey(m)) outlines[m] = m.GetColor("_OutlineColor");
                    m.SetColor("_OutlineColor", Color.Lerp(Colour, Color.white, pulse));
                }
                else
                {
                    Color c;
                    if (outlines.TryGetValue(m, out c)) { m.SetColor("_OutlineColor", c); outlines.Remove(m); }
                }
            }
            if (outlines.Count > 256) outlines.Clear();
        }
    }
}
