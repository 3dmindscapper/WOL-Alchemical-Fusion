using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v1.1.0: the White Mantle as a real robe in the game's wardrobe, through LegendAPI's outfit module (the way other
    // mods add robes; LegendAPI handles the wardrobe, the shop and the save data). It unlocks with the first White
    // Alchemist win; wearing it is what turns the mantle on (white look, white aura, infused arcana +15% damage and
    // 15% faster cooldowns).
    // LegendAPI is optional: without it (or if registering fails) the mantle is worn from the modifiers menu instead.
    // Everything touching LegendAPI's types sits in RegisterWithLegendApi, which only runs when LegendAPI is loaded,
    // so its types are never needed otherwise.
    internal static class MantleRobe
    {
        internal const string LegendApiGuid = "xyz.yekoc.wizardoflegend.LegendAPI";
        internal const string OutfitID = "AlchemicalWhiteMantle";

        internal static bool Registered { get; private set; }
        internal static bool Wearing { get; private set; } // set by the robe's equip callback

        internal static bool LegendApiPresent
        {
            get { try { return BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(LegendApiGuid); } catch (Exception) { return false; } }
        }

        // Plugin startup (it only builds data: no patches, no game assets).
        internal static void TryRegister()
        {
            if (!LegendApiPresent) { Plugin.Log.LogInfo("MANTLE: LegendAPI not installed, the White Mantle is worn from the modifiers menu"); return; }
            try { RegisterWithLegendApi(); Registered = true; Plugin.Log.LogInfo("MANTLE registered as a wardrobe robe (" + OutfitID + ")"); }
            catch (Exception ex) { Plugin.Log.LogWarning("MANTLE: robe registration failed, falling back to the modifiers menu: " + ex.Message); }
        }

        static void RegisterWithLegendApi()
        {
            List<OutfitModStat> mods = new List<OutfitModStat>
            {
                new OutfitModStat(LegendAPI.Outfits.CustomModType, 0f, 0f, 0f, false),
            };
            Outfit robe = new Outfit(OutfitID, 0, mods, false, false);
            LegendAPI.OutfitInfo info = new LegendAPI.OutfitInfo
            {
                outfit = robe,
                name = "White Mantle",
                unlockCondition = () => WhiteMantle.Unlocked,
                customMod = (player, on, outfitChange, stat) =>
                {
                    Wearing = on;
                    Plugin.Log.LogInfo("MANTLE robe " + (on ? "worn" : "taken off"));
                },
                customDesc = (showNumbers, stat) => RobeText.Lines(showNumbers,
                    RobeText.Up("Infused and Pure Damage", WhiteMantle.DamageBonus),
                    RobeText.Down("Infused and Pure Cooldowns", WhiteMantle.CooldownFactor)),
            };
            LegendAPI.Outfits.Register(info);
        }
    }

    // v2.4.50: the mod's robes describe what they boost the way the game's own robes do: a line per stat,
    // "- Increases Damage", with " ( +10% )" in the game's teal where it shows numbers (the pause menu; the wardrobe
    // and the shop ask without). They showed only flavour text in the wardrobe before.
    internal static class RobeText
    {
        internal struct Line { public bool Up; public string Stat, Value; }

        static string Word(string key, string fallback)
        {
            try { string s = TextManager.GetUIText(key); if (!string.IsNullOrEmpty(s) && s != key && !s.StartsWith("[")) return s.EndsWith(" ") ? s : s + " "; } catch (Exception) { }
            return fallback;
        }

        static string Pct(float factor) { return Mathf.RoundToInt(Mathf.Abs(factor - 1f) * 100f) + "%"; }

        internal static Line Up(string stat, float factor) { return new Line { Up = true, Stat = stat, Value = "+" + Pct(factor) }; }
        internal static Line Down(string stat, float factor) { return new Line { Up = false, Stat = stat, Value = "-" + Pct(factor) }; }
        internal static Line UpBy(string stat, string value) { return new Line { Up = true, Stat = stat, Value = value }; }

        internal static string Lines(bool showNumbers, params Line[] lines)
        {
            List<string> l = new List<string>();
            foreach (Line x in lines)
            {
                string s = Word(x.Up ? "wardrobeUI-increaseStat" : "wardrobeUI-decreaseStat", x.Up ? "- Increases " : "- Decreases ") + x.Stat;
                if (showNumbers && !string.IsNullOrEmpty(x.Value)) s += " <color=#009999>( </color><color=#00dddd>" + x.Value + "</color><color=#009999> )</color>";
                l.Add(s);
            }
            return string.Join("\n", l.ToArray());
        }
    }
}
