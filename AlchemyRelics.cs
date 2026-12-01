using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.3: relics built around infusion, unlocked by the Pact (PactModifiers: playing with modifiers raises your
    // best Pact level, each relic unlocks at a level). Registered through LegendAPI like the Philosopher's Stone; each
    // icon is a vanilla relic's, recoloured, unless BepInEx/plugins/<this mod>/icons/<RelicID>.png exists (IconOverride).
    //   Catalyst          infusion bonus +10% -> +20%
    //   Mercury Vial      every third cast of a dual arcana carries both elements' status
    //   Retort            sacrificing an arcana at Tomix refunds 40% of the gold
    //   Salt of Saturn    Tomix costs 40% less, but each infusion costs 8% of your max health
    //   Sal Ammoniac      a Pure arcana's attunements count double
    internal sealed class AlchemyRelicDef
    {
        public string ID, Name, Desc, Ramp;
        public string[] IconWords;
        public int PactLevel; // best Pact level that unlocks it
        public Func<bool> Unlock; // v2.4.56: unlocked by this instead of the Pact (the gilded relics)
        public bool Alchemy;      // v2.4.56: hidden until the Alchemist falls
        public bool Necro;        // v2.4.59: hidden until the Necromancer falls
    }

    internal static class AlchemyRelics
    {
        internal static readonly AlchemyRelicDef[] All =
        {
            new AlchemyRelicDef { ID = "AlchemicalCatalyst", Name = "Catalyst", Desc = "Infused arcana deal +20% damage instead of +10%.", Ramp = "Fire", IconWords = new[] { "flask", "potion", "vial", "bottle" }, PactLevel = 3 },
            new AlchemyRelicDef { ID = "AlchemicalMercuryVial", Name = "Mercury Vial", Desc = "Every third cast of a dual arcana carries both elements' status.", Ramp = "Pure", IconWords = new[] { "vial", "bottle", "drop", "tear" }, PactLevel = 6 },
            new AlchemyRelicDef { ID = "AlchemicalRetort", Name = "Retort", Desc = "Sacrificing an arcana at Tomix refunds 40% of the gold.", Ramp = "Earth", IconWords = new[] { "pot", "cauldron", "jar", "urn", "bowl" }, PactLevel = 9 },
            new AlchemyRelicDef { ID = "AlchemicalSaltOfSaturn", Name = "Salt of Saturn", Desc = "Infusing at Tomix costs 40% less gold, but each infusion costs 8% of your max health.", Ramp = "Chaos", IconWords = new[] { "salt", "sand", "dust", "ash", "bag" }, PactLevel = 12 },
            new AlchemyRelicDef { ID = "AlchemicalSalAmmoniac", Name = "Sal Ammoniac", Desc = "Each element a Pure arcana absorbs at Tomix counts twice.", Ramp = "Water", IconWords = new[] { "crystal", "gem", "shard", "prism" }, PactLevel = 15 },
            // v2.4.56: the gilded relics (Aurification), hidden until the Alchemist falls
            new AlchemyRelicDef { ID = "AlchemicalGoldLeaf", Name = "Gold Leaf", Desc = "Enemies turn silver after 2 gold-arcana hits and gold after 5 (instead of 3 and 6).", Ramp = "Radiant", IconWords = new[] { "leaf", "feather", "page", "scroll" }, Alchemy = true, Unlock = () => Progress.GetInt("aurum.golds") >= 25 },
            new AlchemyRelicDef { ID = "AlchemicalElectrumCoil", Name = "Electrum Coil", Desc = "Each shatter arcs to the nearest gold enemy within reach and shatters it too.", Ramp = "Thunder", IconWords = new[] { "coil", "spring", "wire", "battery", "bolt" }, Alchemy = true, Unlock = () => Progress.GetInt("aurum.shatters") >= 60 },
            new AlchemyRelicDef { ID = "AlchemicalTouchstone", Name = "Touchstone", Desc = "Silver and gold enemies take 10% more of your damage.", Ramp = "Radiant", IconWords = new[] { "stone", "rock", "ore", "gem" }, Alchemy = true, Unlock = () => Progress.GetInt("aurum.gilds") >= 6 },
            // v2.4.59: necromancy's relics, hidden until the Necromancer falls
            new AlchemyRelicDef { ID = "AlchemicalGraveDust", Name = "Grave Dust", Desc = "Enemies are Doomed at 2 stacks instead of 3.", Ramp = "Chaos", IconWords = new[] { "dust", "ash", "sand", "bag", "pouch" }, Alchemy = true, Necro = true, Unlock = () => Progress.GetInt("necro.doomkills") >= 30 },
            new AlchemyRelicDef { ID = "AlchemicalBlackCandle", Name = "Black Candle", Desc = "Revenants last 50% longer.", Ramp = "Chaos", IconWords = new[] { "candle", "torch", "lantern", "flame" }, Alchemy = true, Necro = true, Unlock = () => Progress.GetInt("necro.revenants") >= 20 },
            new AlchemyRelicDef { ID = "AlchemicalBoneCharm", Name = "Bone Charm", Desc = "Corpse Bursts are 30% wider.", Ramp = "Chaos", IconWords = new[] { "bone", "skull", "tooth", "charm", "amulet" }, Alchemy = true, Necro = true, Unlock = () => Progress.GetInt("necro.bursts") >= 50 },
        };

        static readonly Dictionary<string, int> held = new Dictionary<string, int>();
        internal static bool Holds(string id) { int n; return held.TryGetValue(id, out n) && n > 0; }
        internal static void Activate(string id) { int n; held.TryGetValue(id, out n); held[id] = n + 1; Plugin.Log.LogInfo("RELIC " + id + " carried"); }
        internal static void Deactivate(string id) { int n; held.TryGetValue(id, out n); held[id] = Mathf.Max(0, n - 1); }

        internal static bool Catalyst { get { return Holds("AlchemicalCatalyst"); } }
        internal static bool MercuryVial { get { return Holds("AlchemicalMercuryVial"); } }
        internal static bool Retort { get { return Holds("AlchemicalRetort"); } }
        internal static bool SaltOfSaturn { get { return Holds("AlchemicalSaltOfSaturn"); } }
        internal static bool SalAmmoniac { get { return Holds("AlchemicalSalAmmoniac"); } }

        internal static string How(AlchemyRelicDef d)
        {
            switch (d.ID)
            {
                case "AlchemicalGoldLeaf": return "Turn 25 enemies gold (" + Progress.GetInt("aurum.golds") + ")";
                case "AlchemicalElectrumCoil": return "Shatter 60 gold enemies (" + Progress.GetInt("aurum.shatters") + ")";
                case "AlchemicalTouchstone": return "Gild 6 arcana at Tomix (" + Progress.GetInt("aurum.gilds") + ")";
                case "AlchemicalGraveDust": return "Kill 30 Doomed enemies (" + Progress.GetInt("necro.doomkills") + ")";
                case "AlchemicalBlackCandle": return "Raise 20 Revenants (" + Progress.GetInt("necro.revenants") + ")";
                case "AlchemicalBoneCharm": return "Set off 50 Corpse Bursts (" + Progress.GetInt("necro.bursts") + ")";
                default: return "Best Pact " + d.PactLevel;
            }
        }

        internal static AlchemyRelicDef Def(string id) { foreach (AlchemyRelicDef d in All) if (d.ID == id) return d; return null; }
        internal static bool Unlocked(AlchemyRelicDef d)
        {
            if (d == null) return false;
            if (d.Alchemy && !AlchemyElement.Open) return false; // v2.4.56: no hint of them before the Alchemist falls
            if (d.Necro && !WolHybridBosses.Necro.Open) return false; // v2.4.59
            if (TestKeys.AllRobes) return true;
            if (d.Unlock != null) { try { return d.Unlock(); } catch (Exception) { return false; } }
            return PactModifiers.Best >= d.PactLevel;
        }

        internal static void TryRegister()
        {
            if (!MantleRobe.LegendApiPresent) return;
            foreach (AlchemyRelicDef d in All)
            {
                try { Register(d); }
                catch (Exception ex) { Plugin.Log.LogWarning("RELIC " + d.Name + " not registered: " + ex.Message); }
            }
            Plugin.Log.LogInfo("RELIC alchemy relics registered (" + All.Length + ")");
        }

        static Item Create(string id)
        {
            switch (id)
            {
                case "AlchemicalCatalyst": return new CatalystRelic();
                case "AlchemicalMercuryVial": return new MercuryVialRelic();
                case "AlchemicalRetort": return new RetortRelic();
                case "AlchemicalSaltOfSaturn": return new SaltOfSaturnRelic();
                case "AlchemicalGoldLeaf": return new GoldLeafRelic();
                case "AlchemicalElectrumCoil": return new ElectrumCoilRelic();
                case "AlchemicalTouchstone": return new TouchstoneRelic();
                case "AlchemicalGraveDust": return new GraveDustRelic();
                case "AlchemicalBlackCandle": return new BlackCandleRelic();
                case "AlchemicalBoneCharm": return new BoneCharmRelic();
                default: return new SalAmmoniacRelic();
            }
        }

        static void Register(AlchemyRelicDef d)
        {
            AlchemyRelicDef def = d;
            LegendAPI.ItemInfo info = new LegendAPI.ItemInfo { item = Create(d.ID), name = d.Name, tier = 2, priceMultiplier = 1, unlockCondition = () => Unlocked(def) };
            Type textType = AccessTools.TypeByName("TextManager+ItemInfo");
            object text = Activator.CreateInstance(textType);
            Traverse t = Traverse.Create(text);
            t.Field("itemID").SetValue(d.ID);
            t.Field("displayName").SetValue(d.Name);
            t.Field("description").SetValue(d.Desc);
            object boxed = info;
            Traverse.Create(boxed).Field("text").SetValue(text);
            LegendAPI.Items.Register((LegendAPI.ItemInfo)boxed);
        }

        // Icon: the override PNG, else the first vanilla relic whose name has one of its words, recoloured.
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, float> tried = new Dictionary<string, float>();
        internal static Sprite Icon(AlchemyRelicDef d)
        {
            Sprite s;
            if (icons.TryGetValue(d.ID, out s)) return s;
            float last; if (tried.TryGetValue(d.ID, out last) && Time.unscaledTime - last < 2f) return null; // v2.4.6: retries throttled
            tried[d.ID] = Time.unscaledTime;
            s = IconOverride.Get(d.ID);
            if (s == null)
            {
                try
                {
                    List<string> ids = Traverse.Create(typeof(LootManager)).Field("availableItemIDList").GetValue() as List<string>;
                    if (ids == null || ids.Count == 0) // v2.4.6: at home the run pool is empty: every relic the game knows
                    {
                        System.Collections.IDictionary all = Traverse.Create(typeof(LootManager)).Field("completeItemDict").GetValue() as System.Collections.IDictionary;
                        ids = new List<string>();
                        if (all != null) foreach (object k in all.Keys) { string s2 = k as string; if (s2 != null) ids.Add(s2); }
                    }
                    string pick = null;
                    if (ids != null)
                        foreach (string w in d.IconWords)
                        {
                            foreach (string id in ids)
                            {
                                if (id.StartsWith("Alchemical")) continue;
                                string n = null;
                                try { n = TextManager.GetItemName(id); } catch (Exception) { }
                                if (!string.IsNullOrEmpty(n) && n.ToLowerInvariant().Contains(w) && IconManager.GetItemIcon(id) != null) { pick = id; break; }
                            }
                            if (pick != null) break;
                        }
                    if (pick == null && ids != null && ids.Count > 0) pick = ids[Mathf.Abs(d.ID.GetHashCode()) % ids.Count];
                    Sprite src = pick != null ? IconManager.GetItemIcon(pick) : null;
                    s = src != null ? (RecolorEngine.Twin(src, d.Ramp) ?? src) : null;
                    Plugin.Log.LogInfo("RELIC " + d.Name + " icon from " + (pick ?? "nothing"));
                }
                catch (Exception) { }
            }
            if (s != null) icons[d.ID] = s; // v2.4.6: try again later if the game wasn't ready
            return s;
        }
    }

    internal class CatalystRelic : Item { public CatalystRelic() { ID = "AlchemicalCatalyst"; category = Category.Offense; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }
    internal class MercuryVialRelic : Item { public MercuryVialRelic() { ID = "AlchemicalMercuryVial"; category = Category.Offense; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }
    internal class RetortRelic : Item { public RetortRelic() { ID = "AlchemicalRetort"; category = Category.Misc; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }
    internal class SaltOfSaturnRelic : Item { public SaltOfSaturnRelic() { ID = "AlchemicalSaltOfSaturn"; category = Category.Misc; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }
    internal class SalAmmoniacRelic : Item { public SalAmmoniacRelic() { ID = "AlchemicalSalAmmoniac"; category = Category.Misc; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }

    internal class GoldLeafRelic : Item { public GoldLeafRelic() { ID = "AlchemicalGoldLeaf"; category = Category.Offense; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }
    internal class ElectrumCoilRelic : Item { public ElectrumCoilRelic() { ID = "AlchemicalElectrumCoil"; category = Category.Offense; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }
    internal class TouchstoneRelic : Item { public TouchstoneRelic() { ID = "AlchemicalTouchstone"; category = Category.Offense; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }

    internal class GraveDustRelic : Item { public GraveDustRelic() { ID = "AlchemicalGraveDust"; category = Category.Offense; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }
    internal class BlackCandleRelic : Item { public BlackCandleRelic() { ID = "AlchemicalBlackCandle"; category = Category.Misc; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }
    internal class BoneCharmRelic : Item { public BoneCharmRelic() { ID = "AlchemicalBoneCharm"; category = Category.Offense; } public override void Activate() { AlchemyRelics.Activate(ID); } public override void Deactivate() { AlchemyRelics.Deactivate(ID); } }

    // Your own icons: BepInEx/plugins/<the folder this DLL is in>/icons/<ID>.png (relics, and the mod's arcana).
    internal static class IconOverride
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static string folder;

        internal static string Folder
        {
            get
            {
                if (folder == null)
                {
                    try { folder = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "icons"); } catch (Exception) { folder = ""; }
                }
                return folder;
            }
        }

        internal static Sprite Get(string id)
        {
            Sprite s;
            if (cache.TryGetValue(id, out s)) return s;
            s = null;
            try
            {
                string path = Path.Combine(Folder, id + ".png");
                if (File.Exists(path))
                {
                    Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    if (t.LoadImage(File.ReadAllBytes(path)))
                    {
                        s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 16f);
                        s.name = "HB_Icon_" + id;
                        Plugin.Log.LogInfo("ICON override for " + id + " (" + t.width + "x" + t.height + ")");
                    }
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ICON override " + id + " failed: " + ex.Message); }
            cache[id] = s;
            return s;
        }
    }

    [HarmonyPatch(typeof(IconManager), "GetItemIcon")]
    static class AlchemyRelicIconPatch
    {
        static bool inside;
        static void Postfix(string __0, ref Sprite __result)
        {
            if (inside || __0 == null || !__0.StartsWith("Alchemical")) return;
            AlchemyRelicDef d = AlchemyRelics.Def(__0);
            if (d == null) return;
            inside = true;
            try { Sprite s = AlchemyRelics.Icon(d); if (s != null) __result = s; }
            finally { inside = false; }
        }
    }

    // Unlocked in the relic chest at home once its Pact level is reached (the game's save isn't touched).
    [HarmonyPatch(typeof(Item), "IsUnlocked")]
    static class AlchemyRelicUnlockPatch
    {
        static void Postfix(string __0, bool __1, ref bool __result)
        {
            if (__0 == null || !__0.StartsWith("Alchemical")) return; // v2.4.6: both ways the game asks (the run pool and the relic chest)
            AlchemyRelicDef d = AlchemyRelics.Def(__0);
            if (d != null) __result = AlchemyRelics.Unlocked(d);
        }
    }
}
