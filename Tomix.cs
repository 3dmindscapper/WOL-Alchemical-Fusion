using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v1.1.1: Tomix, the Mixing Tome: Tomi's gold-leafed, scorch-marked cousin, and the one who does the infusing now.
    //   - Hub: he floats beside Tomi. His book is where you choose each arcana's version ([I] / pad arcana buttons),
    //     (v1.1.8: his journal is gone; the book itself shows each arcana's versions.)
    //   - Runs: he (not Tomi) comes to the arcana merchant, and his book is where you infuse.
    //   Tomi's own book is the game's again, with nothing of ours in it.
    // He's a recoloured spellbook NPC (Tomi's prefab on the Radiant ramp: gold), with a name over his head. Talking to
    // him skips Tomi's dialogue (it would show Tomi's name and portrait): he says one of his own lines in the speech
    // box and opens his book straight away.
    internal class TomixMark : MonoBehaviour
    {
        static GUIStyle nameStyle, subStyle;
        static Font styleFont;

        // v1.1.2: his pages glow through every element in turn: a soft tint that fades from one element's colour to
        // the next (the book's own detail stays; a full recolour flattened it into a yellow blob), with a little burst of
        // the element as each one arrives. An infusion tome, not a blue Tomi.
        static readonly ElementType[] Cycle = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Chaos, ElementType.Ice };
        const float StepSeconds = 1.8f;
        SpriteRenderer[] parts;
        Color[] baseColours;
        int lastStep = -1;

        void Start()
        {
            parts = GetComponentsInChildren<SpriteRenderer>(true);
            baseColours = new Color[parts.Length];
            for (int i = 0; i < parts.Length; i++) baseColours[i] = parts[i] != null ? parts[i].color : Color.white;
        }

        void Update()
        {
            if (parts == null) return;
            float t = Time.time / StepSeconds;
            int step = Mathf.FloorToInt(t) % Cycle.Length;
            float f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - Mathf.Floor(t)) * 2.5f)); // fade in the first 40% of a step
            Color from = Infusion.ColorOf(Cycle[(step + Cycle.Length - 1) % Cycle.Length]), to = Infusion.ColorOf(Cycle[step]);
            Color glow = Color.Lerp(from, to, f);
            Color tint = Color.Lerp(Color.white, glow, 0.5f + 0.08f * Mathf.Sin(Time.time * 4f));
            for (int i = 0; i < parts.Length; i++)
                if (parts[i] != null) parts[i].color = new Color(baseColours[i].r * tint.r, baseColours[i].g * tint.g, baseColours[i].b * tint.b, baseColours[i].a);
            if (step == lastStep) return;
            lastStep = step;
            Player p = Elites.Player0;
            if (p != null && Vector2.Distance(p.transform.position, transform.position) < 14f)
                HitFlair.Spawn(transform.position + new Vector3(0f, 0.9f, 0f), Cycle[step], parts.Length > 0 ? parts[0] : null);
        }
        void OnGUI()
        {
            if (TomiInfusion.MenuOpen || ModifiersMenu.IsOpen || LeagueMenu.IsOpen || NocturneMenu.IsOpen) return;
            Player p = Elites.Player0;
            Camera cam = Camera.main;
            if (p == null || cam == null || Vector2.Distance(p.transform.position, transform.position) > 6f) return;
            Vector3 sp = cam.WorldToScreenPoint(transform.position + new Vector3(0f, 1.9f, 0f));
            if (sp.z < 0f) return;
            if (nameStyle == null || GameFont.Changed(ref styleFont))
            {
                nameStyle = GameFont.Style(GUI.skin.label, 15, TextAnchor.MiddleCenter, false, true);
                subStyle = GameFont.Style(GUI.skin.label, 12, TextAnchor.MiddleCenter, false, true);
            }
            GameFont.Shadowed(new Rect(sp.x - 150f, Screen.height - sp.y - 30f, 300f, 22f), Tomix.Name, nameStyle, Tomix.Gold);
            GameFont.Shadowed(new Rect(sp.x - 150f, Screen.height - sp.y - 12f, 300f, 18f), Tomix.Subtitle, subStyle, new Color(0.9f, 0.85f, 0.7f));
        }
    }

    internal static class Tomix
    {
        internal const string Name = "Tomix, the Mixing Tome";
        internal static readonly Color Gold = new Color(1f, 0.8f, 0.35f);

        static bool openedByTomix;
        internal static bool ConsumeOpen() { bool b = openedByTomix; openedByTomix = false; return b; }
        internal static bool Opening { get { return openedByTomix; } } // between his interaction and the book's Activate postfix

        static string Pick(string[] o) { return o[UnityEngine.Random.Range(0, o.Length)]; }

        static readonly string[] HubHello =
        {
            "Tomix, Grand Mixing Tome! Mind the scorch marks. And the smell. Mostly the smell.",
            "Ah, a test subj- a valued customer! Which reagent shall we admire today?",
            "Tomi catalogues spells. I improve them. Loudly.",
            "Note to self: the last fusion only exploded a LITTLE. Progress!",
            "Every element goes into every other element, given enough heat and enough nerve.",
        };

        static readonly string[] RunHello =
        {
            "Psst! Two arcana and a little gold, and I'll mix you something wonderful. Probably wonderful.",
            "I followed you down here. Tomi says I'm banned from experimenting in the library.",
            "Fire into ice? Thunder into stone? Hand them over, I'm itching to stir something!",
            "Fresh reagents! Oh, you've brought fresh reagents!",
        };

        static readonly string[] Mixed =
        {
            "Ha HA! It lives! ...the arcana, I mean. Obviously.",
            "Beautiful. Unstable, but beautiful.",
            "Write that one down! No, wait, I'm the book. I'll write it down.",
            "Smell that? That's the smell of SCIENCE. And a bit of singed paper.",
        };

        internal static void SayMixed() { RivalSpeech.Say(Name, Pick(Mixed), Gold, 3f); }

        // v1.1.7: player guidance. The label under his name says what he's for; the first two times his book opens in a
        // run (and the first time at home) he explains instead of a joke. Counted in the progress file.
        internal static bool AnyInfused
        {
            get { foreach (string id in InfusionUnlocks.UnlockedIds) if (InfusionUnlocks.Versions(id).Count > 0) return true; return false; }
        }

        internal static string Subtitle
        {
            get
            {
                if (TomiInfusion.InRun) return "Interact: infuse your arcana";
                return AnyInfused ? "Interact: choose infused versions" : "infuses arcana during runs";
            }
        }

        static string Guide()
        {
            if (TomiInfusion.InRun)
            {
                if (Progress.GetInt("guide.tomix.run") >= 2) return null;
                Progress.AddInt("guide.tomix.run", 1);
                return "Here's how it works! Point at the arcana you want to KEEP and press I (or an arcana button). Then point at one to SACRIFICE: its element goes into the first. The bar up top walks you through it!";
            }
            if (Progress.GetBool("guide.tomix.home")) return null;
            Progress.SetBool("guide.tomix.home", true);
            return AnyInfused
                ? "In here you pick which version of each infused arcana you take on your next run: open an element, point at it and press I."
                : "Nothing infused yet! Find me beside the arcana merchant during a run, bring two arcana and a little gold, and we'll mix something.";
        }

        // Make a spellbook NPC into Tomix.
        internal static void Make(SpellBookNpc npc)
        {
            if (npc == null || npc.GetComponent<TomixMark>() != null) return;
            npc.gameObject.AddComponent<TomixMark>();
            npc.name = "HB_Tomix";
            Plugin.Log.LogInfo("TOMIX is here at " + (Vector2)npc.transform.position);
        }

        internal static bool IsTomix(SpellBookNpc npc) { return npc != null && npc.GetComponent<TomixMark>() != null; }

        // His interaction: his own line, then his book.
        internal static bool Interact(SpellBookNpc npc)
        {
            try
            {
                PlayerRoomUI room = PlayerRoomUI.CurrentUI;
                if (room == null || room.AnyUIOpen) return false;
                Player p = Traverse.Create(npc).Field("player").GetValue() as Player ?? Elites.Player0;
                if (p == null) return false;
                string guide = Guide();
                if (guide != null) RivalSpeech.Say(Name, guide, Gold, 7f);
                else RivalSpeech.Say(Name, Pick(TomiInfusion.InRun ? RunHello : HubHello), Gold, 3.5f);
                openedByTomix = true;
                try { if (npc.anim != null) npc.anim.Play("Straighten", 0, 0f); } catch (Exception) { }
                room.OpenSpellBook(p, npc.transform.position);
                Plugin.Log.LogInfo("TOMIX opened his book");
            }
            catch (Exception ex) { openedByTomix = false; Plugin.Log.LogWarning("TOMIX could not open his book: " + ex.Message); }
            return false;
        }

        // In the Hub: beside Tomi, once per visit.
        // v1.1.2: across from Tomi. Tomi hovers over a planter; the matching planter nearby (same sprite) gets Tomix,
        // at the same offset. Elsewhere it waits for Tomi; in the Hub, Tomix takes his own planter after a few seconds whether Tomi has beamed in or not (v1.1.6). Fallback: 3 to his right.
        static readonly Vector2 HubTomiSpot = new Vector2(14f, 8f);

        internal static IEnumerator BesideTomi()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            SpellBookNpc tomi = null;
            // v1.1.6: Tomi beams into the Hub on his own schedule (once well past 10s, and Tomix never came): wait as long
            // as you stay in this scene. One cheap lookup every half second.
            bool hub = scene == "Hub";
            for (float t = 0f; t < 900f && tomi == null; t += 0.5f)
            {
                yield return new WaitForSeconds(0.5f);
                if (!Plugin.InfusionEnabled.Value || !TomiInfusion.AtHome || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != scene) yield break;
                foreach (SpellBookNpc s in UnityEngine.Object.FindObjectsOfType<SpellBookNpc>())
                {
                    if (IsTomix(s)) yield break; // already here
                    if (tomi == null) tomi = s;
                }
                if (hub && tomi == null && t >= 6f) break; // the Hub's Tomi has a fixed spot: don't wait for him
            }
            if (tomi == null && !hub) { Plugin.Log.LogInfo("TOMIX: no Tomi in " + scene); yield break; }
            // The Hub's planters are built from small pieces the search can't pair, so the Hub uses the measured spot:
            // the matching planter is about 8 units to Tomi's right; the game always puts the Hub's Tomi at (14, 8)
            // (SkillStoreItem.SpawnTomi), so Tomix needs no Tomi there. Elsewhere (your house) the search, then a fallback.
            Vector2 tomiAt = tomi != null ? (Vector2)tomi.transform.position : HubTomiSpot;
            Vector2 at = hub ? tomiAt + new Vector2(8.1f, 0f) : Opposite(tomi);
            SpellBookNpc spawned = TomiInfusion.SpawnAt(at, false);
            if (spawned != null)
            {
                Make(spawned);
                Beam(at); // v1.1.6: the game's own arrival beam, as SkillStoreItem.SpawnTomi plays it for Tomi
                if (hub) BreakTree(at);
            }
            Plugin.Log.LogInfo("TOMIX placed in " + scene + " at " + at + (tomi != null ? " (Tomi at " + tomiAt + ")" : " (Tomi not here yet)"));
        }

        // v1.1.6: the beam Tomi arrives in (SkillStoreItem.SpawnTomi plays the pooled "TeleportEffect" over his spot,
        // then a one-frame hit breaks the planter tree), played the same way over Tomix.
        static void Beam(Vector2 at)
        {
            try
            {
                AnimEffect fx = PoolManager.GetPoolItem<AnimEffect>("TeleportEffect");
                if (fx != null) fx.Play(at, string.Empty, 0f, default(Vector2), 1f, 1f, null);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("TOMIX beam: " + ex.Message); ArcanosBridge.Fx("Teletransporte", at); }
        }

        // The planter tree where Tomix lands breaks, as Tomi's did (the game's own Tree.Break: wood and leaves fly).
        static void BreakTree(Vector2 at)
        {
            try
            {
                global::Tree best = null;
                float bestD = 4.5f;
                foreach (global::Tree t in UnityEngine.Object.FindObjectsOfType<global::Tree>())
                {
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    float d = Vector2.Distance(t.transform.position, at);
                    if (d < bestD) { bestD = d; best = t; }
                }
                if (best == null) { Plugin.Log.LogInfo("TOMIX: no tree where he lands"); return; }
                Traverse.Create(best).Method("Break").GetValue();
                Plugin.Log.LogInfo("TOMIX broke the tree " + best.name + " (" + bestD.ToString("0.0") + " away)");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("TOMIX tree: " + ex.Message); }
        }


        static readonly string[] NotStands ={ "arrow", "pickup", "shadow", "prompt", "icon", "glow", "light", "halo", "emote", "cursor", "card" };

        static Vector2 Opposite(SpellBookNpc tomi)
        {
            Vector2 tp = tomi.transform.position;
            try
            {
                SpriteRenderer[] all = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>();
                // What Tomi hovers over: big-ish scenery sprites under him (not arrows, pickups, shadows, UI bits).
                List<SpriteRenderer> stands = new List<SpriteRenderer>();
                foreach (SpriteRenderer sr in all)
                {
                    if (sr == null || sr.sprite == null || !sr.enabled || sr.transform.IsChildOf(tomi.transform) || sr.GetComponentInParent<Entity>() != null || sr.GetComponentInParent<Canvas>() != null) continue;
                    string n = sr.sprite.name.ToLowerInvariant() + " " + sr.name.ToLowerInvariant();
                    bool bad = false;
                    foreach (string b in NotStands) if (n.Contains(b)) { bad = true; break; }
                    if (bad) continue;
                    Vector3 c = sr.bounds.center;
                    float area = sr.bounds.size.x * sr.bounds.size.y;
                    if (area < 1.2f || area > 30f || Mathf.Abs(c.x - tp.x) > 2.5f || c.y > tp.y + 0.3f || c.y < tp.y - 4f) continue;
                    stands.Add(sr);
                }
                stands.Sort((a, b) => (b.bounds.size.x * b.bounds.size.y).CompareTo(a.bounds.size.x * a.bounds.size.y));
                List<string> tried = new List<string>();
                foreach (SpriteRenderer stand in stands)
                {
                    tried.Add(stand.sprite.name);
                    SpriteRenderer twin = null;
                    float bestD = float.MaxValue;
                    foreach (SpriteRenderer sr in all)
                    {
                        if (sr == null || sr == stand || sr.sprite == null || sr.sprite.name != stand.sprite.name) continue;
                        float dy = Mathf.Abs(sr.bounds.center.y - stand.bounds.center.y), d = Vector2.Distance(sr.bounds.center, stand.bounds.center);
                        if (dy > 1.5f || d < 3.5f || d > 18f) continue;
                        if (d < bestD) { bestD = d; twin = sr; }
                    }
                    if (twin == null) continue;
                    Plugin.Log.LogInfo("TOMIX: Tomi floats over " + stand.sprite.name + "; its twin is " + bestD.ToString("0.0") + " away (tried " + string.Join(", ", tried.ToArray()) + ")");
                    return (Vector2)twin.bounds.center + (tp - (Vector2)stand.bounds.center);
                }
                Plugin.Log.LogInfo("TOMIX: no twin for what Tomi floats over (candidates: " + (tried.Count > 0 ? string.Join(", ", tried.ToArray()) : "none") + ")");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("TOMIX placement: " + ex.Message); }
            return tp + new Vector2(3f, 0f);
        }
    }

    [HarmonyPatch(typeof(SpellBookNpc), "Interacted")]
    static class TomixInteractPatch
    {
        static bool Prefix(SpellBookNpc __instance) { return !Tomix.IsTomix(__instance) || Tomix.Interact(__instance); }
    }

    // v1.1.2: Tomix's book reads as his: while it's open, "Arcana" in the book's labels becomes "Infusions", and each
    // element's "collected / total" count shows what he can work with (v1.1.11: in runs too; see ApplyCounts). Tomi uses the
    // same book screen, so everything changed is put back when it's his book again.
    internal class TomixBookText : MonoBehaviour
    {
        readonly Dictionary<UnityEngine.UI.Text, string> original = new Dictionary<UnityEngine.UI.Text, string>();
        readonly Dictionary<UnityEngine.UI.Text, string> written = new Dictionary<UnityEngine.UI.Text, string>();
        List<UnityEngine.UI.Text> texts = new List<UnityEngine.UI.Text>();
        SpellBookUI cachedFor;
        float nextScan;
        static readonly System.Text.RegularExpressions.Regex Arcana = new System.Text.RegularExpressions.Regex("arcana", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        void Scan(SpellBookUI ui)
        {
            texts = new List<UnityEngine.UI.Text>();
            Component sb = Traverse.Create(ui).Field("sbRef").GetValue() as Component;
            if (sb != null) texts.AddRange(sb.GetComponentsInChildren<UnityEngine.UI.Text>(true));
            foreach (UnityEngine.UI.Text t in ui.GetComponentsInChildren<UnityEngine.UI.Text>(true)) if (!texts.Contains(t)) texts.Add(t);
            cachedFor = ui;
            nextScan = Time.unscaledTime + 1f;
        }

        // v1.1.11: the element page's counters (SBElementPageUI.eleCounterDict, one Text per element, normally
        // "collected / total") show what Tomix can work with on each page: in a run, how many arcana you can fuse there
        // (yours and the merchant's shelf, the same list the book shows); at home, how many have infused versions.
        Dictionary<ElementType, int> counts;
        float countsAt = -10f;

        Dictionary<ElementType, int> Counts()
        {
            if (counts != null && Time.unscaledTime - countsAt < 0.5f) return counts;
            countsAt = Time.unscaledTime;
            counts = new Dictionary<ElementType, int>();
            Player p = Elites.Player0;
            HashSet<string> ids = TomiInfusion.BookFilter(p);
            if (p == null || ids == null || p.skillsDict == null) return counts;
            foreach (string id in ids)
            {
                Player.SkillState s;
                if (!p.skillsDict.TryGetValue(id, out s) || s == null) continue; // v2.2.0: signatures count too
                int n; counts.TryGetValue(s.element, out n); counts[s.element] = n + 1;
            }
            return counts;
        }

        void ApplyCounts(SpellBookUI ui)
        {
            try
            {
                object sbRef = Traverse.Create(ui).Field("sbRef").GetValue();
                object page = sbRef != null ? Traverse.Create(sbRef).Field("elementPage").GetValue() : null;
                Dictionary<ElementType, UnityEngine.UI.Text> texts2 = page != null ? Traverse.Create(page).Field("eleCounterDict").GetValue() as Dictionary<ElementType, UnityEngine.UI.Text> : null;
                if (texts2 == null) return;
                Dictionary<ElementType, int> c = Counts();
                bool run = TomiInfusion.InRun;
                foreach (KeyValuePair<ElementType, UnityEngine.UI.Text> kv in texts2)
                {
                    UnityEngine.UI.Text t = kv.Value;
                    if (t == null) continue;
                    int n; c.TryGetValue(kv.Key, out n);
                    string next = n + (run ? " to fuse" : " infused");
                    if (t.text == next) continue;
                    if (!written.ContainsKey(t) || t.text != written[t]) original[t] = t.text; // the game's own count
                    written[t] = next;
                    t.text = next;
                }
            }
            catch (Exception) { }
        }

        void LateUpdate()
        {
            SpellBookUI ui = TomiInfusion.UI;
            bool tomix = TomiInfusion.TomixOpen;
            if (!tomix) { Restore(); counts = null; return; }
            ApplyCounts(ui);
            if (ui != cachedFor || Time.unscaledTime > nextScan) Scan(ui);
            foreach (UnityEngine.UI.Text t in texts)
            {
                if (t == null || string.IsNullOrEmpty(t.text)) continue;
                string w;
                if (written.TryGetValue(t, out w) && t.text == w) continue; // ours, still shown
                string cur = t.text, next = null;
                if (Arcana.IsMatch(cur)) next = Arcana.Replace(cur, m => m.Value == m.Value.ToUpperInvariant() ? "INFUSIONS" : "Infusions");
                if (next == null || next == cur) continue;
                original[t] = cur; // the game's text (it rewrites labels as you browse: the latest one is kept)
                written[t] = next;
                t.text = next;
            }
        }

        void Restore()
        {
            if (written.Count == 0) return;
            foreach (KeyValuePair<UnityEngine.UI.Text, string> kv in written)
                if (kv.Key != null && kv.Key.text == kv.Value) kv.Key.text = original[kv.Key];
            written.Clear();
            original.Clear();
        }
    }
}
