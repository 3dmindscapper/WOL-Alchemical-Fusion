using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.3.10: our robes straight into the wardrobe. LegendAPI's unlockCondition only puts a robe up for sale at the
    // Hub's robe merchant (OutfitMerchantNpc); the wardrobe (WardrobeUI) lists only outfits whose Outfit.unlocked is
    // set. So before the wardrobe loads, every mod robe whose condition is met is marked unlocked.
    //   - A real unlock (outside test mode) stays: the game saves it with its other robes (GameData.PushOutfitData).
    //   - A test unlock (Alt+R / test mode) is in memory only: the save writes it back as locked, and turning Alt+R
    //     off locks it again.
    internal static class RobeWardrobe
    {
        static readonly HashSet<string> testOnly = new HashSet<string>();
        static bool logged;

        static IEnumerable<KeyValuePair<string, bool>> Robes()
        {
            yield return new KeyValuePair<string, bool>(MantleRobe.OutfitID, WhiteMantle.Unlocked);
            foreach (PrimordialRobe r in PrimordialRobes.All) yield return new KeyValuePair<string, bool>(r.OutfitID, r.Unlocked);
            yield return new KeyValuePair<string, bool>(GrandmasterRobe.OutfitID, GrandmasterRobe.Unlocked);
            yield return new KeyValuePair<string, bool>(PhilosophersRobe.OutfitID, PhilosophersRobe.Unlocked);
        }

        internal static void Sync()
        {
            IDictionary dict;
            try { dict = Outfit.OutfitDict; } catch (Exception) { return; }
            if (dict == null) return;
            int opened = 0, closed = 0;
            foreach (KeyValuePair<string, bool> kv in Robes())
            {
                Outfit o = dict.Contains(kv.Key) ? dict[kv.Key] as Outfit : null;
                if (o == null) continue;
                if (kv.Value && !o.unlocked)
                {
                    o.unlocked = true; opened++;
                    if (Plugin.TestMode || TestKeys.AllRobes) testOnly.Add(kv.Key);
                }
                else if (!kv.Value && o.unlocked && testOnly.Remove(kv.Key)) { o.unlocked = false; closed++; }
            }
            if (opened + closed > 0 || !logged)
            {
                logged = true;
                Plugin.Log.LogInfo("ROBES wardrobe: " + opened + " unlocked, " + closed + " locked again (" + testOnly.Count + " test-only, not saved)");
            }
        }

        // ---------- v2.3.11: robe colours ----------
        // Every mod robe was registered on colour row 0 (the default red robe), so the wardrobe icons and preview were
        // all red. Once the player's wizard palette can be read, each robe takes the vanilla robe row whose robe colour
        // is closest to its own (element colour, white, gold, crimson), one row per robe where possible.
        static bool coloured;

        static IEnumerable<KeyValuePair<string, Color>> Targets()
        {
            yield return new KeyValuePair<string, Color>(MantleRobe.OutfitID, new Color(0.95f, 0.95f, 1f));
            foreach (PrimordialRobe r in PrimordialRobes.All)
            {
                Color c = new Color(0.8f, 0.55f, 1f); // Prism: a pale violet
                string key = r.Prefix == "Prism" ? null : ArchonLook.RampForPrefix(r.Prefix);
                if (key != null && ElementRamps.Has(key)) c = ElementRamps.Mid(key);
                yield return new KeyValuePair<string, Color>(r.OutfitID, c);
            }
            yield return new KeyValuePair<string, Color>(GrandmasterRobe.OutfitID, new Color(1f, 0.78f, 0.25f));
            yield return new KeyValuePair<string, Color>(PhilosophersRobe.OutfitID, ElementRamps.Has("Rubedo") ? ElementRamps.Mid("Rubedo") : new Color(0.75f, 0.1f, 0.12f));
        }

        internal static void AssignColours(Player p)
        {
            if (coloured) return;
            if (p == null) p = Elites.Player0;
            Material pm = p != null && p.spriteRenderer != null ? p.spriteRenderer.sharedMaterial : null;
            if (pm == null || !pm.HasProperty("_Palette") || !pm.HasProperty("_PaletteCount")) return;
            Texture pal = pm.GetTexture("_Palette");
            IDictionary dict = Outfit.OutfitDict;
            if (pal == null || dict == null) return;
            coloured = true;
            int count = Mathf.Max(1, Mathf.RoundToInt(pm.GetFloat("_PaletteCount")));
            int pw, ph;
            Color32[] px = IntroUI.ReadAll(pal, out pw, out ph);
            if (px == null) return;
            Func<int, int, Color> at = (row, col) => px[Mathf.Clamp(Mathf.FloorToInt((row + 0.5f) * ph / count), 0, ph - 1) * pw + col];

            // The robe's columns: the ones that are red on the default robe (row 0).
            List<int> cols = new List<int>();
            for (int x = 0; x < pw; x++) { Color c = at(0, x); if (c.r > c.g + 0.15f && c.r > c.b + 0.15f) cols.Add(x); }
            if (cols.Count == 0) { Plugin.Log.LogWarning("ROBES colours: no robe columns found in the wizard palette"); return; }

            // Candidate rows: the ones vanilla robes use.
            HashSet<string> ours = new HashSet<string>();
            foreach (KeyValuePair<string, Color> kv in Targets()) ours.Add(kv.Key);
            List<int> rows = new List<int>();
            foreach (DictionaryEntry de in dict)
            {
                Outfit o = de.Value as Outfit;
                if (o == null || ours.Contains(o.outfitID)) continue;
                if (o.outfitColorIndex >= 0 && o.outfitColorIndex < count && !rows.Contains(o.outfitColorIndex)) rows.Add(o.outfitColorIndex);
            }
            if (rows.Count == 0) for (int r = 0; r < count; r++) rows.Add(r);
            Dictionary<int, Color> robe = new Dictionary<int, Color>();
            foreach (int r in rows)
            {
                Color sum = Color.black;
                foreach (int x in cols) sum += at(r, x);
                robe[r] = sum / cols.Count;
            }

            HashSet<int> used = new HashSet<int>();
            List<string> report = new List<string>();
            foreach (KeyValuePair<string, Color> kv in Targets())
            {
                Outfit o = dict.Contains(kv.Key) ? dict[kv.Key] as Outfit : null;
                if (o == null) continue;
                int best = -1; float bestD = float.MaxValue;
                foreach (int r in rows)
                {
                    float d = Distance(robe[r], kv.Value) + (used.Contains(r) ? 0.25f : 0f) + (r == 0 ? 0.15f : 0f);
                    if (d < bestD) { bestD = d; best = r; }
                }
                if (best < 0) continue;
                used.Add(best);
                o.outfitColorIndex = best;
                report.Add(kv.Key.Replace("Alchemical", "") + "=" + best);
            }
            Plugin.Log.LogInfo("ROBES colours (" + rows.Count + " vanilla rows, " + cols.Count + " robe columns): " + string.Join(", ", report.ToArray()));
        }

        // Hue matters most for coloured targets; brightness for white / dark ones.
        static float Distance(Color a, Color b)
        {
            float ha, sa, va, hb, sb, vb;
            Color.RGBToHSV(a, out ha, out sa, out va);
            Color.RGBToHSV(b, out hb, out sb, out vb);
            float dh = Mathf.Abs(ha - hb); dh = Mathf.Min(dh, 1f - dh) * 2f; // 0..1
            float sat = Mathf.Min(sa, sb);
            return dh * sat * 2f + Mathf.Abs(sa - sb) * 0.8f + Mathf.Abs(va - vb) * 0.6f;
        }

        // The save never keeps a test unlock.
        internal static void Unsave(GameData data)
        {
            if (testOnly.Count == 0 || data == null) return;
            IDictionary d = Traverse.Create(data).Field("outfitDataDictionary").GetValue() as IDictionary;
            if (d == null) return;
            foreach (string id in testOnly) if (d.Contains(id)) d[id] = false;
        }
    }

    [HarmonyPatch(typeof(WardrobeUI), "LoadOutfits")]
    static class RobeWardrobeLoadPatch
    {
        static void Prefix()
        {
            try { RobeWardrobe.AssignColours(null); } catch (Exception ex) { Plugin.Log.LogWarning("ROBES colours failed: " + ex.Message); }
            try { RobeWardrobe.Sync(); } catch (Exception ex) { Plugin.Log.LogWarning("ROBES wardrobe sync failed: " + ex.Message); }
        }
    }

    // A robe worn from the start of the session takes its colour before the player is drawn in it.
    [HarmonyPatch(typeof(Player), "EquipOutfit")]
    static class RobeColourEquipPatch
    {
        static void Prefix(Player __instance) { try { RobeWardrobe.AssignColours(__instance); } catch (Exception) { } }
    }

    [HarmonyPatch(typeof(WardrobeUI), "UpdateOutfits")]
    static class RobeWardrobeUpdatePatch
    {
        static void Prefix() { try { RobeWardrobe.Sync(); } catch (Exception) { } }
    }

    [HarmonyPatch(typeof(GameData), "PushOutfitData")]
    static class RobeWardrobeSavePatch
    {
        static void Postfix(GameData __instance) { try { RobeWardrobe.Unsave(__instance); } catch (Exception) { } }
    }
}
