using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WolHybridBosses
{
    // v0.7.0: Arcana infusion (ROADMAP 6). During a run the player picks an arcana to keep and one to sacrifice; the
    // kept arcana takes the sacrificed one's element: damage type and status, +10% damage (never stacking), and its
    // look (the recolour engine) and icon. Re-infusing replaces. Infused arcana also turn up rarely as drops and in
    // the arcana merchant's stock. Run only: cleared in the Hub.
    //
    // Where (v0.7.1): Tomi comes to the arcana merchant on every shop visit, and infusing happens in his spellbook menu
    // (TomiInfusion). Cost: the sacrificed arcana plus gold (80 + 40 per tier). Infused versions stay unlocked and can
    // be chosen per arcana at Tomi in the Hub (InfusionUnlocks).
    internal static class Infusion
    {
        internal static float DamageBonus { get { return AlchemyRelics.Catalyst ? 1.20f : 1.10f; } } // v2.4.3: the Catalyst relic
        internal static ElementType? ForcedElement; // v0.8.0: set while an infusion trial runs (TrialEvent)
        static readonly Dictionary<string, ElementType> infused = new Dictionary<string, ElementType>();
        static readonly Dictionary<string, string> pending = new Dictionary<string, string>(); // pre-infused drops / stock until picked up: "Fire", "Fire+Ice" or "Pure" (v2.3.13)
        static readonly HashSet<AttackInfo> done = new HashSet<AttackInfo>();
        // v0.9.16: dual infusion (late run): a second element; the arcana's casts alternate between the two.
        static readonly Dictionary<string, ElementType> second = new Dictionary<string, ElementType>();
        static readonly Dictionary<AttackInfo, ElementType> dualPick = new Dictionary<AttackInfo, ElementType>();
        static readonly Dictionary<string, int> dualCount = new Dictionary<string, int>();

        // From the third section of the castle (or any later loop) on.
        internal static bool DualAllowed { get { return GameController.tierCount >= 2 || GameController.loopCount >= 1; } }
        // v2.3.18: the Shade's poison pools: while you stand in one, every infused / dual version is suspended (your
        // arcana cast plain; Pure ones only lose their status chance). Set by ShadePools.
        internal static bool Drained;

        // v2.3.13: the versions chosen at Tomix apply directly only at home; a run copies them onto its starting loadout.
        static bool AtHomeChoices { get { return !TomiInfusion.InRun; } }
        internal static bool InfusedThisRun(string skillID) { return !string.IsNullOrEmpty(skillID) && infused.ContainsKey(skillID); }
        // The second element of a dual: this run's dual infusion; else (when not infused this run) the pair chosen at
        // Tomi in the Hub; else a dual version rolled for this run (v0.9.18).
        internal static bool TryGetSecond(string skillID, out ElementType el)
        {
            el = ElementType.Neutral;
            if (string.IsNullOrEmpty(skillID) || plain.Contains(skillID) || (Drained && !pending.ContainsKey(skillID))) return false;
            if (second.TryGetValue(skillID, out el)) return true;
            string offered; // v2.3.13: a dual card on offer (drop / shop), not yet picked up
            if (!infused.ContainsKey(skillID) && pending.TryGetValue(skillID, out offered)) { ElementType? o2 = PickSecond(offered); if (o2.HasValue) { el = o2.Value; return true; } return false; }
            if (infused.ContainsKey(skillID)) return false;
            string shuffled;
            if (runPick.TryGetValue(skillID, out shuffled)) { ElementType? s2 = PickSecond(shuffled); if (s2.HasValue) { el = s2.Value; return true; } return false; }
            if (AtHomeChoices && InfusionUnlocks.SelectedRaw(skillID) != null) // v2.3.13: in a run, only the starting loadout keeps it (runPick)
            {
                ElementType? s = InfusionUnlocks.SelectedSecond(skillID);
                if (s.HasValue) { el = s.Value; return true; }
                return false;
            }
            ElementType[] rolled;
            if (runDual.TryGetValue(skillID, out rolled)) { el = rolled[1]; return true; }
            return false;
        }

        internal static void SetSecond(string skillID, ElementType el)
        {
            second[skillID] = el;
            InfusionUnlocks.Unlock(skillID, el); // the single version of that element unlocks too
            Plugin.Log.LogInfo("INFUSION " + skillID + " dual: " + Name(infused[skillID]) + " / " + Name(el));
        }

        internal static bool Any { get { return infused.Count > 0 || pending.Count > 0 || runDual.Count > 0 || runPick.Count > 0 || InfusionUnlocks.AnySelected; } }

        // v0.9.18: dual versions rolled for this run (arcana with 2+ unlocked versions and no version chosen at Tomi).
        static readonly Dictionary<string, ElementType[]> runDual = new Dictionary<string, ElementType[]>();

        // v0.9.19: versions rolled by Nocturne's shuffle (paid randomized build): skill ID -> "" (original), "Fire" or
        // "Fire+Ice". They win over your Tomi choice for that run.
        static readonly Dictionary<string, string> runPick = new Dictionary<string, string>();

        internal static void ClearRunDuals() { runDual.Clear(); runPick.Clear(); plain.Clear(); Albedo.ClearRun(); }

        internal static void RollShuffled(Player p, bool preferInfused = false)
        {
            if (p == null || p.assignedSkills == null || !Plugin.InfusionEnabled.Value) return;
            List<string> names = new List<string>();
            foreach (Player.SkillState s in p.assignedSkills)
            {
                if (s == null || string.IsNullOrEmpty(s.skillID)) continue;
                List<string> opts = InfusionUnlocks.Options(s.skillID);
                if (opts.Count <= 1) continue;
                // v1.1.0: Nocturne's Alchemist preset lands on an infused / dual version whenever there is one.
                string pick = preferInfused ? opts[UnityEngine.Random.Range(1, opts.Count)] : opts[UnityEngine.Random.Range(0, opts.Count)];
                runPick[s.skillID] = pick;
                runDual.Remove(s.skillID);
                if (pick.Length > 0) names.Add(IntroUI.SkillName(s.skillID) + " (" + InfusionUnlocks.Label(pick) + ")");
            }
            Plugin.Log.LogInfo("INFUSION Nocturne's shuffle rolled versions: " + (names.Count > 0 ? string.Join(", ", names.ToArray()) : "all original"));
            if (names.Count > 0) IntroUI.Show("Shuffled versions", string.Join("  ·  ", names.GetRange(0, Mathf.Min(3, names.Count)).ToArray()) + (names.Count > 3 ? "  ·  ..." : ""), new Color(1f, 0.82f, 0.3f), null, 4f);
        }

        static ElementType? PickFirst(string raw) { if (string.IsNullOrEmpty(raw)) return null; int plus = raw.IndexOf('+'); return InfusionUnlocks.FromName(plus >= 0 ? raw.Substring(0, plus) : raw); }
        static ElementType? PickSecond(string raw) { int plus = raw != null ? raw.IndexOf('+') : -1; return plus >= 0 ? InfusionUnlocks.FromName(raw.Substring(plus + 1)) : null; }

        // v2.3.13: the loadout last seen at home (noted by BountyBoard), in case the run's first frame has no player yet.
        static List<string> homeLoadout = new List<string>();
        static float homeNoted;
        internal static void NoteHomeLoadout()
        {
            if (Time.unscaledTime < homeNoted) return;
            homeNoted = Time.unscaledTime + 0.5f;
            List<string> l = LoadoutOf(Elites.Player0);
            if (l.Count > 0) homeLoadout = l;
        }

        static List<string> LoadoutOf(Player p)
        {
            List<string> loadout = new List<string>();
            if (p != null && p.assignedSkills != null)
                foreach (Player.SkillState s in p.assignedSkills)
                    if (s != null && !string.IsNullOrEmpty(s.skillID) && !loadout.Contains(s.skillID)) loadout.Add(s.skillID);
            return loadout;
        }

        internal static void RollRunDuals()
        {
            runDual.Clear();
            if (!Plugin.InfusionEnabled.Value) return;
            // v2.3.13: your Tomix choices go with the loadout you start the run with, and only with it: arcana found or
            // bought in the run take their version from the drop / shop roll (VersionRoll).
            List<string> loadout = LoadoutOf(Elites.Player0);
            if (loadout.Count == 0) loadout = new List<string>(homeLoadout); // the player not set up yet on the run's first frame: the loadout last seen at home
            int kept = 0;
            foreach (string id in loadout)
            {
                string raw = InfusionUnlocks.SelectedRaw(id);
                if (raw == null || runPick.ContainsKey(id) || plain.Contains(id)) continue;
                runPick[id] = raw; kept++;
            }
            Plugin.Log.LogInfo("INFUSION run start: " + kept + " Tomix choice(s) kept on the starting loadout (" + loadout.Count + " arcana)");
            // v2.3.14: the random run duals (15% per arcana left original) are gone: you start exactly as you chose.
        }

        // This run's infusion, else the version chosen at Tomi in the Hub (an unlocked infused version).
        internal static bool TryGet(string skillID, out ElementType el)
        {
            el = ElementType.Neutral;
            if (string.IsNullOrEmpty(skillID) || plain.Contains(skillID) || Drained) return false;
            if (infused.TryGetValue(skillID, out el)) return true;
            string shuffled;
            if (runPick.TryGetValue(skillID, out shuffled)) { ElementType? f = PickFirst(shuffled); if (f.HasValue) { el = f.Value; return true; } return false; }
            ElementType? chosen = AtHomeChoices ? InfusionUnlocks.Selected(skillID) : null; // v2.3.13: in a run, only the starting loadout keeps it (runPick)
            if (chosen.HasValue) { el = chosen.Value; return true; }
            ElementType[] rolled;
            if (runDual.TryGetValue(skillID, out rolled)) { el = rolled[0]; return true; }
            return false;
        }

        // Infused or about to be (shown on the card / icon either way).
        internal static bool TryGetShown(string skillID, out ElementType el)
        {
            if (TryGet(skillID, out el)) return true;
            string raw;
            if (string.IsNullOrEmpty(skillID) || !pending.TryGetValue(skillID, out raw)) return false;
            ElementType? f = PickFirst(raw);
            if (!f.HasValue) return false; // Pure: IsPure covers it
            el = f.Value; return true;
        }

        // v1.1.9: arcana un-infused at Tomix this run: back to their own element whatever else would apply (this run's
        // infusion, a drop, your Hub version, a rolled dual or Nocturne's pick), until infused again or the run ends.
        static readonly HashSet<string> plain = new HashSet<string>();

        // v2.0.0: the arcana is Pure right now: chosen Pure at Tomix (or rolled Pure by Nocturne), and not infused or
        // un-infused this run (a run infusion replaces it, U makes it plain).
        internal static bool IsPure(string skillID)
        {
            if (string.IsNullOrEmpty(skillID) || plain.Contains(skillID) || infused.ContainsKey(skillID)) return false;
            string shuffled;
            if (runPick.TryGetValue(skillID, out shuffled)) return shuffled == InfusionUnlocks.PureRaw;
            if (pending.TryGetValue(skillID, out shuffled)) return shuffled == InfusionUnlocks.PureRaw; // v2.3.13: a Pure card on offer
            return AtHomeChoices && InfusionUnlocks.SelectedRaw(skillID) == InfusionUnlocks.PureRaw;
        }

        // v2.1.0: an infused drop / stock element: the Infused stage's pair when on one, else any other element.
        internal static ElementType StageOrRandom(string skillID)
        {
            ElementType? s = InfusedStages.DropElement(skillID);
            return s.HasValue ? s.Value : RandomOther(skillID);
        }

        // v2.3.0 (the Philosopher's Stone): a run-only version (e.g. Pure) whatever is unlocked, and its release.
        internal static void SetRunPick(string skillID, string raw)
        {
            if (string.IsNullOrEmpty(skillID)) return;
            plain.Remove(skillID); infused.Remove(skillID); second.Remove(skillID); runDual.Remove(skillID);
            runPick[skillID] = raw;
        }

        internal static void ClearRunPick(string skillID, string raw)
        {
            string cur;
            if (!string.IsNullOrEmpty(skillID) && runPick.TryGetValue(skillID, out cur) && cur == raw) runPick.Remove(skillID);
        }

        // v1.1.13 (test key): a dual for this run without unlocking anything.
        internal static void TestDual(string skillID, ElementType a, ElementType b)
        {
            if (string.IsNullOrEmpty(skillID)) return;
            plain.Remove(skillID); pending.Remove(skillID);
            infused[skillID] = a; second[skillID] = b;
            Plugin.Log.LogInfo("INFUSION test dual " + skillID + ": " + Name(a) + " / " + Name(b));
        }

        internal static bool Unfuse(string skillID)
        {
            ElementType el;
            bool pure = IsPure(skillID);
            if (string.IsNullOrEmpty(skillID) || (!TryGet(skillID, out el) && !pure)) return false;
            infused.Remove(skillID); second.Remove(skillID); runPick.Remove(skillID); runDual.Remove(skillID); pending.Remove(skillID);
            plain.Add(skillID);
            Plugin.Log.LogInfo("INFUSION " + skillID + " un-infused for this run (was " + (pure ? "Pure" : Name(el)) + ")");
            return true;
        }

        internal static void Set(string skillID, ElementType el)
        {
            plain.Remove(skillID);
            infused[skillID] = el;
            pending.Remove(skillID);
            InfusionUnlocks.Unlock(skillID, el); // every infused version you get stays unlocked (choose it at Tomi in the Hub)
            Plugin.Log.LogInfo("INFUSION " + skillID + " -> " + el);
        }

        // v1.1.9: the card text for an infused version.
        internal static string Effect(ElementType el)
        {
            switch (Name(el))
            {
                case "Fire": return "burns";
                case "Water": case "Ice": return "freezes";
                case "Earth": return "poisons";
                case "Wind": return "slows";
                case "Thunder": return "shocks";
                case "Chaos": return "inflicts Chaos";
                case "Radiant": return "Radiant damage";
                case "Prism": return "cycles the five elements cast by cast";
            }
            return null;
        }

        internal static string Describe(string skillID, ElementType el)
        {
            string hex = ColorUtility.ToHtmlStringRGB(ColorOf(el));
            ElementType el2;
            string bonus = WhiteMantle.Active ? "+" + Mathf.RoundToInt((DamageBonus * WhiteMantle.DamageBonus - 1f) * 100f) + "% damage (White Mantle)" : "+" + Mathf.RoundToInt((DamageBonus - 1f) * 100f) + "% damage";
            if (TryGetSecond(skillID, out el2))
            {
                string hex2 = ColorUtility.ToHtmlStringRGB(ColorOf(el2));
                return "<color=#" + hex + ">" + Name(el) + "</color> / <color=#" + hex2 + ">" + Name(el2) + "</color> dual: alternates each cast (" + Effect(el) + ", " + Effect(el2) + ")  ·  " + bonus
                    + "\n<color=#" + hex2 + ">Signature:</color> both elements at once (" + Mathf.RoundToInt(DualSignature.FirstShare * 100f) + "% " + Name(el) + ", " + Mathf.RoundToInt((1f - DualSignature.FirstShare) * 100f) + "% " + Name(el2) + ")";
            }
            string what = Effect(el);
            return "<color=#" + hex + ">" + Name(el) + "-infused:</color> " + (what != null ? what + "  ·  " : "") + bonus;
        }

        internal static void SetPending(string skillID, ElementType el) { SetPendingRaw(skillID, Name(el)); }

        // v2.3.13: any version on offer: a single element, a dual pair "A+B" or Pure.
        internal static void SetPendingRaw(string skillID, string raw)
        {
            if (string.IsNullOrEmpty(skillID) || string.IsNullOrEmpty(raw) || infused.ContainsKey(skillID)) return;
            pending[skillID] = raw;
            Plugin.Log.LogInfo("INFUSION pre-infused " + skillID + " (" + InfusionUnlocks.Label(raw) + ") on offer");
        }

        internal static void RemovePending(string skillID) { if (skillID != null) pending.Remove(skillID); }
        internal static bool HasPending(string skillID) { return skillID != null && pending.ContainsKey(skillID); }

        internal static void PickedUp(string skillID)
        {
            string raw;
            if (string.IsNullOrEmpty(skillID) || !pending.TryGetValue(skillID, out raw)) return;
            pending.Remove(skillID);
            if (raw == InfusionUnlocks.PureRaw) { SetRunPick(skillID, raw); Plugin.Log.LogInfo("INFUSION " + skillID + " picked up Pure"); return; } // v2.3.13
            ElementType? a = PickFirst(raw), b = PickSecond(raw);
            if (!a.HasValue) return;
            Set(skillID, a.Value);
            if (b.HasValue && Name(b.Value) != Name(a.Value)) SetSecond(skillID, b.Value);
        }

        internal static void Clear()
        {
            AurumInfusion.Clear(); // v2.4.53: gilding is for one run
            NecroInfusion.Clear(); // v2.4.60: rot too
            if (infused.Count == 0 && pending.Count == 0 && second.Count == 0 && plain.Count == 0) return;
            infused.Clear(); pending.Clear(); done.Clear(); second.Clear(); dualPick.Clear(); dualCount.Clear(); plain.Clear();
            Albedo.ClearRun();
            Plugin.Log.LogInfo("INFUSION cleared (new run)");
        }

        // ---------- elements ----------

        // The elements an infusion can give, with their names (Radiant / Prism only with Arcanos, and only from an
        // arcana the player owns, so already unlocked).
        internal static string Name(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: return "Fire";
                case ElementType.Water: return "Water";
                case ElementType.Ice: return "Ice";
                case ElementType.Earth: case ElementType.Plant: case ElementType.Poison: return "Earth";
                case ElementType.Air: return "Wind";
                case ElementType.Lightning: return "Thunder";
                case ElementType.Chaos: return "Chaos";
            }
            ElementType? ra = ArcanosBridge.ElementFor(StageVariant.Radiant), pr = ArcanosBridge.ElementFor(StageVariant.Prism);
            if (ra.HasValue && el == ra.Value) return "Radiant";
            if (pr.HasValue && el == pr.Value) return "Prism";
            return el.ToString();
        }

        internal static Color ColorOf(ElementType el)
        {
            string key = RampKey(el);
            if (key == "Chaos") return ElementalGiants.ElementColor("Chaos"); // v0.9.15: the same dark purple everywhere
            if (key != null) return ElementRamps.Mid(key);
            return Name(el) == "Prism" ? new Color(1f, 0.55f, 0.9f) : Color.white;
        }

        // v0.9.18: an arcana's shown colour: a dual version's is the mix of both elements.
        internal static Color ShownColour(string skillID, ElementType el)
        {
            ElementType el2;
            return TryGetSecond(skillID, out el2) ? Color.Lerp(ColorOf(el), ColorOf(el2), 0.5f) : ColorOf(el);
        }

        internal static string RampKey(ElementType el)
        {
            string k = ElementRamps.ForElement(el);
            if (k != null) return k;
            return Name(el) == "Radiant" ? "Radiant" : null;
        }

        static bool Same(ElementType a, ElementType b) { return Name(a) == Name(b); }

        // The element a player arcana deals now (its infusion, else its own).
        internal static ElementType CurrentElement(Player.SkillState s)
        {
            ElementType el;
            return s != null && TryGet(s.skillID, out el) ? el : (s != null ? s.element : ElementType.Neutral);
        }

        // A random element other than the arcana's own, for pre-infused drops / stock.
        internal static ElementType RandomOther(string skillID)
        {
            ElementType own = ElementType.Neutral;
            ArcanaDef d = ArcanaCatalog.Get(skillID);
            if (d != null)
                switch (d.Element)
                {
                    case "Flame": own = ElementType.Fire; break;
                    case "Frost": own = ElementType.Water; break;
                    case "Earth": own = ElementType.Earth; break;
                    case "Wind": own = ElementType.Air; break;
                    case "Thunder": own = ElementType.Lightning; break;
                    case "Chaos": own = ElementType.Chaos; break;
                }
            List<ElementType> options = new List<ElementType> { ElementType.Fire, ElementType.Water, ElementType.Ice, ElementType.Earth, ElementType.Air, ElementType.Lightning };
            if (UnityEngine.Random.value < 0.15f) options.Add(ElementType.Chaos);
            options.RemoveAll(e => Same(e, own) || (own == ElementType.Water && e == ElementType.Ice));
            return options[UnityEngine.Random.Range(0, options.Count)];
        }

        // ---------- the player's attacks ----------

        internal static bool IsPlayersAttack(Attack atk)
        {
            if (atk == null || atk.atkInfo == null) return false;
            if (OwnerContext.Current != null || OwnerContext.OwnerOf(atk) != null) return false; // an enemy casting the same arcana
            if (atk.atkInfo.entity is Player) return true;
            return atk.atkInfo.entity == null && atk.atkInfo.skillCategory == "Player" && atk.GetComponentInParent<Enemy>() == null;
        }

        // SetAttackInfo postfix (VariantAttackPatch): an infused arcana's attack takes its element, status, +10%
        // damage (once per attack info: re-infusing never stacks it) and the element's look.
        internal static bool ApplyToAttack(Attack atk)
        {
            bool forced = ForcedElement.HasValue;
            if ((!Any && !forced) || !IsPlayersAttack(atk)) return false;
            if (!forced && IsPure(atk.atkInfo.skillID)) { Albedo.OnCast(atk); return true; } // v2.0.0: its element is chosen per hit
            ElementType el;
            // v0.8.0: an infusion trial forces every arcana into its element (no damage bonus); otherwise the
            // arcana's own infusion.
            if (forced) el = ForcedElement.Value;
            else if (!TryGet(atk.atkInfo.skillID, out el)) return false;
            AttackInfo info = atk.atkInfo;
            // v0.9.16: a dual-infused arcana alternates its two elements cast by cast (decided once per attack info).
            ElementType el2;
            string dualKey = null;
            if (!info.isUltimate) DualSignature.Unmark(info); // a reused info from an earlier signature
            // v1.1.13: a dual arcana's SIGNATURE uses both elements at once: the first element's hit and status, both
            // elements' colours, and a follow-up in the second element (DualSignature splits the damage between them).
            // Its regular casts still alternate.
            if (!forced && info.isUltimate && TryGetSecond(info.skillID, out el2) && Name(el) != "Prism" && Name(el2) != "Prism")
            {
                DualSignature.Mark(info, el, el2);
                string ka = RampKey(el), kb = RampKey(el2);
                if (ka != null && kb != null && ka != kb) dualKey = ka + "+" + kb;
            }
            else if (!forced && TryGetSecond(info.skillID, out el2))
            {
                ElementType pick;
                if (!dualPick.TryGetValue(info, out pick))
                {
                    int n;
                    dualCount.TryGetValue(info.skillID, out n);
                    dualCount[info.skillID] = n + 1;
                    pick = PactModifiers.Unstable ? (UnityEngine.Random.value < 0.5f ? el : el2) : n % 2 == 0 ? el : el2; // v2.4.3: Pact, Unstable Mixture
                    if (dualPick.Count > 8192) dualPick.Clear();
                    dualPick[info] = pick;
                }
                el = pick;
            }
            string name = Name(el);
            if (done.Add(info))
            {
                if (done.Count > 8192) done.Clear();
                float chance = Mathf.Max(Mathf.Max(info.burnChance, info.slowChance), Mathf.Max(Mathf.Max(info.poisonChance, info.shockChance), Mathf.Max(info.freezeChance, info.chaosChance)));
                int level = Mathf.Max(1, Mathf.Max(Mathf.Max(info.burnLevel, info.slowLevel), Mathf.Max(info.poisonLevel, info.shockLevel)));
                if (chance <= 0f) chance = 0.15f; // a move without a status still gets a little of its new element's
                info.burnChance = info.slowChance = info.poisonChance = info.shockChance = info.freezeChance = info.chaosChance = 0f;
                if (!forced) info.damage = Mathf.Max(1, Mathf.RoundToInt(info.damage * DamageBonus));
                if (!forced && WhiteMantle.Active) info.damage = Mathf.Max(1, Mathf.RoundToInt(info.damage * WhiteMantle.DamageBonus)); // v1.1.0
                if (name == "Prism")
                {
                    // Prism, like Arcanos' own: each cast is the next of the five base elements, with its status.
                    PrismElement pe = Prism.Next(atk.atkInfo.entity != null ? (Component)atk.atkInfo.entity : atk);
                    info.elementType = pe.Type;
                    pe.ApplyStatus(info);
                    CouncilCorruption.PreviewRecolor(atk, ElementRamps.ForElement(pe.Type));
                    Recent(ElementRamps.ForElement(pe.Type), atk);
                    return true;
                }
                if (name == "Radiant")
                {
                    if (!ArcanosBridge.SetElement(atk, el)) info.elementType = el; // Arcanos' own element on a player attack, as its arcana do
                }
                else SetStatus(info, el, chance, level);
                // v2.4.3 Mercury Vial: every third cast of a dual arcana carries both elements' status.
                ElementType m1, m2;
                if (!forced && AlchemyRelics.MercuryVial && TryGet(info.skillID, out m1) && TryGetSecond(info.skillID, out m2))
                {
                    int dc; dualCount.TryGetValue(info.skillID, out dc);
                    if (dc > 0 && dc % 3 == 0) SetStatus(info, Same(el, m1) ? m2 : m1, chance, level);
                }
            }
            string key = dualKey ?? RampKey(el);
            if (key != null) { CouncilCorruption.PreviewRecolor(atk, key); PaletteFx(atk, key); }
            Recent(key, atk);
            return true;
        }

        // v1.1.2: some arcana draw their strike with the game's palette shader (Shock Assault's bolt: the player's
        // palette row), which sprite twinning skips. Its material instance gets the palette on the element's ramp.
        // Only the attack's own small object (its parent when that holds just a few parts), never a body.
        static readonly Dictionary<Material, Texture> palOriginal = new Dictionary<Material, Texture>();
        static readonly HashSet<string> palLogged = new HashSet<string>();

        internal static void PaletteFx(Attack atk, string key)
        {
            try
            {
                Transform t = atk.transform;
                Transform p = t.parent;
                if (p != null && p.childCount <= 4 && p.GetComponent<Entity>() == null && p.GetComponentInParent<Enemy>() == null) t = p;
                foreach (SpriteRenderer sr in t.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == null || !RecolorEngine.PaletteSprite(sr) || sr.GetComponentInParent<Entity>() != null) continue;
                    Material m = sr.material;
                    Texture pal;
                    if (!palOriginal.TryGetValue(m, out pal)) { pal = m.GetTexture("_Palette"); if (palOriginal.Count > 512) palOriginal.Clear(); palOriginal[m] = pal; }
                    if (pal == null) continue;
                    Texture2D twin = RecolorEngine.PaletteTwin(pal, key);
                    if (twin == null) continue;
                    m.SetTexture("_Palette", twin);
                    if (palLogged.Add(atk.atkInfo.skillID)) Plugin.Log.LogInfo("INFUSION palette strike " + atk.atkInfo.skillID + " -> " + key + " (" + sr.name + ")");
                }
            }
            catch (Exception) { }
        }

        // v1.1.2: the look of the infused cast made this frame. Effects an arcana draws apart from its attack (Shock
        // Assault's lightning line, a pooled trail emitter) take its colour from this, in the same frame.
        internal static string RecentKey;
        internal static int RecentFrame = -1;
        internal static void Recent(string key, Attack atk) { RecentKey = key; RecentFrame = Time.frameCount; InfusedFx.Note(atk, key); InfusionAccents.Cast(atk, key); } // v1.1.4: and where, for its pooled effects; v1.1.5: element accents

        internal static void SetStatus(AttackInfo info, ElementType el, float chance, int level)
        {
            info.elementType = el;
            switch (Name(el))
            {
                case "Fire": info.burnChance = chance; info.burnLevel = Mathf.Max(info.burnLevel, level); break;
                // v1.1.2: slow is the game's Air status (Health.HandleAirStatusEffect); water arcana freeze.
                case "Wind": info.slowChance = chance; info.slowLevel = Mathf.Max(info.slowLevel, level); break;
                case "Water": info.freezeChance = chance * 0.6f; break; // as Prism's water: freezing is strong
                case "Ice": info.freezeChance = chance; break;
                case "Earth": info.poisonChance = chance; info.poisonLevel = Mathf.Max(info.poisonLevel, level); break;
                case "Thunder": info.shockChance = chance; info.shockLevel = Mathf.Max(info.shockLevel, level); break;
                case "Chaos": info.chaosChance = chance; info.chaosLevel = Mathf.Max(info.chaosLevel, level); break;
            }
        }

        // v0.8.0: an enemy's attack (an infused Council member's) converted to a base element: damage type and its
        // status (the strongest existing status chance moves over), no damage bonus. Once per attack info.
        static readonly HashSet<AttackInfo> enemyDone = new HashSet<AttackInfo>();

        internal static void ConvertEnemyInfo(AttackInfo info, ElementType el)
        {
            if (info == null || !enemyDone.Add(info)) return;
            if (enemyDone.Count > 8192) enemyDone.Clear();
            float chance = Mathf.Max(Mathf.Max(info.burnChance, info.slowChance), Mathf.Max(Mathf.Max(info.poisonChance, info.shockChance), Mathf.Max(info.freezeChance, info.chaosChance)));
            int level = Mathf.Max(1, Mathf.Max(Mathf.Max(info.burnLevel, info.slowLevel), Mathf.Max(info.poisonLevel, info.shockLevel)));
            info.burnChance = info.slowChance = info.poisonChance = info.shockChance = info.freezeChance = info.chaosChance = 0f;
            if (chance > 0f) SetStatus(info, el, chance, level); else info.elementType = el;
        }

        // The game prefix for a base element ("Flame", "Frost", "Earth", "Wind", "Thunder").
        internal static string Prefix(ElementType el)
        {
            switch (Name(el))
            {
                case "Fire": return "Flame";
                case "Water": case "Ice": return "Frost";
                case "Earth": return "Earth";
                case "Wind": return "Wind";
                case "Thunder": return "Thunder";
                case "Chaos": return "Chaos";
            }
            return null;
        }
    }

    // ---------- icons and cards: an infused arcana's icon in its new element's colours ----------

    [HarmonyPatch(typeof(IconManager), "GetSkillIcon")]
    static class InfusionIconPatch
    {
        static readonly HashSet<string> logged = new HashSet<string>();

        static void Postfix(string __0, ref Sprite __result)
        {
            if (__result == null || !Infusion.Any) return;
            ElementType el, el2;
            if (Infusion.IsPure(__0)) { Sprite pure = RecolorEngine.Twin(__result, PhilosophersRobe.Worn ? "Rubedo" : "Pure"); if (pure != null) __result = pure; return; } // v2.0.0 (v2.2.0: Rubedo in the Philosopher's Robe)
            if (!Infusion.TryGetShown(__0, out el)) return;
            string key = Infusion.RampKey(el);
            // v0.9.18: a dual version's icon shows both elements (split gradient).
            string key2 = Infusion.TryGetSecond(__0, out el2) ? Infusion.RampKey(el2) : null;
            Sprite twin = key != null && key2 != null ? RecolorEngine.DualTwin(__result, key, key2) : key != null ? RecolorEngine.Twin(__result, key) : null;
            if (key2 != null) key = key + "+" + key2;
            if (logged.Add(__0 + "|" + key)) Plugin.Log.LogInfo("INFUSION icon " + __0 + " -> " + key + (twin != null ? " (recoloured)" : " (could not recolour)"));
            if (twin != null) __result = twin;
        }
    }

    // v0.7.2: infused cards stand out more than by their art alone: the card's frame takes the element's colour too,
    // on dropped / world cards (Card.SetSkillIcon) and in the merchant's stock (SkillStoreItem.SetCardSprite).
    [HarmonyPatch(typeof(Card), "SetSkillIcon")]
    static class InfusionCardFramePatch
    {
        static readonly HashSet<int> tinted = new HashSet<int>();

        static void Postfix(Card __instance, string __0)
        {
            try
            {
                if (__instance == null) return;
                Traverse tr = Traverse.Create(__instance);
                SpriteRenderer[] frames = { tr.Field("frameSpriteRenderer").GetValue() as SpriteRenderer, tr.Field("backSpriteRenderer").GetValue() as SpriteRenderer };
                ElementType el;
                bool infused = Infusion.Any && Infusion.TryGetShown(__0, out el);
                if (!infused)
                {
                    // A pooled card we tinted before, now showing a normal arcana: back to white.
                    if (tinted.Remove(__instance.GetInstanceID())) foreach (SpriteRenderer sr in frames) if (sr != null) sr.color = Color.white;
                    return;
                }
                Infusion.TryGetShown(__0, out el);
                Color c = Color.Lerp(Color.white, Infusion.ShownColour(__0, el), 0.55f);
                foreach (SpriteRenderer sr in frames) if (sr != null) sr.color = c;
                tinted.Add(__instance.GetInstanceID());
            }
            catch (Exception) { }
        }
    }

    // Tomi's spellbook pages: each card whose icon is a recoloured (infused) one gets its card image tinted in the
    // element's colour, on the spell page, the info page and the loadout page.
    static class TomiCardTint
    {
        internal static void Tint(SpellBookUI ui)
        {
            try
            {
                if (ui == null) return;
                object sbRef = Traverse.Create(ui).Field("sbRef").GetValue();
                if (sbRef == null) return;
                Traverse r = Traverse.Create(sbRef);
                object spell = r.Field("spellPage").GetValue(), info = r.Field("infoPage").GetValue(), player = r.Field("playerPage").GetValue();
                if (spell != null) Pair(Traverse.Create(spell).Field("iconArray").GetValue() as UnityEngine.UI.Image[], Traverse.Create(spell).Field("cardImgArray").GetValue() as UnityEngine.UI.Image[]);
                if (player != null) Pair(Traverse.Create(player).Field("spellIconArray").GetValue() as UnityEngine.UI.Image[], Traverse.Create(player).Field("cardBGArray").GetValue() as UnityEngine.UI.Image[]);
                if (info != null)
                {
                    UnityEngine.UI.Image[] icons = Traverse.Create(info).Field("iconArray").GetValue() as UnityEngine.UI.Image[];
                    GameObject[] cards = Traverse.Create(info).Field("cardArray").GetValue() as GameObject[];
                    if (icons != null && cards != null)
                    {
                        UnityEngine.UI.Image[] cardImgs = new UnityEngine.UI.Image[cards.Length];
                        for (int i = 0; i < cards.Length; i++) cardImgs[i] = cards[i] != null ? cards[i].GetComponent<UnityEngine.UI.Image>() : null;
                        Pair(icons, cardImgs);
                    }
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION Tomi card tint failed: " + ex.Message); }
        }

        static void Pair(UnityEngine.UI.Image[] icons, UnityEngine.UI.Image[] cards)
        {
            if (icons == null || cards == null) return;
            for (int i = 0; i < icons.Length && i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                string key = icons[i] != null ? RecolorEngine.KeyOf(icons[i].sprite) : null;
                cards[i].color = key != null ? Color.Lerp(Color.white, ElementRamps.MidOf(key), 0.55f) : Color.white; // v0.9.18: duals mix both
                VersionBorders.Book(cards[i], key); // v2.4.2: the version's border
            }
        }
    }

    // v1.1.2: a filtered book (a run, or Tomix's at home) can have an element tab with no cards; the card view then
    // indexed past the end of an empty list every frame. Swallow just that error there.
    [HarmonyPatch(typeof(SpellBookUI), "HandleInfoSelection")]
    static class SpellBookEmptyTabGuard
    {
        static bool logged;
        static Exception Finalizer(Exception __exception)
        {
            if (__exception is ArgumentOutOfRangeException)
            {
                if (!logged) { logged = true; Plugin.Log.LogInfo("INFUSION book: an empty card tab (filtered list) was skipped"); }
                return null;
            }
            return __exception;
        }
    }

    // v1.1.2: lightning lines and other sectioned trails (Shock Assault's bolt between its strikes is one, from the pool,
    // not part of the attack) emitted with an infused cast: the cast's element. v1.1.4: shared with the pooled
    // effects (InfusedFx): the same frame as the cast, or near it.
    [HarmonyPatch(typeof(SectionedTrailEmitter), "Emit")]
    static class InfusionTrailColourPatch
    {
        static bool logged;

        static void Prefix(SectionedTrailEmitter __instance, Vector2 __0, ref Color32? __8)
        {
            try
            {
                string key = null;
                if (!__8.HasValue)
                    key = Infusion.RecentFrame == Time.frameCount && ElementRamps.Has(Infusion.RecentKey) ? Infusion.RecentKey : InfusedFx.KeyNear(__0);
                bool retextured = InfusedFx.Retexture(__instance, key);
                if (key == null) return;
                // The emitter's own start colour on the ramp over a recoloured texture; the element's colour when it couldn't be twinned.
                ParticleSystem first = __instance.GetComponentInChildren<ParticleSystem>(true);
                Color start = first != null ? InfusedFx.ColourOf(first.main.startColor) : Color.white;
                __8 = retextured ? (Color32)ElementRamps.Map(key, start) : (Color32)Color.Lerp(ElementRamps.Mid(key), Color.white, 0.2f);
                if (!logged) { logged = true; Plugin.Log.LogInfo("INFUSION trail coloured " + key + (retextured ? " (texture recoloured)" : " (tint only)")); }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION trail colour: " + ex.Message); }
        }
    }

    // v1.1.4: a spellbook whose page handler throws (a filtered list, an arcana removed by an infusion) never reached
    // its own Cancel check, so the player was stuck in the book (the pause menu still worked). The error is logged
    // once with its trace, and Cancel / Esc still closes the book.
    [HarmonyPatch(typeof(SpellBookUI), "Update")]
    static class SpellBookStuckGuard
    {
        static int logged;
        static Exception Finalizer(SpellBookUI __instance, Exception __exception)
        {
            if (__exception == null) return null;
            if (logged++ < 3) Plugin.Log.LogWarning("INFUSION book error (closing with Cancel still works): " + __exception);
            try
            {
                bool cancel = Input.GetKeyDown(KeyCode.Escape);
                ChaosInputDevice dev = Traverse.Create(__instance).Field("inputDev").GetValue() as ChaosInputDevice;
                if (!cancel && dev != null) cancel = dev.GetButtonDown("Cancel") || dev.GetButtonUp("Cancel");
                if (cancel) Traverse.Create(__instance).Method("Deactivate").GetValue();
            }
            catch (Exception) { }
            return null;
        }
    }

    [HarmonyPatch(typeof(SpellBookUI), "LoadSpellPage")]
    static class TomiSpellPageTintPatch { static void Postfix(SpellBookUI __instance) { TomiCardTint.Tint(__instance); } }

    [HarmonyPatch(typeof(SpellBookUI), "LoadInfoPage")]
    static class TomiInfoPageTintPatch { static void Postfix(SpellBookUI __instance) { TomiCardTint.Tint(__instance); } }

    [HarmonyPatch(typeof(SpellBookUI), "SetEquipSlots")]
    static class TomiEquipTintPatch { static void Postfix(SpellBookUI __instance) { TomiCardTint.Tint(__instance); } }

    // v1.1.9: what an infused version does, on the arcana's own description (the spellbooks' card view, the equip menu,
    // the info window): "Fire-infused: burns · +10% damage", "Earth / Fire dual: alternates each cast". The game's
    // descriptions already use colour tags (its "Enhanced:" line).
    [HarmonyPatch(typeof(TextManager), "GetSkillDescription")]
    static class InfusionDescriptionPatch
    {
        static void Postfix(string __0, ref string __result)
        {
            try
            {
                ElementType el;
                if (string.IsNullOrEmpty(__0) || !Infusion.Any) return;
                string line;
                if (Infusion.IsPure(__0)) line = Albedo.Describe(__0); // v2.0.0
                else if (Infusion.TryGetShown(__0, out el)) line = Infusion.Describe(__0, el);
                else return;
                if (!string.IsNullOrEmpty(line)) __result = (__result ?? "") + "\n" + line;
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(SkillStoreItem), "SetCardSprite")]
    static class InfusionStockFramePatch
    {
        static void Postfix(SkillStoreItem __instance)
        {
            try
            {
                ElementType el;
                if (__instance == null || !Infusion.Any || !Infusion.TryGetShown(__instance.skillID, out el)) return;
                Color c = Color.Lerp(Color.white, Infusion.ShownColour(__instance.skillID, el), 0.55f); // v0.9.18: duals mix both
                foreach (SpriteRenderer sr in __instance.GetComponentsInChildren<SpriteRenderer>(true))
                    if (sr != null && sr.name.IndexOf("Frame", StringComparison.OrdinalIgnoreCase) >= 0) sr.color = c;
            }
            catch (Exception) { }
        }
    }

    // v0.9.19: Nocturne the Cardist's paid shuffle (Player.RandomizeBuild, via RandRunMod): each shuffled arcana with
    // unlocked versions lands on one of them at random (original, a single infused version or a dual pair) for the run.
    [HarmonyPatch(typeof(Player), "RandomizeBuild")]
    static class InfusionShufflePatch
    {
        static void Postfix(Player __instance, bool __2)
        {
            if (!__2) return; // v1.1.0: arcana weren't shuffled (Nocturne's "Robe and relic")
            try { Infusion.RollShuffled(__instance, NocturneShuffle.PreferInfused); } catch (Exception ex) { Plugin.Log.LogWarning("INFUSION shuffle roll failed: " + ex.Message); }
        }
    }

    // ---------- versions on drops and in the merchant's stock ----------

    // v2.3.13: one rarity roll for every arcana that drops or is stocked in a run (the game's own enhanced roll is
    // separate and still applies): Regular (the rest), Fused (one other element), Dual (two), Pure (only for an arcana
    // whose Pure version you've unlocked; otherwise its share stays Regular). Infused / Pure stages boost the shares.
    // Your Tomix choices at home don't enter into it.
    internal static class VersionRoll
    {
        internal enum Tier { Regular, Fused, Dual, Pure }
        internal static float PriceOf(Tier t) { return t == Tier.Pure ? 1.75f : t == Tier.Dual ? 1.5f : t == Tier.Fused ? 1.25f : 1f; }

        // r: one uniform roll (kept per drop so a re-picked arcana id lands on the same tier). force: never Regular.
        internal static Tier TierFor(string skillID, float r, bool force)
        {
            float boost = (InfusedStages.OnStage ? InfusedStages.DropBoost : PureStages.OnStage ? PureStages.DropBoost : 1f) * GameModes.HardScale; // v2.4.1: Hard Work
            float fused = Plugin.FusedVersionChance.Value * boost, dual = Plugin.DualVersionChance.Value * boost;
            float pure = InfusionUnlocks.IsPureUnlocked(skillID) ? Plugin.PureVersionChance.Value * boost : 0f;
            float sum = fused + dual + pure;
            if (sum <= 0f) return Tier.Regular;
            float scale = force ? 1f / sum : sum > 0.9f ? 0.9f / sum : 1f; // an elite's drop is always a version; never more than 90% versions
            fused *= scale; dual *= scale; pure *= scale;
            if (r < pure) return Tier.Pure;
            if (r < pure + dual) return Tier.Dual;
            if (r < pure + dual + fused) return Tier.Fused;
            return Tier.Regular;
        }

        // The version itself: an element other than the arcana's own (the Infused stage's pair when on one), a second
        // different one for a dual.
        internal static string RawFor(string skillID, Tier t)
        {
            if (t == Tier.Regular) return null;
            if (t == Tier.Pure) return InfusionUnlocks.PureRaw;
            ElementType a = Infusion.StageOrRandom(skillID);
            if (t == Tier.Fused) return Infusion.Name(a);
            for (int i = 0; i < 12; i++)
            {
                ElementType b = Infusion.StageOrRandom(skillID);
                if (Infusion.Name(b) != Infusion.Name(a) && !(IceWater(a) && IceWater(b))) return Infusion.Name(a) + "+" + Infusion.Name(b);
            }
            return Infusion.Name(a);
        }

        static bool IceWater(ElementType e) { string n = Infusion.Name(e); return n == "Water" || n == "Ice"; }

        internal static Tier Roll(string skillID, float r, bool force, out string raw)
        {
            Tier t = TierFor(skillID, r, force);
            raw = RawFor(skillID, t);
            if (raw == null) t = Tier.Regular;
            else if (raw.IndexOf('+') < 0 && t == Tier.Dual) t = Tier.Fused;
            return t;
        }
    }

    // A drop rolls once; LootManager may try several arcana ids before settling, so only the latest candidate stays
    // pending (the card shows it as it spawns).
    [HarmonyPatch(typeof(LootManager), "DropSkill")]
    static class InfusionDropPatch
    {
        internal static bool rolling;
        internal static bool ForceNext; // an elite's drop: always a version
        internal static float roll;
        static bool force;
        internal static string candidate;
        static bool ours; // the candidate's pending version is this roll's (not a special drop's own)
        static void Prefix(string __2)
        {
            rolling = Plugin.InfusionEnabled.Value && TomiInfusion.InRun;
            roll = UnityEngine.Random.value; force = ForceNext;
            candidate = null; ours = false;
            if (rolling && !string.IsNullOrEmpty(__2)) Offer(__2);
        }
        internal static void Offer(string id)
        {
            if (candidate != null && ours) Infusion.RemovePending(candidate);
            candidate = id; ours = false;
            // v2.3.16: a special drop (Council chest, rematch, rival or trial reward) already chose its version: keep it.
            if (Infusion.HasPending(id)) return;
            string raw;
            VersionRoll.Roll(id, roll, force, out raw);
            if (raw != null) { Infusion.SetPendingRaw(id, raw); ours = true; }
        }
        static void Finalizer() { rolling = false; candidate = null; force = false; ours = false; }
    }

    [HarmonyPatch(typeof(LootManager), "GetSkillID")]
    static class InfusionDropIdPatch
    {
        static void Postfix(string __result)
        {
            if (!InfusionDropPatch.rolling || string.IsNullOrEmpty(__result) || __result == InfusionDropPatch.candidate) return;
            InfusionDropPatch.Offer(__result);
        }
    }

    // The arcana merchant: now and then one of its arcana is on offer already infused, for a bit more gold.
    [HarmonyPatch(typeof(SkillStoreItem), "Initialize")]
    static class InfusionStockPatch
    {
        static void Postfix(SkillStoreItem __instance)
        {
            try
            {
                if (!Plugin.InfusionEnabled.Value || __instance == null || string.IsNullOrEmpty(__instance.skillID) || __instance.signatureOnly || !TomiInfusion.InRun) return;
                // v2.3.13: the same rarity roll as drops (Regular / Fused / Dual / Pure), priced by rarity.
                string raw;
                VersionRoll.Tier tier = VersionRoll.Roll(__instance.skillID, UnityEngine.Random.value, false, out raw);
                if (raw == null) return;
                Infusion.SetPendingRaw(__instance.skillID, raw);
                try { __instance.costStat.AddMod(new NumVarStatMod("HB_Infused", VersionRoll.PriceOf(tier), 10, VarStatModType.Multiplicative, false)); } catch (Exception) { }
                Traverse.Create(__instance).Method("SetCardSprite").GetValue();
                Redescribe(__instance);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION stock failed: " + ex.Message); }
        }

        // v1.1.9: the shelf card's text was written before it became infused: write it again (now with the infusion line).
        internal static void Redescribe(SkillStoreItem item)
        {
            try
            {
                UnityEngine.UI.Text t = Traverse.Create(item).Field("descText").GetValue() as UnityEngine.UI.Text;
                if (t != null) t.text = TextManager.GetSkillDescription(item.skillID, false, true);
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(Player), "PickUpSkill")]
    static class InfusionPickUpPatch
    {
        static void Postfix(string __0) { try { Infusion.PickedUp(__0); } catch (Exception) { } }
    }

    // ---------- Tomi: infusing in his spellbook menu (v0.7.1) ----------
    //
    // Tomi (SpellBookNpc) teleports in beside the arcana merchant on every shop visit (the merchant's own SpawnTomi).
    // During a run his spellbook only lists the arcana you own this run (LootManager.currentPlayerSkills + equipped).
    // In it, [I] marks the arcana under the cursor to keep, [I] on another marks the sacrifice, [I] again infuses
    // (gold: 80 + 40 per tier). Every infused version you get unlocks for good: back in the Hub, [I] in Tomi's
    // spellbook switches an arcana between its unlocked versions, and the chosen one is what you cast in runs.

    [HarmonyPatch(typeof(SkillStoreItem), "Start")]
    static class TomiAtMerchantPatch
    {
        static int lastScene = -1;

        static void Postfix(SkillStoreItem __instance)
        {
            try
            {
                // v0.9.1: runs only: the Hub's shop already has its own Tomi (this added a second one beside him).
                if (!Plugin.InfusionEnabled.Value || __instance == null || (Level.isBossRushMode && !GameModes.AlchemicalRush) || !TomiInfusion.InRun) return; // v2.4.1: Tomix at Iris in a rush
                if (PactModifiers.SealedTome && GameController.tierCount <= 0 && !Level.isBossRushMode) return; // v2.4.3: Pact, Sealed Tome
                int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetHashCode() ^ (GameController.tierCount * 131 + GameController.stageCount * 17);
                if (scene == lastScene) return;
                lastScene = scene;
                __instance.StartCoroutine(SpawnLater(__instance));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION Tomi spawn failed: " + ex.Message); }
        }

        static IEnumerator SpawnLater(SkillStoreItem item)
        {
            yield return new WaitForSeconds(0.5f);
            if (item == null) yield break;
            // v0.7.2: the merchant's own SpawnTomi always puts him at (14, 8), his spot in the Hub's shop, so in a run
            // he landed off somewhere in the level. Instead: just left of the merchant's arcana row, a bit above it.
            Vector2 c = item.transform.position;
            float minX = c.x, sumY = 0f;
            int n = 0;
            foreach (SkillStoreItem s in UnityEngine.Object.FindObjectsOfType<SkillStoreItem>())
            {
                if (s == null || Vector2.Distance(s.transform.position, c) > 12f) continue;
                minX = Mathf.Min(minX, s.transform.position.x);
                sumY += s.transform.position.y;
                n++;
            }
            // v1.1.12: "left of the row, a bit above" put him outside the room, up on the wall, in a shop built against
            // the top wall. Spots around the row are tried in turn: the first one reachable from the cards without
            // crossing a wall, with open floor around it.
            float rowY = n > 0 ? sumY / n : c.y, maxX = c.x;
            foreach (SkillStoreItem s in UnityEngine.Object.FindObjectsOfType<SkillStoreItem>())
                if (s != null && Vector2.Distance(s.transform.position, c) <= 12f) maxX = Mathf.Max(maxX, s.transform.position.x);
            Vector2 from = new Vector2(minX, rowY);
            Vector2[] tries =
            {
                new Vector2(minX - 2.5f, rowY), new Vector2(maxX + 2.5f, rowY), new Vector2(minX - 2.5f, rowY - 2f), new Vector2(maxX + 2.5f, rowY - 2f),
                new Vector2((minX + maxX) / 2f, rowY - 3f), new Vector2(minX - 2.5f, rowY + 1.5f), new Vector2(minX - 4f, rowY), new Vector2(maxX + 4f, rowY),
            };
            Vector2 at = tries[0];
            bool found = false;
            foreach (Vector2 t in tries)
            {
                if (RivalEvent.Blocked(null, from, t) || RivalEvent.Clearance(t) < 1f) continue;
                at = t; found = true; break;
            }
            if (!found) at = RivalEvent.Roomy(from + new Vector2(0f, -2f), from + new Vector2(0f, -3f));
            foreach (SpellBookNpc t in UnityEngine.Object.FindObjectsOfType<SpellBookNpc>())
                if (t != null && Vector2.Distance(t.transform.position, at) < 15f) yield break; // he's already here
            TomiInfusion.SpawnAt(at);
            ArcanosBridge.Fx("Teletransporte", at);
            Plugin.Log.LogInfo("INFUSION Tomix came to the arcana merchant at " + at + (found ? "" : " (no clear spot by the row: most open floor nearby)"));
            // v1.1.7: the first few runs, a card saying he's here and what he does.
            if (Progress.GetInt("guide.tomix.merchant") < 3)
            {
                Progress.AddInt("guide.tomix.merchant", 1);
                IntroUI.Show(Tomix.Name + " is at the arcana merchant", "Infuse an arcana: keep one, sacrifice another, and the kept one takes its element", Tomix.Gold, null, 4.5f);
            }
        }
    }

    // In a run, Tomi's spellbook lists only the arcana you own this run.
    // v0.9.4: LegendApi hooks LoadEleSkillDict too (a MonoMod hook around it) and refills the lists after our
    // postfix ran, so every arcana showed. The lists are now filtered again right before each page is drawn
    // (LoadSpellPage) and after the menu opens, which LegendApi doesn't touch.
    [HarmonyPatch(typeof(SpellBookUI), "LoadEleSkillDict")]
    static class TomiRunListPatch
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(SpellBookUI __instance, Player __0) { Filter(__instance, __0); }

        internal static void Filter(SpellBookUI ui, Player p)
        {
            try
            {
                if (ui == null) return;
                if (p == null) p = Traverse.Create(ui).Field("player").GetValue() as Player;
                if (p == null) return;
                HashSet<string> owned = TomiInfusion.BookFilter(p); // v1.1.2: also Tomix's book at home
                if (owned == null) return;
                int removed = 0;
                foreach (string field in new[] { "eleSpellDict", "eleOverdriveDict" })
                {
                    IDictionary spells = Traverse.Create(ui).Field(field).GetValue() as IDictionary;
                    if (spells == null) continue;
                    foreach (object list in spells.Values)
                    {
                        List<Player.SkillState> l = list as List<Player.SkillState>;
                        if (l != null) removed += l.RemoveAll(s => s == null || !owned.Contains(s.skillID));
                    }
                }
                // (The card view's per-element lists are left alone: the book keeps indices into them, and trimming them
                // after it had counted crashed HandleInfoSelection. Their entries come through AddSkillToInfoSkills, which
                // is filtered.)
                if (removed > 0 && Plugin.DebugKeys.Value) Plugin.Log.LogInfo("INFUSION book list: " + owned.Count + " arcana shown, " + removed + " entries hidden");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION Tomi list filter failed: " + ex.Message); }
        }
    }

    // v0.9.5: the card view ("view all arcana", or opening one of your arcana) is a separate list: LoadInfoSkills
    // walks player.skillsDict (every unlocked arcana) and adds each through AddSkillToInfoSkills, into
    // infoSkillList and the per-element tabs. In a run, arcana you don't hold are skipped there.
    [HarmonyPatch(typeof(SpellBookUI), "AddSkillToInfoSkills")]
    static class TomiRunInfoListPatch
    {
        static HashSet<string> owned;
        static int ownedFrame = -1;

        static bool Prefix(SpellBookUI __instance, Player.SkillState __0)
        {
            try
            {
                if (__0 == null) return true;
                if (ownedFrame != Time.frameCount)
                {
                    owned = TomiInfusion.BookFilter(Traverse.Create(__instance).Field("player").GetValue() as Player);
                    ownedFrame = Time.frameCount;
                }
                if (owned == null) return true;
                // v1.1.3: the arcana whose card you opened (Confirm on a loadout slot) always stays: the card view draws
                // the list at its index, and a filter that left it out (no infused arcana yet) crashed the book.
                if (__0 == Traverse.Create(__instance).Field("currentSkill").GetValue() as Player.SkillState) return true;
                return (TomiInfusion.InRun && owned.Count == 0) || owned.Contains(__0.skillID);
            }
            catch (Exception) { return true; }
        }
    }

    [HarmonyPatch(typeof(SpellBookUI), "LoadSpellPage")]
    static class TomiRunListPagePatch { static void Prefix(SpellBookUI __instance) { TomiRunListPatch.Filter(__instance, null); } }

    [HarmonyPatch(typeof(SpellBookUI), "Activate")]
    static class TomiRunListOpenPatch { [HarmonyPriority(Priority.Last)] static void Postfix(SpellBookUI __instance) { TomiRunListPatch.Filter(__instance, null); } }

    [HarmonyPatch(typeof(SpellBookUI), "Activate")]
    static class TomiOpenPatch { static void Postfix(SpellBookUI __instance) { TomiInfusion.Opened(__instance); } }

    [HarmonyPatch(typeof(SpellBookUI), "Deactivate")]
    static class TomiClosePatch { static void Postfix(SpellBookUI __instance) { TomiInfusion.Closed(__instance); } }

    internal class TomiInfusion : MonoBehaviour
    {
        static TomiInfusion instance;
        SpellBookUI ui;
        Player.SkillState keep, sacrifice;
        string message;
        float messageUntil;

        static readonly string[] RunStages = { "Fire", "Ice", "Earth", "Air", "Lightning" };

        // v1.1.1: the Hub or your house (the title screen and loading scenes are neither home nor a run).
        internal static bool AtHome
        {
            get { string s = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; return s == "Hub" || s == "PlayerRoom"; }
        }

        internal static bool InRun
        {
            get
            {
                // v1.1.1: only the run's own scenes (the stages, their boss levels, the final level). Every other scene is
                // home: the Hub, your house (PlayerRoom, where Tomi's book showed only your equipped arcana), PvP, menus.
                string s = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                if (string.IsNullOrEmpty(s)) return false;
                if (s == "FinalBossLevel") return true;
                foreach (string st in RunStages) if (s == st || s == st + "BossLevel") return true;
                return false;
            }
        }

        static int Cost { get { return 80 + 40 * Mathf.Max(0, GameController.tierCount); } }

        internal static HashSet<string> OwnedIds(Player p, bool includeShelf = true)
        {
            // v0.9.4: LootManager.currentPlayerSkills is never filled by the game (only reset), so it isn't the run's
            // list. What the player holds in a run is what the equip menu shows: the equipped slots (assignedSkills)
            // and the one held arcana (stockSkill, set by PickUpSkill / RemoveSkill / the equip menu's swaps).
            HashSet<string> ids = new HashSet<string>();
            if (p == null) return ids;
            if (p.assignedSkills != null) foreach (Player.SkillState s in p.assignedSkills) if (s != null && !string.IsNullOrEmpty(s.skillID)) ids.Add(s.skillID);
            try
            {
                Player.SkillState stock = Traverse.Create(p).Field("stockSkill").GetValue() as Player.SkillState;
                if (stock != null && !string.IsNullOrEmpty(stock.skillID)) ids.Add(stock.skillID);
            }
            catch (Exception) { }
            // v0.9.6: the merchant's unsold arcana cards nearby also show, as sacrifices only.
            if (includeShelf) foreach (string id in Shelf(p).Keys) ids.Add(id);
            return ids;
        }

        // v0.9.15: what the player holds this run (equipped + stock), for "give something new" reward checks
        // (LootManager.currentPlayerSkills, which those used, is never filled by the game).
        internal static HashSet<string> HeldIds() { return OwnedIds(Elites.Player0, false); }

        // ---------- v0.9.6: sacrificing from the merchant's shelf ----------
        // You can hold only one basic and one dash, so buying one just to sacrifice it was pointless. While Tomi is at
        // the merchant, the merchant's unsold cards (within 20 units, not signature upgrades) appear in his run menu,
        // marked "on the shelf". Picking one as the sacrifice costs its shelf price plus the infusion cost, and the
        // card leaves the shelf (price tag "x" and the card removed, as the shop's own Buy does). A pre-infused card
        // gives its infused element. Shelf cards can't be kept (only your own arcana take an element). Locked arcana
        // on the shelf don't appear (Tomi's book only lists unlocked ones).
        static readonly HashSet<int> consumed = new HashSet<int>();
        static Dictionary<string, SkillStoreItem> shelf = new Dictionary<string, SkillStoreItem>();
        static int shelfFrame = -1;

        internal static Dictionary<string, SkillStoreItem> Shelf(Player p)
        {
            if (shelfFrame == Time.frameCount) return shelf;
            shelfFrame = Time.frameCount;
            shelf = new Dictionary<string, SkillStoreItem>();
            if (p == null || !InRun) return shelf;
            foreach (SkillStoreItem s in UnityEngine.Object.FindObjectsOfType<SkillStoreItem>())
            {
                if (s == null || !s.gameObject.activeInHierarchy || consumed.Contains(s.GetInstanceID())) continue;
                if (string.IsNullOrEmpty(s.skillID) || s.signatureOnly || s.usePlatinumCost) continue;
                if (Vector2.Distance(s.transform.position, p.transform.position) > 20f) continue;
                if (!shelf.ContainsKey(s.skillID)) shelf[s.skillID] = s;
            }
            return shelf;
        }

        // On the shelf and not one you hold (one you hold is your own copy).
        SkillStoreItem ShelfOnly(Player p, Player.SkillState s)
        {
            if (s == null) return null;
            SkillStoreItem item;
            if (!Shelf(p).TryGetValue(s.skillID, out item)) return null;
            if (p != null && p.assignedSkills != null) foreach (Player.SkillState a in p.assignedSkills) if (a != null && a.skillID == s.skillID) return null;
            try { Player.SkillState stock = Traverse.Create(p).Field("stockSkill").GetValue() as Player.SkillState; if (stock != null && stock.skillID == s.skillID) return null; } catch (Exception) { }
            return item;
        }

        // The element a sacrifice gives: a shelf card's own (or its pre-infused one), else the arcana's current one.
        ElementType GiveOf(Player p, Player.SkillState s)
        {
            ElementType el;
            if (ShelfOnly(p, s) != null) return Infusion.TryGetShown(s.skillID, out el) ? el : s.element;
            return Infusion.CurrentElement(s);
        }

        static int ShelfPrice(SkillStoreItem item) { try { return item.Cost; } catch (Exception) { return 0; } }

        static void Consume(SkillStoreItem item)
        {
            consumed.Add(item.GetInstanceID());
            shelfFrame = -1;
            Infusion.RemovePending(item.skillID);
            try { PriceMarker pm = Traverse.Create(item).Field("priceMarker").GetValue() as PriceMarker; if (pm != null) pm.SetText("x"); } catch (Exception) { }
            Destroy(item.gameObject);
        }

        static TomiInfusion Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("HybridBosses_TomiInfusion");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<TomiInfusion>();
                    go.AddComponent<TomixBookText>(); // v1.1.2
                }
                return instance;
            }
        }

        // v1.1.1: only Tomix's book infuses / switches versions; Tomi's is the game's own. The book is still tracked
        // either way (the modifiers menu opens from it on a pad).
        bool infusing;
        internal static bool TomixOpen { get { return instance != null && instance.Active && instance.infusing; } }
        internal static SpellBookUI UI { get { return instance != null ? instance.ui : null; } }

        // v1.1.2: what a spellbook lists. In a run: the arcana you hold (and the shelf). At home in Tomix's book (open,
        // or opening: the game builds the lists inside Activate, before our Activate postfix): only arcana with
        // unlocked infused versions. Tomi's own book at home: everything (null = no filter).
        internal static HashSet<string> BookFilter(Player p)
        {
            if (InRun) return OwnedIds(p);
            if (!TomixOpen && !Tomix.Opening) return null;
            HashSet<string> ids = new HashSet<string>();
            foreach (string id in InfusionUnlocks.UnlockedIds) if (InfusionUnlocks.Versions(id).Count > 0) ids.Add(id);
            return ids;
        }
        internal static void Opened(SpellBookUI ui) { bool tomix = Tomix.ConsumeOpen(); if (!Plugin.InfusionEnabled.Value) return; Instance.ui = ui; Instance.infusing = tomix; Instance.keep = Instance.sacrifice = null; Instance.message = null; }
        internal static void Closed(SpellBookUI ui) { if (instance != null && instance.ui == ui) { instance.ui = null; instance.keep = instance.sacrifice = null; } }

        // Ctrl+F8 test key / fallback: Tomi right here.
        // v1.1.1: Tomix (Tomi's prefab, recoloured and renamed) unless asked otherwise.
        internal static SpellBookNpc SpawnAt(Vector2 at, bool makeTomix = true)
        {
            try
            {
                GameObject prefab = SpellBookNpc.Prefab;
                if (prefab == null) return null;
                SpellBookNpc npc = Globals.ChaosInst<SpellBookNpc>(prefab, null, (Vector3)at, null);
                if (makeTomix) Tomix.Make(npc);
                Plugin.Log.LogInfo("INFUSION spellbook spawned at " + at);
                return npc;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION spellbook spawn failed: " + ex.Message); return null; }
        }

        internal static void SpawnHere()
        {
            Player p = GameController.playerScripts != null && GameController.playerScripts.Length > 0 ? GameController.playerScripts[0] : null;
            if (p != null) SpawnAt((Vector2)p.transform.position + new Vector2(3f, 0f));
        }

        Player.SkillState Cursor()
        {
            if (ui == null) return null;
            try { return Traverse.Create(ui).Field("currentSkill").GetValue() as Player.SkillState; } catch (Exception) { return null; }
        }

        Player PlayerOf()
        {
            Player p = ui != null ? Traverse.Create(ui).Field("player").GetValue() as Player : null;
            if (p == null && GameController.playerScripts != null && GameController.playerScripts.Length > 0) p = GameController.playerScripts[0];
            return p;
        }

        bool Active { get { return ui != null && Traverse.Create(ui).Field("isActive").GetValue<bool>(); } }

        void Say(string m) { message = m; messageUntil = Time.unscaledTime + 3f; }

        // v0.9.16: for the modifiers menu (opened from Tomi's spellbook in the Hub, with its input device).
        internal static bool MenuOpen { get { return instance != null && instance.Active; } }
        internal static ChaosInputDevice Device
        {
            get
            {
                ChaosInputDevice d = null;
                try { if (instance != null && instance.ui != null) d = Traverse.Create(instance.ui).Field("inputDev").GetValue() as ChaosInputDevice; } catch (Exception) { }
                if (d == null) { Player p = Elites.Player0; if (p != null) d = p.inputDevice; }
                return d;
            }
        }

        void Update()
        {
            if (!Active || !infusing || ModifiersMenu.IsOpen) return;
            if (InRun && (Input.GetKeyDown(KeyCode.U) || PadAction(Plugin.UnfuseButton.Value))) { UnfusePress(Cursor()); return; } // v1.1.9
            if (!Input.GetKeyDown(KeyCode.I) && !PadPressed()) return;
            Player.SkillState cur = Cursor();
            if (InRun) RunPress(cur); else HubPress(cur);
        }

        // v0.7.3: controller (Steam Deck): the game's own input actions (Rewired) through the menu's input device.
        // Tomi's menu only reads Confirm and Cancel, so the arcana buttons (config Infusion.Buttons, default
        // Skill1,Skill2,Skill3) are free; a press that is also Confirm / Cancel this frame is ignored.
        bool PadPressed()
        {
            try
            {
                ChaosInputDevice dev = Traverse.Create(ui).Field("inputDev").GetValue() as ChaosInputDevice;
                if (dev == null) { Player p = PlayerOf(); dev = p != null ? p.inputDevice : null; }
                if (dev == null) return false;
                if (dev.GetButtonDown("Confirm") || dev.GetButtonDown("Cancel")) return false;
                foreach (string action in Plugin.InfusionButtons.Value.Split(',', ';', ' '))
                    if (action.Length > 0 && dev.GetButtonDown(action.Trim())) return true;
            }
            catch (Exception) { }
            return false;
        }

        static string Key { get { return "[I] / arcana button"; } }

        bool PadAction(string action)
        {
            if (string.IsNullOrEmpty(action)) return false;
            try
            {
                ChaosInputDevice dev = Traverse.Create(ui).Field("inputDev").GetValue() as ChaosInputDevice;
                if (dev == null) { Player p = PlayerOf(); dev = p != null ? p.inputDevice : null; }
                return dev != null && dev.GetButtonDown(action.Trim());
            }
            catch (Exception) { return false; }
        }

        // v1.1.9: [U] / the un-infuse button in a run: the arcana under the cursor goes back to its own element for the rest
        // of the run (free; the gold and the sacrificed arcana aren't returned). Its unlocked versions stay unlocked.
        void UnfusePress(Player.SkillState cur)
        {
            ElementType el = ElementType.Neutral;
            if (cur == null) { Say("Point at an infused arcana to un-infuse it."); return; }
            bool pure = Infusion.IsPure(cur.skillID);
            if (!pure && !Infusion.TryGet(cur.skillID, out el)) { Say(IntroUI.SkillName(cur.skillID) + " isn't infused."); return; }
            ElementType el2;
            string was = pure ? "Pure" : Infusion.TryGetSecond(cur.skillID, out el2) ? Infusion.Name(el) + " / " + Infusion.Name(el2) : Infusion.Name(el);
            if (keep == cur || sacrifice == cur) keep = sacrifice = null;
            Infusion.Unfuse(cur.skillID);
            Player p = PlayerOf();
            try { if (p != null) p.AnnounceSkillChanged(cur); } catch (Exception) { }
            Refresh(p);
            Say(IntroUI.SkillName(cur.skillID) + " is back to " + Infusion.Name(cur.element) + " (was " + was + ") for the rest of this run. Its versions stay unlocked.");
        }

        void RunPress(Player.SkillState cur)
        {
            Player p = PlayerOf();
            if (cur == null) { Say("Point the cursor at one of your arcana first: your loadout page, or its element's page."); return; }
            // v2.2.0: signature arcana can be infused too (Rubedo's Mirror asks for every equipped arcana Pure, signature included).
            if (keep == null)
            {
                if (ShelfOnly(p, cur) != null) { Say(IntroUI.SkillName(cur.skillID) + " is on the merchant's shelf: it can only be sacrificed. Pick one of your own to keep first."); return; }
                keep = cur; sacrifice = null;
                if (Infusion.IsPure(cur.skillID)) Say(IntroUI.SkillName(cur.skillID) + " is Pure: it can't be infused, but it can absorb an arcana to attune to its element. Point at the arcana to sacrifice and press [I].");
                else Say("Keeping " + IntroUI.SkillName(cur.skillID) + ". Now point at the arcana to sacrifice and press [I].");
                return;
            }
            if (cur == keep) { keep = sacrifice = null; Say("Cancelled. Pick the arcana to keep again."); return; }
            if (sacrifice != cur && Necro.IsMember(cur.skillID)) // v2.4.60: a necromancy arcana rots the kept one
            {
                if (AurumInfusion.IsAlchemy(keep)) { Say(IntroUI.SkillName(keep.skillID) + " is an Alchemy or necromancy arcana already. Rot another arcana."); return; }
                if (NecroInfusion.Has(keep.skillID)) { Say(IntroUI.SkillName(keep.skillID) + " is already rotted this run."); return; }
                if ((cur.isBasic || cur.isDash) && Equipped(p, cur)) { Say("Your equipped " + (cur.isBasic ? "basic" : "dash") + " can't be sacrificed."); return; }
                sacrifice = cur;
                Say("Press [I] again to rot " + IntroUI.SkillName(keep.skillID) + " for " + TotalCost(p, cur) + " gold: its hits will leave Doom, and what it kills will rise.");
                return;
            }
            if (sacrifice != cur && AurumInfusion.IsAlchemy(cur)) // v2.4.53: an Alchemy arcana gilds the kept one instead of giving an element
            {
                if (AurumInfusion.IsAlchemy(keep)) { Say(IntroUI.SkillName(keep.skillID) + " is an Alchemy arcana already. Gild another arcana."); return; }
                if (AurumInfusion.Has(keep.skillID)) { Say(IntroUI.SkillName(keep.skillID) + " is already gilded this run."); return; }
                if ((cur.isBasic || cur.isDash) && Equipped(p, cur)) { Say("Your equipped " + (cur.isBasic ? "basic" : "dash") + " can't be sacrificed."); return; }
                sacrifice = cur;
                Say("Press [I] again to gild " + IntroUI.SkillName(keep.skillID) + " for " + TotalCost(p, cur) + " gold: its hits will turn enemies silver, then gold.");
                return;
            }
            if (sacrifice != cur)
            {
                ElementType giveEl = GiveOf(p, cur), keepSecond;
                bool hasSecond = Infusion.TryGetSecond(keep.skillID, out keepSecond);
                bool pureKeep = Infusion.IsPure(keep.skillID); // v2.0.0: a Pure arcana absorbs any element
                if (!pureKeep && Infusion.Name(giveEl) == Infusion.Name(Infusion.CurrentElement(keep)) || (hasSecond && Infusion.Name(giveEl) == Infusion.Name(keepSecond))) { Say(IntroUI.SkillName(cur.skillID) + " is " + Infusion.Name(giveEl) + ", which " + IntroUI.SkillName(keep.skillID) + " already has. Sacrifice an arcana of another element."); return; }
                if ((cur.isBasic || cur.isDash) && Equipped(p, cur)) { Say("Your equipped " + (cur.isBasic ? "basic" : "dash") + " can't be sacrificed (you'd be left without one). Use another arcana, or a card on the merchant's shelf."); return; }
                sacrifice = cur;
                Say("Press [I] again to " + (pureKeep ? "attune" : "infuse") + " for " + TotalCost(p, cur) + " gold.");
                return;
            }
            Infuse(p);
        }

        // Infusion cost, plus the shelf price when the sacrifice comes off the merchant's shelf.
        int TotalCost(Player p, Player.SkillState sac)
        {
            SkillStoreItem item = ShelfOnly(p, sac);
            int cost = Cost * (Dual(keep) ? 2 : 1) * (PactModifiers.ThinPurse ? 2 : 1); // v2.4.3: Pact, Thin Purse
            if (AlchemyRelics.SaltOfSaturn) cost = Mathf.RoundToInt(cost * 0.6f); // v2.4.3: Salt of Saturn
            return cost + (item != null ? ShelfPrice(item) : 0);
        }

        // v0.9.16: late in a run, infusing an arcana already infused this run adds a second element (dual infusion,
        // double cost); infusing a dual one replaces its second element. Earlier, re-infusing replaces as before.
        static bool Dual(Player.SkillState k) { return k != null && Infusion.DualAllowed && Infusion.InfusedThisRun(k.skillID); }

        static bool Equipped(Player p, Player.SkillState s)
        {
            if (p == null || p.assignedSkills == null) return false;
            foreach (Player.SkillState a in p.assignedSkills) if (a == s) return true;
            return false;
        }

        void Infuse(Player p)
        {
            SkillStoreItem fromShelf = ShelfOnly(p, sacrifice);
            int total = TotalCost(p, sacrifice);
            int gold = Player.goldWallet != null ? Player.goldWallet.balance : 0;
            if (gold < total || !Player.goldWallet.Withdraw(total)) { Say("Not enough gold: this infusion costs " + total + ", you have " + gold + "."); return; }
            // v2.4.3: the Retort refunds 40%; Salt of Saturn takes 8% of your max health.
            if (AlchemyRelics.Retort) try { Player.goldWallet.Deposit(Mathf.RoundToInt(total * 0.4f)); } catch (Exception) { }
            if (AlchemyRelics.SaltOfSaturn && p != null && p.health != null)
                try { p.health.CurrentHealthValue = Mathf.Max(1, p.health.CurrentHealthValue - Mathf.Max(1, Mathf.RoundToInt(p.health.healthStat.CurrentValue * 0.08f))); } catch (Exception) { }
            string keepId = keep.skillID, sacId = sacrifice.skillID;
            if (Necro.IsMember(sacId)) // v2.4.60: rotted (Doom), whatever its element
            {
                if (fromShelf != null) Consume(fromShelf); else try { p.RemoveSkill(sacId); } catch (Exception ex) { Plugin.Log.LogWarning("INFUSION could not remove " + sacId + ": " + ex.Message); }
                NecroInfusion.Rot(keepId);
                try { p.AnnounceSkillChanged(keep); } catch (Exception) { }
                keep = sacrifice = null;
                Refresh(p);
                Say("Rotted " + IntroUI.SkillName(keepId) + "! Its hits leave Doom: what it kills rises as a Revenant.  (" + IntroUI.SkillName(sacId) + (fromShelf != null ? " was taken from the shelf)" : " was consumed)"));
                Bounties.Report(BountyKind.Infuse, null);
                RunSummary.Infused(keepId, "rotted");
                Tomix.SayMixed();
                Plugin.Log.LogInfo("INFUSION " + keepId + " rotted by " + sacId + " for " + total + " gold");
                return;
            }
            if (AurumInfusion.IsAlchemy(sacrifice)) // v2.4.53: gilded (Aurification), whatever its element
            {
                if (fromShelf != null) Consume(fromShelf); else try { p.RemoveSkill(sacId); } catch (Exception ex) { Plugin.Log.LogWarning("INFUSION could not remove " + sacId + ": " + ex.Message); }
                AurumInfusion.Gild(keepId);
                try { p.AnnounceSkillChanged(keep); } catch (Exception) { }
                keep = sacrifice = null;
                Refresh(p);
                Say("Gilded " + IntroUI.SkillName(keepId) + "! Its hits turn enemies silver, then gold; a frozen gold enemy shatters.  (" + IntroUI.SkillName(sacId) + (fromShelf != null ? " was taken from the shelf)" : " was consumed)"));
                Bounties.Report(BountyKind.Infuse, null);
                RunSummary.Infused(keepId, "gilded");
                Tomix.SayMixed();
                Plugin.Log.LogInfo("INFUSION " + keepId + " gilded by " + sacId + " for " + total + " gold");
                return;
            }
            ElementType give = GiveOf(p, sacrifice);
            bool dual = Dual(keep);
            if (fromShelf != null) Consume(fromShelf);
            else
            {
                try { p.RemoveSkill(sacId); } catch (Exception ex) { Plugin.Log.LogWarning("INFUSION could not remove " + sacId + ": " + ex.Message); }
            }
            if (Infusion.IsPure(keepId))
            {
                // v2.0.0: Albedo. A Pure arcana isn't infused: it absorbs the sacrificed element as an attunement.
                int stacks = Albedo.Attune(keepId, give);
                keep = sacrifice = null;
                Refresh(p);
                Say(IntroUI.SkillName(keepId) + " absorbed " + Infusion.Name(give) + ": +" + Mathf.RoundToInt(Albedo.AttunementBonus * 100f * stacks) + "% whenever it strikes with " + Infusion.Name(give) + ", and it leans on " + Infusion.Name(give) + " against enemies with no weakness (this run).  (" + IntroUI.SkillName(sacId) + (fromShelf != null ? " was taken from the shelf)" : " was consumed)"));
                Bounties.Report(BountyKind.Infuse, null);
                RunSummary.Infused(keepId, "attuned to " + Infusion.Name(give));
                Tomix.SayMixed();
                Plugin.Log.LogInfo("INFUSION " + keepId + " (Pure) absorbed " + Infusion.Name(give) + " from " + sacId + " for " + total + " gold");
                return;
            }
            ElementType first = Infusion.CurrentElement(keep);
            if (dual) Infusion.SetSecond(keepId, give); else Infusion.Set(keepId, give);
            try { p.AnnounceSkillChanged(keep); } catch (Exception) { }
            keep = sacrifice = null;
            Refresh(p);
            if (dual) Say(IntroUI.SkillName(keepId) + " now alternates " + Infusion.Name(first) + " and " + Infusion.Name(give) + "!  (" + IntroUI.SkillName(sacId) + (fromShelf != null ? " was taken from the shelf)" : " was consumed)"));
            else Say(Infusion.Name(give) + "-infused " + IntroUI.SkillName(keepId) + "!  (" + IntroUI.SkillName(sacId) + (fromShelf != null ? " was taken from the shelf)" : " was consumed)"));
            Bounties.Report(BountyKind.Infuse, null); // v0.9.16
            RunSummary.Infused(keepId, dual ? Infusion.Name(first) + " / " + Infusion.Name(give) : Infusion.Name(give)); // v1.1.9
            Tomix.SayMixed(); // v1.1.1
            Plugin.Log.LogInfo("INFUSION " + keepId + " took " + Infusion.Name(give) + " from " + sacId + (fromShelf != null ? " (from the shelf)" : "") + " for " + total + " gold");
        }

        void HubPress(Player.SkillState cur)
        {
            // v1.1.2: only on Tomix's arcana pages (spells, signatures, cards), not on your loadout slots: switching
            // from the loadout acted on the wrong arcana. Pick the version here, then equip it to try it out.
            string focus = "";
            try { focus = Traverse.Create(ui).Field("currentFocus").GetValue().ToString(); } catch (Exception) { }
            if (focus == "Player" || focus == "Element" || focus == "Tab") { Say("Open one of Tomix's pages and point at an arcana to switch its version."); return; }
            if (cur == null) { Say("Point the cursor at an arcana."); return; }
            // v0.9.18: the original, each single version, then each unlocked dual pair.
            List<string> options = InfusionUnlocks.Options(cur.skillID);
            if (options.Count <= 1) { Say(IntroUI.SkillName(cur.skillID) + " has no infused versions yet. Bring it to Tomix during a run."); return; }
            int i = options.IndexOf(InfusionUnlocks.SelectedRaw(cur.skillID) ?? "");
            InfusionUnlocks.SelectRaw(cur.skillID, options[(i + 1) % options.Count]);
            Player hp = PlayerOf();
            Refresh(hp);
            try { if (hp != null) hp.AnnounceSkillChanged(cur); } catch (Exception) { } // the HUD's icon, if it's equipped
            Plugin.Log.LogInfo("INFUSION version " + cur.skillID + " -> " + InfusionUnlocks.Label(InfusionUnlocks.SelectedRaw(cur.skillID)) + " (focus " + focus + ")");
            message = null; // the bar itself shows the chosen version (a second line repeated it and overlapped)
        }

        // Rebuild the menu's lists and the shown page so icons and lists update.
        void Refresh(Player p)
        {
            if (ui == null) return;
            // v1.1.2: rebuilding the lists is only needed in runs (an infusion consumes an arcana). At home a version
            // switch changes no list, and rebuilding them out of the book's own flow dropped basics into the arcana
            // grid (a card you couldn't reach): just redraw.
            if (InRun) try { Traverse.Create(ui).Method("LoadEleSkillDict", new[] { typeof(Player) }).GetValue(p); } catch (Exception) { }
            // Redraw the page that's showing: the signature (Overdrive) page lists other cards than the normal one, and
            // redrawing the normal one there showed its cards (a Stone Fist) over the signature page's cursor.
            string focus = "";
            try { focus = Traverse.Create(ui).Field("currentFocus").GetValue().ToString(); } catch (Exception) { }
            if (focus != "Info") try { Traverse.Create(ui).Method("LoadSpellPage", new[] { typeof(bool) }).GetValue(focus == "Overdrive"); } catch (Exception) { }
            try { Traverse.Create(ui).Method("SetEquipSlots", new[] { typeof(Player) }).GetValue(p); } catch (Exception) { }
            try { Traverse.Create(ui).Method("LoadInfoPage").GetValue(); } catch (Exception) { }
        }

        void OnGUI()
        {
            if (!Active || !infusing) return;
            Player.SkillState cur = Cursor();
            string line;
            if (InRun)
            {
                Player p = PlayerOf();
                // v1.1.4: a step-by-step guide (players found the flow confusing): what to do now, and where to look.
                if (keep == null)
                    line = "<color=#ffd27a>Infusing · step 1 of 3</color>  Pick the arcana to KEEP: point at it and press [I]  ·  " + Cost + " gold"
                        + "\nYour six equipped arcana are on the loadout page (basic and dash too); every arcana you hold is also in its element's page"
                        + (Infusion.DualAllowed ? "\nAn arcana infused this run takes a second element (dual)" : "");
                else if (sacrifice == null)
                    line = "<color=#ffd27a>Infusing · step 2 of 3</color>  Keeping " + IntroUI.SkillName(keep.skillID) + (Dual(keep) ? " (dual infusion)" : "")
                        + "  ·  now pick the arcana to SACRIFICE and press [I]"
                        + "\nAnother of yours, or a card on the merchant's shelf (in its element's page): its element goes into " + IntroUI.SkillName(keep.skillID) + "  ·  [I] on the kept one again cancels";
                else if (Necro.IsMember(sacrifice.skillID))
                    line = "<color=#9fe0b0>Rotting \u00b7 step 3 of 3</color>  " + IntroUI.SkillName(keep.skillID) + " is rotted by " + IntroUI.SkillName(sacrifice.skillID)
                        + "  \u00b7  press [I] again (" + TotalCost(p, sacrifice) + " gold)\nIts hits leave Doom this run  \u00b7  a Doomed enemy it kills rises as a Revenant";
                else if (AurumInfusion.IsAlchemy(sacrifice))
                    line = "<color=#ffd27a>Gilding · step 3 of 3</color>  " + IntroUI.SkillName(keep.skillID) + " is gilded by " + IntroUI.SkillName(sacrifice.skillID)
                        + "  ·  press [I] again (" + TotalCost(p, sacrifice) + " gold)\nIts hits turn enemies silver, then gold, this run  ·  a frozen gold enemy shatters for double damage";
                else if (Infusion.IsPure(keep.skillID))
                    line = "<color=#ffd27a>Attuning · step 3 of 3</color>  Pure " + IntroUI.SkillName(keep.skillID) + " absorbs " + Infusion.Name(GiveOf(p, sacrifice)) + " from " + IntroUI.SkillName(sacrifice.skillID)
                        + "  ·  press [I] again to attune (" + TotalCost(p, sacrifice) + " gold)\n+" + Mathf.RoundToInt(Albedo.AttunementBonus * 100f) + "% whenever it strikes with that element this run  ·  " + IntroUI.SkillName(sacrifice.skillID) + " is used up";
                else if (Dual(keep))
                    line = "<color=#ffd27a>Infusing · step 3 of 3</color>  " + IntroUI.SkillName(keep.skillID) + " will alternate " + Infusion.Name(Infusion.CurrentElement(keep)) + " and " + Infusion.Name(GiveOf(p, sacrifice))
                        + "  ·  press [I] again to dual infuse (" + TotalCost(p, sacrifice) + " gold)\n" + IntroUI.SkillName(sacrifice.skillID) + " is used up  ·  point elsewhere and [I] to pick a different sacrifice";
                else
                    line = "<color=#ffd27a>Infusing · step 3 of 3</color>  " + IntroUI.SkillName(keep.skillID) + " takes " + Infusion.Name(GiveOf(p, sacrifice)) + " from " + IntroUI.SkillName(sacrifice.skillID)
                        + "  ·  press [I] again to infuse (" + TotalCost(p, sacrifice) + " gold)\n" + IntroUI.SkillName(sacrifice.skillID) + " is used up  ·  point elsewhere and [I] to pick a different sacrifice";
                // v1.1.7: under the cursor, what pressing [I] there would do (or why it can't).
                if (cur != null && ShelfOnly(p, cur) == null)
                {
                    string name = IntroUI.SkillName(cur.skillID), el = Infusion.Name(Infusion.CurrentElement(cur));
                    string what = null;
                    bool bad = false;
                    ElementType curEl;
                    bool curInfused = Infusion.TryGet(cur.skillID, out curEl) || Infusion.IsPure(cur.skillID);
                    if (keep == null) what = "[I] to keep this one" + (curInfused ? "  ·  U / " + Plugin.UnfuseButton.Value + " to un-infuse it" : "");
                    else if (cur == keep) what = "the kept arcana  ·  [I] cancels";
                    else if (sacrifice == null || cur != sacrifice)
                    {
                        if (Necro.IsMember(cur.skillID)) what = AurumInfusion.IsAlchemy(keep) ? "a necromancy arcana can't rot an Alchemy one" : "[I] to sacrifice it: " + IntroUI.SkillName(keep.skillID) + " becomes rotted (Doom, rising dead)";
                        else if (AurumInfusion.IsAlchemy(cur)) what = AurumInfusion.IsAlchemy(keep) ? "an Alchemy arcana can't gild another" : "[I] to sacrifice it: " + IntroUI.SkillName(keep.skillID) + " becomes gilded (silver, then gold)";
                        ElementType give = GiveOf(p, cur), k2;
                        bool same = Infusion.Name(give) == Infusion.Name(Infusion.CurrentElement(keep)) || (Infusion.TryGetSecond(keep.skillID, out k2) && Infusion.Name(give) == Infusion.Name(k2));
                        if (Infusion.IsPure(keep.skillID)) same = false; // a Pure arcana absorbs any element
                        if (what != null) { }
                        else if (same) { what = "same element as " + IntroUI.SkillName(keep.skillID) + ": can't give it anything"; bad = true; }
                        else if ((cur.isBasic || cur.isDash) && Equipped(p, cur)) { what = "your equipped " + (cur.isBasic ? "basic" : "dash") + ": can't be sacrificed"; bad = true; }
                        else if (Infusion.IsPure(keep.skillID)) what = "[I] to sacrifice it: Pure " + IntroUI.SkillName(keep.skillID) + " absorbs " + Infusion.Name(give);
                        else what = "[I] to sacrifice it: " + IntroUI.SkillName(keep.skillID) + " becomes " + Infusion.Name(give);
                    }
                    line += "\n<color=" + (bad ? "#ff9f85" : "#c8c0b0") + ">Under the cursor: " + name + " (" + el + ")" + (what != null ? "  ·  " + what : "") + "</color>";
                }
                // v0.9.6: under the cursor, a card from the merchant's shelf (sacrifice only) and what it costs.
                SkillStoreItem onShelf = cur != null ? ShelfOnly(p, cur) : null;
                if (onShelf != null) line += "\n<color=#ffd27a>" + IntroUI.SkillName(cur.skillID) + ": on the merchant's shelf  ·  sacrifice only  ·  +" + ShelfPrice(onShelf) + " gold</color>";
            }
            else
            {
                List<ElementType> v = cur != null ? InfusionUnlocks.Versions(cur.skillID) : new List<ElementType>();
                int opts = cur != null ? InfusionUnlocks.Options(cur.skillID).Count : 1;
                // v1.1.2: Tomix's book at home lists only your infused arcana.
                bool anyVersion = false;
                foreach (string id in InfusionUnlocks.UnlockedIds) if (InfusionUnlocks.Versions(id).Count > 0) { anyVersion = true; break; }
                if (!anyVersion) // v1.1.7: an empty book explained
                    line = "<color=#ffd27a>No infused arcana yet</color>  During a run, Tomix waits beside the arcana merchant: keep one arcana, sacrifice another,"
                        + "\nand the kept one takes the sacrificed one's element. Every version you make unlocks here, to choose before your next run.";
                else if (cur == null || v.Count == 0)
                    line = "Tomix's book: only your infused arcana  ·  open an element, then [I] on an arcana to pick its version";
                else
                {
                    int duals = InfusionUnlocks.Pairs(cur.skillID).Count;
                    line = "<b>[I] Switch version</b>  ·  " + IntroUI.SkillName(cur.skillID) + ": " + InfusionUnlocks.Label(InfusionUnlocks.SelectedRaw(cur.skillID))
                        + "  ·  " + (opts - 1) + " infused version" + (opts - 1 == 1 ? "" : "s") + (duals > 0 ? " (" + duals + " dual)" : "");
                    line += "\n" + Memory(cur, v);
                    string pure = Albedo.Progress(cur.skillID); // v2.0.0
                    if (pure != null) line += "\n" + pure;
                }
            }
            if (message != null && Time.unscaledTime < messageUntil) line += "\n<color=#ffe9a8>" + message + "</color>";
            line = line.Replace("<b>", "").Replace("</b>", "").Replace("[I]", Key);
            // v0.7.3: the game's look: its font with a drop shadow on a dark band (no Unity box skin).
            if (hintStyle == null || GameFont.Changed(ref hintFont)) hintStyle = GameFont.Style(GUI.skin.label, 18, TextAnchor.MiddleCenter, false, true);
            // v0.7.4: at the top of the screen (the bottom has the game's own prompts) and as tall as its text.
            float w = Mathf.Min(900, Screen.width - 40);
            float h = hintStyle.CalcHeight(new GUIContent(line), w - 24) + 14f;
            Rect band = new Rect((Screen.width - w) / 2, 18f, w, h);
            Color old = GUI.color;
            GUI.color = new Color(0.04f, 0.03f, 0.07f, 0.82f);
            GUI.DrawTexture(band, Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.8f, 0.45f, 0.9f);
            GUI.DrawTexture(new Rect(band.x, band.y, band.width, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(band.x, band.yMax - 2f, band.width, 2f), Texture2D.whiteTexture);
            GUI.color = old;
            GameFont.Shadowed(new Rect(band.x + 12, band.y + 4, band.width - 24, band.height - 8), line, hintStyle, new Color(1f, 0.97f, 0.9f));
        }

        static GUIStyle hintStyle;
        static Font hintFont;

        // v0.8.2: element memory. Every element this arcana can be infused with (all but its own; Radiant and Prism
        // with Arcanos): collected versions in their colour, missing ones in grey, and the count.
        static string Memory(Player.SkillState s, List<ElementType> have)
        {
            List<ElementType> all = new List<ElementType> { ElementType.Fire, ElementType.Water, ElementType.Ice, ElementType.Earth, ElementType.Air, ElementType.Lightning, ElementType.Chaos };
            ElementType? ra = ArcanosBridge.ElementFor(StageVariant.Radiant), pr = ArcanosBridge.ElementFor(StageVariant.Prism);
            if (ra.HasValue) all.Add(ra.Value);
            if (pr.HasValue) all.Add(pr.Value);
            string own = Infusion.Name(s.element);
            all.RemoveAll(e => Infusion.Name(e) == own);
            HashSet<string> got = new HashSet<string>();
            foreach (ElementType e in have) got.Add(Infusion.Name(e));
            List<string> parts = new List<string>();
            int n = 0;
            foreach (ElementType e in all)
            {
                string name = Infusion.Name(e);
                if (got.Contains(name)) { n++; parts.Add("<color=#" + ColorUtility.ToHtmlStringRGB(Infusion.ColorOf(e)) + ">" + name + "</color>"); }
                else parts.Add("<color=#5a5560>" + name + "</color>");
            }
            return "Collected " + n + " / " + all.Count + ":  " + string.Join("  ", parts.ToArray());
        }
    }

    // Infused versions the player has unlocked (kept between runs) and which one is chosen for each arcana.
    // Stored next to the mod's config: BepInEx/config/osi.wol.hybridbosses.infusions.txt, one arcana per line:
    // skillID|Fire,Water|Fire   (unlocked versions | chosen version, empty = the original).
    internal static class InfusionUnlocks
    {
        static Dictionary<string, List<string>> unlocked;
        static Dictionary<string, string> selected;
        static string FilePath { get { return System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "osi.wol.hybridbosses.infusions.txt"); } }

        static void Load()
        {
            if (unlocked != null) return;
            unlocked = new Dictionary<string, List<string>>();
            selected = new Dictionary<string, string>();
            try
            {
                if (!System.IO.File.Exists(FilePath)) return;
                foreach (string line in System.IO.File.ReadAllLines(FilePath))
                {
                    string[] parts = line.Split('|');
                    if (parts.Length < 2 || parts[0].Length == 0) continue;
                    unlocked[parts[0]] = new List<string>(parts[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    if (parts.Length > 2 && parts[2].Length > 0) selected[parts[0]] = parts[2];
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION could not read unlocks: " + ex.Message); }
        }

        static void Save()
        {
            if (Plugin.TestMode) return; // v1.1.1: test hotkeys on: kept in memory only
            try
            {
                List<string> lines = new List<string>();
                foreach (KeyValuePair<string, List<string>> kv in unlocked)
                {
                    string sel;
                    selected.TryGetValue(kv.Key, out sel);
                    lines.Add(kv.Key + "|" + string.Join(",", kv.Value.ToArray()) + "|" + (sel ?? ""));
                }
                System.IO.File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch (Exception ex) { Plugin.Log.LogWarning("INFUSION could not save unlocks: " + ex.Message); }
        }

        internal static void Unlock(string skillID, ElementType el)
        {
            Load();
            string name = Infusion.Name(el);
            List<string> list;
            if (!unlocked.TryGetValue(skillID, out list)) unlocked[skillID] = list = new List<string>();
            if (list.Contains(name)) return;
            bool wasPure = IsPureUnlocked(skillID);
            list.Add(name);
            Save();
            RunSummary.Unlocked(skillID, name); // v1.1.9
            if (!wasPure && IsPureUnlocked(skillID)) Albedo.Unlocked(skillID); // v2.0.0
            Plugin.Log.LogInfo("INFUSION unlocked " + name + "-infused " + skillID + " for good");
        }

        internal static bool AnySelected { get { Load(); return selected.Count > 0; } }

        internal static List<ElementType> Versions(string skillID)
        {
            Load();
            List<ElementType> res = new List<ElementType>();
            List<string> list;
            if (skillID == null || !unlocked.TryGetValue(skillID, out list)) return res;
            foreach (string n in list) { ElementType? e = FromName(n); if (e.HasValue) res.Add(e.Value); }
            return res;
        }

        // v0.9.18: a chosen version is "Fire" (single) or "Fire+Ice" (a dual pair: any two unlocked singles).
        internal static ElementType? Selected(string skillID)
        {
            string raw = SelectedRaw(skillID);
            if (raw == null) return null;
            int plus = raw.IndexOf('+');
            return FromName(plus >= 0 ? raw.Substring(0, plus) : raw);
        }

        internal static ElementType? SelectedSecond(string skillID)
        {
            string raw = SelectedRaw(skillID);
            int plus = raw != null ? raw.IndexOf('+') : -1;
            return plus >= 0 ? FromName(raw.Substring(plus + 1)) : null;
        }

        internal static string SelectedRaw(string skillID)
        {
            Load();
            string n;
            return skillID != null && selected.TryGetValue(skillID, out n) && n.Length > 0 ? n : null;
        }

        internal static void Select(string skillID, ElementType? el) { SelectRaw(skillID, el.HasValue ? Infusion.Name(el.Value) : null); }

        internal static void SelectRaw(string skillID, string raw)
        {
            Load();
            if (!string.IsNullOrEmpty(raw)) selected[skillID] = raw; else selected.Remove(skillID);
            Save();
        }

        // Everything Tomi can switch an arcana to: the original (""), each single version, each dual pair.
        internal static List<string> Options(string skillID)
        {
            List<string> opts = new List<string> { "" };
            List<ElementType> v = Versions(skillID);
            foreach (ElementType e in v) opts.Add(Infusion.Name(e));
            foreach (ElementType[] p in Pairs(skillID)) opts.Add(Infusion.Name(p[0]) + "+" + Infusion.Name(p[1]));
            if (IsPureUnlocked(skillID)) opts.Add(PureRaw); // v2.0.0: Albedo
            return opts;
        }

        // Dual pairs: v0.9.19: the arcana's own element counts, so one infused version already gives a pair
        // (Stone Fist + Fire-infused = Earth / Fire); two infused versions add a pair of those two, and so on. Prism is
        // never part of a pair (it already cycles through the five elements). A Neutral arcana has no own element.
        internal static List<ElementType[]> Pairs(string skillID)
        {
            List<ElementType> v = Versions(skillID);
            v.RemoveAll(e => Infusion.Name(e) == "Prism");
            List<ElementType[]> res = new List<ElementType[]>();
            ElementType? own = OwnElement(skillID);
            if (own.HasValue) foreach (ElementType e in v) if (Infusion.Name(e) != Infusion.Name(own.Value)) res.Add(new[] { own.Value, e });
            for (int i = 0; i < v.Count; i++) for (int j = i + 1; j < v.Count; j++) res.Add(new[] { v[i], v[j] });
            return res;
        }

        // The arcana's own element (the player's skill state when known, else the catalog), null for Neutral / Prism.
        internal static ElementType? OwnElement(string skillID)
        {
            ElementType el = ElementType.Neutral;
            bool found = false;
            try
            {
                Player p = Elites.Player0;
                Player.SkillState s;
                if (p != null && p.skillsDict != null && p.skillsDict.TryGetValue(skillID, out s) && s != null) { el = s.element; found = true; }
            }
            catch (Exception) { }
            if (!found)
            {
                ArcanaDef d = ArcanaCatalog.Get(skillID);
                if (d != null)
                    switch (d.Element)
                    {
                        case "Flame": el = ElementType.Fire; break;
                        case "Frost": el = ElementType.Water; break;
                        case "Earth": el = ElementType.Earth; break;
                        case "Wind": el = ElementType.Air; break;
                        case "Thunder": el = ElementType.Lightning; break;
                        case "Chaos": el = ElementType.Chaos; break;
                    }
            }
            string n = Infusion.Name(el);
            if (el == ElementType.Neutral || n == "Prism" || FromName(n) == null) return null;
            return FromName(n);
        }

        internal static IEnumerable<string> UnlockedIds { get { Load(); return new List<string>(unlocked.Keys); } }

        // v2.0.0, Magnum Opus / Albedo: an arcana with every base element unlocked as a single version (its own element
        // aside; Radiant and Prism don't count) can be chosen Pure: white, and each hit strikes with the target's
        // weakest element (Albedo). "Pure" is a chosen version like "Fire" or "Fire+Ice".
        // v2.3.3: Water and Ice are one element here (either version counts): Ice was a 7th requirement, and a water
        // arcana could never get its Ice version (Tomix gives a water arcana's element as Water; drops never roll Ice
        // for it), so its Pure version was out of reach. An elemental arcana needs 5, a neutral one 6.
        internal const string PureRaw = "Pure";
        static readonly string[][] PureGroups = { new[] { "Fire" }, new[] { "Water", "Ice" }, new[] { "Earth" }, new[] { "Wind" }, new[] { "Thunder" }, new[] { "Chaos" } };

        internal static int PureProgress(string skillID, out int need)
        {
            need = 0;
            int have = 0;
            if (string.IsNullOrEmpty(skillID)) return 0;
            ElementType? own = OwnElement(skillID);
            string ownName = own.HasValue ? Infusion.Name(own.Value) : null;
            List<string> list;
            Load();
            unlocked.TryGetValue(skillID, out list);
            foreach (string[] g in PureGroups)
            {
                if (Array.IndexOf(g, ownName) >= 0) continue; // its own element (a water arcana skips Water / Ice)
                need++;
                if (list != null && Array.Exists(g, e => list.Contains(e))) have++;
            }
            return have;
        }

        // The elements still missing toward Pure ("Water / Ice" counts as one), for Tomix's hint.
        internal static List<string> PureMissing(string skillID)
        {
            List<string> res = new List<string>();
            if (string.IsNullOrEmpty(skillID)) return res;
            ElementType? own = OwnElement(skillID);
            string ownName = own.HasValue ? Infusion.Name(own.Value) : null;
            List<string> list;
            Load();
            unlocked.TryGetValue(skillID, out list);
            foreach (string[] g in PureGroups)
            {
                if (Array.IndexOf(g, ownName) >= 0) continue;
                if (list == null || !Array.Exists(g, e => list.Contains(e))) res.Add(string.Join(" / ", g));
            }
            return res;
        }

        internal static bool IsPureUnlocked(string skillID) { int need; int have = PureProgress(skillID, out need); return need > 0 && have >= need; }

        internal static string Label(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "original";
            if (raw == PureRaw) return "Pure (Albedo)";
            return raw.Contains("+") ? raw.Replace("+", " / ") + " dual" : raw + "-infused";
        }

        internal static ElementType? FromName(string n)
        {
            switch (n)
            {
                case "Fire": return ElementType.Fire;
                case "Water": return ElementType.Water;
                case "Ice": return ElementType.Ice;
                case "Earth": return ElementType.Earth;
                case "Wind": return ElementType.Air;
                case "Thunder": return ElementType.Lightning;
                case "Chaos": return ElementType.Chaos;
                case "Radiant": return ArcanosBridge.ElementFor(StageVariant.Radiant);
                case "Prism": return ArcanosBridge.ElementFor(StageVariant.Prism);
            }
            return null;
        }
    }
}
