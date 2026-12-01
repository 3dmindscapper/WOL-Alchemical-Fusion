# Changelog

## 2.4.95
- **The special stages are furnished:** their pillars, statues and other decorations are replaced with drawn props: sarcophagi and candles in the Ossuary, alembics and brass pipes in the Athanor, obelisks and rift stones in Chaos, white columns in Radiance, crystal spires in Prism.
- **Each special stage has a hazard** while you fight, always marked before it strikes: grasping graves in the Ossuary, gold vents in the Athanor, drifting rifts in Chaos, sunbeams in Radiance, refracting mirrors in Prism. Turn them off with StageVariants.StageHazards.
- **The rest of the roster is drawn for the special stages:** Lancers, Coffin Knights and blobs wear the stage's design, and every other enemy (Cyclops, Macho Ghouls, golems...) takes its colours.
- **Necromantic and Alchemical Masters:** once those schools are open, a Council Master can now and then fight shifted into necromancy or alchemy, drawn so, with lines of its own. The Alchemical Master's hits transmute you. Chance: StageVariants.MasterSchoolChance.
- **Test overlay (Alt+I, test mode only):** shows the run's tiers and shifts, the unlock ladder, this stage's variant, the Council fight ahead, and the skin every nearby enemy wears. A playtest checklist is in TESTING.md on GitHub.
- **Performance:** redrawn bodies cache their renderers and materials instead of searching for them every frame.
## 2.4.94
- **Every giant now looks like the stage it spawns in**, drawn instead of palette-swapped.
  - **On the elemental stages**, the giant knights, mages, archers, rogues, summoners and ghouls each wear their element:
    - **Fire:** crimson and ember-lit iron, crowned with flame.
    - **Water:** deep blue rimmed with frost, beaded with droplets.
    - **Earth:** moss and bronze, plated with stone, crowned with stone points.
    - **Air:** jade and silver, banded with wind, a whorl round their heads.
    - **Lightning:** indigo and gold, bolts through the cloth, a spark over their heads.
  - **Every other giant follows suit:** the Super Coffin, the Super Lancer, the giant golem, the Giant Cyclops and the rest take their stage's colours, on elemental and special stages alike.
  - Each giant gets an outline in its stage's colour.
## 2.4.93
- **The new tiers now unlock one by one,** each opened by beating what came before:
  1. **The Athanor:** open the Alchemy page (beat the Primordial Alchemist).
  2. **The Ossuary:** open the Necromancy page (beat the Necromancer).
  3. **Chaos:** beat the Philosopher's Golem or the Bone Wyrm Magus.
  4. **Radiance:** beat the Herald of Sura.
  5. **Prism:** beat the Dawn Seraph.
  6. **Shifted tiers:** beat three different school bosses.
- **Each new step is announced** when you return to the Hub, with a hint for the next one. The modifiers menu (F1 in the Hub) shows your progress up the ladder.
- **To skip it:** the "Unlock all tiers" toggle in that menu (or StageVariants.UnlockAllTiers) opens everything at once.
## 2.4.92
- **The custom bosses speak.** The Bone Wyrm Magus, the Philosopher's Golem, the Herald of Sura, the Dawn Seraph and the Prism Eye now talk to you in the game's own dialog box, with their portrait in it, before the fight and after it, as the Council Masters do.
- **Shifted school tiers.** An Ossuary, Athanor, Chaos, Radiance or Prism tier can now come shifted into an element or another school. A Burning Ossuary, a Drowned Athanor and a Gilded Prism are all possible.
  - The stage takes the shift's colours, and so do its enemies.
  - The boss is drawn in the shift: a Wyrm with flame-red wings, a Golem whose seams run with frost.
  - It remarks on the change when it greets you.
  - **Config:** StageVariants.SchoolShiftChance (35% by default).
- The Masters gain Necromancy and Alchemy looks for their shifts.
- **Test keys:** hold Shift with a boss's key (Alt+Shift+W / Q / E / T / U) to fight it in a random shift.
## 2.4.91
- **The Dawn Seraph, Radiance's own Council boss:** a lancer reborn in gold and ivory, with a spear of sunlight, a great halo and six wings of light.
  - **Spears of sunlight** fall from the sky in a line toward you.
  - **Crosses of judgement** burn across the floor where you stand.
  - **Rings of dawn** roll outward: dash through them or outrun them.
  - At half health its wings unfold and feathers of light rain down. After each barrage it kneels, and that's when your hits land harder.
- **The Prism Eye, Prism's own Council boss:** a giant cyclops of faceted crystal with a rainbow in its eye.
  - **Prisms** rise around the room. It fires into them, and each splits the light into a fan of coloured beams, each a different element.
  - **A spectrum ray** sweeps around from its eye.
  - **Shards** fly out and burst.
  - After each barrage it cracks, and your hits land harder.
- **Their giants** are the stage's own designs, grown huge, with a gold or white outline.
- **Their enemies** cast arcana of every element, turned to the stage's: Radiance strikes as light (Thunder's damage) in gold, and Prism cycles through the elements, each in its own colours.
- Both bosses appear on the loading board. Test keys: Alt+T for the Seraph, Alt+U for the Prism Eye.
## 2.4.90
- **Radiance and Prism are now stages of their own,** tiers a run can pick, drawn from scratch. They no longer need WoL Arcanos (with it installed, its arcana join their enemies' pools).
  - **Radiance, a sanctum of light** (built on the Wind stage): white marble on a gold grid with sunbursts, a frieze of golden halos, stained-glass windows, and drops that open onto bright sky. Its enemies wear ivory and gold with halos over their heads; its knights have wings of light.
  - **Prism, a spire of crystal** (built on the Fire stage): dark faceted glass crossed by refracted rays, crystal clusters in every hue, a glowing spectrum along the walls, and aurora in the depths. Its enemies are dark crystal and glass, rimmed with the spectrum, with a prism shard floating over each head.
  - Their Council is the Master, drawn Radiant or Prismatic.
  - **Config:** StageVariants.RadianceWeight and PrismWeight (1 = as likely as any element, 0 = never).
## 2.4.89
- **New loading-board portraits.** The Bone Wyrm Magus, the Philosopher's Golem and the Herald of Sura now sit in proper round medallions: the boss's head and shoulders on a disc in its own colours, kept inside the circle.
- **The shifted Council appears on the loading board too.** A Master that will fight infused or as a variant shows its shifted look in its circle, on a disc of that shift's colours.
## 2.4.88
- **The shifted Council, drawn.** A Council Master that fights infused with another element, or as a Radiant, Prismatic, Pure, Infused or Corrupted Master, is now drawn that way on its own frames instead of tinted.
  - Only its element's garments, its gold trim and its magic change. Skin, hair and its dark clothes stay its own.
  - Each element has its own look:
    - **Fire:** flames licking up from the cloth.
    - **Water:** a rim of frost and falling droplets.
    - **Earth:** the cloth broken into stone plates with moss.
    - **Air:** bands of wind and trailing wisps.
    - **Lightning:** bolts zigzagging through it and sparks.
  - The variants have theirs: **Chaos** violet full of stars, **Radiant** gold glints, **Pure** white with gold filigree, **Prismatic** every hue in bands.

## 2.4.59
- **Necromancy, the Nigredo:** a second arcana school, the dark first stage of the Great Work. Its arcana join the Alchemy page once you beat **the Necromancer**.
  - **Doom:** necromancy's hits leave Doom on enemies. At 3 stacks an enemy is Doomed and a skull hangs over it.
  - **What happens when a Doomed enemy dies:**
    - **Corpse Burst:** it explodes in violet smoke round a screaming skull, hurting and Dooming what's near, so packs chain.
    - **Revenant:** it rises as a ghost of itself and fights for you for a few seconds, then bursts. Revenants are made the way the game's own Mind Control turns enemies, so each keeps its own moves.
  - **The Necromancer:** a new rival portal once the Alchemy page is open.
    - **Look:** its own robe (violet-black, a torn hem, a bone crown, a skull on its back).
    - **Kit:** bone darts, grave hands, a death knell, and it raises the game's Skeleton Mages.
    - **Prizes:** your first win opens necromancy, and each win drops a chest and a necromancy arcana.
- **Ten necromancy arcana:**
  - **Reaper's Scythe (basic):** three sweeps of a scythe, the third reaping wide. *Sig:* a spinning reap.
  - **Bone Darts (basic):** a fan of three darts. *Sig:* five that pierce.
  - **Wraith Step (dash):** you pass through enemies as a wraith, and the shade you leave behind bursts.
  - **Grave Leap (dash):** you sink into the floor and burst out where you aim, and bone hands hold what's near.
  - **Raise Dead:** the last three enemies to die near you rise as Revenants. With no dead around, two of the game's skeleton allies answer instead.
  - **Corpse Bloom:** every corpse near you bursts in turn.
  - **Grave Hands:** bone hands hold every enemy in a zone, Dooming it, and what dies in their grip rises.
  - **Skeleton Legion:** three of the game's skeleton warriors fight beside you, and their blows leave Doom.
  - **Death's Toll:** a great bell rings twice. Doomed enemies take damage for each stack, and the last toll bursts them.
  - **Nigredo:** the blackening. Everything in a circle turns black and Doomed, and a silver or gold enemy rots: its gold turns to twice the Doom and it bursts.
- **Three relics:** Grave Dust (Doomed at 2 stacks), Black Candle (Revenants last longer), Bone Charm (wider Corpse Bursts).
- **Unlocks:** necromancy opens with your first win over the Necromancer. Then each arcana and relic unlocks by its own counter (Doomed kills, Corpse Bursts, Revenants raised); the statue's rewards page shows how.
## 2.4.58
- **New: Gemini** (Alchemy, an agent arcana): Castor and Pollux, gold and silver hooded twins drawn in the style of the game's agents (a glow round them, a floor shadow, a casting pose), fight beside you for 12s. They take turns firing homing orbs. Gold shots turn enemies toward gold, and silver shots slow them too. **Signature:** 15s, and every fourth volley they cast together, a bolt of electrum that leaps between three enemies. **Unlock:** turn 100 enemies gold.
- **Gold Leaf Storm reworked:** the game's own spinning wind ring, gilded, whirls round you while bigger leaves tumble in two orbiting layers with after-image trails. Each leaf cuts with a small slash, and the leaves scatter outward when the storm ends.
- **Electrum Arc works on its own now:** each enemy it strikes turns silver at once, a silver one turns gold, and a gold one takes double and is flash-frozen. With only one enemy around, the arc keeps coming back to it (softer each time).


## 2.3.0: the Philosopher
- **The Philosopher, the true final boss:** once the Great Work is complete, the final room can hold the Philosopher (config FinalBoss.PhilosopherChance, 20% of champion runs; modifiers menu row). Crimson and gold with a red-gold aura, and every attack an empowered Pure arcana: it cycles through every element with full status and 25% more damage. A second phase at half health ("Projected": more arcana, faster) and **the Stone** at 20% (heals to 40%, faster still, the arena glowing red). Its own lines and ending ("The Philosopher's Stone").
- **The Philosopher's Stone (relic):** beating the Philosopher adds it to runs and the Plaza's shop. While you carry it, one of your equipped arcana becomes Pure, even if you haven't unlocked its Pure version. Its icon is a stone / gem relic's, recoloured crimson and gold.
- **Rubedo arcana:** in the Philosopher's Robe your Pure arcana turn crimson and gold instead of white, with a red-gold flare: the robe's empowerment, visible. Their card says so.
- **Purified Council:** a tier whose first variant stage is Pure purifies its Council member: white, attacks cycling through every element, echoes of every element, lines of its own, and a chest with an arcana infused in another element.
- **Rivals and Archons comment on Pure arcana:** one, or all of them (and rivals notice the Philosopher's colours too).
- **Test key:** Alt+P puts the Philosopher in the final room and jumps there.

## 2.2.0: Magnum Opus, part 3 (Rubedo, True Fusion)
- **The Alchemist notices Pure arcana:** its opening comment reacts to your Pure arcana, all of them Pure, or the Mirror.
- **The Mirror:** face the Primordial Alchemist with every equipped arcana Pure (signature, basic and dash included) while wearing its White Mantle. After its true form, at 10% health it becomes **the Pure Alchemist**: a fourth phase, fully white, healed to 45%, its every attack Pure (cycling through the elements, each with its status), the arena turning gold-red. Once the Mirror has happened, every later true-form fight has this fourth phase.
- **True Fusion:** beating the Pure Alchemist ends with "...and so the elements have achieved true fusion" (ending card "True Fusion"). It unlocks **Pure stages** and the **Philosopher's Robe**.
- **Pure stages:** a new variant stage outcome (its own share in the modifiers menu). The stage is pearl white, its loading-board square white with a mirrored Chaos symbol. Its enemies and giants wield arcana of every element, their attacks cycling through the elements (status at half chance), white with a touch of the element in use. Its rival is a Pure wizard. More gold and drops, infused drops twice as common.
- **The Philosopher's Robe** (final reward, crimson and gold, in the wardrobe): your Pure arcana inflict their status at full chance and gain the +10% infusion bonus.
- **Signature arcana can now be infused** (and so become Pure).
- Hints along the way: a Hub card after the true form points toward the Mirror, the glossary teases each step, the League board lists the robe.
- **Test key:** Alt+= turns Rubedo on for the session (the fourth phase always on, Pure stages possible; Shift+F11 on a stage cycles to Pure).

## 2.1.0: Magnum Opus, part 2 (the Unbound Elements)
- **The Unbound Elements:** beat the Primordial Alchemist with every Primordial robe (its true form) and, as it falls, it frees the elements ("...and now the elements are free to roam, and merge, as they wish"; the ending card reads "The Unbound Elements"). A card announces it back in the Hub.
- **Infused stages:** from then on a variant stage can come out **Infused** instead of Chaos / Radiant / Prism: two base elements merged, from the run's seed.
  - The stage in both elements' colours (the first in the shadows, the second in the highlights), titled "Infused Fire / Water ...", and both element icons side by side on its loading-board square.
  - Its enemies, giants and escorts take both elements: two-tone bodies, attacks alternating between the two (each with its own damage type and status), arcana of both. Its rival is a dual wizard whose arcana alternate the pair, and that section's Council member is infused with the second element.
  - More gold and drops (like Chaos stages), and infused drops and shop stock are three times as common there, in the pair's elements.
  - A card explains the stage as you arrive; the glossary teases it until unlocked; the modifiers menu has an "Infused stages" share (config StageVariants.InfusedShare).
- **Pure arcana pick up a touch of colour:** after a Pure arcana strikes with an element, its next casts carry a little of that element's colour while staying mostly white.
- **Test key:** Alt+- turns the Unbound Elements on for the session (then Shift+F11 on a stage cycles to Infused).

## 2.0.0: Magnum Opus, part 1 (Albedo)
- **Pure versions (Albedo):** unlock every element (Fire, Water, Ice, Earth, Wind, Thunder, Chaos; its own element aside) as a version of one arcana and Tomix's book offers it **Pure**: white, with a cycling mix of every element's effects, and each hit strikes with the element that enemy is weakest to, along with that element's status.
  - **The adaptive generalist:** its status comes 40% less often than a normal infusion's, it has no flat +10% (its extra damage is the enemy's own weakness), and Primordial robes don't boost it (it has no fixed element). Against an enemy with no weakness it's a plain hit. Focused builds win on stages you know; Pure wins on mixed ones and against bosses with a weakness.
  - **The White Mantle boosts it** (damage and cooldowns), as it does infused and dual arcana.
  - **Its signature** strikes with the enemy's two weakest elements at once (the dual-signature split).
  - **In runs it can't be infused, but at Tomix it can absorb** a sacrificed arcana: +15% whenever it strikes with that element (stacking), and that element is what it uses against enemies with no weakness. U turns it plain for the run, like any version.
  - Tomix's book shows your progress toward Pure ("4 / 6 elements"), a card announces each Pure unlock, and the glossary explains it.
- **Test key:** Alt+0 sets your equipped arcana Pure (test mode: not saved).

## 1.1.13
- **Dual signatures:** a dual-infused arcana's regular casts still alternate between its two elements, but its signature now uses both at once. Its effects are painted in both elements' colours (the first in the shadows, the second in the highlights), both elements' accents play, and each hit deals 60% of its damage in the first element and a follow-up 40% in the second (each with its own elemental damage modifier and status; the follow-up adds no knockback or stun). The card text explains it.
- **Test keys:** Alt+8 drops a dual arcana of each element whose signature you've unlocked (for the run) with the signature meter full; Alt+9 refills the meter.


## 1.1.1
The first update since 1.0.0; it includes 1.1.0 below.
- **The Primordial Alchemist's true form:** own every Primordial robe and the Alchemist gains a third phase, cycling through each Archon's colours, aura and arcana.
- **Alchemist's Journal:** a second page on the League board (Tab / Left / Right) listing every infused version and dual pair you've unlocked, per arcana, and the version Tomi uses.
- **Gear reactions:** rivals, Archons and the Alchemist comment on the robe you wear (Primordial, White Mantle, Grandmaster's) or your Grandmaster rank.
- **Bounties** are announced as centred cards: in the Hub, when the run starts, and at each step of progress.
- **LegendAPI is now required** (installed automatically); WoL Arcanos is recommended.
- **Nocturne** skips her 10-gem pitch when the shuffle is free and goes straight to the preset menu.
- **Team matches** use the biggest arena, the ally is truly on your side (no more friendly fire, the rivals target it), and all four wizards appear at once: each rival's arcana is shown, then everyone starts together.
- **Rival League board** at the Hub's wizard statue (Interact, or F2): rank, points, record per rival, the Alchemist, the White Mantle, the next bounty. The Hub's corner text is gone.
- **Final room on champion runs:** Sura no longer appears or speaks. The torches light, the champion arrives in a flash on the empty throne and introduces itself; Archons speak as their element, then fight with their own half-health and defeat lines.
- **The final room takes the champion's colours:** floor, walls, torches, the cosmic arena and the lights turn white for the Primordial Alchemist or the element's colours for an Archon. Sura and her health bar no longer flash on screen before the champion arrives.
- **Fixed:** beating a final champion now ends the run properly (the room waited forever for Sura's Chaos form).
- **The whole final castle** takes the champion's colours from the moment you arrive, not just the arena.
- **The arcana merchant** often sells arcana you've unlocked infused versions of as one of those versions (config Infusion.UnlockedStockChance, 50%).
- **Fixed:** robe icons in rival loadouts show the robe in its colours instead of a solid block; the Haunting ghost, Hasted after-images and the Vengeful soul no longer draw as red boxes.
- **Primordial robes:** beating an Archon unlocks its element's robe in the wardrobe: the Archon's look and aura, and that element's arcana hit harder, cool down faster and inflict their status more often (numbers differ per element).
- **Grandmaster's Robe:** reach the league's top rank for a gold robe that deals +30% damage to wizards.
- **Alternate endings:** after an Archon or the Primordial Alchemist, its last words and an ending of its own; Sura keeps the standard ending.
- **Elemental ghouls, blobs and golems** (and elemental Coffin Knights / Cyclops) throw a burst of their element when they hit you: sparks, embers, droplets, shards, dust, gusts.
- **Council portraits** on the loading board are recoloured in their element or variant (no more greyed-out tint).
- **Polish:** NPCs, shop wares and pickups keep their colours in the recoloured castle; no bounty card on the title screen; in team matches the rivals fight your ally too; one menu at a time in the Hub.
- **Loading board:** the final circle shows a white Sura for the Primordial Alchemist and an element-coloured one for an Archon.
- **Archons** look like primordial versions of their element: the whole body in the element's colours, with a permanent aura.
- **Portal labels:** every portal the mod opens says what's behind it (rival and difficulty, tournament, team match, Echo, rematch, trial, way back).
- **Fixes:** the team match ally now attacks the rivals; Tomi's book in your house lists all your arcana again (the house was treated as a run).
- **Test hotkeys:** Alt+1 / Alt+2 tournament / team portals, Alt+3 Primordial Alchemist final, Alt+4 Archon final, Alt+5 Archon portal, Alt+6 instakill. With the hotkeys on, nothing is unlocked for good.
- **The Primordial Alchemist** (formerly the White Alchemist): a godlike manifestation of the essence every element flows from. It now introduces itself before the fight, comments on your infused or dual-infused arcana and on the element you lean on, and speaks at half health and in defeat.

## 1.1.0 (not released on its own; part of 1.1.1)
- **Nocturne the Cardist:** her shuffle is free, and talking to her opens a preset menu:
  - full shuffle
  - arcana only
  - robe and relic
  - element build
  - alchemist (lands on your unlocked infused and dual versions)
- **The White Alchemist** (the Primordial Alchemist from 1.1.1): a new final champion.
  - A pure-white wizard with a permanent aura, every arcana dual-infused, and a Transmuted second phase.
  - Beating it teaches a new infused version; the first win gives the White Mantle, a wardrobe robe via LegendAPI (white look and aura, infused arcana hit harder and cool down faster). Without LegendAPI it's worn from the modifiers menu.
- **Rival League:** named rivals per element who remember your record, with league points, a rank shown in the Hub, and gold bonuses.
- **Rival portals** can hold a three-round tournament or a 2v2 team match with an allied wizard.
- **Bestiary:** five new special mini-bosses, for eleven in all: Golem Gauntlet, Turret Fortress, Summoner Coven, Lancer Phalanx, Archer Volley.

## 1.0.0: first public release (as WOL Alchemical Fusion)
- Elemental giants on elemental stages, with borrowed skills, player arcana, intros and boss bars.
- Six special mini-bosses: Giant Cyclops, Mimic King, Cyclops Eye Court, Elemental Conclave, Hive Mother and Gravewarden.
- Elemental Coffin Knights, Cyclops, blobs and ghouls.
- Twelve elite traits, with gold scaled by risk.
- Rival wizards in starting-room portals:
  - robes and relics, cursed relics included
  - difficulty that scales with the run
  - the Echo of your last run
  - rematches
  - Archons
  - voice lines
- Chaos stages; Radiant and Prism stages with WoL Arcanos.
- Corrupted and infused Council members.
- Final champions in place of Sura.
- Arcana infusion at Tomi:
  - shelf sacrifices
  - dual infusion
  - permanent unlocks, with original-element pairs
  - random run versions
  - Nocturne's shuffle support
  - pre-infused drops
- Infusion trials, bounties and an in-game modifiers menu.
