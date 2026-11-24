using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.2 fixes.

    // A Blob Barrager's thrown blob is its own small palette-shaded sprite: the element tint multiplied its colour and
    // it came out black. It takes the shooter's own palette (texture and row) instead, so it matches the body.
    [HarmonyPatch]
    static class ThrownBlobPalettePatch
    {
        static MethodBase TargetMethod()
        {
            Type t = AccessTools.TypeByName("BlobSpitter+BlobSpitState");
            return t != null ? AccessTools.Method(t, "CreateThrownBlob") : null;
        }

        static void Postfix(object __instance)
        {
            try
            {
                Traverse tr = Traverse.Create(__instance);
                Component blob = tr.Field("currentMB").GetValue() as Component;
                Entity owner = tr.Field("parent").GetValue() as Entity;
                if (blob == null || owner == null || owner.spriteRenderer == null) return;
                Material src = owner.spriteRenderer.material;
                if (src == null || !src.HasProperty("_Palette")) return;
                Texture pal = src.GetTexture("_Palette");
                float row = src.HasProperty("_PaletteIndex") ? src.GetFloat("_PaletteIndex") : -1f;
                foreach (SpriteRenderer sr in blob.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == null) continue;
                    sr.color = Color.white;
                    if (!RecolorEngine.PaletteSprite(sr)) continue;
                    Material m = sr.material;
                    if (pal != null) m.SetTexture("_Palette", pal);
                    if (row >= 0f && m.HasProperty("_PaletteIndex")) m.SetFloat("_PaletteIndex", row);
                    if (src.HasProperty("_PaletteCount") && m.HasProperty("_PaletteCount")) m.SetFloat("_PaletteCount", src.GetFloat("_PaletteCount"));
                }
                RecolorSprites rs = blob.GetComponentInChildren<RecolorSprites>();
                if (rs != null) { rs.Restore(); UnityEngine.Object.Destroy(rs); }
            }
            catch (Exception) { }
        }
    }

    // Nocturne's in-run shuffle deals its own shop cards (SkillStoreItem) and flips / spins them; they showed their
    // plain arcana until picked up. Once the shuffle has settled, each card carries a version from the rarity roll
    // (if it didn't already) and is redrawn with it (icon, frame, border, text, price).
    [HarmonyPatch(typeof(ShufflerNpc), "InitCardShuffle")]
    static class ShufflerVersionPatch
    {
        static void Postfix(ShufflerNpc __instance)
        {
            try { if (__instance != null && Plugin.InfusionEnabled.Value && TomiInfusion.InRun) __instance.StartCoroutine(Refresh(__instance)); } catch (Exception) { }
        }

        static IEnumerator Refresh(ShufflerNpc npc)
        {
            Traverse tr = Traverse.Create(npc);
            float guard = Time.time + 25f;
            yield return new WaitForSeconds(0.5f);
            while (npc != null && Time.time < guard && tr.Field("shufflingInProgress").GetValue<bool>()) yield return new WaitForSeconds(0.2f);
            if (npc == null) yield break;
            SkillStoreItem[] items = tr.Field("skillItems").GetValue() as SkillStoreItem[];
            if (items == null) yield break;
            int n = 0;
            foreach (SkillStoreItem it in items)
            {
                if (it == null || string.IsNullOrEmpty(it.skillID) || it.signatureOnly) continue;
                if (!Infusion.HasPending(it.skillID))
                {
                    string raw;
                    VersionRoll.Tier tier = VersionRoll.Roll(it.skillID, UnityEngine.Random.value, false, out raw);
                    if (raw == null) continue;
                    Infusion.SetPendingRaw(it.skillID, raw);
                    try { it.costStat.AddMod(new NumVarStatMod("HB_Infused", VersionRoll.PriceOf(tier), 10, VarStatModType.Multiplicative, false)); } catch (Exception) { }
                }
                try { Traverse.Create(it).Method("SetCardSprite").GetValue(); } catch (Exception) { }
                InfusionStockPatch.Redescribe(it);
                n++;
            }
            if (n > 0) Plugin.Log.LogInfo("INFUSION Nocturne's shuffle: " + n + " card(s) dealt with a version");
        }
    }

    // v2.4.2: an elemental Coffin Knight's jump lands with a small burst of its element (the Volatile elite's blast,
    // smaller): a ring of its colour and a hit in its element around where it lands.
    [HarmonyPatch]
    static class CoffinLandingBlastPatch
    {
        static MethodBase TargetMethod()
        {
            Type t = AccessTools.TypeByName("Coffin+CoffinAttackState");
            return t != null ? AccessTools.Method(t, "Update") : null;
        }

        static void Prefix(object __instance, ref bool __state)
        {
            __state = false;
            try { __state = Traverse.Create(__instance).Field("isJumping").GetValue<bool>(); } catch (Exception) { }
        }

        static void Postfix(object __instance, bool __state)
        {
            if (!__state) return;
            try
            {
                Traverse tr = Traverse.Create(__instance);
                if (tr.Field("isJumping").GetValue<bool>()) return; // still in the air
                Enemy owner = tr.Field("parent").GetValue() as Enemy;
                if (owner == null || owner.health == null || owner.health.CurrentHealthValue <= 0) return;
                ElementalNeutral en = owner.GetComponent<ElementalNeutral>();
                if (en == null || !Plugin.CoffinLandingBlast.Value) return;
                int tier = Mathf.Max(0, GameController.tierCount);
                bool giant = owner.GetComponent<BossEventEnemy>() != null || owner.transform.localScale.x > 1.2f;
                float radius = giant ? 2.4f : 1.8f;
                EliteBlast.Spawn(owner.transform.position, radius, 10 + 5 * tier, en.Element, owner, 0f);
                HitFlair.Spawn(owner.transform.position, en.Element, null);
            }
            catch (Exception) { }
        }
    }
}