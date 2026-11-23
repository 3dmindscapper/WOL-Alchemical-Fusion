using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v1.1.9: the mod's part of a run, on the game's end screen (death, victory, credits): infusions made, versions
    // unlocked for good, rivals / elites / special mini-bosses / trials beaten, league points, the bounty.
    internal static class RunSummary
    {
        static bool begun;
        static int leagueAtStart;
        static readonly Dictionary<BountyKind, int> counts = new Dictionary<BountyKind, int>();
        static readonly List<string> infusions = new List<string>(), unlocks = new List<string>();
        internal static string Champion; // a final champion beaten this run

        internal static void Begin()
        {
            begun = true;
            counts.Clear(); infusions.Clear(); unlocks.Clear(); Champion = null;
            try { leagueAtStart = League.Points; } catch (Exception) { leagueAtStart = 0; }
        }

        internal static void Count(BountyKind k)
        {
            if (!begun || !TomiInfusion.InRun) return;
            int n; counts.TryGetValue(k, out n); counts[k] = n + 1;
        }

        internal static void Infused(string skillID, string label) { if (begun && infusions.Count < 32) infusions.Add(IntroUI.SkillName(skillID) + " → " + label); }
        internal static void Unlocked(string skillID, string element) { if (begun && TomiInfusion.InRun && unlocks.Count < 32) unlocks.Add(element + "-infused " + IntroUI.SkillName(skillID)); }

        static int Get(BountyKind k) { int n; return counts.TryGetValue(k, out n) ? n : 0; }

        // The panel's lines (null: nothing worth showing).
        internal static List<KeyValuePair<string, string>> Lines()
        {
            if (!begun) return null;
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
            if (Champion != null) l.Add(new KeyValuePair<string, string>("Champion defeated", Champion));
            if (infusions.Count > 0) l.Add(new KeyValuePair<string, string>("Infusions (" + infusions.Count + ")", Join(infusions)));
            if (unlocks.Count > 0) l.Add(new KeyValuePair<string, string>("New versions unlocked", Join(unlocks)));
            int rivals = Get(BountyKind.Rival);
            int pts = 0; try { pts = League.Points - leagueAtStart; } catch (Exception) { }
            if (rivals > 0 || pts != 0)
            {
                string rank = ""; try { if (League.On) rank = "  ·  rank " + League.RankName; } catch (Exception) { }
                l.Add(new KeyValuePair<string, string>("Rivals beaten", rivals + (pts != 0 ? "  ·  league " + (pts > 0 ? "+" : "") + pts + " pts" : "") + rank));
            }
            List<string> foes = new List<string>();
            if (Get(BountyKind.Elite) > 0) foes.Add(Get(BountyKind.Elite) + " elite" + (Get(BountyKind.Elite) == 1 ? "" : "s"));
            if (Get(BountyKind.Special) > 0) foes.Add(Get(BountyKind.Special) + " special mini-boss" + (Get(BountyKind.Special) == 1 ? "" : "es"));
            if (Get(BountyKind.Trial) > 0) foes.Add(Get(BountyKind.Trial) + " trial" + (Get(BountyKind.Trial) == 1 ? "" : "s"));
            if (foes.Count > 0) l.Add(new KeyValuePair<string, string>("Also beaten", string.Join(", ", foes.ToArray())));
            if (Bounties.Active && Plugin.BountiesEnabled.Value)
                l.Add(new KeyValuePair<string, string>("Bounty", Bounties.Text + (Bounties.Done ? "  ·  complete (" + Bounties.Reward + " gold)" : "  ·  " + Bounties.Have + " / " + Bounties.Need)));
            return l.Count > 0 ? l : null;
        }

        static string Join(List<string> items)
        {
            int show = Mathf.Min(4, items.Count);
            return string.Join(", ", items.GetRange(0, show).ToArray()) + (items.Count > show ? " and " + (items.Count - show) + " more" : "");
        }

        internal static void End() { begun = false; }
    }

    internal class RunSummaryPanel : MonoBehaviour
    {
        static RunSummaryPanel instance;
        List<KeyValuePair<string, string>> lines;
        float shownAt;
        static GUIStyle titleStyle, headStyle, bodyStyle;
        static Font styleFont;

        internal static void Show()
        {
            List<KeyValuePair<string, string>> l = RunSummary.Lines();
            if (l == null) return;
            if (instance == null)
            {
                GameObject go = new GameObject("HybridBosses_RunSummary");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<RunSummaryPanel>();
            }
            instance.lines = l;
            instance.shownAt = Time.unscaledTime;
            RunSummary.End(); // shown once per run
            Plugin.Log.LogInfo("RUN SUMMARY: " + l.Count + " line(s)");
        }

        internal static void Hide() { if (instance != null) instance.lines = null; }

        void Update()
        {
            if (lines != null && TomiInfusion.AtHome) lines = null; // back home: the run is over
        }

        void OnGUI()
        {
            if (lines == null) return;
            if (bodyStyle == null || GameFont.Changed(ref styleFont))
            {
                titleStyle = GameFont.Style(GUI.skin.label, 18, TextAnchor.MiddleCenter, true);
                headStyle = GameFont.Style(GUI.skin.label, 14, TextAnchor.UpperLeft);
                bodyStyle = GameFont.Style(GUI.skin.label, 13, TextAnchor.UpperLeft);
                bodyStyle.wordWrap = true; bodyStyle.richText = true;
            }
            float a = Mathf.Clamp01((Time.unscaledTime - shownAt - 1.2f) / 0.6f); // after the game's own screen fades in
            if (a <= 0f) return;
            float w = Mathf.Min(380f, Screen.width * 0.3f), inner = w - 32f;
            float h = 50f;
            foreach (KeyValuePair<string, string> kv in lines) h += 20f + bodyStyle.CalcHeight(new GUIContent(kv.Value), inner) + 8f;
            Rect box = new Rect(Screen.width - w - 24f, Mathf.Max(24f, (Screen.height - h) / 2f), w, h);
            Color old = GUI.color;
            GUI.color = new Color(0.04f, 0.03f, 0.07f, 0.88f * a);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.8f, 0.45f, 0.9f * a);
            GUI.DrawTexture(new Rect(box.x, box.y, box.width, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(box.x, box.yMax - 2f, box.width, 2f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, a);
            GameFont.Shadowed(new Rect(box.x, box.y + 10f, box.width, 26f), "Alchemical Fusion  ·  this run", titleStyle, new Color(1f, 0.9f, 0.6f));
            float y = box.y + 44f;
            foreach (KeyValuePair<string, string> kv in lines)
            {
                GameFont.Shadowed(new Rect(box.x + 16f, y, inner, 20f), kv.Key, headStyle, new Color(1f, 0.82f, 0.45f));
                y += 20f;
                float bh = bodyStyle.CalcHeight(new GUIContent(kv.Value), inner);
                GameFont.Shadowed(new Rect(box.x + 16f, y, inner, bh), kv.Value, bodyStyle, new Color(0.92f, 0.9f, 0.86f));
                y += bh + 8f;
            }
            GUI.color = old;
        }
    }

    [HarmonyPatch(typeof(DeathSummaryUI), "Activate")]
    static class RunSummaryShowPatch { static void Postfix() { try { RunSummaryPanel.Show(); } catch (Exception ex) { Plugin.Log.LogWarning("RUN SUMMARY failed: " + ex.Message); } } }

    [HarmonyPatch(typeof(DeathSummaryUI), "Deactivate")]
    static class RunSummaryHidePatch { static void Postfix() { RunSummaryPanel.Hide(); } }
}
