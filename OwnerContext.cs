using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // Generic ownership for player arcana cast by enemies. Player arcana prefabs are written for the player: they look
    // for targets in GameController.enemies, spawn follow-up hits, and load "Player" stats. While any code of an
    // enemy-owned arcana object runs (its Unity callbacks or coroutines), this context:
    //   - swaps GameController.enemies and GameController.players, so its targeting aims at the players;
    //   - tags anything it spawns (Awake/OnEnable of patched classes, Attack.Awake) with the same owner;
    //   - lets the SetAttackInfo patches re-own every "Player" stat load to the caster.
    internal static class OwnerContext
    {
        static readonly List<Enemy> stack = new List<Enemy>();
        static int swapDepth;
        static FieldInfo enemiesField, playersField;

        internal static Enemy Current { get { return stack.Count > 0 ? stack[stack.Count - 1] : null; } }

        // v2.4.38: an ally's arcana (Echo of the Last Run, the Homunculus' hand) already aim at the enemies: no swap.
        static readonly List<bool> swaps = new List<bool>();
        static bool IsAlly(Enemy o) { try { return o != null && GameController.allies != null && GameController.allies.Contains(o.gameObject); } catch (Exception) { return false; } }

        internal static void Enter(Enemy owner, bool swapTargets)
        {
            if (swapTargets && IsAlly(owner)) swapTargets = false;
            stack.Add(owner);
            swaps.Add(swapTargets);
            if (!swapTargets) return;
            if (swapDepth++ == 0) Swap();
        }

        internal static void Exit(bool swapTargets)
        {
            if (stack.Count > 0) stack.RemoveAt(stack.Count - 1);
            if (swaps.Count > 0) { swapTargets = swaps[swaps.Count - 1]; swaps.RemoveAt(swaps.Count - 1); }
            if (!swapTargets) return;
            if (swapDepth > 0 && --swapDepth == 0) Swap();
        }

        static void Swap()
        {
            if (enemiesField == null)
            {
                enemiesField = AccessTools.Field(typeof(GameController), "enemies");
                playersField = AccessTools.Field(typeof(GameController), "players");
            }
            if (enemiesField == null || playersField == null || enemiesField.FieldType != playersField.FieldType) return;
            object e = enemiesField.GetValue(null);
            enemiesField.SetValue(null, playersField.GetValue(null));
            playersField.SetValue(null, e);
        }

        internal static Enemy OwnerOf(Component c)
        {
            if (c == null) return null;
            ArcanaOwned tag = c.GetComponentInParent<ArcanaOwned>();
            return tag != null && tag.Owner != null ? tag.Owner : null;
        }

        internal static void Tag(GameObject go, Enemy owner)
        {
            if (go == null || owner == null) return;
            ArcanaOwned tag = go.GetComponent<ArcanaOwned>() ?? go.AddComponent<ArcanaOwned>();
            tag.Owner = owner;
        }

        // ---------- dynamic patches on every arcana prefab class ----------

        static readonly HashSet<string> UnityMessages = new HashSet<string>
        {
            "Awake", "Start", "OnEnable", "Update", "FixedUpdate", "LateUpdate",
            "OnTriggerEnter2D", "OnTriggerStay2D", "OnTriggerExit2D", "OnCollisionEnter2D", "OnCollisionStay2D",
        };

        static readonly HashSet<string> Shared = new HashSet<string> { "Projectile", "Wave", "ThrownItem" };

        // v2.4.34: no longer all at once. Patching ~570 methods took ~20s on the main thread at startup (a freeze; worse
        // on a Steam Deck). Now:
        //   - only classes of arcana an enemy could cast (the catalog's own filter: no excluded families, a prefab);
        //   - a background pass, one method per frame, only while you're at home (title, Hub, your room);
        //   - on demand: whatever an enemy is given (EnemyArcana.Give) or casts is patched right then (Ensure).
        static Harmony patcher;
        static HarmonyMethod pre, fin;
        static readonly HashSet<MethodBase> done = new HashSet<MethodBase>();
        static readonly Queue<MethodBase> queue = new Queue<MethodBase>();
        static readonly HashSet<string> ensuredClasses = new HashSet<string>();
        static Dictionary<string, List<string>> classesBySkill;
        static int failed;

        internal static void PatchPrefabClasses(Harmony harmony)
        {
            patcher = harmony;
            pre = new HarmonyMethod(typeof(OwnerContext), "Pre");
            fin = new HarmonyMethod(typeof(OwnerContext), "Fin");
            Stopwatch sw = Stopwatch.StartNew();
            classesBySkill = new Dictionary<string, List<string>>();
            List<string> names = new List<string>(Shared); // the shared bases first: every arcana object uses them
            HashSet<string> seen = new HashSet<string>(Shared);
            foreach (GenArcana g in ArcanaCatalog.AllRows())
            {
                if (g.Family == ArcanaFamily.Excluded || (g.PrefabClass == null && g.PrefabPath == null)) continue;
                List<string> mine = new List<string>();
                if (g.PrefabClass != null) mine.Add(g.PrefabClass);
                foreach (string p in g.AllPrefabs) if (!mine.Contains(p)) mine.Add(p);
                List<string> list;
                if (!classesBySkill.TryGetValue(g.SkillID, out list)) classesBySkill[g.SkillID] = list = new List<string>();
                foreach (string c in mine) { if (!list.Contains(c)) list.Add(c); if (seen.Add(c)) names.Add(c); }
            }
            int classes = 0;
            foreach (string cn in names) { List<MethodBase> ms = MethodsOf(cn); if (ms.Count > 0) classes++; foreach (MethodBase m in ms) queue.Enqueue(m); }
            Plugin.Log.LogInfo("ARCANA ownership: " + queue.Count + " methods on " + classes + " prefab classes queued (" + sw.ElapsedMilliseconds + " ms); patched gradually at home, or on demand");
            // The shared bases now (cheap, and every arcana object relies on them).
            foreach (string s in Shared) EnsureClass(s);
        }

        // The background pass (started by Plugin): one method per frame, paused during runs.
        internal static System.Collections.IEnumerator Gradually()
        {
            Stopwatch total = new Stopwatch();
            while (queue.Count > 0)
            {
                if (TomiInfusion.InRun) { yield return new WaitForSeconds(1f); continue; }
                MethodBase m = queue.Dequeue();
                if (!done.Contains(m)) { total.Start(); TryPatch(patcher, m, pre, fin, done); total.Stop(); }
                yield return null;
            }
            Plugin.Log.LogInfo("ARCANA ownership patches done: " + done.Count + " methods (" + total.ElapsedMilliseconds + " ms spread over frames" + (failed > 0 ? ", " + failed + " failed" : "") + ")");
        }

        // Everything an arcana's objects need, now (an enemy was just given it, or is casting it).
        internal static void Ensure(string skillID)
        {
            if (patcher == null || skillID == null || classesBySkill == null) return;
            List<string> list;
            if (!classesBySkill.TryGetValue(skillID, out list)) return;
            foreach (string c in list) EnsureClass(c);
        }

        static void EnsureClass(string cn)
        {
            if (patcher == null || cn == null || !ensuredClasses.Add(cn)) return;
            foreach (MethodBase m in MethodsOf(cn)) TryPatch(patcher, m, pre, fin, done);
        }

        // A prefab class's Unity callbacks and coroutines (its own and its bases' in the game's assembly).
        static List<MethodBase> MethodsOf(string cn)
        {
            List<MethodBase> list = new List<MethodBase>();
            Type t = AccessTools.TypeByName(cn);
            if (t == null || !typeof(MonoBehaviour).IsAssignableFrom(t)) return list;
            for (Type b = t; b != null && b != typeof(MonoBehaviour); b = b.BaseType)
            {
                if (b.Assembly != t.Assembly) break;
                foreach (MethodInfo m in b.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (UnityMessages.Contains(m.Name) && !m.IsAbstract && !m.ContainsGenericParameters) list.Add(m);
                foreach (Type nt in b.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (!nt.Name.StartsWith("<")) continue; // compiler-generated coroutine iterators
                    MethodInfo mn = nt.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (mn != null) list.Add(mn);
                }
            }
            return list;
        }
        static void TryPatch(Harmony h, MethodBase m, HarmonyMethod pre, HarmonyMethod fin, HashSet<MethodBase> done)
        {
            if (!done.Add(m)) return;
            try { h.Patch(m, prefix: pre, finalizer: fin); }
            catch (Exception ex) { failed++; Plugin.Log.LogWarning("ARCANA could not patch " + m.DeclaringType + "." + m.Name + ": " + ex.Message); }
        }

        // Component behind a patched method: the instance itself, or the "this" captured by a coroutine iterator.
        static Component AsComponent(object instance)
        {
            Component c = instance as Component;
            if (c != null) return c;
            if (instance == null) return null;
            Traverse t = Traverse.Create(instance);
            foreach (string f in new[] { "$this", "<>f__this", "<>4__this" })
            {
                Traverse ft = t.Field(f);
                if (ft.FieldExists()) return ft.GetValue() as Component;
            }
            return null;
        }

        static void Pre(object __instance, MethodBase __originalMethod, out bool __state)
        {
            __state = false;
            // v2.4.34: nothing enemy-owned exists and no cast is running: nothing to do (this runs on every projectile's
            // updates, yours included).
            if (ArcanaOwned.Live == 0 && stack.Count == 0) return;
            try
            {
                Component c = AsComponent(__instance);
                if (c == null) return;
                Enemy owner = OwnerOf(c);
                if (owner == null && Current != null && (__originalMethod.Name == "Awake" || __originalMethod.Name == "OnEnable"))
                {
                    owner = Current; // spawned while an owned object's code (or our cast) was running
                    Tag(c.gameObject, owner);
                }
                if (owner == null) return;
                Enter(owner, true);
                __state = true;
            }
            catch (Exception) { }
        }

        static Exception Fin(Exception __exception, bool __state)
        {
            if (__state) Exit(true);
            return __exception;
        }
    }

    // Any Attack created inside an owned context belongs to that owner.
    [HarmonyPatch(typeof(Attack), "Awake")]
    static class AttackAwakeTagPatch
    {
        static void Prefix(Attack __instance)
        {
            Enemy owner = OwnerContext.Current;
            if (owner != null && OwnerContext.OwnerOf(__instance) == null) OwnerContext.Tag(__instance.gameObject, owner);
        }
    }

    // Follow-up hits often copy their parent's info: SetAttackInfo(AttackInfo, level) looks up stat data by the info's
    // category + skillID. Ours carry the enemy category with a player skill ID, so point the lookup back at "Player",
    // then re-own the result.
    [HarmonyPatch(typeof(Attack), "SetAttackInfo", new Type[] { typeof(AttackInfo), typeof(int) })]
    static class SetAttackInfoCopyPatch
    {
        static void Prefix(Attack __instance, AttackInfo __0, out Enemy __state)
        {
            __state = null;
            if (__0 == null) return;
            Enemy owner = __0.entity as Enemy;
            if (owner == null || !(Rivals.IsRival(owner) || OwnerContext.OwnerOf(__instance) != null || OwnerContext.Current != null)) return;
            if (EnemyArcana.WasReOwned(__0)) __0.skillCategory = "Player";
            __state = owner;
        }

        static void Postfix(Attack __instance, AttackInfo __0, Enemy __state)
        {
            if (__state == null) return;
            if (__instance.atkInfo != null) EnemyArcana.ReOwn(__instance.atkInfo, __state);
            if (__0 != null && __0 != __instance.atkInfo && EnemyArcana.WasReOwned(__0)) __0.skillCategory = __state.skillCategory;
        }
    }
}
