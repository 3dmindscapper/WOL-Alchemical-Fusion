using System;
using System.Reflection;
using BepInEx.Logging;

namespace WolHybridBosses
{
    // v2.4.33: the mod's log, light by default (Steam Deck). Routine notes (LogInfo / LogDebug) are written only with
    // Debug.VerboseLog on, or in test mode (Debug.Hotkeys). Warnings, errors and LogMessage (the startup line) always are.
    // Same method names as BepInEx's ManualLogSource, so every call site stays as it was.
    internal sealed class QuietLog
    {
        readonly ManualLogSource src;
        internal QuietLog(ManualLogSource source) { src = source; }
        internal ManualLogSource Source { get { return src; } }

        internal static bool Verbose
        {
            get
            {
                try { return (Plugin.VerboseLog != null && Plugin.VerboseLog.Value) || Plugin.TestMode; }
                catch (Exception) { return false; }
            }
        }

        public void LogInfo(object data) { if (Verbose) src.LogInfo(data); }
        public void LogDebug(object data) { if (Verbose) src.LogDebug(data); }
        public void LogMessage(object data) { src.LogMessage(data); }
        public void LogWarning(object data) { src.LogWarning(data); }
        public void LogError(object data) { src.LogError(data); }

        // A method declared on this type, or null, without HarmonyX's "could not find method" warning (about 40 of those
        // on every launch came from patches asking for Update / FixedUpdate / LateUpdate on classes that don't declare them).
        internal static MethodInfo Declared(Type t, string name)
        {
            if (t == null || name == null) return null;
            foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                if (m.Name == name) return m;
            return null;
        }
    }
}
