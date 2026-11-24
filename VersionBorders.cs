using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace WolHybridBosses
{
    // v2.4.2: a border that says an arcana's version at a glance (config Infusion.VersionBorders):
    //   fused: the element's colour; dual: the two elements' colours, alternating; Pure: white, shimmering
    //   (crimson and gold in the Philosopher's Robe).
    // World and shop cards get a coloured silhouette of their frame just behind it (no game art needed); the HUD's
    // skill slots and Tomix's book get a UI outline.
    internal static class VersionBorders
    {
        internal static bool On { get { return Plugin.VersionBorders != null && Plugin.VersionBorders.Value; } }

        // The border colour now (it moves for dual / Pure), or null for a plain arcana.
        internal static Color? ColourFor(string skillID)
        {
            if (!On || string.IsNullOrEmpty(skillID) || !Infusion.Any) return null;
            float t = Time.unscaledTime;
            if (Infusion.IsPure(skillID))
            {
                if (PhilosophersRobe.Worn) return Color.Lerp(new Color(0.85f, 0.12f, 0.12f), new Color(1f, 0.8f, 0.3f), 0.5f + 0.5f * Mathf.Sin(t * 3f));
                return Color.Lerp(new Color(0.85f, 0.88f, 1f), Color.white, 0.5f + 0.5f * Mathf.Sin(t * 4f));
            }
            ElementType a, b;
            if (!Infusion.TryGetShown(skillID, out a)) return null;
            Color ca = Infusion.ColorOf(a);
            if (Infusion.TryGetSecond(skillID, out b))
                return Color.Lerp(ca, Infusion.ColorOf(b), Mathf.SmoothStep(0f, 1f, Mathf.PingPong(t * 0.9f, 1f)));
            return ca;
        }

        // From a recoloured icon's ramp key (Tomix's book: the cards only know their icon).
        internal static void FromKey(string key, out Color a, out Color? b)
        {
            b = null;
            if (key.StartsWith("Pure")) { a = Color.white; return; }
            if (key.StartsWith("Rubedo")) { a = new Color(0.9f, 0.2f, 0.15f); b = new Color(1f, 0.8f, 0.3f); return; }
            int plus = key.IndexOf('+');
            if (plus > 0) { a = ElementRamps.Mid(key.Substring(0, plus)); b = ElementRamps.Mid(key.Substring(plus + 1)); return; }
            a = ElementRamps.Mid(key);
        }

        // ---------- UI (HUD slots) ----------
        internal static void UI(Graphic g, Color? c)
        {
            if (g == null) return;
            Outline o = g.GetComponent<Outline>();
            if (c == null) { if (o != null && o.enabled) o.enabled = false; return; }
            if (o == null) { o = g.gameObject.AddComponent<Outline>(); o.effectDistance = new Vector2(2.5f, -2.5f); o.useGraphicAlpha = true; }
            o.enabled = true;
            Color col = c.Value; col.a = 1f;
            o.effectColor = col;
        }

        // Tomix's book: a static two-colour edge (inner outline + outer shadow) from the icon's key.
        internal static void Book(Graphic g, string key)
        {
            if (g == null) return;
            Outline o = g.GetComponent<Outline>();
            Shadow outer = null;
            foreach (Shadow s in g.GetComponents<Shadow>()) if (!(s is Outline)) outer = s;
            if (key == null || !On)
            {
                if (o != null) o.enabled = false;
                if (outer != null) outer.enabled = false;
                return;
            }
            Color a; Color? b;
            FromKey(key, out a, out b);
            if (o == null) o = g.gameObject.AddComponent<Outline>();
            o.enabled = true; o.effectDistance = new Vector2(2f, -2f); a.a = 1f; o.effectColor = a;
            if (b.HasValue)
            {
                if (outer == null) outer = g.gameObject.AddComponent<Shadow>();
                outer.enabled = true; outer.effectDistance = new Vector2(4f, -4f);
                Color bb = b.Value; bb.a = 1f; outer.effectColor = bb;
            }
            else if (outer != null) outer.enabled = false;
        }
    }

    // A world / shop card's border: a silhouette of its frame in the version's colour, slightly larger, just behind it.
    internal class VersionBorderWorld : MonoBehaviour
    {
        public SpriteRenderer Frame;
        public string SkillID;
        SpriteRenderer sr;
        static Material silhouette;

        internal static void Set(SpriteRenderer frame, string skillID)
        {
            if (frame == null) return;
            VersionBorderWorld vb = frame.GetComponent<VersionBorderWorld>() ?? frame.gameObject.AddComponent<VersionBorderWorld>();
            vb.Frame = frame;
            vb.SkillID = skillID;
        }

        void LateUpdate()
        {
            Color? c = VersionBorders.ColourFor(SkillID);
            if (c == null || Frame == null || Frame.sprite == null || !Frame.enabled) { if (sr != null) sr.enabled = false; return; }
            if (sr == null)
            {
                GameObject go = new GameObject("HB_VersionBorder");
                go.transform.SetParent(Frame.transform, false);
                go.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
                sr = go.AddComponent<SpriteRenderer>();
                if (silhouette == null) { Shader s = Shader.Find("GUI/Text Shader"); if (s != null) silhouette = new Material(s); }
                if (silhouette != null) sr.sharedMaterial = silhouette;
            }
            sr.enabled = true;
            sr.sprite = Frame.sprite;
            sr.flipX = Frame.flipX;
            sr.sortingLayerID = Frame.sortingLayerID;
            sr.sortingOrder = Frame.sortingOrder - 1;
            Color col = c.Value; col.a = 0.95f;
            sr.color = col;
        }
    }

    [HarmonyPatch(typeof(Card), "SetSkillIcon")]
    static class VersionBorderCardPatch
    {
        static void Postfix(Card __instance, string __0)
        {
            try
            {
                if (__instance == null) return;
                SpriteRenderer frame = Traverse.Create(__instance).Field("frameSpriteRenderer").GetValue() as SpriteRenderer;
                VersionBorderWorld.Set(frame, __0);
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(SkillStoreItem), "SetCardSprite")]
    static class VersionBorderStorePatch
    {
        static void Postfix(SkillStoreItem __instance)
        {
            try
            {
                if (__instance == null) return;
                foreach (SpriteRenderer sr in __instance.GetComponentsInChildren<SpriteRenderer>(true))
                    if (sr != null && sr.name.IndexOf("Frame", StringComparison.OrdinalIgnoreCase) >= 0 && sr.GetComponentInParent<VersionBorderWorld>() == null) { VersionBorderWorld.Set(sr, __instance.skillID); break; }
                    else if (sr != null && sr.GetComponent<VersionBorderWorld>() != null) { sr.GetComponent<VersionBorderWorld>().SkillID = __instance.skillID; break; }
            }
            catch (Exception) { }
        }
    }

    // The HUD's skill slots: an outline on each icon, refreshed every frame (dual / Pure colours move).
    [HarmonyPatch(typeof(CooldownUI), "LateUpdate")]
    static class VersionBorderHudPatch
    {
        static void Postfix(CooldownUI __instance)
        {
            try
            {
                CooldownEntry[] entries = Traverse.Create(__instance).Field("cooldownEntries").GetValue() as CooldownEntry[];
                if (entries == null) return;
                foreach (CooldownEntry e in entries)
                {
                    if (e == null) continue;
                    Traverse te = Traverse.Create(e);
                    // v2.4.5: the slot's own border frame takes the version's colour (the game sets it every frame:
                    // ready / not ready / signature). A UI outline on the icon smeared the icon art instead.
                    Image icon = te.Field("skillIcon").GetValue() as Image;
                    if (icon != null) VersionBorders.UI(icon, null); // drop the 2.4.2 outline
                    Image border = te.Field("skillBorder").GetValue() as Image;
                    if (border == null) continue;
                    Player.SkillState s = te.Field("skillState").GetValue() as Player.SkillState;
                    Color? c = s != null ? VersionBorders.ColourFor(s.skillID) : null;
                    if (c == null) continue;
                    Color game = border.color;
                    Color notReady = Traverse.Create(__instance).Field("notReadyBorderColor").GetValue<Color>();
                    bool dim = Mathf.Abs(game.r - notReady.r) + Mathf.Abs(game.g - notReady.g) + Mathf.Abs(game.b - notReady.b) < 0.05f;
                    Color v = c.Value;
                    if (dim) v = new Color(v.r * 0.5f, v.g * 0.5f, v.b * 0.5f);
                    v.a = game.a;
                    border.color = v;
                }
            }
            catch (Exception) { }
        }
    }
}
