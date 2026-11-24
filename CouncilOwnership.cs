using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.22: what a summoned Master makes is marked as its own, so its attacks are recognised by a real link (see
    // CouncilEcho.Source) instead of by the enemies' shared skill category.
    // v2.4.24: no patch on Attack.Awake or the Lightning partner's Update any more (2.4.22/23 crashed the game while a
    // Master was appearing, in its first frames, exactly when those ran). Objects are tagged from the attack spawn methods
    // already hooked (CouncilSigHooks), and the partner's attacks are linked by being under her or naming her as parent.

    // An object a summoned Master made. Gone when the object is put away, so a pooled object reused later by a real
    // enemy is never taken for the Master's.
    internal class FriendlyTag : MonoBehaviour
    {
        public FriendlyCouncil Fc;
        void OnDisable() { Destroy(this); }

        internal static void On(Component c, FriendlyCouncil fc)
        {
            if (c == null || fc == null || c.GetComponent<Entity>() != null) return;
            FriendlyTag t = c.GetComponent<FriendlyTag>();
            if (t == null) t = c.gameObject.AddComponent<FriendlyTag>();
            t.Fc = fc;
        }

        // The object an attack belongs to: its projectile, bomb, wave, or the attack itself.
        internal static Component RootOf(Attack atk)
        {
            if (atk == null) return null;
            return (Component)atk.GetComponentInParent<Projectile>() ?? (Component)atk.GetComponentInParent<ThrownItem>() ?? (Component)atk.GetComponentInParent<Wave>() ?? atk;
        }
    }

    // v2.4.28: objects created while a summoned Master's code runs are recorded by instance id (nothing is added to
    // them: an id in a table). Their later attacks (Shock Net's orbs firing, bombs exploding, waves) are recognised by
    // it; 2.4.22-2.4.27 missed those, and every Council arcana hurt you.
    [HarmonyPatch(typeof(Attack), "Awake")]
    static class CouncilCreatedPatch
    {
        static void Postfix(Attack __instance)
        {
            FriendlyCouncil fc = CouncilEcho.Current;
            if (fc == null || __instance == null) return;
            try { CouncilEcho.NoteCreated(__instance, fc); } catch (Exception) { }
        }
    }
    // v2.4.24: breadcrumbs for a summon's first frames, written to the log at once (a hard crash loses unwritten lines).
    // Only in test mode (hotkeys on).
    internal static class Breadcrumb
    {
        static object writer;
        static bool looked;

        internal static void Note(string msg)
        {
            if (!Plugin.TestMode) return;
            Plugin.Log.LogInfo("ECHO step: " + msg);
            try
            {
                if (!looked)
                {
                    looked = true;
                    IEnumerable listeners = AccessTools.Property(typeof(BepInEx.Logging.Logger), "Listeners").GetValue(null, null) as IEnumerable;
                    if (listeners != null)
                        foreach (object l in listeners)
                            if (l != null && l.GetType().Name == "DiskLogListener") { writer = Traverse.Create(l).Property("LogWriter").GetValue() ?? Traverse.Create(l).Field("LogWriter").GetValue(); break; }
                }
                System.IO.TextWriter w = writer as System.IO.TextWriter;
                if (w != null) w.Flush();
            }
            catch (Exception) { }
        }
    }
}
