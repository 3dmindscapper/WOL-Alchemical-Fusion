# WOL Alchemical Fusion

A run-changing content mod for Wizard of Legend: five new stages drawn from scratch with their own enemies and Council bosses, elemental giants, rival wizards, elites, new mini-boss fights and an arcana infusion system.

## Features

### Bosses and enemies
- **Elemental giants.** Mini-bosses take the element of the stage they're on: its colours, borrowed elemental skills and real player arcana, with an intro card and a boss health bar.
- **Special mini-bosses.** Sometimes a mini-boss is replaced by one of twelve fights: the **Giant Cyclops**, the **Mimic King**, the **Cyclops Eye Court**, the **Elemental Conclave**, the **Hive Mother**, the **Gravewarden**, the **Golem Gauntlet**, the **Turret Fortress**, the **Summoner Coven**, the **Lancer Phalanx**, the **Archer Volley** and the **Homunculus** (a small copy of you, with your arcana, robe and relics, that divides at half health and leaves an infused arcana, sometimes dual). They have armour that breaks into stun phases, and they match the stage's element.
- **Elemental enemies.** Coffin Knights, Cyclops, blobs and ghouls get elemental versions on elemental stages, with a burst of their element when they hit you.
- **Elites.** Twelve traits that change how you fight an enemy: Shielded, Hasted, Splitting, Draining, Blinking, Volatile, Vengeful, Haunting, Anchored, Overcharged, Infused, Thief. Riskier elites drop more gold.
- **Final champions.** The final room sometimes holds a primordial Archon, the Chaos Sovereign or **the Primordial Alchemist** instead of Sura: an entrance of its own, the whole castle in its colours, spoken lines, a second phase and its own ending.
- **Azoth, the Philosopher.** The true final boss once the Great Work is complete: the one who finished it first. Empowered Pure arcana of every element, Solve and Coagula phases, and the Philosopher's Stone relic as its reward.
- **Citrinitas, the Yellowing.** Once the elements are free, the final room sometimes holds the dawn: a gold herald that absorbs every element you hit it with (an orb of that colour joins the ring around it, and that element deals 60% less). Pure arcana shine here. With five absorbed it starts shedding them.
- **The Shade.** Once you've unlocked a Pure version, a Council fight sometimes has a half-transparent apprentice in the Master's place. Its purple poison pools drain your infusions while you stand in them.
- **Ouroboros.** Once the elements are free, the third section's Council fight is sometimes the whole Council as one serpent: the members one after another, then the last two together, trading elements.
- **Game modes.** **Alchemical Rush**: Boss Rush with special mini-bosses, variant / infused / Shade Masters, Ouroboros on the last Council floor, Tomix at the shop and League points for clearing it. **Hard Work**: Hard Mode makes the mod's rolls harder too (tougher rivals, more elites, Chaos stages and special Masters) and pays more (versions 1.5x as likely, +1 League point per win). Both can be turned off in the modifiers menu.
- **The Alchemist's Pact.** Toggle run modifiers at the wizard statue (Thin Purse, Chaos Tide, Elite Swarm, Rival Season, Volatile Elements, Glass Wizard, Shade-touched, Council Ascendant, Ouroboros Bound and more); each adds heat, and finishing a run raises your best Pact level, which unlocks new **infusion relics** (Catalyst, Mercury Vial, Retort, Salt of Saturn, Sal Ammoniac).
- **Council arcana.** Cast a Council Master's own attacks: Zeal's Dragon Line and Fire Barrage, Freiya's Ice Greatsword and Water Bomb, Earth Pillar and Poison Bomb, Gale Blast and Wind Arrows, the Lightning twins' Shock Net, Thunder Drum, Shock Blender, Shrink Box and Chain Spin, and Sura's Chaos Wave and Chaos Ascension (her giant chaos spirit rises around you). Each signature changes the attack: a bigger greatsword, exploding fireballs, splitting water bombs, a massive pulling poison bomb, a volley of Chaos Waves and more. Each unlocks by beating that Master in a changed Council fight (corrupted, radiant, prismatic, infused or purified) and reaching its best Pact level; Sura's by beating Sura herself (Chaos Wave at Pact 5, Chaos Ascension at Pact 15).
- **Expansion arcana (73).** New arcana built from the bosses' and special enemies' own attacks and objects and the mod's systems: a fire cyclone, a meteor heel drop, Zeal's ember wings, a glacier dash, frost familiars, petrification, a wall of rock, coffin volleys, poison broods, wind rails, a twister slide, a pickpocket gust, Thunder Javelins, a cyclops beam, Tele Strike, a line of stone spikes, a spark that runs along the floor and ignites, a circle that breaks an enemy down, Sura's chaos spirit as a shield, Chaos Grab, the Shade's pools, the Rebis' bond, Ouroboros' twin Echoes, the Echo of your last run as an ally, and more. Each unlocks its own way (Council wins and the Pact, the League, elite traits slain, bestiary fights, the new bosses, Tomix versions, trials); the statue's rewards page shows how. The alchemy ones (Transmutation Circle, Element Theft, Great Work, Distillation Flask, Homunculus Mimic, Decomposition, Citrine Absorption, Rebis Tether, Echo of the Last Run) have their own **Alchemy** page in Tomi's and Tomix's books (the Alchemy arcana stay hidden until you've beaten the Primordial Alchemist: then the page opens and they appear, including the transmutation arcana: Projection, Chrysopoeia, Aurum Fist, Tria Prima, Conjunction, Sublimation, the Two Dragons and Homunculi, and the gilded wave: Midas Touch and Auric Cleaver (basics), Quicksilver Lance and Mint Step (dashes), Gold Leaf Storm, Crucible, Golden Cage, Philosopher's Hoard, Electrum Arc, Golden Rain and Gemini (twin gold and silver agents), with three gilded relics; and necromancy, the Nigredo, opened by beating the Necromancer, with its own book page: Doom on enemies, and a Doomed enemy you kill rises as a ghost of itself to fight for you (or bursts); ten arcana, three relics, the Necromancer's Robe, and rotting at Tomix; the gold ones build Aurification: enemies turn silver, then gold, and a frozen gold enemy shatters; at Tomix, sacrificing an Alchemy arcana gilds another so it builds it too), and cast as alchemy: transmutation circles trace themselves on the floor in pixel art, and arcs of alchemic energy crackle out of them (crimson and white, the philosopher's stone; set `Arcana.AlchemyColour` to `Azure` for blue).
- **Custom icons.** Put a PNG named after an arcana's ID in the mod's `icons` folder to replace its art (the file names are listed in `icons/ICONS.md`).
- **Echoes.** Beat a Council Master in its Purified form (with a best Pact of 8) for its **Echo**: its ghost appears beside you and fights with its own attacks. Beat Sura at Pact 10 for hers. Beat Azoth for **Azoth's Mirror** (a small copy of you that fights with you).

### Rival wizards
- A **rival portal** can open in a stage's starting room. Inside is a wizard with its own robe, relics, arcana and signature, who talks back.
- The **Echo of your last run**: sometimes the rival is your previous run's build, infusions and all.
- **Rematches**: a beaten rival may return later in the run, tougher, with infused arcana and a chance to drop one.
- **Tournaments, team matches and the Rebis**: some portals hold three rounds in a row, a 2-vs-2 with an allied wizard, or **the Rebis**: Sol and Luna, two rivals of opposite elements bound by a tether. Hit one and the other heals, unless you hit both within a moment of each other; when one falls, the other fights on enraged. Beating it pays a chest and a dual arcana of their elements.
- **Rival League**: each element's rival is a named wizard who remembers your record. Wins earn league points and ranks, and the top rank unlocks the **Grandmaster's Robe** (+30% damage to wizards).

### Stages
- **New tiers, drawn from scratch.** A run picks its three tiers from up to ten: the five elements, plus five stages of the mod's own, each with its own tileset, props, enemies, giant, hazard and Council boss:
  - **The Ossuary** (necromancy): a crypt of bone and candle. Grave Knights, Bone Mages, Wraith Archers, Shades, Gravecallers and Plague Ghouls; the **Bone Colossus**; grasping graves; the **Bone Wyrm Magus**.
  - **The Athanor** (alchemy): a laboratory of marble and brass. Its servants' hits turn you to silver, then to gold. The Alembic Knight, Adept, Quicksilver Archer, Gilded Thief, Homunculus Breeder and Leaden Ghoul; the **Athanor Colossus**; gold vents; the **Philosopher's Golem**, who floods the floor with molten gold and cools to stone between barrages.
  - **Chaos** (Sura's corruption): obsidian and violet rifts. Void Knights, Chaos Magi, Rift Archers and Stalkers, Chaos Cultists and Void Ghouls; the **Void Colossus**; drifting rifts; the **Herald of Sura**, a bullet-hell fight of portals and chaos orbs.
  - **Radiance**: a sanctum of white marble and gold whose pits open onto the sky. Haloed enemies in ivory and gold; sunbeams; the **Dawn Seraph**, with spears of sunlight and crosses of judgement.
  - **Prism**: a spire of dark crystal and aurora. Glass enemies rimmed with the spectrum; mirrors; the **Prism Eye**, which splits its light through prisms into beams of every element.
- **They unlock one by one:** the Athanor with the Alchemy page, the Ossuary with the Necromancy page, then Chaos, Radiance and Prism by beating the boss before. The modifiers menu shows the ladder, and **Unlock all tiers** skips it.
- **Shifted tiers:** once three school bosses have fallen, a school tier can come shifted into an element or another school: a Burning Ossuary, a Gilded Prism. Its stage, enemies and boss take the shift, and the boss remarks on it.
- **The bosses speak** in the game's own dialog box, before and after the fight, and appear on the loading board.
- **Every giant is drawn for its stage:** on elemental stages too (flame-crowned, frost-rimmed, stone-plated, wind-banded, storm-lit).
- **The Council shifted:** a Council Master fighting infused, or as a Radiant, Prismatic, Pure, Corrupted, Necromantic or Alchemical Master, is drawn so and has its own lines.
- **Infused stages** (after freeing the elements by beating the Primordial Alchemist's true form): two elements merged, with enemies, giants and rivals that use both, and drops that lean toward that pair.
- **Pure stages** (after completing the Great Work): pearl white, enemies wield every element, fused, dual and Pure versions more common in drops and at the merchant.
- **WoL Arcanos** is optional: with it, its Radiant and Prism arcana join those stages' pools.

### Infusion
- **Tomix, the Mixing Tome** (Tomi's gold cousin) comes to the arcana merchant during runs. In his spellbook, keep one arcana and sacrifice another (or buy a card off the shelf to sacrifice). The kept arcana takes the sacrificed one's element: damage type, status effect, +10% damage, and its animation, icon and card in that element's colours.
- **Dual infusion**: later in a run, an infused arcana can take a second element. Its casts alternate between the two.
- **Unlocks**: every infused version you make stays unlocked. In the Hub, Tomix floats across from Tomi on the matching planter: his book lets you choose each arcana's version: the original, a single infused version, or a dual pair (the arcana's own element counts). Your choices go with the loadout you start a run with; arcana you find or buy in a run take their own version.
- **Random versions**: **Nocturne's shuffle** (free, with presets: full, arcana only, robe and relic, one element, alchemist) can roll any version you've unlocked.
- **Infusion trials**: three waves with all your arcana forced into one element, for a pre-infused reward.
- **Albedo: Pure versions**: unlock every element as a version of one arcana and it can be chosen Pure at Tomix: white, and each hit strikes with the enemy's weakest element. In runs it can't be infused but absorbs sacrificed arcana for extra damage of their element. The White Mantle boosts it.
- **Version borders**: fused, dual and Pure arcana show a border in their colours on cards, shop cards, the HUD and Tomix's book.
- **Found and sold versions**: every arcana that drops or is sold at the arcana merchant during a run rolls its version (the game's enhanced roll still applies on top): regular 75%, fused (one other element) 15%, dual fused 7%, and Pure 3% once you've unlocked that arcana's Pure version. Rarer versions cost more at the merchant. The chances are in the config.

### Robes (in the wardrobe, through LegendAPI)
- **White Mantle**: beat the Primordial Alchemist. Infused and dual arcana hit harder and cool down faster.
- **Primordial robes**: beat each element's Archon. Its look and aura, and that element's arcana hit harder, cool down faster and inflict their status more often. Own them all and the Primordial Alchemist shows its **true form**.
- Rivals and champions notice what you wear.
- **Grandmaster's Robe**: reach the league's top rank.
- **Philosopher's Robe**: complete the Great Work (beat the Pure Alchemist, the fourth phase you meet by facing the Alchemist with every arcana Pure in its White Mantle). Your Pure arcana lose their limits.

### Run extras
- **Bounties**: one per run, announced in the Hub and at the start of the run, with a gold reward.
- **Rival League board**: walk up to the big wizard statue in the Hub and press Interact (or F2) for your rank, your record against each rival, your robes and the next bounty.
- **Modifiers menu**: press **F1** in the Hub (controller: **Skill4** while Tomi's spellbook is open) to switch systems on or off and tune their chances. No config file editing needed, which makes it handy on the Steam Deck.

## Installation
Install with **r2modman** or the **Thunderstore Mod Manager**. Manual install: put `WolHybridBosses.dll` in `BepInEx/plugins`.

Requires **BepInExPack of Legend** and **LegendAPI** (installed automatically). **WoL Arcanos** is recommended: with it installed, Radiant and Prism content turns on automatically, and it respects Arcanos' own unlock rules.

## Controls
- **Infusing at Tomix**: press **I** on the keyboard. On a controller, press any of the **Skill1 / Skill2 / Skill3** arcana buttons (changeable in the config, `Infusion.Buttons`).
  1. Point at the arcana to keep (your loadout page shows all six equipped arcana, the element pages show everything you hold) and press I.
  2. Point at the arcana to sacrifice (another of yours, or a card on the merchant's shelf, in its element's page) and press I.
  3. Press I again to pay and infuse. The bar at the top of the book walks you through it.
- **Modifiers menu**: F1 in the Hub, or Skill4 while Tomi's spellbook is open.
- **Rival League board, glossary and Chronicle**: Interact at the big wizard statue in the Hub, or F2. Left / Right switches to the glossary of the mod's features and to the Chronicle, the mod's lore, written as you progress.
- **Un-infusing in a run**: U (pad: Skill4) on an infused arcana in Tomix's book returns it to its own element for the rest of the run.
- **Champion conversations**: Confirm / Interact (pad) or Space / Enter to go to the next line.
- **Nocturne's shuffle menu**: stick / D-pad or Up / Down to choose, Confirm or Enter to deal. Your wizard stays put while any of the mod's menus is open.
- **Test hotkeys** are off by default. Turn on `Debug.Hotkeys` in the config to use them; the list is in the project's ROADMAP.md. With them on, every mod robe is in the wardrobe for that session (Alt+R toggles it) and nothing is saved.
- **Logging** is light by default (good for the Steam Deck): only warnings and errors. Turn on `Debug.VerboseLog` for the mod's detailed notes when reporting a bug.

## Files it creates
All are in `BepInEx/config`:
- **`osi.wol.hybridbosses.infusions.txt`**: your unlocked infused versions and Hub choices.
- **`osi.wol.hybridbosses.echo.txt`**: your last run, for the Echo.
- **`osi.wol.hybridbosses.progress.txt`**: league records and rank, Alchemist wins, robe unlocks.

Delete one to reset it. With the test hotkeys on, nothing is saved to them.

## Credits
- Built on the game's own enemies, arcana, relics and art (nothing from the game is redistributed).
- Recommended: integration with **WoL Arcanos** by Nahuelx32: Radiant and Prism elements, its icons and effects, and its unlocks.

## Feedback
Bugs and ideas: open an issue on the GitHub page. The BepInEx log (`BepInEx/LogOutput.log`) helps a lot. The mod's lines are tagged RIVAL, ELITE, MINIBOSS, INFUSION, BOUNTY, REMATCH and so on.
