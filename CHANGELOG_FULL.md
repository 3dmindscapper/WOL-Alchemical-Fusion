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
## 2.4.87
- **The Void Colossus, the Chaos stage's giant:** an obsidian titan split open down its chest by a rift of light. It has one great rose eye, long crystal horns and a crystal greatblade.
- **The Herald of Sura, the Chaos tier's own Council boss.** A towering void priest with a crown of floating crystal and a great eye, in robes of nebula, with a portal where its book should be. It fights like a bullet hell:
  - spirals of chaos orbs wheeling out from it;
  - rings bursting outward, each turned to fill the last one's gaps;
  - rifts opening around you that fire fans of orbs at you;
  - lances: a line marked across the floor, then a stream of orbs racing down it.

  Between cycles it blinks through portals, and it falters for a few seconds: that's when your hits land harder. Watch for the ring it bursts out with as it rises. At half health its eye opens and the patterns overlap.
- Its face is on the loading board for a Chaos tier. Test key: Alt+E.
## 2.4.86
- **Chaos is now a stage of its own,** not a recolour. It's one of the tiers a run can pick, built on the Thunder stage.
  - **Its stage is drawn from scratch:** glassy obsidian floors cracked with rifts of violet light, Sura's chaos star inlaid, violet crystals jutting from the walls, eyes of light in fissured void rock, and stars far below the drops.
  - **Its enemies are drawn from scratch:**
    - **the Void Knight:** obsidian plate, a visor that's one slit of light, a crystal blade;
    - **the Chaos Magus:** three rose eyes in an empty hood;
    - **the Rift Archer:** a crystal bow strung with rose light;
    - **the Rift Stalker:** its cloak full of drifting stars;
    - **the Chaos Cultist:** a crown of floating crystal and a void tome;
    - **the Void Ghoul.**

    They flicker at the edges as if half out of the world.
  - **Its Council is the Thunder Master, corrupted,** in a room drawn as the Chaos stage.
  - **Config:** StageVariants.ChaosWeight (1 = as likely as any element, 0 = never).
- Random Chaos stages no longer appear inside other elements' tiers.
## 2.4.85
- **Necromancy and Alchemy are now tiers of their own.** A run picks its three tiers from seven: Earth, Fire, Frost, Wind, Thunder, Necromancy and Alchemy.
  - **Necromancy** is the Ossuary, built on the Earth stage, ending in the Bone Wyrm Magus.
  - **Alchemy** is the Athanor, built on the Frost stage, ending in the Philosopher's Golem.
  - A school never appears in the same run as the element whose stage it's built on.
  - **Config:** StageVariants.NecromancyWeight and AlchemyWeight (1 = as likely as any element, 0 = never).
## 2.4.84
- **The Ossuary and the Athanor now replace a whole element, and they're live.**
  - The Ossuary can take a run's Earth tier, and the Athanor one of its Fire, Frost, Wind or Thunder tiers (35% per run each).
  - Both of that tier's stages become the swap's. Its Council fight is the swap's boss (the Bone Wyrm Magus or the Philosopher's Golem), in an arena drawn as the crypt or the laboratory.
  - On the loading board, that tier's squares show necromancy's skull or alchemy's sigil, and its Council portrait is the boss's own face.
- **The Philosopher's Golem, drawn:** white marble mended with seams of gold, runes burning white-gold, spikes tipped in gold.
  - **Its slams rain molten gold** from above around you: every drop is marked on the floor first and leaves a small pool.
  - **After each attack sequence it cools to stone:** grey, frozen and harmless for a few seconds, taking extra damage. That's your window to combo it. It flares gold as it wakes, so step back.
## 2.4.83
- **The Athanor Colossus, the Athanor's giant:** a walking furnace in gilded plate. It has a grate for a visor with fire roaring behind it, a furnace door on its chest, brass chimney horns, and a great iron slab of a blade glowing red-hot along its edge.
- **The Philosopher's Golem, the Athanor's boss:** on a tier that had the Athanor, a towering golem of marble and gold takes the Council Master's place. It fights by ruining the floor, and every hit of its turns you to silver, then gold:
  - **molten gold:** globs lobbed around you leave burning pools;
  - **the grid:** transmutation circles cover the floor in a checker, and one half erupts, then the other;
  - **salt lanes:** lines of salt crystals burst out from it and cut the room up for a few seconds;
  - **at half health the furnace overflows:** rings of molten gold rise around the edge of the room and close in.
- **Test keys:** Alt+Q starts the Golem fight. Alt+D now also saves the golem's sprite sheets, wherever you press it.
## 2.4.82
- **The Athanor's servants, drawn from scratch** on the same enemies as the Ossuary's:
  - **the Alembic Knight:** cream enamel and brass, its visor a glass pane full of glowing amber, a crimson tabard with a gold circle;
  - **the Adept:** an azure scholar's hood, brass goggles with amber lenses, a robe embroidered with a transmutation circle, vials on its belt;
  - **the Quicksilver Archer:** a hood and mantle like poured mercury, dripping, with a brass bow strung with quicksilver;
  - **the Gilded Thief:** a wine-dark cloak and a polished gold mask, coins on its straps, gilded daggers;
  - **the Homunculus Breeder:** a copper distilling hood, a stained apron, and a flask with a tiny homunculus inside;
  - **the Leaden Ghoul:** flesh gone to lead, gold breaking through.
- Still test-only (Alt+J) until its giant and boss are in.
## 2.4.81
- **The Athanor begins: alchemy's own stage.** It will take over one Fire, Frost, Wind or Thunder stage per run. For now it only appears with the test key Alt+J (test mode), while its enemies are being drawn.
  - **Its laboratory is drawn from scratch:**
    - checkered marble floors on a brass grid, with transmutation circles inlaid;
    - brass pipes and valve wheels along the walls, and marble panels with alembic portholes glowing amber;
    - riveted brass kick plates with steam vents and pressure gauges;
    - brick foundations with copper pipes over the drops.
  - **What its servants do to you:** a hit turns you to silver and slows you. Get hit again while silvered and you turn to gold, a statue for a moment (mash to break free). The next hit on gold lands harder and shatters it.
  - **Its rival portal holds the Alchemist.**
## 2.4.80
- **The Bone Wyrm Magus looks like its own creature now.** Freiya's ice crown is gone: two ridged dragon horns sweep out and back from a bone brow, and its wings are slimmer. It keeps her robes.
- **It casts necromancy only,** never her ice. It uses her casting poses for:
  - bone darts, grave hands and the death knell;
  - its grave-fire breath and weaving bone dragons;
  - portals that pour out its dead.

  It also steps through the grave to keep its distance.
- **It doesn't laugh like her.**
## 2.4.79
- **The Bone Wyrm Magus, redrawn.** It now stands where the Master stood with Freiya's own poise, as an upright bone-dragon lich:
  - a faceted bone dragon skull with horns in place of her ice crown, and green fire burning in its sockets;
  - a violet lich's robe over a shadow-dark gown torn into wisps at the hem;
  - ribbed bone arms and skeletal hands, tarnished gold and a green soul-gem;
  - bone wings folded behind its shoulders.
- **It fights with Freiya's whole moveset,** her attacks burning in grave-fire colours, plus its own: grave-fire breath, weaving bone dragons, and portals pouring out its dead. At half health its dead come faster.
## 2.4.78
- **Test key Alt+D also saves the five Council Masters' sprite sheets,** read straight from the game's files, into `BepInEx/hb_dump/Bosses`, wherever you press it. The Bone Wyrm Magus is being redrawn on Freiya's frames: an upright bone-dragon lich, not a winged beast.
## 2.4.77
- **The Ossuary's boss: the Bone Wyrm Magus.** On a tier whose stage was the Ossuary, it takes the Council Master's place. It's drawn from scratch: a skeletal dragon-mage hovering over the floor on bone wings with torn membranes, a dragon skull with a burning green eye, a lich's robe open on its ribs and trailing into wisps, a bone staff crowned with green flame.
  - **It casts** the Necromancer's spells, and its own: grave-fire breath racing at you, skeletal bone dragons that weave toward you, and green portals that pour out Grave Knights and Bone Mages.
  - **At half health it takes wing:** it rises higher and everything comes faster.
  - **Beat it** for a necromancy arcana besides the Master's chest.
## 2.4.76
- **The Ossuary's giant, the Bone Colossus, drawn for it.** The Super Knight is redrawn as a towering dead champion:
  - a skull in its visor's place under long bone horns;
  - its plate broken open on a ribcage with green soul-fire burning inside;
  - skull pauldrons with burning sockets;
  - a great bone cleaver carved with green runes;
  - bone legs and hands cracked with green light, a deeply torn shroud, and a soul-fire green outline.

  It rings Death's Toll and raises Grave Hands. The Ossuary's other giants take their kind's design (a giant Mage is a giant Bone Mage, and so on).
## 2.4.75
- **Three more Ossuary enemies drawn for it,** each on its own frames:
  - **The Shade** (Rogues): a living shadow with a violet rim-light and green slit eyes, wielding obsidian daggers with green edges. Smoke curls off it and its legs thin into smoke.
  - **The Gravecaller** (Summoners): a grave-priest in a reliquary mitre of bone and iron set with a green soul-gem, in funeral robes and a stained, torn skirt, reading from a grimoire whose pages glow with green glyphs.
  - **The Plague Ghoul** (Ghouls): rotting green flesh over a bare ribcage, sick yellow-green eyes, pustules and dripping ooze.
## 2.4.74
- **The Wraith Archer, drawn for the Ossuary.** Every Archer there becomes a spectral hunter, redrawn on its own frames:
  - a lilac hood over a void with two green pinpoint eyes, edged in a ghostly rim, and a pale torn shroud;
  - a bow of bone with a glowing green string;
  - it floats: its legs dissolve into wisps, its lower body see-through.
## 2.4.73
- **The Bone Mage, the Ossuary's lich, drawn for it.** Every Mage there (Skeleton Mages too) is redrawn on its own frames:
  - a deep violet hood trimmed in bone, crowned with bone spikes;
  - a skull showing in the hood's dark, its eyes burning green;
  - bone shoulder spikes, tattered violet robes with a torn hem and green runes down the front, a skull buckle and bandaged feet;
  - its magic swirls green ectoplasm instead of white.
## 2.4.72
- **The Ossuary's first enemy drawn for it: the Grave Knight.** Every Knight in the Ossuary is redrawn on the Knight's own frames, so it moves and fights the same:
  - its visor opens on a bone skull with green fire in the sockets, under bone horns;
  - its plate is blackened iron eaten by rust, with cracked bone pauldrons and skeletal hands;
  - its violet tabard is torn and holed, with tarnished trim;
  - its notched iron sword glows green along the edge.
  It casts Grave Hands. The Ossuary's other enemies still use the placeholder look until they're drawn.
## 2.4.71
- **The Ossuary gets its own crypt, drawn for it.** Every floor, wall and cliff tile is replaced by new art:
  - flagstone floors with cracks, grave dirt and the odd bone inlaid;
  - walls of carved coping over arched niches, each holding a skull (some with green fire in their eyes);
  - an ossuary face of stacked femurs and skulls, and a base lined with candles burning green and dripping wax;
  - cliffs of earth and buried bones falling away into the dark.
- **The Ossuary is one stage of its own, not a version of every stage.** A run may have one (35%, config `StageVariants.OssuaryChance`): one of its stages is replaced by "The Ossuary". It stays test only (Alt+G) until its own enemies, giant and boss are drawn.
## 2.4.70
- **Quicksilver Lance, rebuilt.** You melt into a lance of living mercury: a chrome droplet streaks forward, leaving a mirror trail and slashing through everything it pierces, then splashes and stands back up as you. **It crosses chasms now** (stop over a hole and you fall, as with any dash), and it goes farther.
- **The Haunted stage from 2.4.69 is now the Ossuary, and it's being redrawn.** It's the mod's first stage built from custom sprites (its own crypt tileset, props and enemies). Until that art is in, it doesn't appear in runs (test key Alt+G).
- **Test key Alt+D:** saves the current stage's tile atlases and the enemies' sprite sheets to `BepInEx/hb_dump`, as a reference for drawing the new art.
## 2.4.69
- **New stage swap: the Haunted stage.** Any regular stage can now turn Haunted, the way stages turn Chaos. Its floor and decorations fade to violet-black and bone under cold green light, and it's titled "Haunted <stage>" with its own square on the board.
  - **Its enemies are the dead,** each repainted as a necromantic version of itself:
    - Knights, Lancers and Coffin Knights become **Grave Knights** (rusted iron, torn violet cloth, green eyes).
    - Mages become **Bone Mages**, Summoners **Gravecallers**, Archers and Cyclops see-through **Wraiths**, Rogues near-black **Shades**, and Ghouls and Blobs a rotten **Plague** green.
    - The humanoids cast the Necromancer's spells: Grave Hands or Bone Darts.
  - **Its giants are Revenant Colossi:** horned ghost knights that ring Death's Toll and raise Grave Hands.
  - **The dead come back:** some of what you kill there rises again as a ghost to fight you for a while. What your own Doom kills still rises for you.
  - **Its rival portal always holds the Necromancer.**
  - Config: `StageVariants.NecroShare` (0.35) sets how often a variant stage is Haunted. Test key: Alt+G makes the current stage Haunted.
## 2.4.68
- **Basic and dash arcana can't go in the signature slot any more,** matching the game's own. The mod's basics and dashes have signature versions, so the book offered them there, and a basic equipped as your signature broke the book. Any already set as a signature lose the mark: pick a new signature arcana.
## 2.4.67
- **The book's element page scrolls.** With WoL Arcanos' Prism and Radiance pages plus Alchemy and Necromancy there are ten pages, and only nine fit, so Necromancy was hidden below the bottom. The list now shows nine at a time and slides as you move past the top or bottom, with small arrows when there's more.
## 2.4.66
- **The spellbook opens even with a gap in your loadout.** 2.4.65 still pointed the book at an empty slot, so it failed one step later. It now shows the slots that are filled and skips the empty one.
## 2.4.65
- **Fixed: the spellbook could get stuck open.** The book sorts your first four slots into basic, dash, standard and signature by the arcana in them. When one type had no slot (for example, two basics), it failed every time it opened and you couldn't leave it. A missing type now gets its usual slot.
## 2.4.64
- **Test mode only: a hang catcher.** If the game freezes, a report of where it stopped is written to `BepInEx/osi.wol.hybridbosses.hang.txt` (a freeze at the Hub's spellbook left nothing in the log).
- A pixel-art line drawn from a broken coordinate is skipped instead of running away.
## 2.4.63
- **Revenant hits show damage numbers.** Enemy-type attacks never showed numbers, so Revenants looked like they did nothing. (Training dummies also heal back between hits: test on a real stage.)
- **Revenants get their full ghost look:** burning eyes, a glowing outline and, on the giant, bone horns. 2.4.62 found no spare colour slots on the enemy sheets and skipped them.
- **Nigredo's description is short now.**
## 2.4.62
- **Revenants fight the enemies, not each other or you:**
  - The game's Mind Control lets a switched enemy's blows land on any other switched enemy, so a horde tore itself apart. Now a Revenant never hits another Revenant, you or your skeletons, and your attacks and skeletons never hit a Revenant.
  - **They deal damage:** attacks a Revenant set up before it rose (the giant's lunge) still aimed at you; they now hit the enemies instead.
  - **The giant no longer hurts you,** and it no longer calls in hostile Knights (the dead don't summon).
- **Revenants look like ghosts of themselves.** Their own sprites are repainted frame by frame, not tinted: spectral colours, a glowing outline, burning eyes, and legs that dissolve into wisps (they float). The giant grows curling bone horns out of its own helm instead of wearing a floating one.
- **Nigredo is rebuilt as a spectacle.** The world goes dark round the circle. A black sun rises over it (an eclipse in a corona of violet fire) while tar tendrils tear out of the ground and souls are dragged in out of the dark. The sun collapses to a point, time stops for a moment, and it detonates: rings of darkness race over the floor, black geysers erupt, a screaming skull. Everything inside is struck, blackened and Doomed. The ground stays black for a while (longer on the signature) and keeps Dooming whatever stands in it.
## 2.4.61
- **Revenants fight properly:**
  - **They chase:** a raised enemy hunts across the room instead of giving up on far targets and standing idle.
  - **They always hurt:** each one rakes the nearest enemy with a ghostly green claw every second, on top of its own attacks. The claw is your hit, so it Dooms too, and what it kills can rise. The giant Revenant's claw is much stronger, and a horde Revenant's is weak.
- **Reaper's Scythe is bigger:** a wider sweep and longer cuts, since its blade curves inward.
- **Grave Leap is calmer:** no rock burst and one floor crack (only where you burst out), with grave dirt instead.
## 2.4.60
- **Revenants are now the core of necromancy:** any Doomed enemy you kill rises as a ghost of itself and fights for you for a while, then bursts. Corpse Bloom, Death's Toll and Nigredo burst their Doomed instead, and so does a kill when six Revenants already stand.
- **Necromancy has its own book page** in Tomi's and Tomix's books, with a skull icon. It opens when you beat the Necromancer; the Alchemy page sits beside it.
- **The Necromancer's Robe** is in the wardrobe once you've beaten the Necromancer. You wear its violet-black robe with the torn hem and bone crown, with violet smoke round you. Your Revenants last 40% longer, and any enemy you kill has a 15% chance to rise.
- **Rotting at Tomix:** in a run, sacrifice a necromancy arcana to rot the arcana you keep. Its icon and art turn a sickly rotten green, and its hits leave Doom, so what it kills rises. Rotting lasts the run.
- **Arcana:**
  - **Death's Toll:** a regal new bell in dark iron banded with gold. A great skull is set in its face, its rim is a jaw of teeth, horned skulls open their mouths on its shoulders, and a skull hangs as its clapper.
  - **Skeleton Legion:** *Sig:* a horde. Three green grave portals open round you and pour out a dozen weak, fast Revenants that rush the enemies.
  - **Grave Hands:** the hands are giant now, with small hands clawing up and clutching all round them. They squeeze with a shake every second, fingers flexing.
  - **Corpse Bloom:** the game leaves no corpses, so while you hold Corpse Bloom (or Raise Dead), every enemy that dies leaves its soul floating where it fell for 20s. Corpse Bloom bursts every soul near you in a chain.
  - **Raise Dead:** *Sig:* a giant Revenant rises, a Super Knight in a spectral horned helm wreathed in green fire, plus two more of the dead.
  - **Reaper's Scythe:** redrawn all in bone. The haft is a spine, a horned skull sits at the top, and the heavy blade is sharpened bone with a steel edge.
- **Grave Leap no longer lags:** the hand sprites were being rebuilt on every call (the same fix speeds up the Aurum Fist's hands and Midas Touch's palm).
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
## 2.4.57
- **Polish pass on the transmutation and gilded arcana:**
  - **Vanilla-style effects:** swings and impacts now use the game's own slash smears and hit sparks, tinted gold or silver, plus short hit-stops on big hits, after-image trails and the game's crater and glass-burst effects.
  - **Wider hits, less knockback:** these arcana reach a bit farther and barely push enemies away, so grabbed, caged and circled enemies stay where the spell wants them.
- **Aurum Fist:**
  - **The grabbers are now open golden hands.** They burst out of the floor, close their fingers round each enemy, squeeze, then yank everyone into the middle for the slam. The slam has a hit-stop, a crater, a ring of sparks and spikes.
  - **Signature:** the giant golden fist (the one on the icon) appears high above while the hands haul everyone in. It glints, winds up and smashes down.
- **The Two Dragons:** Coagula is now gold (Solve is already silver), and their breath covers a much wider area and bursts where it lands.
- **Auric Cleaver:** a bigger, more detailed blade that slows as it turns. It leaves a trail of after-images and hits a wider path.
- **Midas Touch:** two gilded slash swings, each with a step forward, then a palm strike with the open golden hand (sparks and a hit-stop). **Signature:** the palm slams the floor in a bigger shockwave.
- **Also:**
  - **Dashes:** Quicksilver Lance leaves silver after-images. Mint Step stamps a big gold coin into the floor.
  - **Spells:** Golden Rain's ingots are bigger and land with sparks. Electrum, Hoard, Gold Leaf Storm, Golden Cage, Projection and Chrysopoeia got hit sparks and impact effects.
## 2.4.56
- **The gilded wave: ten new Alchemy arcana built round Aurification** (silver, gold, shatter). Every hit of theirs builds stacks, and the kit finally has Alchemy basics and dashes. Like the other Alchemy arcana, they stay hidden until you beat the Primordial Alchemist.
  - **Midas Touch (basic):** three swipes of a gold-gloved hand, each worth two steps toward gold; the third is a heavy palm. **Signature:** a gold shockwave round you. **Unlock:** shatter 5 gold enemies.
  - **Auric Cleaver (basic):** a spinning gold crescent that flies out and boomerangs back, cutting on both ways. **Signature:** three blades, fanned. **Unlock:** gild 3 arcana at Tomix.
  - **Quicksilver Lance (dash):** you flow through enemies as untouchable quicksilver, leaving each three steps toward gold; gold ones are flash-frozen and brittle. **Signature:** farther, and the silver trail keeps working for 2s. **Unlock:** beat the Alchemist rival twice.
  - **Mint Step (dash):** you land in a stamped gold coin that turns everything under it toward gold. **Signature:** coins at both ends, gilding everyone at once. **Unlock:** shatter 15 gold enemies.
  - **Gold Leaf Storm:** gold leaf whirls round you for 6s, each touch a step toward gold. **Unlock:** turn 50 enemies gold.
  - **Crucible:** a pool of molten gold for 5s; a gold enemy that leaves it hardens into a brittle statue. **Unlock:** turn 150 enemies gold.
  - **Golden Cage:** gold bars rise round a zone for 4s and keep the enemies inside; a caged gold enemy is brittle. **Unlock:** shatter 40 gold enemies.
  - **Philosopher's Hoard:** every gold enemy near you collapses into coins at once, harder the more there are; silver ones turn gold. **Unlock:** kill 30 enemies by shattering them.
  - **Electrum Arc:** lightning leaps between up to six enemies, silver and gold ones first; gold ones take double and are flash-frozen. **Unlock:** unlock 30 versions at Tomix.
  - **Golden Rain:** gold ingots rain over a zone; the signature drops a great ingot at the end. **Unlock:** beat Azoth.
- **Three gilded relics** (also hidden until the Alchemist falls; the statue's rewards page shows their progress):
  - **Gold Leaf:** silver after 2 hits and gold after 5. **Unlock:** turn 25 enemies gold.
  - **Electrum Coil:** each shatter arcs to the nearest gold enemy and shatters it too. **Unlock:** shatter 60 gold enemies.
  - **Touchstone:** silver and gold enemies take 10% more of your damage. **Unlock:** gild 6 arcana at Tomix.
- **Aurum Fist fixed:** the fists now always rise at the edge of the zone and drag enemies, lifted off the ground, into the middle (with a lone enemy the fist used to rise under it and never move, so it looked like the old fist).
- **The Two Dragons' bodies** are now jointed body sections (a back fin, belly plates and scales) that turn to follow the curve of the body, instead of teardrop-shaped beads.
## 2.4.55
- **Aurum Fist reworked:**
  - **Normal cast:** a golden circle opens over a zone. A golden fist rises under each enemy in it (up to five), grabs it and drags it to the middle, where they're slammed together for one big hit and gilded. Bosses are held in place but still struck.
  - **Signature:** the fists haul everyone in, then a giant fist falls from above onto the pile, leaving them gold statues that your next hit shatters.
- **The Two Dragons' bodies are thicker:** fifteen overlapping segments, wide at the neck and tapering to the tail (it was a thin chain).
## 2.4.54
- **Gilding at Tomix:** in a run, sacrifice an Alchemy arcana to gild the arcana you keep. It keeps its element and infusions, and its hits now build Aurification like the gold arcana's: enemies turn silver, then gold, and a frozen gold enemy shatters for double damage (triple gold on a kill). Gilding lasts the run, and Tomix's guide bar walks you through it.
- **The Two Dragons use the game's own dragon art:** the Dragon Arc's heads (flame streaks trailing from the horns, open fanged jaws) and the Aqua Dragon's body, recoloured white for Solve and crimson-gold for Coagula, so they match the game's style.
- **Aurum Fist:** a prominent thumb, folded up across the index finger with a gleaming nail.
## 2.4.53
- **Stone Fist is now the Aurum Fist** (Earth already has stone). The ground turns to gold and a heavy golden fist erupts under your target, hurling and gilding enemies, and golden spikes run on past it.
  - **The fist:** broad and thick, with polished metal shading, flat knuckle plates, an engraved cuff set with a ruby, and a transmutation circle round the philosopher's stone on the back of the hand. It rises from a heap of gold nuggets, and a shine sweeps across it while it stands.
  - **Signature:** two golden fists clap together.
- **Aurification**, a combo for the gold arcana (Projection, Chrysopoeia, Aurum Fist, the Two Dragons):
  - Each of their hits turns an enemy further toward gold: silver after 3 hits (it takes 10% more of your damage), gold after 6 (gilded: slowed, 20% more).
  - A gold enemy that's frozen or turned to a statue is brittle: your next hit of any kind shatters it for double damage, and a kill that way drops triple gold.
  - Stacks fade after 4s without a hit.
- **New: The Two Dragons** (Alchemy): alchemy's white and red dragons, drawn as serpents, hunt the same enemy from opposite sides for 5s.
  - **Solve,** the white, breathes a dissolving mist that slows. **Coagula,** the red, breathes gold.
  - An enemy caught by both is transmuted in a burst and left a gold statue for a moment, so your next hit shatters it.
  - **Signature:** they coil round the nearest enemy as an ouroboros and detonate.
  - **Unlock:** beat the Alchemist's true form.
- **New: Homunculi** (Alchemy): two of the game's elemental agents fight beside you for 12s, and every 4s each transmutes into the next element in a flash.
  - **Signature:** three of them for 15s, each bursting in its element at the end.
  - **Unlock:** beat the Homunculus 3 times.
- **The Red Lion is a Fire arcana** now, so it's on the Fire page and doesn't wait for the Alchemist.
## 2.4.52
- **The Alchemy arcana are hidden until you beat the Primordial Alchemist.** They don't show in the books, drops, shops or on the statue's page before that. After its epilogue, an "Alchemy revealed" card lists the ones you've already earned, and the rest unlock as before.
- **Seven new transmutation arcana** on the Alchemy page, each with its own pixel-art showpiece:
  - **Projection:** the Stone's dust in a widening cone. Enemies it touches are gilded: gold, slowed, taking 20% more damage, and they burst into gold if they die gilded. *Signature:* a great coin falls, turning everything under it into gold statues that shatter into gold. *Unlock:* beat an Alchemist rival.
  - **Chrysopoeia:** lead into gold, in two claps. A grey circle turns enemies to lead; the second clap turns them gold, bursting through them one after another. *Unlock:* beat 3 Alchemist rivals.
  - **Stone Fist:** hands to the floor, and a stone fist with the alchemist's glowing mark erupts under your target, followed by a line of spikes. *Signature:* two fists rise and clap together, raising a ring of spikes. *Unlock:* beat the Primordial Alchemist twice.
  - **Tria Prima:** salt, sulphur and mercury orbit you. Salt freezes, sulphur burns, mercury slows; then they form a triangle and detonate. *Unlock:* the Mercury Vial, Salt of Saturn and Sal Ammoniac relics.
  - **Conjunction:** your last two elements braided into one twisting beam, hitting with each in turn. *Signature:* three strands. *Unlock:* 20 versions at Tomix.
  - **Sublimation:** you turn to vapour and pass through enemies untouchable, striking each with your last element, then re-form in a burst. *Signature:* the vapour rains that element along your path. *Unlock:* slay 10 Blinking elites.
  - **The Red Lion:** a lion of fire leaps from enemy to enemy, mauling each and leaving the ground burning. *Signature:* a great lion, five leaps. *Unlock:* beat the Flame Archon.
- **The Grandmaster's Robe has its own look:** the undefeated champion.
  - **The robe:** black with gold trim and a crimson sash, the hem braided gold like a title belt, a gold trophy cup on the back, and a floating gold laurel wreath with a white star.
  - **Its flair:** the laurel glints now and then, and gold confetti bursts over you whenever you win a rival fight while wearing it.

## 2.4.51
- **The Alchemy page opens when you first beat the Primordial Alchemist.** Until then, the alchemy arcana sit on the Chaos page. The Alchemist's last words and its reward card mark the moment. (With WoL Arcanos, Alchemy joins its pages at that point.)
- **New: the Alchemist rival.** Once the page is open, a Medium or Hard rival portal sometimes holds an adept who read the Alchemist's notes (config `RivalWizards.AlchemistRivalChance`, 0.1).
  - **Its look:** a white-and-crimson robe with gold trim and the philosopher's stone on its back. It casts with the player's own arcana animations.
  - **Its alchemy:** every attack draws its circle first, so you can see it coming.
    - **Projection (new):** gold dust thrown in a cone; if it lands, you're gilded, slowed and glinting gold for a moment.
    - **Decomposition:** a circle follows you, locks, then breaks down what's inside.
    - **Transmutation Circle:** the floor turns into an element and pulses with its status.
    - **Distillation Flask:** flasks arc onto small circles and shatter into elements.
    - **Citrine Absorption:** a gold circle eats your projectiles, then throws them back as homing gold orbs.
    - **Great Work:** six elements burst around you in turn, then the heart bursts crimson. It's also its signature: two rings and a blast across the whole array.
  - **Its prize:** a chest (gold on Hard) and an Alchemy arcana you've unlocked.
- **Tomix has his own look**, repainted from Tomi's book.
  - **The book:** the cover is split between two elements, with a glowing seam where they mix, and the pair changes every few seconds. He has a white-gold emblem, gold-leaf trim, rainbow page edges, scorched parchment and a ribbon striped in the pair's colours.
  - **Around him:** two element orbs circle the book and fuse in a flash when the pair changes, with a small transmutation circle under him.
- **Fix: Radiant and Prism rivals never got WoL Arcanos' arcana.** They were silently skipped because those arcana have no game prefab. (Only with WoL Arcanos installed.)

## 2.4.50
- **The mod's robes list what they boost**, the way the game's own robes do, instead of flavour text. The wardrobe and shop show the stats ("- Increases Fire Damage"); the pause menu adds the numbers in the game's teal ("( +20% )").
  - **White Mantle:** infused and Pure damage up, their cooldowns down.
  - **Primordial robes:** their element's damage up, its cooldowns down, and its status chance up (Dawn and Prism have no status line).
  - **Philosopher's Robe:** Pure damage up, and Pure status chance raised from 60% to 100%.
  - **Grandmaster's Robe:** damage to wizards up.
- **Hive Brood's icon** shows black slimes with white eyes, in the game's slime colours (it was green).

## 2.4.49
- **Echo of the Last Run is an Alchemy arcana** (it was Chaos), on the Alchemy page with crimson and white art.
- **Fix: the Echo and Frost Familiars stood around.** The game's wizard AI kept trying its own Tornado, Fireball and Sword Throw whenever an enemy was in range. Allies aren't allowed those, but they stayed "ready", so the AI asked for one every frame and never moved. Allies now never ready them, so they run, dash, swing and cast like a teammate.
- **Allies cast with animations:** each cast now stops, turns to the enemy, plays the cast animation, winds up and fires, instead of the arcana popping out mid-run.
- **Rivals and wizard bosses cast like the player:** each arcana plays the animation the player uses for it (forehand and backhand swings, the two-handed burst, the ground slam, a kick, a charge...), wherever the wizard's animator has it, and the wizard's own cast pose otherwise.
- **Fix: wizards facing left had no cast animation.** The game mirrors left-facing animations from the right-facing ones, and the mod asked for left-facing ones that don't exist, so they kept running in place while casting.

## 2.4.48
- **Every wizard boss now wears its own robe** (repainted from the game's wizard sprites, every pose and direction):
  - **The eight Primordial Archons:**
    - **Flame:** fire orange with flame-gold trim, a fire sign and a crown.
    - **Tide:** ice blue and white with a water sign.
    - **Stone:** earth brown with moss trim and an earth sign under a mountain crown.
    - **Gale:** mint and white with an air sign.
    - **Storm:** midnight blue with lightning-yellow trim and a bolt.
    - **The Chaos Sovereign:** black-violet with magenta trim and a chaos star.
    - **Dawn:** gold and white with a sun and a halo.
    - **Prism:** rainbow bands with a prism gem.
  - **Citrinitas:** citrine gold with white trim, a citrine gem on its back, amber eyes and a gold halo. It still takes on the colours of what it absorbs.
  - **The Shade:** a ghostly robe tinted with its Master's element, the trim and eyes glowing, the hem torn. It's still half-transparent.
  - **The Homunculus and its lesser copies:** grown in a flask, with pale green skin and robe, brass trim, a brass moon on its back, red eyes and a bubble over its head.
  - **The Alchemist's true form** wears each child's Primordial robe as it takes on that element. **The Pure Alchemist** has its own robe: pearl white, an iridescent hem and sign, and a crowned halo.
  - **The Rebis** wear their robes from the moment they appear (they showed their plain element robes during the intro before).
- **The Primordial Alchemist's robe** stays white, now with a hint of every element: its hem banded fire, water, earth, wind, thunder and chaos, and the sign on its back in all six.
- **Your robes look like their bosses':** the White Mantle dresses you as the Alchemist, the Philosopher's Robe as the Philosopher, and each Primordial robe as its Archon. Taking one off brings your own colours back.
## 2.4.47
- **Fix: Hive Brood's slimes and Coffin Volley's icon showed balls.** The art was taken from the enemy prefab's biggest sprite, which is its round shadow (a 64x64 disc), not its body. They now use the game's own sprites by name, in their real colours: the mini slime (BlobMiniIdle, hopping with its wind-up frame BlobMiniWindup) and the thrown coffin block (CoffinBlock, with its skull).
## 2.4.46
- **Fix: Hive Brood's slimes were invisible, and Coffin Volley's icon was wrong.** The enemy's prefab material carries a different palette than the one the game uses for them, so the decode came out clear or off-colour. The real palettes (the blob's and the Coffin Knight's) are used first now. A decode that comes out mostly invisible falls back to a colour ramp, and if the blob sprite can't be read at all, Hive Brood uses a drawn slime in the same style.
- **Frost Familiars** no longer speak.
- **Allies stop standing around:** the Echo and Frost Familiars used the duel AI's short chase radius. When an enemy was out of it they walked back to their spawn point and stood idle. Their chase now reaches across the room.
- Homunculus Mimic confirmed copying your arcana (from the 2.4.45 log).
## 2.4.45
- **Fix: Homunculus Mimic, Echo of the Last Run and Frost Familiars aimed their casts at you.** The caster was given a position where it expected a direction, and an allied caster's own aim fell back to the nearest player. Their copies and spells went the wrong way or landed on you and did nothing (the Echo's "broken water spells"). Allied casters now aim at the nearest enemy.
- **Echo and Frost Familiars stop idling:** when the nearest enemy is far, they blink beside it (a ripple and sparks where they leave and land), then cast.
- **Hive Brood:** the slimes are the game's slime enemies (dark goo, white eyes, glossy highlights). The highlights are translucent, and drawing them opaque made the white balls.
- **Coffin Volley's icon** is the Coffin Knight's block in its real colours (dark stone with a skull), no longer squashed.
- **Ember Wings:** dragon wings (bones, finger spars, dark membrane with a glowing rim and scalloped edges), set at your shoulders.
- **Cyclops Beam, redrawn:** a crackling pixel beam sweeps from a glowing ring at your hands, arcs flicking along it, a flare where it lands. The signature's beam is twice as thick.
## 2.4.44
- **New: robes of their own for the mod's great wizards,** repainted frame by frame from the game's own wizard sprites (every animation, every direction), keeping the game's hit flash and effects:
  - **The Primordial Alchemist:** a white robe with crimson trim along the hem, the hood and the cuffs, an alchemical triangle on its back, crimson eyes and a pale halo floating over its head. Its true form still takes on its elements.
  - **The Philosopher:** crimson and gold, with a gold hem and hood, a gold sun on its back, red eyes, and a floating gold crown set with a red stone.
  - **The Rebis:** Sol in warm halves (gold and sun-orange) with a red sun on its back, and Luna in cool halves (silver and blue, mirrored) with a gold crescent. Each has a small crown, and their tunics and eyes take their element's colour.
## 2.4.43
- **Fix: allied casters hit enemies now.** The Echo of the Last Run, the Homunculus' hand and Frost Familiars cast with the enemies' target list, so their arcana could only hit you (the Echo's rock ball "did nothing"). Their attacks are yours now: they hit enemies and count as your damage.
- **Homunculus Mimic:** its floating hand (the card's hand) hovers behind your shoulder while it's open, crackling, and casts a copy of each arcana you cast 0.35s later at half damage. If enemies can't cast that arcana, it casts one of the same element (always the same one for a given arcana). The hand's caster no longer vanishes partway through.
- **Echo of the Last Run:** it now casts its arcana at the nearest enemy itself (the team AI aimed them at you). Most arcana have no enemy version, so it's topped up to four with its element's own.
- **Frost Familiars:** icy little wizards (they were plain dark ones) casting Frost arcana at enemies.
- **Hive Brood:** the slimes look like the game's blobs, green (they were drawn white).
- **Distillation Flask:** the flask is really thrown: it tumbles through the air and shatters. **Signature:** a great flask with all six elements, a wider circle and a final blast.
- **Ember Wings, rebuilt:** fire wings spread from your back and flap, flinging flame feathers that home on enemies. **Signature:** wings twice the size for 4s, quicker, ending in a ring of feathers and a blast of flame.
- **Sura's Aegis:** the shield is the game's own now, so the HUD's shield bar shows how much is left. A pixel bubble pulses around you, its runes circling; its ring shrinks as the shield drains and flashes when hit. The spirit bobs.
- **Fire Cyclone:** a spinning pixel fire tornado rides on it (twice the size for the signature).
- **Every expansion signature opens with a burst in its element:** a circle traced at your feet, waves of arcs, a fountain of sparks and a shake.
- **Citrine Absorption and Rebis Tether** are alchemy arcana now (Alchemy page).
- **Coffin Volley's icon** is the Coffin Knight's block itself.
## 2.4.42
- **New icons for all 43 expansion arcana:** hand-placed pixel art in the game's own format (16x16, its element colour ramps, lit from the top-left; Chaos black with a purple rim; the alchemical ones white and crimson). A PNG in `icons/` still replaces any of them.
- **Three new arcana:**
  - **Ground Transmutation** (Earth, unlock 3 Earth versions at Tomix): a circle at your feet, then a line of stone spikes breaks out of the floor toward your aim, arcs running between them, staggering what they hit. Signature: two lines.
  - **Spark Line** (Fire, unlock the Catalyst relic): an alchemic spark runs along the floor to your target, then the whole line bursts into flame. Signature: three lines.
  - **Decomposition** (Alchemy, slay 10 Splitting elites): a circle marks the nearest enemy; a moment later arcs close in and break it down for heavy damage, and if that kills it, it bursts. Signature: up to three enemies.

## 2.4.41
- **The alchemical arcana now cast as alchemy.** Transmutation circles are drawn on the floor in pixel art, at the game's own pixel size. They trace themselves stroke by stroke with a white-hot tip, glow and pulse, then dissolve. Arcs of alchemic energy crackle out of them, with sparks and a ripple at your feet as you cast. All of it is drawn in code; nothing is copied.
  - **Transmutation Circle:** a double ring holding a band of alchemical signs and a hexagram. Arcs run along the rim, and it pulses faster while you stand inside.
  - **Element Theft:** a siphon circle under the target, then arcs in the stolen element run from it to you. After the hit, the element streams into you as sparks, and it crackles around you while you hold it.
  - **Great Work:** the squared circle (the old sign of the philosopher's stone) with the four elements around it. Each element bursts from a small node circle bearing its sign, with arcs running out to it. The signature ends in a storm of arcs. The bursts now stay where you cast it rather than following you.
  - **Distillation Flask:** an alembic circle where the flask lands, with a node for each element of your build. Arcs run from the nodes into the middle as it bursts.
  - **Homunculus Mimic:** a vessel circle as it opens. The hand crackles while it's open, and each copied cast starts from a small circle at the hand with an arc to the target.
- **Colour:** crimson and white (Rubedo, the philosopher's stone) by default. Set `Arcana.AlchemyColour` to `Azure` for blue and white.
## 2.4.40
- **The Alchemy page no longer needs WoL Arcanos.** Without it, the mod draws the page itself: an Alchemy row on the element page of Tomi's and Tomix's books (the seven rows share the space the six had), its tab in the card view, and its small icon on the cards, with up and down cycling through all seven. With Arcanos installed, Alchemy still joins Arcanos' own pages instead, so the two never draw rows over each other.
- **Your art for it** works the same either way: `icons/AlchemyElement.png`, or `_Color` (the selected row), `_Tinta` (the other rows), `_Lista` / `_ListaElegido` (the card-view tab, plain and selected) and `_Mini` (the small card icon).
- **Safety:** the card view's tab refresh skips a tab it can't find a marker for instead of throwing, so the book can't get stuck on a new element.
## 2.4.39
- **New: the Alchemy page.** The element-shifting arcana (Transmutation Circle, Element Theft, Great Work, Distillation Flask, Homunculus Mimic) have their own Alchemy row, card-view tab and mini icon in Tomi's and Tomix's books, with the philosopher's stone (circle, triangle and heart) as its icon in gold and crimson. It joins WoL Arcanos' book pages (the game and LegendAPI draw none for new elements), so it needs Arcanos installed; without it those arcana stay on the Chaos page.
- **Your art for it:** `icons/AlchemyElement.png` replaces its icon everywhere, or `AlchemyElement_Color / _Tinta / _Lista / _ListaElegido / _Mini.png` one by one (see `icons/ICONS.md`).
## 2.4.38
- **Echo of the Last Run** now casts your last run's arcana (it was using the wizard AI's own spells, like Blizzard). With no last run recorded, it takes your current build.
- **Homunculus Mimic** really mimics now: each arcana you cast is cast again a moment later by the Homunculus' invisible hand, at half damage. (Arcana enemies can't cast are mimicked as a burst of their element.)
- **Wall Wave** raises rows of Atlas' own stone pillars that march forward; they block enemies, never you, then shatter. Its card shows pillars lined up.
- **Hive Brood** sends tiny slimes (the game's blob, small) crawling to enemies; its card shows a slime. **Coffin Volley**'s card shows the coffin block.
- **The alchemical arcana** (Transmutation Circle, Element Theft, Great Work, Distillation Flask, Homunculus Mimic) have white and crimson (Rubedo) art.
- **Fix:** the alchemical arcana were missing from the books (their element had no page). They're on the Chaos page until the mod draws an Alchemy page of its own.
- **Thunder Duet removed** (three arcana in one was too much).
## 2.4.37
- **Fix: Tomi's (and Tomix's) book got stuck.** Congelation was filed under Ice, an element the spellbook has no page for, and opening the book broke. It's a Water arcana now.
- **Fix: Sura's Aegis dragged you down.** Its spirit's collision now stays off every frame (as Chaos Ascension's does).
- **New: the Alchemy element.** The element-shifting arcana (Transmutation Circle, Element Theft, Great Work, and the new Distillation Flask and Homunculus Mimic) have their own Alchemy page in Tomi's and Tomix's books (LegendAPI's element system, as WoL Arcanos adds its pages).
- **New: the rest of the expansion, 19 more arcana** (41 in all):
  - **Fire:** Heel Drop (a real leap, then the game's meteors rain around you), Ember Wings (fans of Zeal's Fire Arcs from both sides).
  - **Water:** Glacier Dash (dash on freezing ice, icicles burst after), Frost Familiars (two small frost wizards fight for you), Water Barrage (Freiya's ultimate), Ice Bulwark (enemy projectiles that reach you are turned back as yours).
  - **Earth:** Wall Wave (rows of rock surge forward), Coffin Volley (bouncing Coffin Knight blocks), Hive Brood (crawling poison blobs that burst into poison).
  - **Air:** Air Rail (cutting wind rails), Twister Slide (slide inside a twister, dragging enemies), Pickpocket Gust (pulls every coin and health drop to you).
  - **Lightning:** Cyclops Beam (a sweeping crackling beam), Thunder Duet (Thunder Drum and Shock Net at once).
  - **Chaos:** Chaos Grab (Sura's coils drag enemies in), Ouroboros Coil (two Council Echoes at once), Echo of the Last Run (your last run's wizard fights beside you).
  - **Alchemy:** Distillation Flask (bursts in the element and status of every arcana you carry), Homunculus Mimic (your casts are mimicked as element bursts).
- **Icons:** any arcana whose card art the game doesn't have now falls back to its element's card. You can replace any arcana's art with your own: drop `<ID>.png` into the mod's `icons` folder (the file names are in `icons/ICONS.md`, which this release installs).
- **New progress:** facing the Echo of your last run is counted (for its arcana).
## 2.4.36
- **Sky Javelin** now drops the game's real Thunder Javelin from the sky (the one from Thunder Drop and the twins' Sky Javelin), with its own lightning burst, plus a lightning hit. As your signature, three javelins on the nearest enemies.
- **Atlas' Leap** is a real jump now: your own jump arc (as Flame Leap and Thunder Drop use it) in the ground-slam pose, safe over pits and untouchable in the air, landing in a crater with rock bursts and a ring of rocks forming.
- **No more generic explosions on the expansion arcana:** their hits show their element's own game effects (flame geysers, water bursts, ice bursts, rocks forming, wind bursts, lightning hits, chaos geysers, golden sparkles). That covers Great Work, Undertow, Wandering Spirits, Element Theft, Coagulation's crack and the rest.
- **Overcharge** shows lightning sparks instead of fire, and its arc a lightning hit. **Citrine Absorption** uses golden sparkles. **Congelation** shows snow.
## 2.4.35
- **New: 22 expansion arcana** (EXPANSION_COMPENDIUM.md, first wave), each with its own unlock shown on the statue's rewards page:
  - **Fire:** Fire Cyclone (a fire vortex that pulls enemies, trails flame and spits embers), Kindling Seal (marked enemies explode on death and spread the mark), Vacuum Burst (Zeal's implosion), Calcination (your attacks burn, Fire hits harder).
  - **Water / Ice:** Undertow (crashing water that drags enemies to you), Congelation (your slows become freezes).
  - **Earth:** Golem Slam (a staggering slam), Coagulation (petrify: stunned, +30% damage taken, then they crack), Atlas' Leap (leap and slam with a ring of stone bursts).
  - **Air:** Pressure Wave (Shu's), Slipstream (a wind lane: you speed up, enemies slow), Wandering Spirits (wind spirits drift through walls and burst).
  - **Lightning:** Overcharge (next hits deal 80% more and arc), Tele Strike (blink between enemies striking each), Sky Javelin (a lightning javelin crashes down).
  - **Chaos:** Sura's Aegis (her chaos spirit shields you, then shatters), Shade's Pools (draining pools that heal you a little), Citrine Absorption (absorb enemy projectiles, return golden orbs), Rebis Tether (linked enemies share damage).
  - **Alchemical:** Transmutation Circle (stand in it: your arcana take the element you last hit), Element Theft (steal an elemental enemy's element), Great Work (every element you've unlocked bursts around you).
- **New progress for the unlocks:** elite traits slain, bestiary fights won, the Shade, Ouroboros and the Rebis beaten, infusion trials cleared.
- **Test key:** Alt+A now drops the 22 expansion arcana (Alt+R unlocks them in Tomi's book for the session).
## 2.4.34
- **No more startup freeze (Steam Deck):** the setup that lets enemies and rivals cast player arcana safely used to patch about 570 game methods in one go when the game loaded, freezing it for around 20 seconds. Now it covers only arcana enemies can actually cast, and does a little each frame while you're at home (title, Hub, your room), pausing during runs. Whatever an enemy is given is set up the moment it gets it, so nothing waits on the background pass.
- **Lighter every frame:** that setup's per-projectile check (which ran on your own spells too) now skips itself when no enemy-cast arcana exist, which is most of the time.
## 2.4.33
- **Lighter logging (Steam Deck):** the mod now writes only warnings, errors and its startup line by default. Its routine notes come back with the new `Debug.VerboseLog` setting (or with the test hotkeys on), for bug reports.
- **Quieter startup:** about 40 "could not find method" warnings HarmonyX printed on every launch are gone (the mod looked for update methods some boss classes don't have).
## 2.4.32
- **Unlocks checked:** every Council arcana, Echo and Sura arcana unlock path was traced through the code (Council wins in a changed fight, Purified wins, Sura wins and the Pact levels all record and announce correctly).
- **Fix:** in normal play the mod's arcana now always match their unlock condition in Tomi's book. A test session that opened them could otherwise leave them showing as unlocked. (With hotkeys on, what your testing opened stays open.)
- **Statue glossary:** the Council arcana entry now explains the real unlocks, and there's a new Echoes entry (15s cooldown, Purified wins at Pact 8, Sura's at Pact 10, Azoth's Mirror).
- **Tidy:** removed the abandoned Solve / Coagula / Athanor arcana and other unused code; the hotkey list's Alt+A entry is up to date.
## 2.4.31
- **Fix: Zeal (and any Echo) dragged the camera.** The game's camera centres on the players and every boss; a summoned Master counted as a boss. It no longer does.
- **Echoes cycle much faster:** an Echo blinks next to its target before each attack instead of walking or chasing there, its wind-ups and recoveries are as short as a cast's, its animations play 30% faster, and each attack gets at most about 3 seconds before the next.
## 2.4.30
- **Fix: Sura's Chaos Ascension dragged you down.** The chaos spirit's own animation turns its collision back on; it's now kept off every frame and never touches you.
- **Echoes: 15-second cooldown** for every Echo, Sura's included (was 32s, Sura's 40s).
- **Echoes and the real Council Master:** your summons' hits now show damage numbers and hit effects (a boss attack's numbers are normally hidden, so their hits on the real Master looked like nothing). With hotkeys on, the log notes each summon's first hit on a boss ("ECHO ... hit LightningBoss for N").
- **Echoes look:** no outline, and much less see-through (about 75%).
## 2.4.29
- **Sura's Chaos Ascension: the big guy.** Her giant hooded chaos spirit (the one from her Chaos Shield, with her inside) now rises around you while she unleashes her Chaos Beam and Chaos Wave unseen (her Chaos Ball first as your signature), and shatters when she's done. No ghost of Sura behind you any more.
- **Fix: Sura's Chaos Ball and Chaos Wave hurt you** (the log named them). A Master's attacks carry its name; one named after a summoned Master is now its own even when made later by its projectiles. If a real Master of that kind is in the fight (or Sura, who borrows every Master's attacks), it goes to whichever of the two it's nearer.
## 2.4.28
- **Fix: Council arcana hurt you.** Since 2.4.22, attacks a summoned Master's objects make later (Shock Net's orbs firing, bombs going off, waves) weren't recognised as yours, so they hit you. Everything a Master's code creates is now remembered and its later attacks count as yours. If anything still hits you while a Master is out, the log names it ("ECHO you were hit while a Master was out: ...").
- **Sura's Chaos Ascension:** her chaos monster is part of her own chaos-form animations, not a separate effect. Sura's ghost now rises just behind and above you and performs her Chaos Beam and Chaos Wave (her Chaos Ball first as your signature), monster and all. The wrong effect is gone.
- **New test key: Alt+K** jumps to this tier's Council fight, plain (start a run first, press it on a stage), to test the arcana and Echoes against the real Master.
## 2.4.27
- **Fix: the crash on casting a Council arcana (found for real this time).** Since 2.4.22, the code that makes a summoned Master's attacks yours built its reference player attack the first time it was needed, and building it counted as one of the Master's attacks, so it built another, endlessly, until the game ran out of memory for it and crashed. It always hit the first Council cast of a session. The reference attack is now built before the Master appears, can never rebuild itself, and player attacks are never touched by that code. (The changes in 2.4.23-2.4.26 were aimed at the wrong cause; they're harmless and stay.)
## 2.4.26
- **Fix: crash when a Council arcana's Master attacked (Fire Barrage spawning Zeal and crashing).** The log notes showed it dying the moment her attack began. Since 2.4.22, the code that makes a summoned Master's attacks yours also added a marker to each attack while the game was still building it, and that crashed the game. The markers (and the bigger signature attacks) are now added a frame later.
## 2.4.25
- **Fix: crash when casting Fire Barrage** (the Master now appears fine; the crash came as her attack started). 2.4.21 patched the methods that throw the Masters' fireballs and bombs. Those patches are all gone: the Master's own attack loop now checks its fireballs and bombs every frame and marks them as its own (and as the signature's: Fire Barrage's blasts, Water Bomb's split, Poison Bomb's giant bomb). The Earth Master's arena-intro pillars are cleared as they appear instead.
- The hotkey log notes now also cover the start of each attack ("ECHO step: ... starting / started / attack frame").
## 2.4.24
- **Fix: crash when a Council Master appeared** (Zeal for Fire Barrage or her Echo, seen twice). 2.4.22 hooked the game's attack creation and the Lightning partner's update, which ran while the Master appeared and crashed the game. Both hooks are gone. A Master's bombs and fireballs are now marked as its own where they're thrown, in hooks that were already working (2.4.23's change stays too).
- With hotkeys on, the log notes each step of a Master appearing ("ECHO step: ..."), written straight away, so a crash shows how far it got.
## 2.4.23
- **Fix: crash when casting Fire Barrage's signature.** Its big explosions were created inside the game's own hit and clean-up callbacks, which crashed the game. Every signature effect (Fire Barrage's blasts, Water Bomb's split, Poison Bomb's giant bomb) now happens a frame later, outside them. Each blast is also a little lighter (one big explosion and two small ones).
## 2.4.22
- **Fix: summoned Masters made you invincible and stole enemy attacks.** Their attacks were recognised by the enemies' skill category, which every enemy shares. While any Council arcana or Echo was out (and for 8 seconds after), no enemy attack could hurt you, and enemy attacks near the Master turned into yours. This affected every room, matching Council fights included.
- A summoned Master's attacks are now recognised only by a real link: it owns them, they were made while its own code ran (its partner's included), they sit on something it created, or its projectile names it as parent. The real Council Master in a matching fight is unaffected, and enemies hurt you normally while your Masters are out.
## 2.4.21
- **Sura's Chaos Ascension:** her chaos monster (the one that appears over her when she powers up) now rises over you and follows you while she casts.
- **Fix: Ice Greatsword jerked the camera.** The hidden Freiya lunged at the target while being held on you, so the sword snapped back and forth. A cast no longer lunges.
- **Fix: Poison Bomb's stone pillars.** They were the Earth Master's arena-intro pillars, raised every time he's summoned. A summoned Earth Master no longer raises them.
- **Fix: signatures that didn't trigger.** They're now set where each attack spawns its bombs and fireballs:
  - Poison Bomb's signature throws one giant bomb (not several) that drags enemies into its poison.
  - Water Bomb's signature splits each bomb into rings of splashes.
  - Fire Barrage's signature fireballs end in a big, visible explosion (also when one fades out without hitting).
- **Chaos Wave:** no portal on cast (the chaos burst stays); the signature's waves fan out instead of stacking.
- **Lightning casts:** the twins' partner is hidden too; only the Echo shows them.
- **Shrink Box** is smaller (full size as your signature).
## 2.4.20
- **Signatures reworked: no more delay.** A signature repeated the attack, which meant a second full wind-up. Now each changes the attack instead:
  - Freiya's Ice Greatsword: an even bigger greatsword (no second swing, no camera nudge).
  - Zeal's Fire Barrage: bigger fireballs, each ending in a big explosion.
  - Freiya's Water Bomb: its bombs split into rings of splashes when they land.
  - Poison Bomb: one massive bomb that drags enemies into its poison, with stone bursts.
  - Sura's Chaos Wave: three waves in quick succession.
  - Gale Blast and Wind Arrows bigger; Shock Net with twice the orbs.
- **Faster casts:** a Council arcana's wind-up is much shorter, and Echoes are quicker too (Sura's included).
- **Sura's Chaos Wave** opens with a chaos portal and burst at your feet.
- **New: Sura's Chaos Ascension.** Her chaos monster from her final form rises over you while she unleashes her Chaos Cluster and Chaos Spear (her Chaos Beam too as your signature). Beat Sura at Pact 15.
- **Lightning twins:** Shock Net is Shock Net again (twice the orbs as your signature). **Thunder Drum** is its own arcana (bigger waves), and three of their attacks no player arcana matches join it: **Shock Blender**, **Shrink Box** and **Chain Spin**. The partner takes part as a ghost.
- **Fix:** Poison Bomb no longer raises the Earth Master's stone pillars.
## 2.4.19
- **New: Sura joins.** **Echo of Sura**: her ghost fights beside you with her Chaos Beam and Chaos Ball (more as your signature). **Sura's Chaos Wave**: her Chaos Wave from you (then her Chaos Ball as your signature).
- **Changed: Freiya's arcana is now her Ice Greatsword** (two slashes as your signature); Aqua Beam stays in her Echo.
- **New Council arcana** for Master attacks no player arcana matches: **Zeal's Fire Barrage**, **Freiya's Water Bomb**, **Poison Bomb** (Earth Master), **Wind Arrows** (Wind Master). Gale Blast's signature is now two Gale Blasts.
- **Unlocks refined (they were too easy for how strong they are):**
  - Council arcana: beat that Master in a changed Council fight (corrupted, radiant, prismatic, infused or purified) and reach its best Pact level (Dragon Line 4, Fire Barrage 6, Ice Greatsword 7, Water Bomb 9, Earth Pillar 10, Poison Bomb 12, Gale Blast 14, Wind Arrows 16, Shock Net 18).
  - Echoes: beat the Master Purified, with a best Pact of 8.
  - Sura: her Chaos Wave for beating Sura herself at Pact 5, her Echo at Pact 10.
  - The statue's rewards gallery shows each condition.
- **Balance:** Council arcana deal 50% of the Master's damage (was 60%) on a 10s cooldown (was 7s); Echoes deal 40% on a 32s cooldown (was 20s; Sura's 40s).
- **Echoes look like ghosts:** pale blue-white, half see-through and flickering, so it doesn't seem the real Master is there.
## 2.4.18
- **Fix: Thunder Drum's drum was invisible.** The drum is the Lightning Master's partner, who turns into it. She stays visible for Thunder Drum while the Master stays hidden.
- **Fix: the Wind Master's hair and wind left showing** (Gale Blast, the Wind Echo after it leaves). Hiding a Master now covers every kind of renderer, particles included, and its particle effects stop. Its attacks stay visible.
## 2.4.17
- **Fix: Thunder Drum (Shock Net's signature) never played.** The Lightning Master dashes into place before drumming, and that dash was refused, which ended its turn. A dash that leads into its given attack is now allowed.
- **Fix: a wind swirl left floating after Gale Blast and the Wind Echo.** The Wind Master's wind ball and ready effect follow it without being part of its body. They're now hidden with the cast and removed when it leaves.
## 2.4.16
- **Fix: the Wind Master's vortex pulling you in.** Its pull is a gravity field, the only thing in the game that drags bodies. While a friendly Wind Master is out (or just leaving) and no real one is fighting you, no gravity field can pull you, whatever object it sits on.
- **Diagnosis:** the log now notes every state a summoned Master enters ("ECHO AirBoss enters ...") and when a pull on you was blocked.
## 2.4.15
- **Fix: the Wind Echo's "vortex" pulling and hurting you.** When an Echo left early, the arrows its Gale Blast fires after a short delay came out as plain boss arrows: they hit you, and a charged wind arrow catches and spins its target. A Master now lingers for 8 seconds after it leaves, invisible and doing nothing, so everything it set going stays yours.
- **Better: visible Echoes attack sooner.** A chasing attack (Gale Blast) fires from 8 units away instead of running all the way to its target. An Echo leaves only if it gets more than 22 units from you.
## 2.4.14
- **Fix: Echoes sliding off the map.** 2.4.13 made the Masters' bodies non-solid, so a visible Echo (Freiya's Dragon Line, the Wind Master's chase) went through walls. Echoes keep their walls again, and one that strays more than 16 units from you leaves.
- **Fix: being shoved, carried or launched (Shock Net, Gale Blast).** The Lightning Master turns its colliders back on mid-attack, and the hidden Master glued to you launched you. Now no collider of a summoned Master (or its partner) can ever touch yours, checked every physics step.
- **Fix: Gale Blast (cast) never fired.** The hidden Wind Master kept chasing its target while glued to you (the vibrating). It now attacks from where you stand at once.
- **Fix: attacks aimed at you.** A Master's attack picks its spot when it starts; that start now sees the enemies as its targets too.
## 2.4.13
- **Fix: summoned Masters shoved you.** Their bodies (and the Lightning twins' second Master) are no longer solid: Gale Blast no longer makes you vibrate, and Shock Net no longer pushes you down and takes away your control.
- **Fix: leftovers.** The Lightning twins' partner, their orbs and the Earth Master's pillars go when the Master does; the Wind Master's vortex is cleared the moment it appears (no more pulling you in); its pillars aren't solid while they stand, so you can't get stuck in them.
- **Fix: attacks cut short.** A Master may continue the steps of the attack it was given (Aqua Beam was being cut off, leaving its arrows behind); anything else still ends its turn (logged as "ECHO refused ...").

## 2.4.12
- **Fix: summoned Masters attacked you.** A Master keeps its own reference to who it fights; it now points at the enemies (2.4.9 lost this). Their hits can't touch you either, knockback included (Shock Net's burst blasted you away).
- **Fix: no more follow-ups.** A summoned Master can only enter the attacks it was given: no Wind Master vortex pulling you in, no lingering after its attack, no wandering off.
- **Faster:** a summoned Master's wind-ups and recoveries take about a third of the time.
- **Fix: no camera drag** while a Master is on your side.
- **Fix: the cast versions stay hidden** (Freiya no longer shows up during Aqua Beam).
- **Dragon Line:** dashes where you aim, and its dragon arcs (the Fire Arcs) now actually launch.

## 2.4.11
- **Freiya's Dragon Line, rebuilt as a real player arcana:** you dash 10 units toward the nearest enemy (stopped by walls, untouchable while dashing), leaving her fire trail behind you and throwing her fans of Fire Arcs as you go. As your signature: a 14-unit dash with twice the fans. Its card is Fire Arc.
- **Echoes are a proper summon now:** the Master fights beside you for three of its attacks in a row (more as your signature), with a 20s cooldown, instead of a single attack that overlapped with its Council arcana.

## 2.4.10
- **Council arcana show in Tomi's and Tomix's books** once unlocked (also in test mode), so you can equip them, as your signature too.
- **No more extra attacks:** a summoned Master performs only the attack it was given and leaves the moment it ends (it used to carry on with fireballs, poison and more).
- **The cast versions are fully hidden** (the Master no longer shows up on you) and use attacks where the Master stands still, named after what they are: Freiya's Fire Barrage / Vacuum Explosion (Fire Bombard card), Aqua Beam / Water Bomb, Earth Pillar / Earth Clap (Earth Drill card), Gale Blast / Wind Arrows, Shock Net / Thunder Drum. Dragon Line and Sky Javelin, which move the Master around, stay with the Echoes; the Earth Echo leaps instead of the pillar-less Rock Throw.

## 2.4.9
- **Council arcana replace the alchemical ones.** Solve, Coagula and Athanor are gone. In their place, five arcana that cast a Council Master's own attack from you, with its second attack as your signature, each on the matching card art: Freiya's Dragon Line / Fire Barrage (Fire Arc card, Pact 4), the Frost Master's Aqua Beam / Water Bomb (Aqua Beam, Pact 7), the Earth Master's Rock Throw / Earth Pillar (Throw Boulder, Pact 10), the Wind Master's Gale Blast / Wind Arrows (Vortex Wave, Pact 14), the Lightning Masters' Sky Javelin / Shock Net (Lightning Storm, Pact 18). Each is named after its Master.
- **Fix: the Council Echoes attacked you.** Their attacks now aim at enemies and count as yours (and never hurt you); as your signature the Master performs its second attack instead of its ultimate.
- **Fix:** the Wind Master's vortex no longer stays after it leaves, and it no longer flies off with the camera (that was its ultimate).

## 2.4.8
- **Council Echoes summon the Master itself:** its own body, pale and on your side, performs one of its real attacks (the Flame Empress' Dragon Line, the Frost Master's Aqua Beam, the Earth Master's Rock Throw, the Wind Master's Gale Blast, the Lightning Masters' Sky Javelin); cast as your signature, it performs its ultimate. Its attacks hit enemies, never you (60% of its damage), then it fades.
- **Azoth's Mirror's icon:** your wizard in your robe's colours on an arcana card, without the dark box.
- **Each arcana has its own look:** Solve opens a Chaos portal on the enemy in your last element, then bursts; Coagula gathers a pool at your feet that pulses through your arcana's elements; Athanor rings you with flame bursts in six elements' colours. Their icons are different cards now (Hammer Throw, Earth Ward, Fire Ward), recoloured.

## 2.4.7
- **Council Echoes:** their icons show the Master's own portrait over a card of its element (they came out white), and each is named after its Master's first name (for example "Freiya's Echo").
- **Azoth's Mirror** summons a real teammate: the game's own wizard AI fighting on your side (like the team match's ally), small and in your robe's colours, for 12s (20s as a signature). Its icon is a wizard in your robe's colours.
- **The mod's arcana use the game's own effects:** their impacts are the game's explosion recoloured onto the element, with that element's own hit effect (splash, sparks, crater, gale...), instead of the mod's generic burst.

## 2.4.6
- **The mod's arcana are back on, fixed.** In 2.4.3 they froze your wizard: Solve, Coagula, Athanor and Azoth's Mirror had no element, and the game files every arcana under its element while building your wizard, so it stopped partway. They're Chaos arcana now, every element they use is prepared first, and if one of them ever fails to build, only that arcana is skipped (logged) and your wizard is set up as normal.
- **In the run's pools:** unlocked relics and arcana now appear in drops, chests and shops during a run, as well as in the relic chest at home.
- **Relics and Arcana page** (fifth page of the wizard statue's board): every infusion relic and new arcana with its art, its name, and how to unlock it (greyed until then).
- Test keys (with Debug.Hotkeys on): Alt+A drops every new arcana around you, Alt+L every infusion relic.
- Enemies don't use the new arcana or relics yet.

## 2.4.5
- **Fix: smeared HUD icons.** The version border on the HUD drew blurred copies of the icon around itself. The slot's own border frame now takes the version's colour instead (dimmed while the arcana is cooling down), and the icon stays clean.
- The prompt over the wizard statue sits on a dark band, in a larger font, so it's readable.

## 2.4.4
- **Fix: you could get stuck unable to move.** The mod's new arcana (Solve, Coagula, Athanor, Azoth's Mirror, the Council Echoes) are now off by default (config Arcana.CustomArcana, experimental): registering them through LegendAPI is the likely cause. With the option on, any error while the game loads their stats is now written to the log.

## 2.4.3
- **The Alchemist's Pact.** A fourth page on the wizard statue's board: 11 run modifiers you toggle on or off at any time, each adding heat (Thin Purse, Sealed Tome, Chaos Tide, Unstable Mixture, Elite Swarm, Rival Season, Volatile Elements, Glass Wizard, Shade-touched, Council Ascendant, Ouroboros Bound; up to Pact 20). Finishing a run (the final room won) raises your best Pact level, which unlocks the new relics and arcana below. At Pact 0 nothing changes.
- **Five infusion relics** (Pact 3, 6, 9, 12, 15): Catalyst (infusion bonus +20% instead of +10%), Mercury Vial (every third cast of a dual arcana carries both elements' status), Retort (Tomix refunds 40% of the gold), Salt of Saturn (Tomix 40% cheaper, but each infusion costs 8% of your max health), Sal Ammoniac (a Pure arcana's attunements count double). Icons are vanilla relics, recoloured.
- **New arcana** (real arcana through LegendAPI: they drop, sell, equip and infuse like any other):
  - Solve (Pact 5): a burst on the nearest enemy in the element of the last arcana you cast. Coagula (Pact 10): four pulses around you, each the element of one of your equipped arcana. Athanor (Pact 18): a ring of six bursts, one of each element.
  - Azoth's Mirror (beat Azoth): a small clone of you for 12s that echoes each arcana you cast as a smaller burst of its element, versions included.
  - Echoes of the Council (beat each Master in its Purified form): the Master's ghost appears and casts a pattern of its element (a flame line, a frost ring, three slams, a gale spiral, lightning strikes). Their icons show the Master over a card of its element.
- **Your own icons:** put `<ID>.png` in an `icons` folder next to the mod's DLL to replace any of the new relic or arcana icons.

## 2.4.2
- **Version borders.** Fused, dual and Pure arcana now have a border on dropped cards, shop cards, the HUD's skill slots and Tomix's book: the element's colour for fused, the two colours alternating for dual, a white shimmer for Pure (crimson and gold in the Philosopher's Robe). Config Infusion.VersionBorders.
- **Elemental Coffin Knights** land their jump attack with a small burst of their element (config Enemies.CoffinLandingBlast).
- **Fix:** Falconry's signature falcon now takes its infused colour (and element). It swapped in a fresh attack right after it was set up, which dropped the recolour.
- **Fix:** Lightning (and other elemental) Blob Barragers' thrown blobs match their body instead of turning black.
- **Fix:** the Radiant (and other variant) Thunder Twins speak their custom lines.
- **Fix:** Nocturne's in-run card shuffle shows each card's version (and border) before you pick it.

## 2.4.1
- **Alchemical Rush (Boss Rush).** Boss Rush now uses the mod: each mini-boss floor holds a special mini-boss 60% of the time (every fight once before any repeats), each Council floor can be a variant Master, an infused Master or the Shade, and the last Council floor is Ouroboros once the elements are free. Tomix comes to the shop, the final floor rolls the final champions, and clearing the rush gives +5 League points.
- **Hard Work (Hard Mode).** With Hard Mode on, rivals roll one difficulty step up; elites, Chaos stages, infused Masters, the Shade and Ouroboros are 1.5x as likely; fused, dual and Pure drops are 1.5x as likely; rival wins give +1 League point.
- Both modes can be turned off in the modifiers menu (config GameModes).
- **Rewards toned down:** the Homunculus leaves the mini-boss chest and one infused arcana (20% dual); no extra chest, heal or second arcana, gold back to 1.4x. The Rebis leaves one chest (gold on Hard portals) and its dual arcana; no extra chest or gold piles.

## 2.4.0
The bosses update, rolled up for release (2.3.16 to 2.3.19 below): the Homunculus, the Rebis, the Shade, Ouroboros and Citrinitas, the version rarity roll, robes in the wardrobe with their own colours.
- **The Homunculus pays more:** its flask is now a gold chest and restores a third of your health, and it leaves two arcana that are always fused, dual or Pure versions (on top of the mini-boss chest and 2.5x gold).
- **The Rebis pays more:** a gold chest and a regular chest, a pile of gold, and always a dual arcana of its two elements (half the time a second one).
- Test hotkeys are off by default (config Debug.Hotkeys); with them off, progress saves normally.

## 2.3.19
- **Fix: beating the Shade (or Ouroboros) now opens the chest and the exit.** The room waited for the hidden Master to walk off on its own, which it never did; it now leaves as soon as the victory is declared.
- **Fix: the Shade's pools work.** They stay visible for their full 6 seconds, and standing in one really drains your infusions: hits from infused and dual arcana land plain (their own element, no status, no infusion bonus), Pure arcana lose their status, the HUD icons go back to normal and you pulse violet until you step out.
- **Fix: Citrinitas' last line no longer stays on screen.** The champions' farewell runs on a persistent object now (the room's ending could stop it partway), and any conversation that stops early closes its box and unpauses you.
- Ouroboros stays on the last Council fight (the third section's) in normal play; Alt+Y sends you to the current section's Council for testing.
- The test hotkey list (ROADMAP) is reorganized by area, with a suggested order for testing the newest bosses.

## 2.3.18
- **New boss: the Shade.** Once you've unlocked a Pure version, a Council fight sometimes (15%, config Council.ShadeChance) has a half-transparent, dark violet apprentice of the Master's element in the Master's place, trailing after-images. Every few seconds a purple poison pool (the game's own) opens under you; while you stand in it, your infused and dual arcana cast plain (icons back to normal) and Pure arcana lose their status chance, until a moment after you step out. Reward: the Master's chest plus a fused or dual arcana of its element.
- **New boss: Ouroboros.** Once the elements are free, the third section's Council fight is sometimes (25%, config Council.OuroborosChance) the whole Council as one serpent: three members one after another, each coiling away at the end of its share of health, then the last two together, swapping elements every 8s with a burst of both colours. Reward: a gold chest on top of the Master's.
- **New final champion: Citrinitas, the Yellowing.** Once the elements are free, a champion final room sometimes (20%, config FinalBoss.CitrinitasChance) holds a gold and white herald. Every element you hit it with twice is absorbed: a card, a pulse, an orb of that colour joins the ring circling it, its body takes a touch of that colour, it gains an arcana of that element, and that element deals 60% less to it. With five absorbed it turns white-gold and sheds the oldest every 20s. Its own entrance, second phase (Dawning), lines and ending (The Dawn).
- Glossary entries for all three. Test keys: Alt+S (Shade), Alt+Y (Ouroboros) jump to this section's Council from a regular stage; Alt+C jumps to Citrinitas in the final room.

## 2.3.17
- **The Homunculus pays better.** Besides the mini-boss chest, it now drops 2.5x the gold (was 1.4x), its flask (a second, regular chest) and an arcana that is always a fused, dual or Pure version. Each lesser copy spills gold when it falls.

## 2.3.16
- **New special mini-boss: the Homunculus.** Grown from what you carry: a small wizard with your equipped arcana (infusions included), your robe and your relics. At half health it divides into two lesser copies that shield it until both fall. It drops the mini-boss chest.
- **New rival portal encounter: the Rebis.** Sol and Luna, two rivals of opposite elements (Fire and Water, Earth and Wind, Thunder and Chaos) bound by a tether in both their colours. Damage to one heals the other unless you hit both within a moment of each other; the tether fades while both are open. When one falls, the other fights on enraged. Reward: a gold chest, and half the time a dual arcana of their two elements. Medium and Hard portals only (config RivalWizards.RebisChance, 8%).
- **Fix:** the new version roll no longer overwrites versions that special drops chose on purpose (Council chests, rematch, rival and trial rewards).
- Glossary at the wizard statue: entries for the Homunculus and the Rebis; the Versions and Pure stages entries describe the new rarity roll.
- Test keys: Alt+H spawns the Homunculus beside you, Alt+B opens a Rebis portal.

## 2.3.15
- **Summoned bodies take the version's colours.** Phantom Brigade's knights stayed purple on infused, dual and Pure versions; they're now recoloured to the arcana's version when they appear.
- **Chaos bursts take the version's colours.** The dark puff many Chaos arcana spawn (Phantom Brigade's arrival, Chaos dashes, Chaos weapons) wasn't recoloured because the game creates it outside its effect pool; it now takes the infused or Pure look near your cast.

## 2.3.14
- **No more random run duals.** Runs no longer give an arcana you left original a random dual version (the old 15% roll and its 'Dual versions this run' card). You start exactly as you chose at Tomix; duals come from drops, the merchant, or infusing at Tomix during the run.

## 2.3.13
- **Versions are a rarity roll.** Every arcana that drops or is sold at the arcana merchant during a run rolls its version, on top of the game's own enhanced roll: regular 75%, fused (one other element) 15%, dual fused 7%, Pure 3% (only once you've unlocked that arcana's Pure version; otherwise it stays regular). Fused costs 25% more at the merchant, dual 50%, Pure 75%. Infused and Pure stages make versions more common; elite drops are always a version. New config: Infusion.FusedVersionChance, DualVersionChance, PureVersionChance (the old InfusedDropChance, InfusedStockChance and UnlockedStockChance are no longer used).
- **Tomix choices stay with your starting loadout.** The version you pick at home applies to the arcana you start a run with, not to copies you find or buy during the run. A dual or Pure card you pick up becomes that version for the run, and a dual unlocks both of its elements.

## 2.3.12
- Release packaging: README notes that test mode puts every mod robe in the wardrobe; refreshed store description. No gameplay changes since 2.3.11.

## 2.3.11
- **Robe colours in the wardrobe.** Every mod robe showed as the default red robe on its icon and preview. Each now takes the game's closest robe colour: the element's for the Primordial robes, white for the White Mantle, gold for the Grandmaster's Robe, crimson for the Philosopher's Robe.

## 2.3.10
- **Robes really reach the wardrobe.** Unlocked mod robes (the Primordial robes, the White Mantle, the Grandmaster's Robe, the Philosopher's Robe) were only put up for sale at the Hub's robe merchant, never into the wardrobe. They're now added to the wardrobe directly once unlocked. In test mode (and with Alt+R) they're added for the session only and never written to your save.

## 2.3.9
- **Test mode: every robe unlocked.** With the test hotkeys on (config Debug.Hotkeys), the 8 Primordial robes, the White Mantle, the Grandmaster's Robe and the Philosopher's Robe start unlocked in the wardrobe (nothing saved). Alt+R toggles it.

## 2.3.8
- **The Philosopher's Stone is chosen, not given:** after beating Azoth it's unlocked in the relic chest at home, so you can pick it to start a run with (it's also in the Plaza's shop and in runs). Runs no longer start with it automatically.

## 2.3.7
- **Azoth's rewards:** after beating Azoth, every run starts with the Philosopher's Stone in your inventory (it was only added to the shop and drop pools, so you never saw it). Beating Azoth also unlocks the Philosopher's Robe if you don't have it yet.
- **Pure and Infused enemy attacks** recolour their palette-shaded sprites too: Azoth's (and Pure / Infused stage enemies') arcana partly kept their own element's colours.

## 2.3.6
- **Dark effects recolour properly:** art that is dark overall (a Chaos arcana's black portal) is brightened and lifted off black before recolouring, so a Pure Chaos portal turns pale instead of staying a black hole (and a Fire-infused one turns orange-red). The log now notes how each piece of a recoloured pooled effect is drawn, to catch any that still resist.

## 2.3.5
- **Test keys:** Alt+O puts the final champion just under its next phase threshold (one hit starts that phase; after its last phase it's left at 1 HP), to test every phase safely. Shift+F12's forced Council variants now include Purified, with a card naming the current choice.

## 2.3.4
- **Infused effects:** the game's pooled sprite animations (a Chaos arcana's portals, water bursts and the like) now take an infused or Pure cast's colours too, not just its beams and particles.
- **Infused and Pure stages:** decorations are recoloured onto the stage's colours like the floor (they were only lightly tinted and looked uncoloured). Tile meshes the recolour leaves out are now named in the log, to track down any that still stay uncoloured.

## 2.3.3
- **Fixed: Pure versions counted Ice as a separate element.** Water and Ice now count as one for Pure (either version does), so an elemental arcana needs 5 elements (Fire, Water / Ice, Earth, Wind, Thunder, Chaos, minus its own) and a neutral one 6. Before, a water arcana could never get Pure (it needed an Ice version it could never obtain).
- Tomix's book names the elements an arcana is still missing toward Pure.

## 2.3.2
- **Azoth is an \
- **The Philosopher is Azoth:** named for alchemy's universal solvent ("the first letter and the last"), the philosopher who finished the Great Work before the Council existed. New lines that reach into the lore (the Chaos Trials, the Council, the Museum's empty plinth, Sura and Chaos), and she fights in the alchemist's two motions: **Solve** at half health, **Coagula** (the Stone) at 20%. Her ending: "Lapis Philosophorum".
- **The Chronicle:** a third page on the wizard statue's board (Left / Right) telling the mod's story: the Chaos Trials, solve et coagula, Tomi and Tomix, the Primordial Alchemist, the Archons, and the Great Work's four colours (nigredo, albedo, citrinitas, rubedo), ending with Azoth and the Museum's empty plinth. Each entry is written once you reach its part of the story.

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

## 1.1.12
- **Fixed: Tomix floating outside the room at the merchant.** In shops built against the top wall he appeared up on the wall. He now takes the first spot beside the merchant's arcana row that is open floor reachable from the cards (left, right, below, then a little above), else the most open floor nearby.

## 1.1.11
- **Tomix's book counts what you can fuse:** each element row shows how many arcana you can fuse on that page during a run (yours plus the merchant's shelf), and how many have infused versions at home, instead of the game's collected / total. Tomi's book keeps the game's numbers.

## 1.1.10
- **Fixed: unable to move after closing Tomix's book.** Opening the modifiers menu from inside his (or Tomi's) book paused your wizard, and the pause wasn't released when the book closed. The mod's menus now only pause you while one of them is open outside a spellbook, and always release it.

## 1.1.9
- **Infusion details on cards:** an infused arcana's description (the spellbooks' card view, the equip menu, the merchant's shelf) says what its version does: "Fire-infused: burns · +10% damage", or "Earth / Fire dual: alternates each cast".
- **Un-infuse during a run:** in Tomix's book, U (pad: Skill4, config Infusion.UnfuseButton) on an infused arcana sends it back to its own element for the rest of the run. Free, but the gold and the sacrificed arcana aren't returned; its unlocked versions stay unlocked. Outside runs you still switch versions freely in his book.
- **Run summary on the end screen:** beside the game's own summary, the mod's part of the run: infusions made, versions unlocked for good, a champion defeated, rivals beaten and league points, elites / special mini-bosses / trials beaten, and the bounty.
- **Glossary at the wizard statue:** the League board has a second page (Left / Right, stick or D-pad) explaining every system the mod adds, scrolled with Up / Down.

## 1.1.8
- **Tomix's journal is gone** (J / pad Interact in his book). His book itself shows each arcana's versions as you browse it.

## 1.1.7
- **Infusion guidance polish:**
  - The first few runs, a card says when Tomix is at the arcana merchant and what he does.
  - The first two times you open his book in a run (and the first time at home) he explains how it works instead of telling a joke.
  - His label says what Interact does (infuse your arcana in runs, choose versions at home).
  - While choosing the sacrifice, the bar previews what pressing I on the card under the cursor would do (what element the kept arcana becomes), or why it can't (same element, your equipped basic or dash).
  - Clearer messages for every refusal, including how much gold you have against the cost.
  - An empty book at home explains how to get your first infused arcana.

## 1.1.6
- **Fixed: Tomix missing from the Hub.** He waited 10 seconds for Tomi, but Tomi only beams in when you walk near his spot or buy an arcana. Tomix now takes his own planter a few seconds after you arrive, in the same beam of light Tomi arrives in, and the tree there breaks as before.

## 1.1.5
- **Infusion accents:** an infused arcana's cast and its hits now also play a small effect of its new element from the game's own effects (a flame burst for Fire, a splash for Water, an icicle break for Ice, sparks for Thunder, a gust for Wind, a crater for Earth, a Chaos burst for Chaos), on top of the recolour. Radiant and Prism use the mod's own element burst.

## 1.1.4
- **Infused effects take their element:** effects an arcana draws apart from its attack (a fire dash's flames, hit sparks, lightning lines, many of WoL Arcanos' effects) now recolour when they appear at an infused cast, so a Water-infused fire dash throws water-coloured flames instead of orange ones.
- **Bright arcana recolour properly:** art that is bright overall (lightning's near-white bolts) is brought into the middle of the new element's colours instead of its pale end, so a Fire-infused Shock Assault reads orange, not white-yellow (icon, card and effects).
- **Infusing is easier to follow:** Tomix's book walks you through it in three steps (keep, sacrifice, confirm), says where to find each arcana (all six equipped ones on the loadout page, everything you hold and the merchant's shelf in the element pages) and shows what's under the cursor.
- **Fixed: stuck in a spellbook.** If the book hit an error (reported after infusing into a dash), Cancel never got through and you couldn't leave. Cancel / Esc now always closes it, and the error is written to the log for a proper fix.
- **Chaos Cyclops now look the part:** the Giant Cyclops, regular Cyclops and Coffin Knights on Chaos stages are recoloured onto the Chaos colours by the recolour engine (their sheets have no real Chaos row, so they only looked faintly purple), and the Cyclops beam turns Chaos too.
- **Fixed:** opening one of your equipped arcana in Tomix's book with no infused arcana yet crashed the book (an empty card view).
- **Chaos, Radiant and Prism stages** no longer wash the merchants, Tomi, their wares or the lights you and other characters carry in the stage's colour; only the stage itself is recoloured.
- **Menus on a controller:** while Nocturne's shuffle menu, the modifiers menu or the League board is open your wizard stays put. Nocturne's menu (and the modifiers menu outside a spellbook) moves with the stick / D-pad and deals or changes with Confirm.

## 1.1.3
- **Tomix arrives in the Hub like Tomi did:** the planter tree where he lands breaks and Tomi's beam of light comes down on him. He sits a little further left, centred on his planter.
- **Fixed: Water infusions froze nothing.** They applied slow, the game's wind status; they now freeze, as water arcana and Prism's water do. The Primordial Water robe boosts freezing too.
- **Infused lightning takes its new colour:** Shock Assault's bolt between strikes and other lightning lines drawn apart from the attack. Lightning art recoloured into another element no longer stays pale yellow, so the card and icon change colour clearly too.
- **Fixed:** switching a version on the signature page of Tomix's book drew the normal page's cards over it (a Stone Fist you couldn't select). Basics with infused versions stay in his book and switch on the normal page.
- No more HarmonyX warnings in the log each time a giant spawns.

## 1.1.2
- **Tomix, the Mixing Tome:** Tomi's scorch-marked cousin now does all the infusing; his pages shimmer through every element in turn. He floats across from Tomi in the Hub and your house (on the matching planter) (choose each arcana's version in his book) and comes to the arcana merchant during runs (infuse there). His journal (J, or pad Interact, with his book open) lists your infused versions and dual pairs page by page, per element. His book at home lists only arcana you've unlocked infused versions of, and reads as his ("Infusions", and per element how many arcana you've infused); Tomi's own book is back to the game's.
- **Versions at home** are switched only on Tomix's arcana pages ([I] / pad arcana buttons), not from your loadout slots; pick one, then equip it to try it in the Hub.
- **Conversations:** champions stay in place and you're paused while they talk; Confirm / Interact (pad) or Space / Enter / E / F finishes the line, then moves on. Lines still advance by themselves.
- **Fixed:** the Primordial Alchemist's true form could start during its intro (cycling colours and attacking while it talked); it now waits for the fight and its second phase. The true-form card lists the elements instead of blank squares.
- The infusion journal moved from the League board to Tomix.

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
