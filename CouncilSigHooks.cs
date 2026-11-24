using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.21: signature marks on each attack's bombs and fireballs. v2.4.25: no method patches any more (2.4.21 patched
    // ShootFireball, ThrowBomb, ThrowWaterBombs and SpawnIntroPillars, and casting Fire Barrage crashed the game right as
    // its attack began). Instead the Master's attack loop looks at the attack's own fields every frame (CouncilEcho.Run):
    // what it spawned is marked as its own, and as the signature's when there is one.
    internal static class CouncilSpawnWatch
    {
        internal static void Tick(Boss b, FriendlyCouncil fc)
        {
            if (b == null || fc == null) return;
            object st = CurrentState(b);
            if (st == null) return;
            Traverse t = Traverse.Create(st);
            try
            {
                // Zeal's fireballs (her barrage's pool and the one in flight).
                Each(t, "fbList", fc, fc.Mode == "Blast");
                One(t, "currentFB", fc, fc.Mode == "Blast");
                // Freiya's water bombs.
                Each(t, "wbList", fc, fc.Mode == "Split");
                One(t, "currentWB", fc, fc.Mode == "Split");
                // The Earth Master's poison bombs: as a signature, the first is the giant one and any other is removed.
                if (t.Field("currentPB").FieldExists())
                {
                    Component pb = t.Field("currentPB").GetValue() as Component;
                    if (pb != null)
                    {
                        if (fc.Mode == "MegaBomb")
                        {
                            if (fc.FirstBomb == null) { fc.FirstBomb = pb.gameObject; CouncilEcho.Mark(pb, fc); }
                            else if (fc.FirstBomb != pb.gameObject && pb.gameObject.activeInHierarchy) { UnityEngine.Object.Destroy(pb.gameObject); return; }
                        }
                        FriendlyTag.On(pb, fc);
                    }
                }
            }
            catch (Exception) { }
        }

        static void Each(Traverse t, string field, FriendlyCouncil fc, bool sig)
        {
            if (!t.Field(field).FieldExists()) return;
            IEnumerable list = t.Field(field).GetValue() as IEnumerable;
            if (list == null) return;
            foreach (object o in list) Tag(o as Component, fc, sig);
        }

        static void One(Traverse t, string field, FriendlyCouncil fc, bool sig)
        {
            if (!t.Field(field).FieldExists()) return;
            Tag(t.Field(field).GetValue() as Component, fc, sig);
        }

        // Only live objects (a pooled one waiting in its pool is marked when it's out).
        static void Tag(Component c, FriendlyCouncil fc, bool sig)
        {
            if (c == null || !c.gameObject.activeInHierarchy) return;
            FriendlyTag.On(c, fc);
            if (sig) CouncilEcho.Mark(c, fc);
        }

        internal static object CurrentState(Boss b)
        {
            try
            {
                IDictionary states = Traverse.Create(b.fsm).Field("states").GetValue() as IDictionary;
                string cur = b.fsm.currentStateName;
                return states != null && cur != null && states.Contains(cur) ? states[cur] : null;
            }
            catch (Exception) { return null; }
        }
    }
}
