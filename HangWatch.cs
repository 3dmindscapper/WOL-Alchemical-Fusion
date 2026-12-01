using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v2.4.64: a hang catcher (test mode only). The whole game froze at the Hub's spellbook and the log said nothing, since
    // a stuck main thread writes nothing. So:
    //   - every frame Plugin.Update ticks a heartbeat;
    //   - the methods that run when a book or icon is drawn (the game's SpellBookUI / SB* pages / IconManager, WoL
    //     Arcanos' book pages, the mod's own book, icon and page code) note when they start and finish, in a ring;
    //   - a background thread watches the heartbeat: when it stops for 5s it writes the ring to
    //     BepInEx/osi.wol.hybridbosses.hang.txt, with the methods that started and never finished (where it's stuck).
    // A stall while the game is in the background (alt-tab) can show up too: the report says so.
    internal static class HangWatch
    {
        const int Ring = 64;
        static readonly MethodBase[] ring = new MethodBase[Ring];
        static readonly bool[] enter = new bool[Ring];
        static int head;           // next slot (only the main thread writes)
        static volatile int beat;  // frames
        static Thread watcher;
        static string file;

        internal static void Beat() { beat++; }

        static void Note(MethodBase m, bool start)
        {
            int i = head;
            ring[i] = m; enter[i] = start;
            head = (i + 1) % Ring;
        }

        static void Pre(MethodBase __originalMethod) { Note(__originalMethod, true); }
        static void Post(MethodBase __originalMethod) { Note(__originalMethod, false); }

        internal static void Start(Harmony h)
        {
            if (!Plugin.TestMode || watcher != null) return;
            int n = 0;
            try
            {
                List<Type> types = new List<Type>();
                foreach (Type t in typeof(SpellBookUI).Assembly.GetTypes())
                    if (t.Name.StartsWith("SB") || t.Name.StartsWith("SpellBook") || t.Name == "IconManager" || t.Name == "NewSpellHandler") types.Add(t);
                Type arc = AccessTools.TypeByName("WolArcanos.LibroElementos"); if (arc != null) types.Add(arc);
                Type arcEl = AccessTools.TypeByName("WolArcanos.ElementosNuevos"); if (arcEl != null) types.Add(arcEl);
                foreach (Type t in new[] { typeof(AlchemyBook), typeof(AlchemyPage), typeof(AlchemyElement), typeof(NecroElement), typeof(AlchemyIconArt), typeof(TomiInfusion) }) types.Add(t);
                HarmonyMethod pre = new HarmonyMethod(typeof(HangWatch), "Pre"), post = new HarmonyMethod(typeof(HangWatch), "Post");
                foreach (Type t in types)
                    foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    {
                        if (m.IsAbstract || m.IsGenericMethodDefinition || m.ContainsGenericParameters || m.GetMethodBody() == null) continue;
                        string nm = m.Name;
                        if (nm == "Update" || nm == "LateUpdate" || nm == "FixedUpdate" || nm == "OnGUI" || nm.StartsWith("get_") || nm.StartsWith("set_") || nm.StartsWith("<")) continue;
                        if (m.DeclaringType == typeof(HangWatch)) continue;
                        try { h.Patch(m, prefix: pre, postfix: post); n++; } catch (Exception) { }
                    }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("HANG watch: " + ex.Message); }
            file = Path.Combine(BepInEx.Paths.BepInExRootPath, "osi.wol.hybridbosses.hang.txt");
            watcher = new Thread(Watch) { IsBackground = true, Name = "HB hang watch" };
            watcher.Start();
            Plugin.Log.LogInfo("HANG watch on (test mode): " + n + " book / icon / page methods noted; a stall of 5s writes " + Path.GetFileName(file));
        }

        static void Watch()
        {
            int last = beat; DateTime since = DateTime.Now; bool reported = false;
            while (true)
            {
                Thread.Sleep(500);
                int b = beat;
                if (b != last) { last = b; since = DateTime.Now; reported = false; continue; }
                double secs = (DateTime.Now - since).TotalSeconds;
                if (reported || secs < 5) continue;
                reported = true;
                try { File.WriteAllText(file, Report(secs)); } catch (Exception) { }
            }
        }

        static string Name(MethodBase m) { try { return m == null ? "?" : m.DeclaringType.FullName + "." + m.Name; } catch (Exception) { return "?"; } }

        static string Report(double secs)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("WOL Alchemical Fusion " + Plugin.Version + ": the game stopped for " + secs.ToString("0") + "s at " + DateTime.Now.ToString("HH:mm:ss") + " (if the game was only in the background, ignore this).");
            int h = head;
            // started and not finished: replay the ring, oldest first, as a stack
            List<MethodBase> open = new List<MethodBase>();
            List<string> seq = new List<string>();
            for (int k = 0; k < Ring; k++)
            {
                int i = (h + k) % Ring;
                MethodBase m = ring[i]; if (m == null) continue;
                bool s = enter[i];
                seq.Add((s ? "> " : "< ") + Name(m));
                if (s) open.Add(m);
                else { int j = open.LastIndexOf(m); if (j >= 0) open.RemoveRange(j, open.Count - j); }
            }
            sb.AppendLine();
            sb.AppendLine("Still running (outermost first; the last is where it's stuck, or what it called last):");
            if (open.Count == 0) sb.AppendLine("  (none of the watched methods: the stall is elsewhere)");
            foreach (MethodBase m in open) sb.AppendLine("  " + Name(m));
            sb.AppendLine();
            sb.AppendLine("The last " + seq.Count + " starts (>) and finishes (<), oldest first:");
            foreach (string s in seq) sb.AppendLine("  " + s);
            return sb.ToString();
        }
    }
}
