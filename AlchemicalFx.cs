using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.7: the mod's arcana look like the game's: their impacts are the game's own explosion (the one the Golem's
    // slam and the Volatile elite use) recoloured onto the element's ramp, plus that element's own hit effect from the
    // game's pools (a splash, sparks, a crater...). Bigger hits shake the camera a little.
    internal static class AlchemicalFx
    {
        internal static void Impact(Vector2 at, ElementType el, float radius)
        {
            string key = Infusion.RampKey(el);
            try
            {
                GameObject prefab = Explosion.Prefab;
                if (prefab != null)
                {
                    Explosion ex = Globals.ChaosInst<Explosion>(prefab, null, (Vector3)at, null);
                    if (ex != null)
                    {
                        if (key != null) CouncilCorruption.RecolorTree(ex.gameObject, key, null);
                        ex.Explode(Mathf.Clamp(radius * 0.55f, 0.6f, 2.2f));
                    }
                }
            }
            catch (Exception) { }
            try { InfusionAccents.ImpactAt(key, at); } catch (Exception) { }
            if (radius >= 2.2f) try { CameraController.ShakeCamera(0.4f, true); } catch (Exception) { }
        }

        // v2.4.8: more of the game's own effects, so each arcana has its own look.
        // A Chaos arcana's portal (the pooled AnimEffect), recoloured onto the element.
        internal static void Portal(Vector2 at, string key, float scale)
        {
            try
            {
                AnimEffect fx = PoolManager.GetPoolItem<AnimEffect>("ChaosPortal");
                if (fx == null) return;
                fx.Play((Vector3)at, "Spawn", 0f, Vector2.zero, 1f, scale, null);
                if (key != null) RecolorSprites.Attach(fx.gameObject, key, null);
            }
            catch (Exception) { }
        }

        // The Earth Master's poison pool (PoisonCircle), recoloured onto the element; Stop it when done.
        internal static IEnumerator Pool(Vector2 at, float radius, string key, float seconds)
        {
            PoisonCircle pc = null;
            try { GameObject prefab = PoisonCircle.Prefab; if (prefab != null) pc = UnityEngine.Object.Instantiate(prefab, (Vector3)at, Quaternion.identity).GetComponent<PoisonCircle>(); } catch (Exception) { }
            if (pc == null) yield break;
            yield return null;
            yield return null;
            if (pc == null) yield break;
            try { pc.Play((Vector3)at, radius, PoisonType.Purple); if (key != null) CouncilCorruption.RecolorTree(pc.gameObject, key, null); } catch (Exception) { }
            yield return new WaitForSeconds(seconds);
            if (pc == null) yield break;
            try { pc.Stop(); } catch (Exception) { }
            UnityEngine.Object.Destroy(pc.gameObject, 2f);
        }

        // A flame circle burst (the game's pooled fire effect) in any colour.
        internal static void Burst(Vector2 at, Color colour)
        {
            try
            {
                ParticleEffect fx = PoolManager.GetPoolItem<ParticleEffect>("FlameCircleBurstEmitter");
                if (fx == null) return;
                InfusionAccents.Playing = true;
                try { fx.Emit(null, (Vector3)at, new ParticleSystemOverride { startColor = (Color32)colour }, null, 0f, null, null); }
                finally { InfusionAccents.Playing = false; }
            }
            catch (Exception) { }
        }
    }

    // v2.4.7: Azoth's Mirror summons a teammate: the game's own wizard AI on your side (as the team match's ally), small,
    // in your robe's colours and your main element, for a while.
    internal static class FriendlyWizard
    {
        static Enemy current;
        static float until;

        internal static void Summon(Player p, float seconds)
        {
            if (p == null) return;
            if (current != null && current.health != null && current.health.CurrentHealthValue > 0) { until = Time.time + seconds; return; }
            Vector2 at = (Vector2)p.transform.position + new Vector2(-1.5f, 0.5f);
            try { at = Entity.GetAvailableNearbyLocation(at, false, false); } catch (Exception) { }
            Enemy a = null;
            try { a = Enemy.Spawn("Contestant", at, null, false, true, false, false, false); } catch (Exception) { a = null; }
            if (a == null) { Plugin.Log.LogWarning("ARCANA Azoth's Mirror: no wizard"); return; }
            Contestant ct = a as Contestant;
            if (ct != null) ct.targetEnemyGroup = true;
            string prefix = "Flame";
            try { EchoRecord r = EchoRecorder.Snapshot(); if (r != null) prefix = EchoRival.Prefix(r); } catch (Exception) { }
            ElementType el;
            if (ElementalGiants.TryGetElement(a, prefix, out el)) a.element = el;
            a.gameObject.AddComponent<BossEventEnemy>();
            current = a;
            until = Time.time + seconds;
            ArcanosBridge.Fx("Teletransporte", at);
            p.StartCoroutine(Run(a, p));
            Plugin.Log.LogInfo("ARCANA Azoth's Mirror: a " + prefix + " teammate for " + seconds + "s");
        }

        static IEnumerator Run(Enemy a, Player p)
        {
            yield return null; // its Start (ally hurtbox, enemy-only skills)
            yield return null;
            if (a == null) yield break;
            try
            {
                if (a.targetGroup != GameController.enemies) Traverse.Create(a).Property("targetGroup").SetValue(GameController.enemies);
                Traverse.Create(a).Property("currentGroup").SetValue(GameController.allies);
                GameController.enemies.Remove(a.gameObject);
                if (!GameController.allies.Contains(a.gameObject)) GameController.allies.Add(a.gameObject);
                a.skillCategory = "EnemyOnly";
                a.onlyTargetPlayers = false;
                a.transform.localScale = a.transform.localScale * 0.75f;
                int row = p != null && p.equippedOutfit != null ? p.equippedOutfit.outfitColorIndex : -1;
                if (row >= 0) RivalLoadout.ApplyRobeColor(a, row);
                float hp = Rivals.TierHP(RivalTier.Medium);
                a.health.healthStat.AddMod(new NumVarStatMod("HB_MirrorHP", hp, 10, VarStatModType.Override, true));
                a.health.CurrentHealthValue = Mathf.RoundToInt(hp);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("ARCANA Azoth's Mirror setup: " + ex.Message); }
            RivalSpeech.Say("Your reflection", "I'm you, only smaller. Let's go!", new Color(1f, 0.85f, 0.6f), 2.5f);
            while (a != null && a.health != null && a.health.CurrentHealthValue > 0 && Time.time < until && p != null && !p.IsDead) yield return new WaitForSeconds(0.25f);
            if (a != null)
            {
                ArcanosBridge.Fx("Teletransporte", a.transform.position);
                try { GameController.allies.Remove(a.gameObject); } catch (Exception) { }
                UnityEngine.Object.Destroy(a.gameObject);
            }
            if (current == a) current = null;
        }
    }

    // v2.4.7: the Council Masters' own art and names, for their Echoes.
    internal static class CouncilArt
    {
        static Dictionary<string, Sprite> portraits;
        static readonly Dictionary<string, string> names = new Dictionary<string, string>();

        static readonly Dictionary<string, string[]> Words = new Dictionary<string, string[]>
        {
            { "FireBoss", new[] { "fire", "flame", "zeal" } }, { "IceBoss", new[] { "ice", "frost", "water", "freiya" } }, { "FinalBoss", new[] { "finalboss", "sura" } }, { "EarthBoss", new[] { "earth", "atlas" } },
            { "AirBoss", new[] { "air", "wind" } }, { "LightningBoss", new[] { "lightning", "thunder", "light" } },
        };

        // The Master's dialogue portrait (Assets/Sprites/UI/Portraits.png, sprites named by speaker).
        internal static Sprite Portrait(string master)
        {
            if (portraits == null)
            {
                portraits = new Dictionary<string, Sprite>();
                try
                {
                    Sprite[] all = ChaosBundle.GetWithSubAssets<Sprite>("Assets/Sprites/UI/Portraits.png");
                    List<string> seen = new List<string>();
                    if (all != null) foreach (Sprite s in all) if (s != null) { portraits[s.name] = s; seen.Add(s.name); }
                    Plugin.Log.LogInfo("ARCANA portraits: " + string.Join(", ", seen.ToArray()));
                }
                catch (Exception ex) { Plugin.Log.LogWarning("ARCANA portraits failed: " + ex.Message); }
            }
            Sprite best = null;
            if (portraits.TryGetValue(master, out best)) return best;
            string[] words;
            if (!Words.TryGetValue(master, out words)) return null;
            foreach (string w in words)
                foreach (KeyValuePair<string, Sprite> kv in portraits)
                    if (kv.Key.ToLowerInvariant().Contains(w)) return kv.Value;
            return null;
        }

        // A Master's first name, from its prefab's display name ("Freiya" from "Freiya, the Flame Empress").
        internal static string FirstName(string master)
        {
            string n;
            if (names.TryGetValue(master, out n)) return n;
            if (master == "FinalBoss") return "Sura"; // v2.4.19: her name is only set when she wakes (Awake)
            n = null;
            try
            {
                GameObject prefab = ChaosBundle.Get(CouncilSpecials.PrefabPath(master));
                Boss b = prefab != null ? prefab.GetComponent<Boss>() : null;
                string full = b != null ? Traverse.Create(b).Field("bossDisplayName").GetValue<string>() : null;
                if (!string.IsNullOrEmpty(full))
                {
                    try { string t = TextManager.GetUIText(full); if (!string.IsNullOrEmpty(t) && t != full && !t.StartsWith("[")) full = t; } catch (Exception) { }
                    int cut = full.IndexOfAny(new[] { ',', ' ' });
                    n = cut > 0 ? full.Substring(0, cut) : full;
                    Plugin.Log.LogInfo("ARCANA " + master + " is " + full + " (" + n + ")");
                }
            }
            catch (Exception) { }
            if (string.IsNullOrEmpty(n)) return null; // not loaded yet: ask again later
            names[master] = n;
            return n;
        }
    }

    // The arcana's names: the Echoes take their Master's first name ("Freiya's Echo").
    [HarmonyPatch(typeof(TextManager), "GetSkillName")]
    static class AlchemicalArcanaNamePatch
    {
        static void Postfix(string __0, ref string __result)
        {
            if (__0 == null || !__0.StartsWith("Alchemical")) return;
            try
            {
                AlchemicalArcanaDef d = AlchemicalArcana.Def(__0);
                if (d == null || d.Master == null) return;
                string first = CouncilArt.FirstName(d.Master);
                if (first == null) return;
                if (__0.StartsWith("AlchemicalGhost")) __result = first + "'s Echo";
                else if (d.SpellName != null) __result = first + "'s " + d.SpellName; // v2.4.19: each Council arcana's own attack ("Freiya's Ice Greatsword")
            }
            catch (Exception) { }
        }
    }
}
