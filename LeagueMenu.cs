using System;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v1.1.1: the Rival League's board, at the giant wizard statue in the middle of the Hub. Walk up to it and press
    // Interact (or F2 anywhere in the Hub) to see your rank, points, your record against each named rival, the
    // Primordial Alchemist and the White Mantle, and the next run's bounty. Replaces the Hub's top-left text.
    //
    // The statue has no component of its own in the game's code, so it's found by its art: the largest sprite in the
    // Hub whose object or sprite name says "statue" (the candidates are logged once, to check in game).
    internal class LeagueMenu : MonoBehaviour
    {
        internal static bool IsOpen;
        static Transform statue;
        static Bounds statueBounds;
        static float searchedAt = -100f;
        static bool loggedSearch;
        float openedAt;
        static GUIStyle titleStyle, rowStyle, small, prompt;
        static Font styleFont;

        const float Range = 2.8f;

        static bool InHubScene { get { return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Hub"; } }

        static void FindStatue()
        {
            searchedAt = Time.unscaledTime;
            statue = null;
            List<KeyValuePair<float, SpriteRenderer>> found = new List<KeyValuePair<float, SpriteRenderer>>();
            foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>())
            {
                if (sr == null || !sr.enabled || sr.transform.root.name.StartsWith("HybridBosses")) continue;
                string n = (sr.name + " " + (sr.sprite != null ? sr.sprite.name : "") + " " + (sr.transform.parent != null ? sr.transform.parent.name : "")).ToLowerInvariant();
                if (!n.Contains("statue")) continue;
                if (sr.GetComponentInParent<Enemy>() != null) continue;
                Vector3 s = sr.bounds.size;
                found.Add(new KeyValuePair<float, SpriteRenderer>(s.x * s.y, sr));
            }
            found.Sort((a, b) => b.Key.CompareTo(a.Key));
            if (found.Count > 0) { statue = found[0].Value.transform; statueBounds = found[0].Value.bounds; }
            if (!loggedSearch)
            {
                loggedSearch = true;
                List<string> l = new List<string>();
                for (int i = 0; i < found.Count && i < 6; i++)
                {
                    SpriteRenderer sr = found[i].Value;
                    l.Add(sr.name + "/" + (sr.sprite != null ? sr.sprite.name : "-") + " @" + sr.bounds.center.ToString("0.0") + " size " + sr.bounds.size.ToString("0.0"));
                }
                Plugin.Log.LogInfo("LEAGUE statue: " + (statue != null ? "using " + statue.name : "none found (F2 opens the board)") + " | candidates: " + string.Join("; ", l.ToArray()));
            }
        }

        static bool Near(Player p)
        {
            if (statue == null || p == null) return false;
            Vector3 pos = p.transform.position;
            Vector3 c = statueBounds.ClosestPoint(new Vector3(pos.x, pos.y, statueBounds.center.z));
            return Vector2.Distance(pos, c) < Range;
        }

        void Update()
        {
            if (!InHubScene || TomiInfusion.InRun) { IsOpen = false; statue = null; }
            MenuInput.Hold("league", IsOpen); // v1.1.3: the wizard stays put while the board is open
            if (!InHubScene || TomiInfusion.InRun) return;
            if (statue == null && Time.unscaledTime - searchedAt > 3f) FindStatue();
            Player p = Elites.Player0;
            ChaosInputDevice dev = p != null ? p.inputDevice : null;
            if (!IsOpen)
            {
                if (ModifiersMenu.IsOpen || NocturneMenu.IsOpen) return;
                if (Input.GetKeyDown(KeyCode.F2) || (Near(p) && Pad(dev, "Interact"))) { IsOpen = true; openedAt = Time.unscaledTime; page = 0; scroll = 0; glossary = null; chronicle = null; }
                return;
            }
            if (Time.unscaledTime - openedAt < 0.25f) return;
            if (Input.GetKeyDown(KeyCode.F2) || Input.GetKeyDown(KeyCode.Escape) || Pad(dev, "Cancel") || Pad(dev, "Interact"))
            {
                IsOpen = false;
                MenuInput.Hold("league", false);
                return;
            }
            // v1.1.9: two pages, the league and the glossary of the mod's features: Left / Right (stick, D-pad, arrows / A / D,
            // pad Skill1 / Skill2) switch, Up / Down scroll the glossary.
            int h = MenuInput.Horizontal(dev, "league");
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Pad(dev, "Skill1")) h = -1;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || Pad(dev, "Skill2")) h = 1;
            if (h != 0) { page = (page + h + Pages) % Pages; scroll = 0; }
            if (page == 3) // v2.4.3: the Pact: Up / Down choose a modifier, Space / Enter / Confirm toggle it
            {
                int pv = MenuInput.Vertical(dev, "league");
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) pv = -1;
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) pv = 1;
                pactCursor = Mathf.Clamp(pactCursor + pv, 0, PactModifiers.All.Length - 1);
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Pad(dev, "Confirm") || Pad(dev, "Skill3"))
                {
                    PactMod m = PactModifiers.All[pactCursor];
                    m.On = !m.On;
                    Plugin.Log.LogInfo("PACT " + m.Name + " " + (m.On ? "on" : "off") + " (level " + PactModifiers.Level + ")");
                }
                return;
            }
            if (page == 4) return; // v2.4.6: the rewards gallery doesn't scroll
            if (page >= 1) // v2.3.1: the glossary and the Chronicle scroll
            {
                int v = MenuInput.Vertical(dev, "league");
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) v = -1;
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) v = 1;
                scroll = Mathf.Clamp(scroll + v, 0, Mathf.Max(0, (page == 1 ? Glossary() : Chronicle()).Count - 1));
            }
        }

        static int page, scroll, pactCursor;
        const int Pages = 5; // the league, the glossary, the Chronicle (v2.3.1), the Pact (v2.4.3), its rewards (v2.4.6)

        // v2.3.1: the Chronicle: the mod's lore (LORE.md), entry by entry, each written once you reach its part of the story.
        static List<KeyValuePair<string, string>> chronicle;
        static List<KeyValuePair<string, string>> Chronicle()
        {
            if (chronicle != null) return chronicle;
            bool alchemist = Progress.GetInt("alchemist.wins") > 0, archon = PrimordialRobes.UnlockedCount > 0, pure = false;
            foreach (string id in InfusionUnlocks.UnlockedIds) if (InfusionUnlocks.IsPureUnlocked(id)) { pure = true; break; }
            bool unbound = Progress.GetBool(InfusedStages.UnlockKey), fused = Progress.GetBool(Rubedo.FusedKey), azoth = Philosopher.Defeated;
            List<KeyValuePair<string, string>> c = new List<KeyValuePair<string, string>>
            {
                Entry("The Chaos Trials", "The Council of Elemental Masters teaches five elements, and that a wizard masters one, maybe two. The Trials prove it. The Museum keeps their champions behind glass. It has no exhibit for where the elements came from, only an empty plinth near the back: \"Lapis, on loan.\" Nobody remembers to whom."),
                Entry("Solve et coagula", "Dissolve, then bind: the alchemist's whole method. Infusion pours one element into another, on purpose, in measured amounts. Chaos is the same mixture with no recipe at all, which is why it is so hard to wield. Sura reached into it without a method, and it reached back."),
                Entry("Tomi and Tomix", azoth
                    ? "Tomix thinks he is Tomi's scorch-marked cousin. He is not a copy of anything: he is the working notebook of the philosopher who finished the Great Work first, back when Azoth was still someone. The scorch marks are from its athanor. Every recipe he 'invents', he is remembering."
                    : "Tomi catalogues every arcana. Tomix, scorch-marked and loud, would rather mix them. He says Tomi banned him from the library. Tomi says there was an incident. Where the scorch marks came from, neither will say."),
                alchemist ? Entry("The Primordial Alchemist", "Before the first spark, there was one matter, unsorted: the prima materia. The elements are the Alchemist, sorted into jars: patience became earth, breath wind, voice thunder, reflection water, impatience fire. Chaos is the jars knocked over. Beaten, it does not die: it settles into the one who fused it, and leaves its White Mantle as a receipt.") : Locked("Someone the Council never mentions."),
                archon ? Entry("The Archons", "Each element, at its purest, has a will: the Archons, the Alchemist's children. The Masters studied them from afar; none ever met one. Their robes are woven from their essence, and only an Archon's defeat lets one go. Wear them all and the Alchemist stops pretending to be one thing.") : Locked("The will inside an element."),
                Entry("Nigredo: the black", "The first colour of the Great Work: matter dissolved, every element running together. The Trials already know it as Chaos: purple stages, and Masters corrupted for touching it without a method."),
                pure ? Entry("Albedo: the white", "Unlock every element in one arcana and it can be washed clean: Pure, white, finding whatever element its target fears. It is not stronger than a specialist's arcana. It is complete, which is different.") : Locked("The second colour: the washing."),
                unbound ? Entry("Citrinitas: the dawn", "The Alchemist, beaten in all its children's forms, admitted the truth: the elements are free to roam and merge as they wish. The jars are open. Stages where two elements have flowed together, Masters borrowing from one another.") : Locked("The third colour: the dawn."),
                fused ? Entry("Rubedo: the red", "Faced with nothing but Pure arcana in its own White Mantle, the Alchemist became a mirror, and when it fell it said the Work was done: true fusion. Stages turn Pure, their enemies wielding every element. The Philosopher's Robe is the Work made cloth: in it, Pure arcana stop holding back and burn crimson.") : Locked("The last colour: the Stone."),
                azoth ? Entry("Azoth", "Someone completed the Great Work before you, before the Council, before the Trials: Azoth, named for the universal solvent, the first letter and the last. Whoever it was before, the Work left nothing to call he or she: Azoth is an it, the Great Work walking. It made the Stone, found nothing left to want, and waited at the end of the road. Solve: it dissolves. Coagula: it binds every element into one. It did not break. It passed the Stone on, because a Stone is meant to be.") : Locked("Someone waiting at the end of the road."),
                azoth ? Entry("The empty plinth", "\"Lapis, on loan.\" The Museum's plate never meant a lender. It meant the next one who would finish the Work. Carry the Stone, and one of your arcana is Pure whether or not you completed its Work yourself. It was always a teaching tool.") : Locked("A brass plate in the Museum."),
            };
            chronicle = c;
            return c;
        }

        static KeyValuePair<string, string> Locked(string hint) { return Entry("???", "Not yet written. " + hint); }

        // The glossary: every system the mod adds, in a line or two each (Radiant / Prism only with WoL Arcanos).
        static List<KeyValuePair<string, string>> glossary;
        static List<KeyValuePair<string, string>> Glossary()
        {
            if (glossary != null) return glossary;
            List<KeyValuePair<string, string>> g = new List<KeyValuePair<string, string>>
            {
                Entry("Infusion", "At Tomix (beside the arcana merchant in runs): keep one arcana, sacrifice another, and the kept one takes the sacrificed one's element: its damage type, status, +10% damage and colours. U un-infuses for the rest of the run."),
                Entry("Dual infusion", "From the third section of the castle on, infusing an arcana already infused this run adds a second element. Its casts alternate between the two."),
                Entry("Versions", "Every infused version you make unlocks for good. In the Hub, Tomix's book picks which version (original, single or dual) each arcana you start your next run with. Arcana found or bought in a run roll their own: regular, fused, dual, or (once unlocked) Pure."),
                Entry("Albedo: Pure versions", "Unlock every element as a version of one arcana and it can be chosen Pure at Tomix: white, and each hit strikes with the enemy's weakest element (its status less often, no flat bonus, no robe bonus; the White Mantle boosts it). In runs it can't be infused but absorbs sacrificed arcana: each absorbed element adds damage and is what it uses against enemies with no weakness."),
                Entry("Elemental giants", "Mini-bosses take the stage's element: its colours, elemental skills and real player arcana, with an intro card and a health bar."),
                Entry("Special mini-bosses", "A mini-boss is sometimes one of twelve fights: Giant Cyclops, Mimic King, Eye Court, Elemental Conclave, Hive Mother, Gravewarden, Golem Gauntlet, Turret Fortress, Summoner Coven, Lancer Phalanx, Archer Volley, the Homunculus. Break their armour for stun phases."),
                Entry("The Homunculus", "A special mini-boss grown from what you carry: a small wizard with your arcana (infusions included), your robe and your relics. At half health it divides into two lesser copies that shield it until both fall (each spills gold). Beaten, it leaves the mini-boss chest and the arcana it was growing: infused with another element (sometimes dual)."),
                Entry("Elites", "Enemies with a trait and a coloured outline (Shielded, Hasted, Splitting, Draining, Blinking, Volatile, Vengeful, Haunting, Anchored, Overcharged, Infused, Thief). Riskier traits drop more gold."),
                Entry("Elemental enemies", "On elemental stages Coffin Knights, Cyclops, blobs and ghouls take the element, with a burst of it when they hit you."),
                Entry("Rival wizards", "A rival portal can open in a stage's starting room: a wizard with a robe, relics, arcana and a signature. Some portals hold a tournament (three rounds), a 2-vs-2 team match, or the Rebis."),
                Entry("The Rebis", "Sol and Luna, two rivals of opposite elements bound by a tether. Damage to one heals the other unless you hit both within a moment of each other (the tether fades while both are open). When one falls, the other fights on enraged. Beaten: a chest (gold on Hard portals) and a dual arcana of their two elements."),
                Entry("The Echo", "Sometimes the rival is your previous run's build, infusions and all."),
                Entry("Rematches", "A beaten rival may come back later in the run, tougher and with infused arcana, and may drop one."),
                Entry("Rival League", "Each element's rival is a named wizard who remembers your record. Wins earn points and ranks; the top rank unlocks the Grandmaster's Robe."),
                InfusedStages.Unlocked
                    ? Entry("Infused stages", "The elements are unbound: a variant stage can be Infused, two elements merged (both icons on the loading board). Its enemies, giants and rival use both elements, alternating attack by attack; drops there lean toward that pair.")
                    : Entry("??? stages", "Beat the Primordial Alchemist's true form (own every Primordial robe) to find out what happens when the elements are freed."),
                Rubedo.Fused
                    ? Entry("Pure stages", "The Great Work is complete: a variant stage can be Pure (a mirrored Chaos symbol on the board). Its enemies wield every element, cycling attack by attack; more gold, fused, dual and Pure versions more common.")
                    : Entry("Rubedo", Progress.GetBool(InfusedStages.UnlockKey) ? "The Alchemist watches your Pure arcana. Face it with every equipped arcana Pure (signature too) in its own White Mantle, and see what it becomes." : "There is more to the Primordial Alchemist than its true form..."),
                Rubedo.Fused
                    ? Entry("Azoth, the Philosopher", "The true final boss, once your Great Work is complete: the one who finished it first. Every attack an empowered Pure arcana (crimson, full status, extra damage); Solve at half health, Coagula (the Stone) at 20%. Beating it unlocks the Philosopher's Stone relic (choose it from the relic chest at home to start a run with it; also in the Plaza's shop and runs): one of your arcana is Pure while you carry it. It also unlocks the Philosopher's Robe, if you don't have it yet.")
                    : Entry("???", "Someone is waiting beyond the Great Work."),
                Entry("Philosopher's Robe", PhilosophersRobe.Unlocked ? "The Great Work's reward (in the wardrobe): your Pure arcana inflict their status at full chance and gain the +10% infusion bonus." : "The Great Work's final reward. Locked."),
                Entry("The Shade", "Once you've unlocked a Pure version, a Council fight sometimes has the Shade in the Master's place: a half-transparent apprentice of the Master's element. Its purple pools drain your infusions while you stand in them (your arcana cast plain; Pure ones lose their status chance). It leaves the Master's chest and a fused or dual arcana."),
                Entry("Ouroboros", "Once the elements are free, the third section's Council fight is sometimes the whole Council as one serpent: the members one after another, each coiling away at the end of its share, then the last two together, trading elements every few seconds. A gold chest on top of the Master's."),
                Entry("Alchemical Rush", "Boss Rush (Sir Goodspeed) with the mod: special mini-bosses on the mini-boss floors (each one before any repeats), Masters that can be variant, infused or the Shade, Ouroboros on the last Council floor once the elements are free, Tomix at the shop, and +5 League points for clearing it. Toggle in the modifiers menu."),
                Entry("Hard Work", "Hard Mode (Mah-Linda) with the mod: rivals one difficulty step up; elites, Chaos stages, infused Masters, the Shade and Ouroboros 1.5x as likely; fused, dual and Pure drops 1.5x as likely and +1 League point per rival win. Toggle in the modifiers menu."),
                Entry("The Alchemist's Pact", "The statue's fourth page: run modifiers you toggle (each adds heat). Finish a run to raise your best Pact level; your best unlocks the infusion relics, and (with a win over their Master) the Council arcana. At Pact 0 runs are untouched."),
                Entry("Infusion relics", "Catalyst (infusion bonus +20%), Mercury Vial (every third dual cast carries both statuses), Retort (Tomix refunds 40%), Salt of Saturn (Tomix 40% cheaper, costs health), Sal Ammoniac (Pure attunements count double). Unlocked by the Pact."),
                Entry("Council arcana", "Cast a Council Master's own attacks from you; your signature changes them (bigger, a blast, a split...). Each unlocks by beating that Master in a changed Council fight (corrupted, radiant, prismatic, infused or purified) and reaching its best Pact level; Sura's by beating Sura herself (Chaos Wave at Pact 5, Chaos Ascension at Pact 15). The statue's rewards page shows each condition. Real arcana: they drop, sell and infuse like any other."),
                Entry("Expansion arcana", "73 arcana built from the bosses' and special enemies' own attacks and the mod's systems: a fire cyclone, a sealing mark that chains deaths, petrification, a wind lane, blinking lightning strikes, Sura's chaos spirit as a shield, the Shade's pools, the Rebis' bond, an element-stealing circle... Each unlocks its own way (Council wins and the Pact, the League, elite traits slain, bestiary fights, the new bosses, Tomix versions, trials): the rewards page shows how."),
                Entry("Echoes", "A Council Master's ghost fights beside you for a while with its own attacks (15s cooldown). Beat the Master in its Purified form with a best Pact of 8; Sura's Echo for beating her at Pact 10. Azoth's Mirror (beat Azoth): a small wizard of you fights beside you."),
                Entry("Version borders", "Fused, dual and Pure arcana have a border in their colours on cards, shop cards, the HUD and Tomix's book."),
                Entry("Chaos stages", "Some stages turn Chaos: purple tiles, Chaos enemies and giants, better rewards, and that section's Council member corrupted."),
                Entry("Final champions", "The final room sometimes holds a primordial Archon, the Chaos Sovereign or the Primordial Alchemist instead of Sura, with its own entrance, second phase and ending."),
                InfusedStages.Unlocked
                    ? Entry("Citrinitas, the Yellowing", "A gold herald in the final room once the elements are free. Each element you hit it with twice is absorbed (an orb of its colour joins the ring around it) and deals 60% less from then on. Pure arcana keep finding the elements it lacks. With five absorbed it sheds the oldest every 20s.")
                    : Entry("???", "Something waits at dawn, once the elements are free."),
                Entry("Primordial robes", "Beat an element's Archon for its robe: its look, and that element's arcana hit harder, cool down faster and inflict their status more often. Own them all for the Alchemist's true form."),
                Entry("White Mantle", "Beat the Primordial Alchemist: infused and dual arcana hit harder and cool down faster while you wear it."),
                Entry("Infusion trials", "A trial portal: three waves with all your arcana forced into one element, for a pre-infused reward."),
                Entry("Bounties", "One per run, announced in the Hub and at the run's start, with a gold reward."),
                Entry("Nocturne's shuffle", "Free, with presets: full, arcana only, robe and relic, one element, or alchemist (lands on infused versions)."),
                Entry("Modifiers menu", "F1 in the Hub (pad: Skill4 in Tomi's book): switch each system on or off and tune its chances."),
            };
            if (ArcanosBridge.Present) g.Insert(12, Entry("Radiant and Prism stages", "With WoL Arcanos, variant stages can also be Radiant (bright, healing drops) or Prism (cycling elements), with their own enemies, arcana and rewards."));
            glossary = g;
            return g;
        }

        static KeyValuePair<string, string> Entry(string k, string v) { return new KeyValuePair<string, string>(k, v); }

        static GUIStyle wrap;
        static void DrawGlossary() { DrawList("Glossary", Glossary()); }
        static void DrawChronicle() { DrawList("The Chronicle", Chronicle()); }

        static void DrawList(string title, List<KeyValuePair<string, string>> g)
        {
            Rect box = Panel(Mathf.Min(560f, Screen.height - 40f));
            if (wrap == null || wrap.font != rowStyle.font) { wrap = new GUIStyle(rowStyle) { wordWrap = true, fontSize = 14, alignment = TextAnchor.UpperLeft, richText = true }; }
            Color text = new Color(0.9f, 0.88f, 0.84f), dim = new Color(0.7f, 0.68f, 0.64f), head = new Color(1f, 0.82f, 0.45f);
            GameFont.Shadowed(new Rect(box.x, box.y + 10f, box.width, 30f), title, titleStyle, new Color(1f, 0.9f, 0.6f));
            float y = box.y + 48f, bottom = box.yMax - 40f, inner = box.width - 60f;
            for (int i = scroll; i < g.Count; i++)
            {
                float bh = wrap.CalcHeight(new GUIContent(g[i].Value), inner);
                if (y + 22f + bh > bottom) break;
                GameFont.Shadowed(new Rect(box.x + 30f, y, inner, 22f), g[i].Key, rowStyle, head);
                y += 22f;
                GameFont.Shadowed(new Rect(box.x + 30f, y, inner, bh), g[i].Value, wrap, text);
                y += bh + 8f;
            }
            GameFont.Shadowed(new Rect(box.x, box.yMax - 30f, box.width, 22f), (scroll + 1) + " / " + g.Count + "  ·  Up / Down: scroll  ·  Left / Right: pages  ·  Interact / Esc: close", small, dim);
        }

        // v2.4.3: the Alchemist's Pact: modifiers with their heat, the level, the best cleared and the next unlock.
        static void DrawPact()
        {
            Rect box = Panel(Mathf.Min(560f, Screen.height - 40f));
            Color text = new Color(0.9f, 0.88f, 0.84f), dim = new Color(0.62f, 0.6f, 0.58f), head = new Color(1f, 0.82f, 0.45f), on = new Color(1f, 0.7f, 0.35f);
            GameFont.Shadowed(new Rect(box.x, box.y + 10f, box.width, 30f), "The Alchemist's Pact", titleStyle, new Color(1f, 0.9f, 0.6f));
            float y = box.y + 44f;
            GameFont.Shadowed(new Rect(box.x + 30f, y, box.width - 60f, 22f), "Pact level " + PactModifiers.Level + " / " + PactModifiers.MaxLevel + "  ·  best cleared " + PactModifiers.Best + "  ·  " + PactModifiers.NextUnlock(), rowStyle, head);
            y += 28f;
            if (wrap == null || wrap.font != rowStyle.font) wrap = new GUIStyle(rowStyle) { wordWrap = true, fontSize = 14, alignment = TextAnchor.UpperLeft, richText = true };
            for (int i = 0; i < PactModifiers.All.Length; i++)
            {
                PactMod m = PactModifiers.All[i];
                bool sel = i == pactCursor;
                string mark = m.On ? "[x] " : "[ ] ";
                Color c = m.On ? on : sel ? text : dim;
                Rect r = new Rect(box.x + 30f, y, box.width - 60f, 20f);
                GameFont.Shadowed(r, (sel ? "> " : "  ") + mark + m.Name + "  (+" + m.Heat + ")", rowStyle, c);
                y += 20f;
                if (sel)
                {
                    float bh = wrap.CalcHeight(new GUIContent(m.Desc), box.width - 90f);
                    GameFont.Shadowed(new Rect(box.x + 60f, y, box.width - 90f, bh), m.Desc, wrap, text);
                    y += bh + 4f;
                }
            }
            y += 6f;
            List<string> unlocks = new List<string>();
            foreach (AlchemyRelicDef d in AlchemyRelics.All) if (d.Unlock == null) unlocks.Add((AlchemyRelics.Unlocked(d) ? "<color=#ffd27a>" : "<color=#8a8680>") + d.Name + " (" + d.PactLevel + ")</color>");
            foreach (AlchemicalArcanaDef a in AlchemicalArcana.All) if (a.PactLevel > 0) unlocks.Add((AlchemicalArcana.Unlocked(a) ? "<color=#ffd27a>" : "<color=#8a8680>") + a.Name + " (" + a.PactLevel + ")</color>");
            string ul = "Unlocks by best Pact cleared: " + string.Join(", ", unlocks.ToArray());
            float uh = wrap.CalcHeight(new GUIContent(ul), box.width - 60f);
            if (y + uh < box.yMax - 36f) GameFont.Shadowed(new Rect(box.x + 30f, y, box.width - 60f, uh), ul, wrap, text);
            GameFont.Shadowed(new Rect(box.x, box.yMax - 30f, box.width, 22f), "Up / Down: choose  ·  Space / Enter / Confirm: toggle  ·  finish a run to raise your best  ·  Left / Right: pages", small, dim);
        }

        // v2.4.6: the Pact's rewards (and the reward arcana), each with its art, its name and how it unlocks; greyed until then.
        static void DrawRewards()
        {
            Rect box = Panel(Mathf.Min(580f, Screen.height - 40f));
            Color text = new Color(0.9f, 0.88f, 0.84f), dim = new Color(0.55f, 0.53f, 0.5f), head = new Color(1f, 0.82f, 0.45f);
            GameFont.Shadowed(new Rect(box.x, box.y + 10f, box.width, 30f), "Relics and Arcana", titleStyle, new Color(1f, 0.9f, 0.6f));
            List<KeyValuePair<Sprite, string[]>> cells = new List<KeyValuePair<Sprite, string[]>>();
            List<bool> open = new List<bool>();
            foreach (AlchemyRelicDef d in AlchemyRelics.All)
            {
                if (d.Alchemy && !AlchemyElement.Open) continue; // v2.4.56: the gilded relics stay secret until the Alchemist falls
                Sprite s = null; try { s = AlchemyRelics.Icon(d); } catch (Exception) { }
                cells.Add(new KeyValuePair<Sprite, string[]>(s, new[] { d.Name + "  (relic)", d.Unlock != null ? AlchemyRelics.How(d) : "Best Pact " + d.PactLevel }));
                open.Add(AlchemyRelics.Unlocked(d));
            }
            foreach (AlchemicalArcanaDef a in AlchemicalArcana.All)
            {
                if (AlchemicalArcana.Hidden(a)) continue; // v2.4.52: the Alchemy arcana stay secret until the Alchemist falls
                Sprite s = null; try { s = AlchemicalArcana.Icon(a); } catch (Exception) { }
                string how = a.How ?? (a.PactLevel > 0 ? "Best Pact " + a.PactLevel : "Beat Azoth"); // v2.4.19: each arcana says how it unlocks
                string shown = a.Name; try { string n = TextManager.GetSkillName(a.ID); if (!string.IsNullOrEmpty(n)) shown = n; } catch (Exception) { } // v2.4.9: the arcana's own name
                cells.Add(new KeyValuePair<Sprite, string[]>(s, new[] { shown, how }));
                open.Add(AlchemicalArcana.Unlocked(a));
            }
            float y0 = box.y + 46f, colW = (box.width - 60f) / 2f, rowH = Mathf.Min(66f, (box.height - 90f) / Mathf.Ceil(cells.Count / 2f));
            if (wrap == null || wrap.font != rowStyle.font) wrap = new GUIStyle(rowStyle) { wordWrap = true, fontSize = 14, alignment = TextAnchor.UpperLeft, richText = true };
            for (int i = 0; i < cells.Count; i++)
            {
                int col = i % 2, row = i / 2;
                float x = box.x + 30f + col * colW, y = y0 + row * rowH;
                float ic = Mathf.Min(44f, rowH - 6f);
                if (cells[i].Key != null) IntroUI.DrawSprite(new Rect(x, y + 2f, ic, ic), cells[i].Key, open[i] ? Color.white : new Color(0.35f, 0.35f, 0.38f, 0.9f));
                GameFont.Shadowed(new Rect(x + ic + 8f, y + 2f, colW - ic - 12f, 20f), cells[i].Value[0], rowStyle, open[i] ? head : dim);
                GameFont.Shadowed(new Rect(x + ic + 8f, y + 22f, colW - ic - 12f, 20f), open[i] ? "unlocked" : cells[i].Value[1], wrap, open[i] ? text : dim);
            }
            GameFont.Shadowed(new Rect(box.x, box.yMax - 30f, box.width, 22f), "Unlocked ones join the run's drops and shops  ·  Left / Right: pages  ·  Interact / Esc: close", small, dim);
        }

        static bool Pad(ChaosInputDevice dev, string action)
        {
            if (dev == null) return false;
            try { return dev.GetButtonDown(action); } catch (Exception) { return false; }
        }

        void OnGUI()
        {
            if (!InHubScene || TomiInfusion.InRun) return;
            if (rowStyle == null || GameFont.Changed(ref styleFont))
            {
                titleStyle = GameFont.Style(GUI.skin.label, 22, TextAnchor.MiddleCenter, true);
                rowStyle = GameFont.Style(GUI.skin.label, 16, TextAnchor.MiddleLeft);
                small = GameFont.Style(GUI.skin.label, 12, TextAnchor.MiddleCenter);
                prompt = GameFont.Style(GUI.skin.label, 17, TextAnchor.MiddleCenter, false, true);
            }
            Player p = Elites.Player0;
            if (!IsOpen)
            {
                // The prompt over the statue when you're close.
                if (ModifiersMenu.IsOpen || NocturneMenu.IsOpen || !Near(p)) return;
                Camera cam = Camera.main;
                if (cam == null) return;
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(statueBounds.center.x, statueBounds.max.y + 0.4f, 0f));
                if (sp.z < 0f) return;
                // v2.4.5: on a dark band (it was hard to read over the statue).
                string label = "Rival League  ·  Glossary  ·  Chronicle  ·  Pact  ·  Interact";
                float tw = prompt.CalcSize(new GUIContent(label)).x + 28f;
                Rect band = new Rect(sp.x - tw / 2f, Screen.height - sp.y - 17f, tw, 32f);
                Color old = GUI.color;
                GUI.color = new Color(0.04f, 0.03f, 0.07f, 0.85f);
                GUI.DrawTexture(band, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.82f, 0.45f, 0.9f);
                GUI.DrawTexture(new Rect(band.x, band.y, band.width, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(band.x, band.yMax - 2f, band.width, 2f), Texture2D.whiteTexture);
                GUI.color = old;
                GameFont.Shadowed(band, label, prompt, new Color(1f, 0.88f, 0.55f));
                return;
            }
            if (page == 1) DrawGlossary(); else if (page == 2) DrawChronicle(); else if (page == 3) DrawPact(); else if (page == 4) DrawRewards(); else Draw();
        }

        static void Row(Rect box, ref float y, string left, string right, Color c)
        {
            Rect r = new Rect(box.x + 30f, y, box.width - 60f, 24f);
            GameFont.Shadowed(r, left, rowStyle, c);
            if (right != null) GameFont.Shadowed(r, "<color=#ffd27a>" + right + "</color>", Right(), c);
            y += 24f;
        }

        static GUIStyle right;
        static GUIStyle Right() { if (right == null || right.font != rowStyle.font) right = new GUIStyle(rowStyle) { alignment = TextAnchor.MiddleRight, richText = true }; return right; }

        static Rect Panel(float h)
        {
            float w = Mathf.Min(620f, Screen.width - 40f);
            Rect box = new Rect((Screen.width - w) / 2f, Mathf.Max(20f, (Screen.height - h) / 2f), w, h);
            Color old = GUI.color;
            GUI.color = new Color(0.04f, 0.03f, 0.07f, 0.92f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.8f, 0.45f, 0.9f);
            GUI.DrawTexture(new Rect(box.x, box.y, box.width, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(box.x, box.yMax - 2f, box.width, 2f), Texture2D.whiteTexture);
            GUI.color = old;
            return box;
        }

        static void Draw()
        {
            List<string> prefixes = new List<string> { "Flame", "Frost", "Earth", "Wind", "Thunder", "Chaos" };
            if (ArcanosBridge.Present) { prefixes.Add("Radiant"); prefixes.Add("Prism"); }
            Rect box = Panel(302f + 24f * prefixes.Count); // v2.2.0: + the Philosopher's Robe row (v2.3.0: + the Philosopher)
            Color text = new Color(0.9f, 0.88f, 0.84f), dim = new Color(0.7f, 0.68f, 0.64f);
            GameFont.Shadowed(new Rect(box.x, box.y + 10f, box.width, 30f), "Rival League", titleStyle, new Color(1f, 0.9f, 0.6f));
            float y = box.y + 48f;
            if (!League.On) { Row(box, ref y, "The league is off (modifiers menu, F1)", null, dim); }
            else
            {
                Row(box, ref y, "Rank:  " + League.RankName, League.Points + " pts  ·  " + League.NextRankText, text);
                y += 6f;
                int tw = 0, tl = 0;
                foreach (string pf in prefixes)
                {
                    LeagueRival r = League.For(pf);
                    if (r == null) continue;
                    tw += r.Wins; tl += r.Losses;
                    Color ec = ElementalGiants.ElementColor(pf);
                    Row(box, ref y, r.Name + "  <color=#" + ColorUtility.ToHtmlStringRGB(ec) + ">(" + ElementalGiants.ElementColorName(pf) + ")</color>",
                        r.Wins + r.Losses == 0 ? "not met yet" : r.Wins + " – " + r.Losses, text);
                }
                Row(box, ref y, "All rivals", tw + " – " + tl, dim);
            }
            y += 6f;
            int aw = Progress.GetInt("alchemist.wins");
            Row(box, ref y, WhiteAlchemist.Name, aw > 0 ? "defeated " + aw + (aw == 1 ? " time" : " times") : "not yet defeated", text);
            Row(box, ref y, "White Mantle", !WhiteMantle.Unlocked ? "locked" : WhiteMantle.Worn ? "worn" : "in the wardrobe", text);
            Row(box, ref y, Philosopher.Name, !Rubedo.Fused ? "???" : Philosopher.Defeated ? "defeated " + Progress.GetInt("philosopher.wins") + "x  ·  the Stone is yours" : "not yet defeated", text); // v2.3.0
            Row(box, ref y, PhilosophersRobe.Name, PhilosophersRobe.Unlocked ? (PhilosophersRobe.Worn ? "worn" : "in the wardrobe") : "complete the Great Work", text); // v2.2.0
            Row(box, ref y, GrandmasterRobe.Name, GrandmasterRobe.Unlocked ? (GrandmasterRobe.Worn ? "worn" : "in the wardrobe") : "reach Grandmaster", text);
            Row(box, ref y, "Primordial robes (beat Archons)", PrimordialRobes.UnlockedCount + " / " + PrimordialRobes.All.Length + (PrimordialRobes.Worn != null ? "  ·  wearing " + PrimordialRobes.Worn.Element : ""), text);
            if (Bounties.Active && Plugin.BountiesEnabled.Value)
                Row(box, ref y, "Next run's bounty:  " + Bounties.Text, Bounties.Reward + "+ gold", text);
            if (Plugin.TestMode) Row(box, ref y, "Test hotkeys on: nothing is saved this session", null, new Color(1f, 0.55f, 0.45f));
            if (AlchemistTrueForm.Earned) Row(box, ref y, "Every Primordial robe: the Alchemist will show its true form", null, new Color(1f, 0.95f, 0.8f));
            GameFont.Shadowed(new Rect(box.x, box.yMax - 30f, box.width, 22f), "Left / Right: glossary  ·  the Chronicle (lore)  ·  Interact / Esc / F2: close", small, dim);
        }
    }
}
