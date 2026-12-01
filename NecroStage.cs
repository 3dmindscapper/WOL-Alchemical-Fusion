using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.69: the Ossuary, necromancy's stage swap (EXPANSION_PLAN.md, "Stage swaps"). Any regular stage can roll
    // it, like Chaos. A variant in the Variants framework (StageVariant.Necro), so the tiles, lights, title, board mark and
    // rewards come from there; this file is what lives on it:
    //   - its dead: every regular enemy is repainted as a derived necromantic version of itself (GhostSkin styles:
    //     Grave Knight, Bone Mage, Wraith Archer, Shade, Gravecaller, Plague Ghoul) and the humanoids carry one of the
    //     Necromancer's own spells (Bone Darts or Grave Hands, the "N:" ports);
    //   - its giants: Revenant Colossi, horned ghost knights, with Death's Toll and Grave Hands;
    //   - what dies here may come back: a hostile ghost of it rises for a while (never when your own Doom raised it);
    //   - its rival portal always holds the Necromancer.
    internal static class NecroStage
    {
        // v2.4.70: the Ossuary doesn't roll on its own until its custom art (tileset, enemies) is in: Alt+G for testing.
        internal const bool Rolls = true; // v2.4.84: its boss is drawn: it rolls (a whole Earth tier, ChaosRun.IsOssuary)
        internal static bool IsHost(string scene) { return scene == "Earth" || scene == "Forest"; }
        internal static bool OnStage { get { return ChaosStages.Planned && ChaosStages.PlannedVariant == StageVariant.Necro; } }
        internal static readonly VariantInfo Info = new VariantInfo
        {
            Variant = StageVariant.Necro, Prefix = "Chaos", StageTitle = "Ossuary", CouncilTitle = "Ossuary", ArcanosElement = "Chaos",
            Color = new Color(0.55f, 0.85f, 0.65f), RampDark = new Color(0.08f, 0.04f, 0.12f), RampBright = new Color(0.62f, 0.95f, 0.75f),
            BodyTint = new Color(0.78f, 0.74f, 0.88f), AttackTint = new Color(0.58f, 0.42f, 0.78f), LightTint = new Color(0.42f, 0.95f, 0.66f),
            BoardSquare = new Color(0.1f, 0.14f, 0.12f), BoardIcon = new Color(0.55f, 1f, 0.72f),
            // the floor onto necromancy's ramp (violet-black to bone), the decorations too; cold green light
            Tiles = new ChaosVariant("Necro", new Color(0.7f, 0.68f, 0.82f), new Color(0.42f, 0.95f, 0.66f)) { RampKey = "Necro" },
        };

        // ---------- its enemies ----------
        static SkinStyle StyleFor(Enemy e)
        {
            for (Type t = e.GetType(); t != null && t != typeof(Enemy); t = t.BaseType)
                switch (t.Name)
                {
                    case "Knight": case "Lancer": case "Coffin": return SkinStyles.GraveKnight;
                    case "Mage": case "SkeletonMage": return SkinStyles.BoneMage;
                    case "Archer": case "Cyclops": return SkinStyles.Wraith;
                    case "Rogue": return SkinStyles.Shade;
                    case "Summoner": return SkinStyles.Gravecaller;
                    case "Ghoul": case "GhoulLarge": case "Blob": case "BlobSpitter": return SkinStyles.Plague;
                }
            return null;
        }

        static string PortFor(Enemy e)
        {
            for (Type t = e.GetType(); t != null && t != typeof(Enemy); t = t.BaseType)
                switch (t.Name)
                {
                    case "Knight": case "Lancer": case "Coffin": return NecroPorts.Hands;
                    case "Mage": case "Archer": case "Rogue": case "Summoner": case "Cyclops": return NecroPorts.Darts;
                }
            return null;
        }

        static bool UsesSheet(Enemy e, string sheet)
        {
            foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr != null && sr.sprite != null && sr.sprite.texture != null && sr.sprite.texture.name == sheet) return true;
            return false;
        }

        internal static bool Eligible(Enemy e)
        {
            if (e == null || e is Boss || e is MiniBoss || Rivals.IsRival(e) || GiantCyclops.IsGiant(e)) return false;
            if (e.GetComponent<Revenant>() != null || e.GetComponent<ChaosArmed>() != null || e.GetComponent<FriendlyCouncil>() != null) return false;
            return StyleFor(e) != null;
        }

        internal static bool Arm(Enemy e)
        {
            if (!Eligible(e)) return false;
            e.gameObject.AddComponent<ChaosArmed>();
            VariantMark.Set(e, StageVariant.Necro);
            // v2.4.72: enemies drawn by us take their own design (the Grave Knight on the Knight's sheet); the rest keep the
            // GhostSkin placeholder until they're drawn
            if (UsesSheet(e, "Knight")) e.gameObject.AddComponent<DrawnSkin>();
            else if (UsesSheet(e, "Mage")) DrawnSkin.WearBoneMage(e.gameObject.AddComponent<DrawnSkin>()); // v2.4.73
            else if (UsesSheet(e, "Archer")) DrawnSkin.WearWraithArcher(e.gameObject.AddComponent<DrawnSkin>()); // v2.4.74
            else if (UsesSheet(e, "Rogue")) DrawnSkin.WearShade(e.gameObject.AddComponent<DrawnSkin>());             // v2.4.75
            else if (UsesSheet(e, "Summoner")) DrawnSkin.WearGravecaller(e.gameObject.AddComponent<DrawnSkin>());
            else if (UsesSheet(e, "Ghoul")) DrawnSkin.WearPlagueGhoul(e.gameObject.AddComponent<DrawnSkin>());
            else if (!GiantSkins.Dress(e, "Necro")) { GhostSkin skin = e.gameObject.AddComponent<GhostSkin>(); skin.Style = StyleFor(e); skin.OwnTint = true; } // v2.4.95: Lancers, Coffin Knights, blobs, Cyclops on the grave's theme
            string port = PortFor(e);
            if (port != null)
            {
                ArcanaDef d = NecroPorts.Kit(4).Find(k => k.AlchemyPort == port);
                if (d != null) EnemyArcana.Give(e, new List<ArcanaDef> { d }, 1.6f);
            }
            return true;
        }

        // A giant: a Revenant Colossus, a horned ghost knight, with Death's Toll and Grave Hands.
        internal static void ArmGiant(Enemy e)
        {
            if (e == null) return;
            VariantMark.Set(e, StageVariant.Necro);
            // v2.4.76: drawn by us: the Super Knight is the Bone Colossus; giants on the other drawn sheets take their design
            if (UsesSheet(e, "Knight")) DrawnSkin.WearBoneColossus(e.gameObject.AddComponent<DrawnSkin>());
            else if (UsesSheet(e, "Mage")) DrawnSkin.WearBoneMage(e.gameObject.AddComponent<DrawnSkin>());
            else if (UsesSheet(e, "Archer")) DrawnSkin.WearWraithArcher(e.gameObject.AddComponent<DrawnSkin>());
            else if (UsesSheet(e, "Rogue")) DrawnSkin.WearShade(e.gameObject.AddComponent<DrawnSkin>());
            else if (UsesSheet(e, "Summoner")) DrawnSkin.WearGravecaller(e.gameObject.AddComponent<DrawnSkin>());
            else if (!GiantSkins.Dress(e, "Necro")) { GhostSkin skin = e.gameObject.AddComponent<GhostSkin>(); skin.Style = SkinStyles.Wraith; skin.Giant = true; skin.OwnTint = true; } // v2.4.94: other sheets on the grave's theme
            List<ArcanaDef> kit = NecroPorts.Kit(4).FindAll(k => k.AlchemyPort == NecroPorts.Toll || k.AlchemyPort == NecroPorts.Hands);
            int n = EnemyArcana.Give(e, kit);
            if (Plugin.GiantIntros.Value) GiantIntro.Attach(e, "Ossuary", "");
            Plugin.Log.LogInfo("GIANT " + e.GetType().Name + " -> an Ossuary giant (Bone Colossus on the Knight sheet), " + n + " necromancy spells");
        }

        // The rivals and giants of this stage draw from the Necromancer's kit.
        internal static List<ArcanaDef> Pool() { return NecroPorts.Kit(4); }

        // ---------- what dies here may come back ----------
        const float GhostChance = 0.22f;
        const int MaxGhosts = 4;
        static readonly List<Enemy> ghosts = new List<Enemy>();

        // From the death patch, before necromancy's own resolution. Your Doom wins: a Doomed kill rises (or bursts) for you.
        internal static void OnDeath(Enemy e)
        {
            if (!OnStage || e == null || e.GetComponent<NecroStageGhost>() != null || e.GetComponent<Revenant>() != null) return;
            if (e.GetComponent<ChaosArmed>() == null || e is MiniBoss || e is Boss) return;
            NecroDoom d = e.GetComponent<NecroDoom>();
            if (d != null && d.Doomed) return;
            ghosts.RemoveAll(g => g == null || g.health == null || g.health.CurrentHealthValue <= 0);
            if (ghosts.Count >= MaxGhosts || UnityEngine.Random.value >= GhostChance) return;
            string key = e.gameObject.name; int cut = key.IndexOf('('); if (cut > 0) key = key.Substring(0, cut).Trim();
            string type = e.GetType().Name;
            Vector2 at = e.transform.position;
            GildedFx.Spawn(Rise(new[] { key, type }, at));
        }

        static IEnumerator Rise(string[] keys, Vector2 at)
        {
            AlchemyArt.Circle(AlchemyArt.Design.Node, at, 0.9f, 1.1f, Necro.Doom, null, () => true, 5f, AlchemyArt.GSalt);
            AlchemyArt.Motes(at + new Vector2(0f, 0.3f), 6, Necro.Doom, 0.4f, 1.2f);
            yield return new WaitForSeconds(1.1f); // a moment to see it coming
            if (!OnStage) yield break;
            Enemy g = null;
            foreach (string k in keys)
            {
                if (string.IsNullOrEmpty(k)) continue;
                try { g = Enemy.Spawn(k, at, null, false, true, false, false, true); } catch (Exception) { g = null; }
                if (g != null) break;
            }
            if (g == null) yield break;
            g.gameObject.AddComponent<NecroStageGhost>();
            g.gameObject.AddComponent<ChaosArmed>(); // not armed again as a regular
            g.gameObject.AddComponent<BossEventEnemy>(); // never an elite
            GhostSkin skin = g.gameObject.AddComponent<GhostSkin>();
            skin.Style = SkinStyles.Wraith; skin.OwnTint = true;
            ghosts.Add(g);
            Sprite[] w = NecroArt.Wisps();
            GildedFx.Play(w, 0, w.Length, at + new Vector2(0f, 1.1f), 0f, 0.08f, Color.white, 1.2f, false, 12);
            GildedFx.Sparks(at + new Vector2(0f, 0.6f), 1, Necro.Violet);
        }
    }

    // A hostile ghost of something that died on the Ossuary: weak, and it fades after a while.
    internal class NecroStageGhost : MonoBehaviour
    {
        Enemy e; float until; bool ready;
        IEnumerator Start()
        {
            e = GetComponent<Enemy>();
            yield return null; yield return null;
            if (e == null || e.health == null) yield break;
            try { e.health.healthStat.AddMod(new NumVarStatMod("HB_HauntedGhost", 0.4f, 10, VarStatModType.Multiplicative, true)); e.health.CurrentHealthValue = Mathf.Max(1, Mathf.RoundToInt(e.health.CurrentHealthValue * 0.4f)); } catch (Exception) { }
            try { e.dropLoot = false; } catch (Exception) { }
            until = Time.time + 12f;
            ready = true;
        }
        void Update()
        {
            if (!ready || e == null) return;
            if (Time.time >= until && e.health != null && e.health.CurrentHealthValue > 0)
            {
                ready = false;
                AlchemyArt.Motes((Vector2)transform.position + new Vector2(0f, 0.5f), 10, Necro.Doom, 0.4f, 1.4f);
                try { if (GameController.enemies != null) GameController.enemies.Remove(gameObject); } catch (Exception) { }
                Destroy(gameObject);
            }
        }
    }
}
