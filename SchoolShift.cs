using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace WolHybridBosses
{
    // v2.4.92: the custom tiers shifted, and their bosses speaking (the user's "give the bosses dialogue like the other
    // Council members have, and make shifted versions so all bosses and their stages can be any of the other versions,
    // and they comment on it").
    //   - A tier of a school (the Ossuary, the Athanor, Chaos, Radiance, Prism) may roll a shift (SchoolShiftChance): one
    //     of the five elements or another school. Its stage's drawn tiles take the shift's colours on their accents, its
    //     enemies' designs too, its title gains the shift ("The Burning Ossuary"), and its boss is drawn shifted
    //     (ShiftedCouncilArt over its design) and says so.
    //   - Each boss speaks in the game's own dialog box, as the Masters do: an intro before the fight (its shift remarked
    //     on), and parting words after it.
    internal static class SchoolShift
    {
        internal static readonly string[] Themes = { "Fire", "Water", "Earth", "Air", "Lightning", "Chaos", "Radiant", "Prism", "Pure", "Necro", "Alchemy" };
        internal static string ForceTheme; // test: Shift held with a boss's test key

        internal static string OwnTheme(RunTiers.Kind k)
        {
            switch (k) { case RunTiers.Kind.Necromancy: return "Necro"; case RunTiers.Kind.Alchemy: return "Alchemy"; case RunTiers.Kind.Chaos: return "Chaos"; case RunTiers.Kind.Radiance: return "Radiant"; case RunTiers.Kind.Prism: return "Prism"; }
            return null;
        }

        // A school tier's shift (null: none). From the seed, so the board, the stage and the boss agree.
        internal static string For(int tier)
        {
            if (ForceTheme != null && tier == GameController.tierCount) return ForceTheme; // the test keys: any tier
            RunTiers.Kind k = RunTiers.KindOf(tier);
            string own = OwnTheme(k);
            if (own == null || !TierUnlocks.Open(TierUnlocks.Step.Shifts)) return null; // v2.4.93: once three school bosses have fallen
            unchecked
            {
                int h = FinalRun.Seed ^ 0x5c41f7 ^ (tier * 92821);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                if ((h & 0x7fffffff) % 10000 >= Plugin.SchoolShiftChance.Value * 10000f) return null;
                List<string> pool = new List<string>(Themes); pool.Remove(own);
                return pool[((h >> 7) & 0x7fffffff) % pool.Count];
            }
        }
        internal static string Current { get { return For(GameController.tierCount); } }

        internal static string Adjective(string t)
        {
            switch (t) { case "Fire": return "Burning"; case "Water": return "Drowned"; case "Earth": return "Petrified"; case "Air": return "Windswept"; case "Lightning": return "Stormlit"; case "Chaos": return "Corrupted"; case "Radiant": return "Radiant"; case "Prism": return "Prismatic"; case "Pure": return "Pure"; case "Necro": return "Haunted"; case "Alchemy": return "Gilded"; }
            return "";
        }
        internal static string Of(string t)
        {
            switch (t) { case "Fire": return "flame"; case "Water": return "the tide"; case "Earth": return "stone"; case "Air": return "the gale"; case "Lightning": return "thunder"; case "Chaos": return "Sura's chaos"; case "Radiant": return "radiance"; case "Prism": return "every colour at once"; case "Pure": return "the Pure Work"; case "Necro": return "the grave's chill"; case "Alchemy": return "the Great Work's gold"; }
            return t;
        }
        internal static Color ColourOf(string t)
        {
            int bg, rim; ShiftedCouncilArt.DiscColours(t, out bg, out rim);
            return new Color(((rim >> 16) & 255) / 255f, ((rim >> 8) & 255) / 255f, (rim & 255) / 255f);
        }

        // A drawn stage's accents onto the shift (its saturated colours by brightness; stone, bone and shadow kept).
        internal static void ShiftPixels(Color32[] px, string theme)
        {
            if (theme == null) return;
            Dictionary<int, int> map = new Dictionary<int, int>();
            for (int i = 0; i < px.Length; i++)
            {
                Color32 c = px[i]; if (c.a == 0) continue;
                int k = (c.r << 16) | (c.g << 8) | c.b, o;
                if (!map.TryGetValue(k, out o)) { o = ShiftedCouncilArt.ShiftColour(k, theme); map[k] = o; }
                px[i] = new Color32((byte)(o >> 16), (byte)(o >> 8), (byte)o, c.a);
            }
        }

        // ---------- bosses in their shift ----------
        internal static void Wear(TrueSkin skin, string theme)
        {
            if (skin == null || theme == null) return;
            Func<Color32[], int, int, int, Color32[]> baseFn = skin.Repaint; string th = theme;
            skin.Repaint = (src, w, h, seed) => ShiftedCouncilArt.Draw(baseFn(src, w, h, seed), w, h, seed, "Generic", th);
            skin.Name = skin.Name + "_" + theme;
        }
        internal static void Wear(DrawnSkin skin, string theme)
        {
            if (skin == null || theme == null) return;
            Func<int[]> baseCols = skin.Colours; string th = theme;
            skin.Colours = () => ShiftedCouncilArt.ShiftColours(baseCols(), th);
            skin.Name = skin.Name + "_" + theme;
        }
    }

    // ---------- what the bosses say ----------
    internal static class BossLines
    {
        // intro lines (the last one about its shift, when it has one), parting lines; {s} = the shift's words
        internal static string[] Intro(CouncilSpecial k, string shift)
        {
            List<string> l = new List<string>();
            switch (k)
            {
                case CouncilSpecial.BoneWyrm:
                    l.Add("So. The Master sent a child to the grave's door.");
                    l.Add("I was old when your Council was young. I will be old when it is dust.");
                    if (shift != null) l.Add("Look at my bones, wizard. They burn with " + SchoolShift.Of(shift) + " now. The grave takes everything, even that.");
                    else l.Add("Come. Let the dead show you how a wizard dies.");
                    break;
                case CouncilSpecial.Golem:
                    l.Add("INTRUDER. IN THE FURNACE.");
                    l.Add("THE WORK IS NOT FINISHED. YOU WILL BE PART OF IT.");
                    if (shift != null) l.Add(SchoolShift.Of(shift).ToUpper() + " RUNS IN MY SEAMS NOW. THE WORK ADAPTS. SO WILL YOUR REMAINS.");
                    else l.Add("LEAD. SILVER. GOLD. YOU.");
                    break;
                case CouncilSpecial.Herald:
                    l.Add("Ah, the little wizard Sura keeps talking about.");
                    l.Add("The Master is resting. Sura asked me to keep its chair warm.");
                    if (shift != null) l.Add("Sura lent me " + SchoolShift.Of(shift) + " for tonight. Doesn't it suit me? Dance for me.");
                    else l.Add("Dance, little wizard. The void is watching.");
                    break;
                case CouncilSpecial.Seraph:
                    l.Add("You climbed all this way to stand in the light. Good.");
                    l.Add("The Master yields its seat to the dawn. Kneel, and be made bright.");
                    if (shift != null) l.Add("Even the dawn can be dyed. Today it rises in " + SchoolShift.Of(shift) + ". Behold it, and burn.");
                    else l.Add("Look upon the light. Look until it hurts.");
                    break;
                case CouncilSpecial.PrismEye:
                    l.Add("I SEE YOU. I HAVE SEEN YOU SINCE THE FIRST STAIR.");
                    l.Add("ONE LIGHT IN. SEVEN OUT. THE MASTER'S EYES WERE DIM. MINE ARE NOT.");
                    if (shift != null) l.Add("TODAY MY LIGHT SPLITS INTO " + SchoolShift.Of(shift).ToUpper() + ". COUNT THE COLOURS, IF YOU CAN.");
                    else l.Add("COUNT THE COLOURS, WIZARD. THEN COUNT YOUR BREATHS.");
                    break;
            }
            return l.ToArray();
        }

        internal static string[] Parting(CouncilSpecial k, string shift)
        {
            switch (k)
            {
                case CouncilSpecial.BoneWyrm: return new[] { "Bones... remember... I will be... gathered...", shift != null ? "Even " + SchoolShift.Of(shift) + " could not keep me warm. The grave keeps its own. For now." : "The grave keeps its own. It will keep me. For now." };
                case CouncilSpecial.Golem: return new[] { "...THE... WORK...", "...CONTINUES... WITHOUT... ME..." };
                case CouncilSpecial.Herald: return new[] { "Oh, how rude. You actually won.", shift != null ? "Tell Sura the " + SchoolShift.Of(shift) + " was a lovely touch. She'll send another. She always does." : "Sura will send another. She always does." };
                case CouncilSpecial.Seraph: return new[] { "The light dims... but it always returns.", "Every dusk has its dawn, wizard. Remember me at yours." };
                case CouncilSpecial.PrismEye: return new[] { "...THE LIGHT... SCATTERS...", "...DARK... AT LAST... HOW... QUIET..." };
            }
            return new string[0];
        }

        internal static string Title(CouncilSpecial k)
        {
            switch (k) { case CouncilSpecial.BoneWyrm: return BoneWyrmFight.Title; case CouncilSpecial.Golem: return GolemFight.Title; case CouncilSpecial.Herald: return HeraldFight.Title; case CouncilSpecial.Seraph: return SeraphFight.Title; case CouncilSpecial.PrismEye: return PrismEyeFight.Title; }
            return null;
        }
        internal static bool Speaks(CouncilSpecial k) { return Title(k) != null; }
    }

    // ---------- the game's dialog box, for our bosses ----------
    // A dialog entry of our own (copying the Master's intro entry's speakers, so the box sets up as it does for them),
    // played through DialogManager.HandleDialog (which pauses the players). The box shows the boss's own bust and name.
    internal static class BossDialog
    {
        internal static bool Active;          // a fight's own spoken lines (RivalSpeech) step aside while dialog handles them
        internal static string ShowingId;
        internal static Sprite Portrait;
        internal static string Name;
        static int seq;

        internal static IEnumerator Play(BossRoomEventHandler room, string name, Sprite portrait, string[] lines)
        {
            DialogManager dm = GameUI.dialogManager;
            if (dm == null || lines == null || lines.Length == 0) yield break;
            string id = null;
            try
            {
                Traverse tr = Traverse.Create(dm);
                IDictionary dict = tr.Field("dialogDict").GetValue() as IDictionary;
                string intro = room != null ? Traverse.Create(room).Field("bossIntroDialogID").GetValue<string>() : null;
                DialogEntry template = dict != null && intro != null && dict.Contains(intro) ? dict[intro] as DialogEntry : null;
                DialogMessage first = template != null && template.messages != null && template.messages.Length > 0 ? template.messages[0] : null;
                id = "HB_Boss_" + (seq++);
                DialogEntry e = (DialogEntry)Activator.CreateInstance(typeof(DialogEntry), true);
                DialogMessage[] msgs = new DialogMessage[lines.Length];
                for (int i = 0; i < lines.Length; i++)
                {
                    DialogMessage m = (DialogMessage)Activator.CreateInstance(typeof(DialogMessage), true);
                    Traverse mt = Traverse.Create(m);
                    if (first != null)
                    {
                        mt.Field("leftActive").SetValue(true); mt.Field("leftSpeakerID").SetValue(first.leftSpeakerID);
                        mt.Field("rightActive").SetValue(first.rightActive); mt.Field("rightSpeakerID").SetValue(first.rightSpeakerID);
                    }
                    m.message = lines[i];
                    msgs[i] = m;
                }
                Traverse et = Traverse.Create(e);
                et.Field("ID").SetValue(id); et.Field("messages").SetValue(msgs);
                if (dict != null) dict[id] = e;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("BOSS dialog setup failed: " + ex.Message); id = null; }
            if (id == null) yield break;
            ShowingId = id; Portrait = portrait; Name = name;
            float guard = Time.unscaledTime + 60f;
            while (Time.unscaledTime < guard)
            {
                bool done = false;
                try { done = dm.HandleDialog(id, true, true, 0.3f); } catch (Exception ex) { Plugin.Log.LogWarning("BOSS dialog: " + ex.Message); done = true; }
                if (done) break;
                yield return null;
            }
            ShowingId = null;
            try { IDictionary dict = Traverse.Create(dm).Field("dialogDict").GetValue() as IDictionary; if (dict != null) dict.Remove(id); } catch (Exception) { }
            try { GameController.PauseAllPlayers(false); } catch (Exception) { }
        }
    }

    // While our dialog shows: the boss's bust in the left portrait, its name on the box.
    [HarmonyPatch(typeof(DialogManager), "Activate")]
    static class BossDialogPortraitPatch
    {
        static void Postfix(DialogManager __instance)
        {
            try
            {
                Traverse tr = Traverse.Create(__instance);
                string id = tr.Field("currentDialogID").GetValue<string>();
                if (id == null || id != BossDialog.ShowingId) return;
                Image img = tr.Field("leftPortraitImage").GetValue() as Image;
                if (img != null && BossDialog.Portrait != null) { img.sprite = BossDialog.Portrait; img.preserveAspect = true; img.color = Color.white; }
                Text name = tr.Field("nameText").GetValue() as Text;
                if (name != null && BossDialog.Name != null) name.text = BossDialog.Name;
            }
            catch (Exception) { }
        }
    }
}
