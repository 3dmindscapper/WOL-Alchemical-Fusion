using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WolHybridBosses
{
    // v1.1.1: Archons (the final champions that replace Sura, and the Archons behind Hard rival portals) look like
    // primordial versions of their element: the whole body in the element's palette (as the Primordial Alchemist is in
    // white) with a permanent aura of its colour. In the final room they also speak before the fight, as the element
    // itself: the Primordial Alchemist's eldest children.
    internal static class ArchonLook
    {
        // Ramp key for a rival prefix (Flame, Frost, Earth, Wind, Thunder, Chaos, Radiant). Prism has its own cycling
        // look, so it keeps it.
        internal static string RampFor(Enemy e, string prefix)
        {
            if (prefix == "Chaos") return "Chaos";
            if (prefix == "Radiant") return "Radiant";
            if (prefix == "Prism") return null;
            ElementType el;
            return ElementalGiants.TryGetElement(e, prefix, out el) ? ElementRamps.ForElement(el) : null;
        }

        // Without an enemy at hand (the loading board).
        internal static string RampForPrefix(string prefix)
        {
            switch (prefix)
            {
                case "Flame": return "Fire";
                case "Frost": return "Water";
                case "Earth": return "Earth";
                case "Wind": return "Wind";
                case "Thunder": return "Thunder";
                case "Chaos": return "Chaos";
                case "Radiant": return "Radiant";
                default: return null;
            }
        }

        internal static void Setup(Enemy e, string prefix)
        {
            if (e == null) return;
            string key = RampFor(e, prefix);
            if (key != null) try { RecolorEngine.RecolorBody(e, key, false); } catch (Exception ex) { Plugin.Log.LogWarning("ARCHON recolour failed: " + ex.Message); }
            Color c = ElementalGiants.ElementColor(prefix);
            WhiteAura.Attach(e.transform, e.spriteRenderer != null ? e.spriteRenderer.material : null, new Color(c.r * 1.5f, c.g * 1.5f, c.b * 1.5f, 0.5f));
            RobeArt.Dress(e, RobeArt.ForPrefix(prefix)); // v2.4.48: its own Primordial robe
            Plugin.Log.LogInfo("ARCHON look: " + prefix + " (" + (key ?? "own look") + "), aura");
        }
    }

    internal static class ArchonLines
    {
        static string Pick(string[] o) { return o[UnityEngine.Random.Range(0, o.Length)]; }

        static readonly Dictionary<string, string[]> Hello = new Dictionary<string, string[]>
        {
            { "Flame", new[] { "I am the first fire. Every spark you have cast was a candle lit from me.", "Before there was warmth, there was me. I am the Fire Archon." } },
            { "Frost", new[] { "I am the first tide and the first frost. Every drop remembers my name.", "The oceans are my breath held still. I am the Water Archon." } },
            { "Earth", new[] { "I am the bedrock under every world. Mountains are my bones.", "Patience made flesh. I am the Earth Archon, and I have waited for you." } },
            { "Wind", new[] { "I am the first breath. Every gust you have ridden was me, passing through.", "You cannot cage the sky. I am the Wind Archon." } },
            { "Thunder", new[] { "I am the first storm. Every bolt you throw is an echo of my voice.", "The sky splits when I speak. I am the Thunder Archon." } },
            { "Chaos", new[] { "I am what the elements were before they had names. I am the Chaos Sovereign.", "Order is a story you tell yourself. I am the Chaos Sovereign, and I am done listening." } },
            { "Radiant", new[] { "I am the first light, the dawn before all dawns. I am the Radiant Archon.", "Every shadow you cast, I made possible. I am the Radiant Archon." } },
            { "Prism", new[] { "I am every colour at once, light split and reborn. I am the Prismatic Archon.", "One light, endless faces. I am the Prismatic Archon." } },
        };

        static readonly string[] Throne =
        {
            "Sura's throne is empty tonight. The elements have sent their eldest instead.",
            "The Council's master is not here. You face something older.",
            "Sura borrowed our power for years. Tonight we take the stage ourselves.",
        };

        static readonly string[] Challenge =
        {
            "Show me you are worthy of the power you have borrowed.",
            "Come, little wizard. Return what is ours.",
            "Let us see if the elements still answer you when I am in the room.",
        };

        internal static List<string> IntroLines(string prefix)
        {
            string[] h;
            List<string> l = new List<string> { Hello.TryGetValue(prefix ?? "", out h) ? Pick(h) : "I am an Archon, the element made flesh." };
            l.Add(Pick(Throne));
            string gear = GearReaction.ForArchon(prefix); // v1.1.1
            if (gear != null) l.Add(gear);
            l.Add(Pick(Challenge));
            return l;
        }
    }

    // A champion's spoken intro in the final room: frozen and untouchable while it speaks, the camera on it.
    internal static class ChampionSpeech
    {
        internal static IEnumerator Monologue(Enemy boss, string speaker, List<string> lines, Color colour)
        {
            if (boss == null || lines == null || lines.Count == 0) yield break;
            // v1.1.1: it stays put and untouchable for as long as the conversation lasts (no fixed timer any more).
            boss.enabled = false;
            if (boss.movement != null) boss.movement.EndMovement();
            if (boss.health != null) try { boss.health.SetInvulnerabilityDuration(600f, false); } catch (Exception) { }
            try { CameraController cam = CameraController.Instance; if (cam != null) cam.OverrideAndMoveCameraToLocation(boss.transform, null, 600f, true, false, false, false); } catch (Exception) { }
            yield return Converse(speaker, lines, colour);
            if (boss != null && boss.health != null) try { boss.health.SetInvulnerabilityDuration(0.5f, false); } catch (Exception) { }
            Plugin.Log.LogInfo("FINAL " + speaker + " spoke " + lines.Count + " lines");
        }
        // v1.1.1: a conversation: everyone stays put (the players paused, the speaker frozen by its caller), each line
        // stays until Confirm / Interact (pad) or Space / Enter / E / F is pressed: the first press finishes the
        // typing, the next one moves on. Lines still move on by themselves after a generous read time.
        internal static IEnumerator Converse(string speaker, List<string> lines, Color colour)
        {
            if (lines == null || lines.Count == 0) yield break;
            RivalSpeech.Skippable = true;
            RivalSpeech.Pulse();
            try { GameController.PauseAllPlayers(true); } catch (Exception) { }
            foreach (string l in lines)
            {
                RivalSpeech.Say(speaker, l, colour, 600f);
                float start = Time.unscaledTime, auto = 4.5f + l.Length * 0.06f;
                yield return null;
                while (Time.unscaledTime - start < auto)
                {
                    RivalSpeech.Pulse();
                    if (Time.unscaledTime - start > 0.2f && Advance())
                    {
                        if (!RivalSpeech.FullyShown) RivalSpeech.ShowAll();
                        else break;
                    }
                    yield return null;
                }
            }
            RivalSpeech.Hide();
            RivalSpeech.Skippable = false;
            try { GameController.PauseAllPlayers(false); } catch (Exception) { }
        }

        static bool Advance()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)) return true;
            Player p = Elites.Player0;
            ChaosInputDevice dev = p != null ? p.inputDevice : null;
            if (dev == null) return false;
            try { return dev.GetButtonDown("Confirm") || dev.GetButtonDown("Interact"); } catch (Exception) { return false; }
        }
    }

    // v1.1.1: alternate endings. Sura keeps the game's own ending. When a champion falls instead, the room's victory
    // runs as usual (Sura's victory dialogue is off on champion runs), and this epilogue plays in its place: the
    // champion's last words while you stand in the recoloured castle, then an ending card of its own. The exit portal
    // and the game's ending scene follow as normal.
    internal static class ChampionEpilogue
    {
        static readonly Dictionary<string, string[]> Last = new Dictionary<string, string[]>
        {
            { "Flame", new[] { "So... the spark outshines the fire.", "I return to the first flame. Every ember you light will remember tonight.", "Burn brightly, wizard. Burn for both of us." } },
            { "Frost", new[] { "The tide... recedes.", "I flow back into every sea and every frost. You will find me in the rain.", "Be like water, wizard. Do not let them hold you." } },
            { "Earth", new[] { "Even mountains wear away.", "I sink back into the bedrock. Every stone you raise is mine, lent to you.", "Stand firm, wizard. The ground will hold you." } },
            { "Wind", new[] { "Ha... caught at last.", "I scatter into every breeze. You will feel me on every road you run.", "Run free, wizard. Nothing should cage you." } },
            { "Thunder", new[] { "The storm... falls quiet.", "I go back into the clouds. Listen for me in every thunderclap.", "Strike first, wizard. Strike true." } },
            { "Chaos", new[] { "Order wins... for now.", "I unravel into everything at once. You will never be rid of me, and you would not want to be.", "Stay strange, wizard. It suits you." } },
            { "Radiant", new[] { "The light... dims.", "I return to the dawn. Every morning, I will rise where you can see me.", "Shine, wizard. Someone is always watching for your light." } },
            { "Prism", new[] { "Every colour... fading to one.", "I split back into the spectrum. Look for me where the light bends.", "Be many things, wizard. Be all of them well." } },
        };

        static readonly Dictionary<string, string> Endings = new Dictionary<string, string>
        {
            { "Flame", "The First Fire Returns" }, { "Frost", "The Tide Goes Out" }, { "Earth", "The Mountain Sleeps" }, { "Wind", "The Gale Is Free" },
            { "Thunder", "The Storm Falls Silent" }, { "Chaos", "The Sovereign Unravels" }, { "Radiant", "The Last Dawn" }, { "Prism", "The Spectrum Scatters" },
        };

        static readonly string[] AlchemistLast =
        {
            "So this is what it feels like... to be transmuted.",
            "Do not mourn me. I was never one thing. I was always every element, waiting to be mixed.",
            "Now I settle into the one who fused me. Carry the essence, wizard. Every spark you cast is mine, and yours.",
        };

        internal static IEnumerator Play(string prefix, bool alchemist, string title)
        {
            // After the victory card and the reward cards.
            float wait = 0f;
            while (IntroUI.Busy && wait < 10f) { wait += 0.25f; yield return new WaitForSeconds(0.25f); }
            yield return new WaitForSeconds(1f);
            bool philosopher = FinalRun.Philosopher; // v2.3.0
            bool citrinitas = FinalRun.Citrinitas; // v2.3.18
            Color colour = philosopher ? Philosopher.Colour : citrinitas ? Citrinitas.Colour : alchemist ? WhiteAlchemist.White : ElementalGiants.ElementColor(prefix);
            string[] last;
            if (philosopher) last = Philosopher.Last;
            else if (citrinitas) last = Citrinitas.Last;
            else if (alchemist)
            {
                last = AlchemistLast;
                // v2.4.51: the first win: its notes, the Alchemy page.
                if (AlchemyElement.JustOpened) { AlchemyElement.JustOpened = false; last = new List<string>(AlchemistLast) { "Take my notes, wizard. Alchemy is yours to read now... and others will come to read it too." }.ToArray(); }
                // v2.1.0: its true form beaten for the first time: it frees the elements.
                if (InfusedStages.JustUnlocked) { last = new List<string>(AlchemistLast) { "...and now the elements are free to roam, and merge, as they wish." }.ToArray(); }
                // v2.2.0: its fourth phase beaten for the first time: the Work is complete.
                if (Rubedo.JustFused) last = new[] { "White... and now red. So this is how the Work ends.", "Every element, one at last. You did not defeat me. You completed me.", "...and so the elements have achieved true fusion." };
            }
            else if (!Last.TryGetValue(prefix ?? "", out last)) last = new[] { "The element returns to its source." };
            yield return ChampionSpeech.Converse(title, new List<string>(last), colour); // v1.1.1: skippable, everyone paused
            string ending;
            if (philosopher) ending = "Lapis Philosophorum";
            else if (citrinitas) ending = "The Dawn";
            else if (alchemist) ending = Rubedo.JustFused ? "True Fusion" : InfusedStages.JustUnlocked ? "The Unbound Elements" : "The Primordial Return";
            else if (!Endings.TryGetValue(prefix ?? "", out ending)) ending = "The Element Returns";
            IntroUI.Show("Ending: " + ending, citrinitas ? "The dawn has passed through you  ·  the red is next" : alchemist ? "The essence of every element lives on in you" : "Sura's throne stays empty  ·  " + title + " has returned to its element", colour, null, 6f);
            Plugin.Log.LogInfo("FINAL epilogue: " + ending);
            // v2.4.52: the first win over the Alchemist reveals the Alchemy arcana (hidden until now)
            if (alchemist && AlchemyElement.Revealed != null)
            {
                List<string> names = AlchemyElement.Revealed;
                AlchemyElement.Revealed = null;
                yield return new WaitForSeconds(6.3f);
                IntroUI.Show("Alchemy revealed", (names.Count > 0 ? "Unlocked now: " + string.Join(", ", names.ToArray()) + "  ·  " : "") + "a new page in Tomi's book  ·  the statue's page shows how to unlock the rest", AlchemistRival.Colour, null, 6f);
                Plugin.Log.LogInfo("ALCHEMY revealed (" + names.Count + " unlocked now)");
            }
        }
    }
}