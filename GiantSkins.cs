using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.94: every giant drawn to match the stage it spawns in (the user's "convert all giants to look like the stages
    // they are spawning in"). One entry point, GiantSkins.Dress(enemy, theme), picks the best design it has:
    //   - the six mapped sheets (Knight, Mage, Archer, Rogue, Summoner, Ghoul): the theme's design (ThemedCast: Radiance,
    //     Prism and the five elements; the school stages keep their own drawn giants: Bone / Athanor / Void Colossus);
    //   - any other palette-indexed sheet (the Super Coffin, the Lancer, blobs...): its whole palette remapped onto the
    //     theme's materials by brightness (every row, so its own shading holds);
    //   - a full-colour sheet (the giant golem, the Giant Cyclops, the large ghoul's...): its frames redrawn on the theme
    //     (ShiftedCouncilArt "All", with the theme's motif).
    // With an outline in the theme's colour.
    internal static class GiantSkins
    {
        internal static bool IsGiant(Enemy e)
        {
            if (e == null) return false;
            if (e is MiniBoss || GiantCyclops.IsGiant(e)) return true;
            string n = e.GetType().Name;
            return n.StartsWith("Super") || n.Contains("Large");
        }

        // a stage prefix (Flame, Frost...) or a variant to the theme names the designs use
        internal static string ThemeOfPrefix(string prefix)
        {
            switch (prefix) { case "Flame": return "Fire"; case "Frost": return "Water"; case "Earth": return "Earth"; case "Wind": return "Air"; case "Thunder": return "Lightning"; case "Chaos": return "Chaos"; case "Radiant": return "Radiant"; case "Prism": return "Prism"; }
            return null;
        }
        internal static string ThemeOfVariant(StageVariant v)
        {
            switch (v)
            {
                case StageVariant.Chaos: return "Chaos"; case StageVariant.Radiant: return "Radiant"; case StageVariant.Prism: return "Prism";
                case StageVariant.Pure: return "Pure"; case StageVariant.Necro: return "Necro"; case StageVariant.Athanor: return "Alchemy";
                case StageVariant.Infused: return ShiftedCouncilArt.ThemeOf(StageVariant.Infused);
            }
            return null;
        }
        static string CastTheme(string theme) { return theme == "Radiant" ? "Radiance" : theme; } // ThemedCast's name for it

        internal static Color OutlineOf(string theme)
        {
            int bg, rim; ShiftedCouncilArt.DiscColours(theme, out bg, out rim);
            return new Color(((rim >> 16) & 255) / 255f, ((rim >> 8) & 255) / 255f, (rim & 255) / 255f, 1f);
        }

        // The body's renderer: the biggest sprite among its parts.
        static SpriteRenderer Body(Enemy e)
        {
            SpriteRenderer best = null; float area = 0f;
            foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null || sr.sprite == null || sr.sprite.texture == null || sr.sprite.texture.name.StartsWith("HB_")) continue;
                float a = sr.sprite.rect.width * sr.sprite.rect.height;
                if (a > area) { area = a; best = sr; }
            }
            return best;
        }

        // Dresses the giant in the theme. False when it already wears a design of its own, or has nothing to dress.
        internal static bool Dress(Enemy e, string theme)
        {
            if (e == null || theme == null || e.GetComponent<DrawnSkin>() != null || e.GetComponent<TrueSkin>() != null) return false;
            SpriteRenderer body = Body(e);
            if (body == null) return false;
            string sheet = body.sprite.texture.name;
            bool palette = RecolorEngine.PaletteSprite(body);
            Color outline = OutlineOf(theme);
            string how;
            if (palette && ThemedCast.Parts(sheet) != null && ThemedCast.Supports(CastTheme(theme)))
            {
                Action<DrawnSkin> look = DrawnSkin.ThemedDesign(e.gameObject, CastTheme(theme));
                DrawnSkin d = e.gameObject.AddComponent<DrawnSkin>(); look(d); d.Outline = outline;
                how = "drawn (" + sheet + ")";
            }
            else if (palette)
            {
                DrawnSkin d = e.gameObject.AddComponent<DrawnSkin>();
                string th = theme, sh = sheet;
                d.Name = "GiantPalette_" + sheet + "_" + theme; d.Sheet = t => t != null && t.name == sh;
                d.Slots = 1; d.Background = -1; d.Colours = () => new[] { -1 }; d.Alphas = null; d.Edit = (s, w, h, seed) => s;
                d.PaletteOnly = true; d.PaletteMap = c => ShiftedCouncilArt.MapAll(c, th);
                d.Outline = outline;
                how = "palette on the theme (" + sheet + ")";
            }
            else
            {
                TrueSkin t = e.gameObject.AddComponent<TrueSkin>();
                string th = theme;
                t.SheetName = sheet; t.Swap = null; t.Name = "Giant_" + sheet + "_" + theme;
                t.Repaint = (src, w, h, seed) => ShiftedCouncilArt.Draw(src, w, h, seed, "All", th);
                foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true)) if (sr != null && sr.sharedMaterial != null && sr.sharedMaterial.HasProperty("_OutlineColor")) { sr.material.SetColor("_OutlineColor", outline); }
                how = "redrawn (" + sheet + ")";
            }
            Plugin.Log.LogInfo("GIANT " + e.GetType().Name + " dressed as " + theme + ": " + how);
            return true;
        }
    }
}
