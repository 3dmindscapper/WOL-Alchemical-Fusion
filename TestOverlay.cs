using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.95: a test-mode readout (Alt+I toggles it, hotkeys only): what the run picked and what's on screen, so a
    // playtest report can say exactly what was going on. Top left, small, over everything.
    //   the run's three tiers (with any shift) and the ladder · this stage's variant and title · the Council fight this
    //   tier holds · the enemies around and the skin each wears (drawn design / redrawn / palette / none)
    internal class TestOverlay : MonoBehaviour
    {
        static TestOverlay instance;
        float nextScan; string text = "";
        GUIStyle style;

        internal static void Toggle()
        {
            if (instance != null) { Destroy(instance.gameObject); instance = null; return; }
            GameObject g = new GameObject("HB_TestOverlay"); DontDestroyOnLoad(g);
            instance = g.AddComponent<TestOverlay>();
        }

        void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.5f;
            try { text = Build(); } catch (Exception ex) { text = "overlay: " + ex.Message; }
        }

        static string Build()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("WOL Alchemical Fusion " + Plugin.Version + "  ·  test overlay (Alt+I)");
            sb.AppendLine("scene " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "  ·  tier " + GameController.tierCount + " stage " + GameController.stageCount);
            List<string> tiers = new List<string>();
            for (int t = 0; t < 3; t++)
            {
                string scene = AthanorStage.TierScene(t), sh = SchoolShift.For(t);
                tiers.Add(t + ":" + RunTiers.KindOf(t) + (scene != null ? "(" + scene + ")" : "") + (sh != null ? "+" + sh : ""));
            }
            sb.AppendLine("tiers " + string.Join("  ", tiers.ToArray()) + "  ·  ladder " + TierUnlocks.OpenCount() + "/6");
            sb.AppendLine("stage " + (ChaosStages.Planned ? ChaosStages.PlannedVariant.ToString() : "plain") + (ChaosStages.ActiveVariant != StageVariant.None ? " (drawn " + ChaosStages.ActiveVariant + ")" : "") + "  ·  shift " + (SchoolShift.Current ?? "none") + (SchoolShift.ForceTheme != null ? " (forced " + SchoolShift.ForceTheme + ")" : ""));
            int tier = GameController.tierCount;
            string council = BoneWyrmFight.TierHasOssuary(tier) ? "Bone Wyrm" : GolemFight.TierHasAthanor(tier) ? "Golem" : HeraldFight.TierIsChaos(tier) ? "Herald" : SeraphFight.TierIsRadiance(tier) ? "Seraph" : PrismEyeFight.TierIsPrism(tier) ? "Prism Eye" : "Master";
            StageVariant cv = CouncilCorruption.CouncilVariant(tier);
            sb.AppendLine("council " + council + (council == "Master" && cv != StageVariant.None ? " (" + cv + ")" : "") + (CouncilSpecials.ForceNext != CouncilSpecial.None ? "  ·  forced next " + CouncilSpecials.ForceNext : ""));
            Dictionary<string, int> skins = new Dictionary<string, int>();
            Player p = Elites.Player0;
            if (GameController.enemies != null)
                foreach (GameObject go in GameController.enemies)
                {
                    if (go == null) continue;
                    if (p != null && (go.transform.position - p.transform.position).sqrMagnitude > 30f * 30f) continue;
                    Enemy e = go.GetComponent<Enemy>(); if (e == null) continue;
                    DrawnSkin d = go.GetComponent<DrawnSkin>(); TrueSkin ts = go.GetComponent<TrueSkin>();
                    string k = e.GetType().Name + (GiantSkins.IsGiant(e) ? "*" : "") + "=" + (d != null ? (d.PaletteOnly ? "palette:" : "drawn:") + d.Name : ts != null ? "redrawn:" + ts.Name : "none");
                    int n; skins.TryGetValue(k, out n); skins[k] = n + 1;
                }
            foreach (KeyValuePair<string, int> kv in skins) sb.AppendLine("  " + kv.Value + "x " + kv.Key);
            return sb.ToString();
        }

        void OnGUI()
        {
            if (style == null) { style = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = false }; style.normal.textColor = new Color(0.9f, 1f, 0.9f); }
            GUI.depth = -1000;
            Vector2 size = style.CalcSize(new GUIContent(text));
            GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(new Rect(4, 4, size.x + 12, size.y + 8), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(10, 8, size.x + 4, size.y + 4), text, style);
        }
    }
}
