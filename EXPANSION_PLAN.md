# Expansion plan: custom stages, necromancy, custom Council

*Written after 2.4.58; reworked after 2.4.68 around stage swaps (section 0). Sizes: S (a session), M (a few), L (many), XL (a release of its own). ✅ marks what's built.*

The goal: grow the mod from recolours and variants into real content: stages with their own tilesets and enemies, a second arcana school (necromancy) as big as Alchemy, and later custom art for the elemental stage variants and the Council.

---

## 0. The direction: stage swaps (decided after 2.4.68)

**The user's choice:** rather than separate custom stages, any regular stage can be **swapped** for a themed version of itself, the way Chaos stages already work. Three official swaps, each a whole package:

| Swap | Theme | Status |
|---|---|---|
| **Chaos** | Sura's corruption | Built as a recolour variant. Gets its own derived enemies and Council art (below). |
| **Ossuary** | necromancy (the Nigredo) | *Not a swap of each stage:* one stage of a run is replaced by the Ossuary, a stage of its own, at `OssuaryChance` per run (the user's call, 2.4.71). Its crypt tileset is drawn (2.4.71); enemies, giant and boss next (section 4). |
| **Athanor** | alchemy (the Great Work) | *A stage of its own, like the Ossuary:* once a run (`AthanorChance`), one of its **Fire, Frost, Wind or Thunder** stages is replaced (the user's call, 2.4.81). Tileset, curse and plumbing built (2.4.81); enemies, giant and boss next (section 3). |

**v2.4.86: Chaos is a stage of its own too** (the user's "Chaos its own actual stage, not just a palette swap").
- It's a tier in the pick (`ChaosWeight`), played on the Lightning stage's scene, and never comes with Lightning in the same run.
- **Its tileset (`ChaosArt`):** obsidian slabs with rifts of violet light and Sura's chaos star inlaid; coping lit from below; crystals jutting from the wall tops; fissured void walls with eyes of light; light seeping at the wall's foot; void drops with stars.
- **Its cast (`ChaosCastArt.cs`):** the Void Knight, Chaos Magus (three rose eyes), Rift Archer, Rift Stalker (a starfield cloak), Chaos Cultist (a crystal crown, a void tome) and Void Ghoul. Their shared marks: starry void cloth, violet crystal, rose eyes, rifts of light, and a glitch in their lower rows.
- **Its Council** is the host's member Corrupted (the existing Corrupted Council), in a room drawn with the Chaos tiles.
- **Random Chaos stages are gone:** a random variant stage is now Radiant / Prism / Infused / Pure only.
- **2.4.87, its giant and its boss:**
  - **The Void Colossus** (`VoidColossusArt`, Super Knight): an obsidian titan split down its chest by a rift of light, one great rose eye, crystal horns and greatblade, a starry torn tabard.
  - **The Herald of Sura** (`HeraldArt` on the Summoner ×2.1, `ChaosHerald.cs`, CouncilSpecial.Herald for a Chaos tier, Alt+E): a crystal crown with floating shards, a great rose eye and more eyes in its face, nebula robes, a gold collar, crystal claws, a portal where its book was. Its own AI is stilled. Its bullet-hell kit:
    - Spiral: 3 arms, 4 in phase 2;
    - Rings, each turned half a step from the last;
    - Portals round you firing fans at you;
    - Lances: a marked line, then a stream of orbs.

    Between cycles it blinks through portals and kneels, spent, for 3.2s (2.4s in phase 2), taking ×1.3 damage, then rises with a ring of orbs. Phase 2 at 50% overlaps the patterns.
  - Its face is on the loading board for a Chaos tier.
- **Next:** element-based sprites for the shifted Council members.

**v2.4.85, the user's call: Necromancy and Alchemy are tiers of their own.**
- A run draws its three tiers from seven: Earth, Fire, Frost, Wind, Thunder, Necromancy, Alchemy (weights: `NecromancyWeight`, `AlchemyWeight`, 1 = as likely as an element). `RunTiers` does this on `GameController.set_NextLevelName`.
- **One host scene each, so one atlas to draw:** Necromancy plays on the Earth scene and never comes with Earth; Alchemy plays on the Frost scene and never comes with Frost.
- **Next (the user's plan):** Chaos as its own real stage (drawn, not a palette swap), and custom element-based sprites for the shifted Council members.

**v2.4.84 (superseded by 2.4.85): the Ossuary and the Athanor each replace a whole element.**
- The Ossuary takes the run's Earth tier (`OssuaryChance`); the Athanor takes one of its Fire, Frost, Wind or Thunder tiers (`AthanorChance`).
- That tier's two stages are the swap's.
- Its Council fight is the swap's boss (the Bone Wyrm Magus / the Philosopher's Golem), in an arena drawn as the stage.
- On the loading board, its squares carry the school's icon and its Council portrait is the boss's face.
- Both roll now (`Rolls` true).

**What every swap brings:**
- **Its look:** the tiles and decorations on the swap's ramp (later a repainted tileset, F2), its lights, its title ("Ossuary Forest"), and its own board square.
- **Its enemies:** every regular enemy replaced by a version drawn by us, frame-mapped on the original's animation (F3; the Ossuary is the first), carrying the swap's own spells (its school's enemy ports, F5).
- **Its giants:** a swap-specific colossus.
- **Its rival:** the swap's own (Ossuary: the Necromancer; Athanor: the Alchemist rival; Chaos: a Chaos rival).
- **Its Council:** when a tier has a swapped stage, that tier's Council member appears **shifted**: custom, element-specific sprites per member and per swap (for example a Ossuary Flame Empress, a Gilded Frost Queen, a Corrupted Earth Lord), with lines and one new attack (section 5).
- **Its rewards:** the school's arcana and relics weighted up.

**The other variants:**
- **Radiant and Prism** (WoL Arcanos' elements) **retire from the stage roll.** They stay as Arcanos compatibility only (its arcana in pools, infusions, its book pages). *Open:* whether Radiance comes back later as the mod's own swap, drawn by us, with Arcanos only patched for compatibility.
- **Infused and Pure** (late-game, after the elements are unbound / the Work is complete) stay as they are.

**How it's built:** each swap is a `StageVariant` in the existing framework (`Variants`, `ChaosStages`), which already plans the slot from the run seed, recolours, titles, marks the board, arms enemies, swaps giants and adds rewards. A swap adds its own file (`NecroStage.cs` is the template) for its enemies, giants, rival and extras.

---

## 1. Foundations (build these first)

The plan stands on five pieces of tech. Each should be prototyped on its own before any content goes on top.

| # | Piece | What it does | Builds on | Size | Risk |
|---|---|---|---|---|---|
| F1 | **Stage takeover** | A regular stage slot becomes a custom stage: its own title, board square, tileset, props, lights, ambient particles, enemy roster and music. | The variant-stage plan (`ChaosStages`), which already plans a slot, titles it, marks the board and arms enemies. | M | Low |
| F2 | **Repainted tilesets** | A new tileset drawn over a host tileset's atlas, tile by tile, in the same layout, and swapped into the stage's material at runtime. Nothing shipped: generated in code. | The Chaos-stage atlas recolour (it already clones the material and rewrites the texture). | L | Medium |
| F3 | **FrameSkin** (frame-mapped sprite replacement) | A component that swaps each animation frame for our own version of it in LateUpdate (the same trick `RecolorSprites` uses for attacks). The game keeps running the enemy's animator, hitboxes and AI; only the pixels change. | RecolorEngine twins, the palette shader. | M | Medium |
| F4 | **Revenants** (enemies raised as allies) | A dead enemy's prefab respawned on your side for a few seconds, drawn as a ghost. | The team-match ally (it flips an enemy to `GameController.allies`, fixes hurtbox names and layers, clears `onlyTargetPlayers`). | M | High (each enemy's AI has to accept new targets) |
| F5 | **Hostile school arcana** | Enemies casting Alchemy or necromancy arcana with enemy-owned hits. | `AlchemyPorts` (the Alchemist rival's kit), `EnemyArcana.MakeEnemyAttack`. | S–M | Low |

### F2 in detail: how a repainted tileset gets made
1. **Offline dump:** extend the bundle scanner (`texdump.py`, the 2.4.57 tool) to export each host tileset atlas and its sprite rects.
2. **Tile classes:** each tile is sorted automatically into floor, wall top, wall face, pit edge, trim or decoration. This uses its position in the atlas and its pixels (alpha shape, brightness, how much of it is edge).
3. **Repaint:** each class is redrawn procedurally in the new stage's materials, keeping the original's alpha and edge structure so it still lines up with its neighbours and the game's collision:
   - **Alchemy:** checkered marble, brass trim, inlaid circles.
   - **Necromancy:** cracked flagstones, bone mosaics, wax drips.
4. **Preview tool:** `tileset_preview.ps1` renders the repainted atlas next to the original, like the icon and transmute previews.
5. **Runtime:** generate it once, cache it, and swap `mainTexture` on the stage's mesh materials. This is the path the Chaos recolour takes now, with a repaint in place of the hue shift.

### F3 in detail: derived enemies without drawing every frame by hand
Enemy sheets are palette-indexed (the `_Palette` shader), so a derived version can come from four layers of work, from cheapest to most expensive:
- **New palette rows** (cheap): a new colour scheme, shading kept. This is what `PaletteTwin` already does.
- **Overlays:** accessories drawn on each frame (hoods, goggles, skull masks, brass pauldrons, a lantern). They're placed by anchor points found per frame: the top of the head, the facing side and the hands, found by scanning the frame's pixels.
- **Silhouette edits:** grow or trim shapes (a tattered hem, a horned helm, a longer cloak).
- **Hand-drawn replacements:** only for key frames (attack poses) where the derivation falls short.

Every derived frame is cached per sprite name. The same tool covers the custom Council versions later (section 5).

---

## 2. Necromancy: the Nigredo school (XL)

**Theme:** Nigredo, the blackening. In alchemy, decay comes before every rebirth, so necromancy is the dark first stage of the Great Work. It sits beside Alchemy as its own book page.

### Core mechanic: Doom
Necromancy's hits leave **Doom** on enemies. This mirrors Alchemy's Aurification, so the two schools play the same way but feel opposite.

| Stacks | State | Effect |
|---|---|---|
| 1–2 | Marked | A faint violet smoke on the enemy. |
| 3+ | **Doomed** | A skull mark over its head. If it dies while Doomed, it resolves (below). |

When a Doomed enemy dies, it resolves one of two ways:
- **Corpse Burst:** a necrotic explosion. It damages enemies around it and gives each a Doom stack, so packs can chain.
- **Rise:** it stands back up as a **Revenant**, a ghostly copy of itself fighting for you for a few seconds (like the Revenant's summons in Nightreign), then it bursts.

Each arcana says which one it favours, and some let the player choose (the signature flips it). Doom fades after 5s without a necromancy hit.

**Souls:** some arcana leave a soul wisp when a Doomed enemy dies. The wisp flies to you, and a few arcana spend souls.

### Unlock and gating (mirrors Alchemy)
- **The Necromancer:** a rival-style boss, built like the Alchemist rival: a robed wizard who raises the dead it kills.
- **Where it appears:** in the custom necromancy stage, or as a rare rival portal before that stage exists.
- **What beating it does:** opens the **Nigredo** page in Tomi's and Tomix's books. Until then, every necromancy arcana and relic stays hidden, as Alchemy does before the Alchemist falls.
- **Each arcana** then unlocks by its own counter (Doomed kills, Revenants raised, Corpse Bursts...).

### The 28 arcana (matching Alchemy's 28)
Each one says how it resolves Doom (Burst / Rise / either) and which existing tech it reuses.

**Basics (2)**
1. **Reaper's Scythe:** a three-swing scythe combo, using the game's slash smear tinted violet-black. The third swing gives 2 Doom. *Sig:* a full spinning reap. Reuses GildedFx.Slash.
2. **Bone Darts:** a fan of bone shards. Each gives 1 Doom, and darts sticking in an enemy burst on its death. *Sig:* five darts, piercing.

**Dashes (2)**
3. **Wraith Step:** you pass through enemies as a wraith, Dooming each. Your after-image stays behind and bursts. Reuses Ghost.
4. **Grave Leap:** you sink into the floor and burst out at the destination. Bone hands erupt round the landing and grab nearby enemies. Reuses the Aurum Fist hands, redrawn in bone.

**Raising the dead (Rise)**
5. **Raise Dead:** the last three corpses near you rise as Revenants for 8s.
6. **Mortis Mark:** marks one enemy. When it dies, everything near it is Doomed and it rises as an elite Revenant.
7. **Revenant Pact:** spend 10% of your health. Your Revenants hit harder and last 50% longer.
8. **Danse Macabre:** your Revenants whirl round you, then each detonates in a Corpse Burst.
9. **Ectoplasm Pool:** a pool that slows enemies. Anything that dies in it always rises.

**Bursting the dead (Burst)**
10. **Corpse Bloom:** every corpse in range bursts in sequence, a chain of necrotic blooms.
11. **Death's Toll:** a great bell rings once. Every Doomed enemy on screen takes damage per stack and resolves at once.
12. **Spirit Chain:** links up to four enemies. When one dies, the others take its Corpse Burst.
13. **Plague Censer:** a swinging censer leaves a trail of plague cloud: poison and Doom over time.
14. **Carrion Swarm:** a swarm of bats or crows picks at a target, giving Doom each second, then scatters into the next.

**Agents (like Gemini and Homunculi)**
15. **Skeleton Legion:** three skeleton warriors fight beside you. The game already has a skeleton ally (Summon Skeleton Minion), so this recolours and arms it.
16. **Lich Lantern:** a floating lantern-bearer ghost that fires soul bolts (necromancy's Gemini).
17. **Bone Hound:** a skeletal hound that pounces on Doomed enemies and drags them back to you.

**Control**
18. **Grave Hands:** bone hands erupt and hold every enemy in a zone; a held enemy is Doomed over time. Reuses the hand tech.
19. **Bone Prison:** a ribcage snaps shut round one enemy (Golden Cage's counterpart).
20. **Banshee Wail:** a cone scream. Enemies flee in fear and gain Doom.
21. **Ossuary:** a wall of stacked bones that blocks shots. When it breaks, the bones fly outward.

**Drain and souls**
22. **Wight's Grasp:** a tether that drains health from an enemy into you.
23. **Necrotic Orb:** a slow orb that withers what it passes. Kills inside it heal you a little.
24. **Soul Harvest:** a wide sickle sweep. Doomed kills it causes give 2 souls each, and your next arcana is empowered per soul.
25. **Soul Storm:** collected souls orbit you (Gold Leaf Storm's counterpart) and dart at enemies.

**Big hitters**
26. **Exhume:** a giant skeletal hand tears out of the ground and slams down (the giant fist's counterpart). *Sig:* a whole skull.
27. **Bone Lance:** a line of bone spikes erupts from the floor toward the target. Reuses AlchemyArt.Spike.

**The bridge between the schools**
28. **Nigredo:** blackens everything in a circle. A gilded or gold enemy that's blackened rots: its gold turns to Doom at double the stacks, and it bursts with a gold-and-black Corpse Burst. It's the one arcana built to combine both schools.

### Necromancy relics (4)
| Relic | Effect |
|---|---|
| **Grave Dust** | Doomed at 2 stacks instead of 3. |
| **Black Candle** | Revenants last 50% longer. |
| **Bone Charm** | Corpse Bursts are 30% wider. |
| **Soul Jar** | Each soul collected heals 1% of your max health. |

### Look and art
- **Palette:**
  - **Doom:** bone white, ash grey and violet-black.
  - **Ectoplasm:** a sickly green.
- **Effects:** Doom smoke and skull marks get new AlchemyArt designs. Corpse Bursts use the game's explosion recoloured, plus a ring of the game's hit sparks in green and violet.
- **Revenants:** the enemy's own sprite through a translucent ghost palette (PaletteTwin onto a new "Wraith" ramp), with after-images and a floating bob.
- **New pixel art:** bone hands, the scythe, the bell, the lantern ghost, the ribcage, the giant skeletal hand and the skull. All drawn in TransmuteArt with previews, like the gilded wave.

---

## 3. The Alchemy swap: *the Athanor* (XL)

**The user's direction (after 2.4.80):** "the alchemical stage now, same treatment, custom enemy designs".
- **The slot:** it swaps out a Fire, Thunder, Wind or Water (Frost) stage, "with applicable props and tileset alteration".
- **The enemies:** "they turn you silver, slowing you a bit, then freeze as gold, and the next hit deals increased damage".
- **The boss:** "start with the golem enemy look, and make it an area-denial focused fight".

**Built (2.4.81, `AthanorStage.cs`, `AthanorArt.cs`):**
- **The slot:** `StageVariant.Athanor`. `AthanorStage.IsAthanor(tier, stage)` picks a tier whose scene (`GameController.levelNameList[tier]`) is Fire, Ice, Air or Lightning, and one of its stages, from the seed. `Rolls` is false until the enemies are drawn; Alt+J turns the current stage into it.
- **The tileset (`AthanorArt`, on the Ossuary's method; preview: `tools/ossuary_preview.ps1 -Art AthanorArt.cs -Atlas … -Classes …`):**
  - floors: checkered marble on a brass grid, with transmutation-circle inlays;
  - caps: dark marble coping with a riveted brass edge;
  - wall tops: brick with flanged brass pipes and valve wheels;
  - wall faces: dark marble panels with brass pipes and amber alembic portholes;
  - wall bases: brass kick plates with vents and gauges;
  - cliffs and pits: brick foundations with copper pipes;
  - platforms: brass-rimmed.

  Props take the gold ramp ("Athanor") until drawn.
- **The curse (`AthanorCurse`):**
  - A landed hit from anything with the Athanor's mark silvers you for 5s (×0.82 speed).
  - Hit again while silvered and you turn to gold: the game's freeze for 1.4s, its overlay gold and the ice sounds quiet. The next hit within 4s lands ×1.5 and shatters it.
  - After a gilding there are 7s of immunity to gold (silver still lands).
- **Placeholders:** enemies on the gold ramp, with one alchemy port each (Knight / Lancer / Coffin Decompose, Mage / Summoner Distillation, Archer / Rogue / Cyclops Projection). Giants get Transmute and Decompose. The rival portal holds the Alchemist rival.

**The cast, drawn (2.4.82, `AthanorCastArt.cs`, the user's "the same ones you did for the Ossuary"):**
- **Alembic Knight** (Knight): cream enamel and brass, a glass visor full of glowing amber with bubbles, riveted brass pauldrons and gauntlets, a crimson tabard with a gold circle, a gilded blade.
- **Adept** (Mage): an azure hood rimmed in gold, brass goggles with amber lenses, brass shoulder plates, a cream panel embroidered with a gold circle, a gold hem, glass vials on its belt, golden magic.
- **Quicksilver Archer** (Archer): a hood and mantle like poured mercury, with a sheen and droplets running off; silver eyes, a teal tunic, a brass bow with a quicksilver string.
- **Gilded Thief** (Rogue): a wine cloak with a gold hem, a polished gold mask with black eye slits, coins on its straps, gilded daggers, a ruby.
- **Homunculus Breeder** (Summoner): a copper distilling hood with a green glass bulb, amber goggles, a stained apron, a brass-bound journal, and a round flask of green fluid with a pink homunculus inside.
- **Leaden Ghoul** (Ghoul): lead-grey flesh, gold crusting through in patches and on every highlight, molten amber eyes.

Lancers, Coffin Knights and the large ghoul stay on the ramp. Giants on the drawn sheets wear these with a gold outline until the Athanor's own giant is drawn.

**The giant and the boss (2.4.83):**
- **The Athanor Colossus** (`AthanorColossusArt`, on the Super Knight's Knight sheet), a walking furnace in gilded plate:
  - a grate for a visor, fire behind the bars;
  - a furnace door on its chest with a round window of fire;
  - brass chimney horns and riveted brass pauldrons;
  - a soot-black apron, fire through cracks in its iron legs;
  - an iron slab of a blade with a red-hot edge, and an orange outline.
- **The Philosopher's Golem** (`AthanorGolem.cs`, CouncilSpecial.Golem, picked when `GolemFight.TierHasAthanor(tier)`; Alt+Q tests it). Its body is the game's giant golem (SuperMovingStatue) ×1.35, with HP 2800 + 550 × tier and the Athanor's mark (its every hit transmutes). The area-denial kit:
  - molten gold: globs leaving 9s pools that burn and gild;
  - a checker grid of transmutation circles round you, erupting half then half;
  - salt lanes: lines of salt crystals that stand 3s;
  - phase 2 (50%): a flood, rings of molten-gold pools round the room's edge closing in (8.5 → 6) every 14s, and everything faster.

  Its look for now is the golem on the marble-and-gold "Philosopher" ramp with a throbbing gold outline. **To draw it properly:** Alt+D now also dumps the golem's prefabs (and Lancer, Coffin, GhoulLarge, Cyclops, blobs) into `hb_dump/Prefabs`, from any scene.

**2.4.84:**
- **The golem drawn:** `PhilosopherGolemArt` on the SuperGolem sheet (full colour, worn by TrueSkin): white marble mended with gold kintsugi, white-gold runes, brass face plate, gold-tipped spikes, and a cooled grey version for its stone phase.
- **The fight in sequences:** molten gold, the grid, salt lanes (plus the flood in phase 2), then a **stone phase** of 4.5s (3.2s in phase 2): it stands frozen and grey, can't attack, and takes ×1.35 damage, the window to combo it. It flares gold as it wakes.
- **Its slams rain molten gold** from above round you: 8 drops, 12 in phase 2, each marked first, each leaving a small pool.

**Still to do:** props.

**Earlier plan for the boss:** a golem (the MovingStatue's look, drawn bigger) in an area-denial fight, as the tier's Council special (as the Bone Wyrm is the Ossuary's). Then props, and `Rolls` on.

**Older notes:** any regular stage can be swapped for its Athanor version (section 0), probably once the Primordial Alchemist has fallen.

**Host:** whatever stage it swaps; its rooms are kept and repainted.

**Tileset (F2):**
- **Floor and walls:** polished checkered marble floors with inlaid transmutation circles, and brass-trimmed walls with pipes.
- **Props:** glass alembics and athanor furnaces replace the host's.
- **Lights and particles:** warm amber light, steam and floating gold motes.

### Enemies (derived, F3), each with alchemy attacks (F5)

| Base enemy | Alchemy version | Look | Attack |
|---|---|---|---|
| Knight | **Alembic Knight** | Brass pauldrons, glass visor | Its shield bash gilds |
| Archer | **Quicksilver Archer** | Silver hood, mercury quiver | Arrows split into quicksilver droplets |
| Mage | **Adept** | Robes with circle embroidery | Casts Chrysopoeia, Tria Prima |
| Summoner | **Homunculus Breeder** | A flask on its back | Summons tiny homunculi |
| Rogue | **Gilded Thief** | A gold mask | Steals gold and leaves golden caltrops |
| Lancer | **Retort Lancer** | A glass-tipped lance | A lance thrust that bursts into salt |
| Blob | **Mercury Slime** | Silver | Splits into droplets |

- **Giants:**
  - **Philosopher's Golem:** a Super Knight in marble and brass, with an Aurum Fist slam.
  - **Gold Colossus:** a Super Lancer.
- **New enemies:**
  - **Living Flask:** a hopping glass vessel that bursts into a pool.
  - **Gold Sentinel:** a statue that wakes when you pass it.
- **Mini-boss:** the Homunculus (it already exists in the mod, so it becomes the stage's own).
- **Rewards:** Alchemy arcana and gilded relics weighted up, and gold ×1.3.

---

## 4. The necromancy swap: *the Ossuary* (XL), the first stage drawn by us

**The user's direction (after 2.4.69):** the mod starts moving into custom sprites built in code. The Ossuary is the first full try: its own tileset, props and enemies drawn by us, not recolours or palette swaps.

**The model (the user's call, 2.4.71):** not an Ossuary version of every stage. **One** regular stage of a run is replaced by the Ossuary at `StageVariants.OssuaryChance` (0.35 per run). The slot (tier 0–2, stage) comes from the run seed (`ChaosRun.IsOssuary`), so the board and the stage agree. It's a stage of its own: the title "The Ossuary", the same crypt whichever stage it takes over, its own enemies, giant and boss.

**What exists (2.4.69–2.4.71):**
- **The crypt tileset (2.4.71):** `OssuaryArt` paints every tile cell by its class: flagstone floors with bone inlays, cracks and grave dirt, and shadow under the walls; coping caps with skull reliefs; skull niches; an ossuary face of femurs and skulls; a base with candles and wax; earth-and-bone cliffs fading into the pit; platforms with crumbled rims. Each tile keeps the original's alpha. Preview it with `tools/ossuary_preview.ps1` on an Alt+D dump. The props and decorations still take the ramp.
- **The swap's plumbing:** `StageVariant.Necro` (`NecroStage.cs`) with its title, board square, lights, the Necromancer as its rival, hostile ghosts of the dead, and Revenant Colossi.
- **A placeholder look:** the tiles mapped onto a ramp, and enemies palette-repainted by GhostSkin styles.
- **Test only:** `NecroStage.Rolls` is false, so it never rolls on its own. Alt+G turns the current stage into it.
- **The dump tool (Alt+D):** writes the stage's tile atlases, with every cell labelled by class, and every enemy's frame sheet, palette and frame list to `BepInEx/hb_dump/<scene>/`. That's the reference everything below is drawn against.

**The custom art, in order:**
1. **Reference data:** the user runs Alt+D on each of the five stages (Fire, Ice, Earth, Air, Lightning) with enemies on screen.
2. ✅ **The tileset (F2):** a crypt tileset drawn per tile class at the game's cell size, in code (`OssuaryArt`, a `#region pure` with a preview tool). It's swapped into the stage's tile material at runtime, replacing the ramp placeholder.
   - floors: cracked flagstones, bone-mosaic inlays, grave dirt;
   - wall faces: an ossuary wall of stacked skulls and long bones in niches;
   - wall tops: carved stone with candle stubs;
   - pits: an abyss edge with roots and dangling bones;
   - platforms: worn stone slabs.

   Each tile keeps the original's alpha and edge shape, so it lines up with its neighbours and the collision.
3. **Props:** sarcophagi, candle clusters in wax pools, bone piles, iron gates, skull braziers. They're placed on the host's decoration spots in place of its own decorations.
4. **Enemies, drawn by us:** full sprite sets, frame-mapped onto a host enemy's animation. Each one has the same frame names, sizes and pivots, so the game's AI, hitboxes and timings still work, but every pixel is ours.
   - ✅ **Pilot: the Grave Knight** (2.4.72, `GraveKnightArt.cs`): drawn on the Knight's own pose data, every frame.
     - **The method:** the sheet is palette-indexed, and the Alt+D dump showed which colour slot is which body part (horns, visor rim, hilt, blade, plate, pauldrons, belt, trim, tabard, greaves, hands). Each part is redrawn in its own material with new details: a skull where the visor was, rust patches, cracked bone pauldrons, a tabard torn and holed, a notched sword.
     - **The result:** the animator, hitboxes and hit-flash shader all still work.
     - **Tools:** `DrawnSkin` swaps the frames in. Preview with `tools/drawn_preview.ps1 -Art GraveKnightArt.cs -Sheet Knight_Knight -Dump <dump folder>`. Every other enemy follows the same recipe: map its slots from its dump, write its design.
   - ✅ **The Bone Mage** (2.4.73, `BoneMageArt.cs`), a lich on the Mage's frames (the game's Mage is already a hooded skeleton): a violet hood with bone trim and a bone crown, a skull showing in the hood's dark with green-burning eyes, bone shoulder spikes, tattered violet robes with glowing runes, a skull buckle, bandaged feet, green ectoplasm magic.
   - ✅ **The Wraith Archer** (2.4.74, `WraithArcherArt.cs`): a lilac-hooded wraith with a void face and green pinpoint eyes, a spectral rim, a pale torn shroud, legs dissolving into wisps (it floats, see-through below), a bone bow with a glowing green string. Its arrows are still the game's.
   - ✅ **The Shade** (Rogue), **Gravecaller** (Summoner) and **Plague Ghoul** (Ghoul) (2.4.75, `OssuaryCastArt.cs`):
     - **the Shade:** a living shadow with a violet rim-light, green slit eyes, obsidian daggers, smoke curling off it, its legs thinning to smoke;
     - **the Gravecaller:** a grave-priest with a bone-and-iron mitre and a green soul-gem, funeral robes, a stained torn skirt, and a grimoire glowing with glyphs;
     - **the Plague Ghoul:** rotting green flesh, a bare ribcage, yellow-green eyes, pustules, dripping ooze.

     Lancers and Coffin Knights still use the placeholder.
5. ✅ **The giant:** the **Bone Colossus** (2.4.76, `BoneColossusArt.cs`), on the Super Knight (which uses the Knight's sheet, scaled up): a skull in the visor's place under long bone horns, the plate broken open on a ribcage with soul-fire inside, skull pauldrons with burning sockets, a bone cleaver with green runes, bone legs and hands with glowing cracks, a deeply torn shroud, and a green outline. Other giants on the drawn sheets (Mage, Archer, Rogue, Summoner) take those designs.
6. **New enemies with their own animations:** the **Banshee** (floats, wails in a cone) and the **Bone Hound** (fast and low), on a host's AI.
7. ✅ **The boss: the Bone Wyrm Magus, redrawn on Freiya (2.4.79; the user's direction after 2.4.77).**
   - **2.4.79, done:** `WyrmLichArt.Repaint` redraws every IceBoss frame (preview: `tools/drawn_true_preview.ps1 -Art WyrmLichArt.cs -Sheet IceBoss_IceBoss -Dump <hb_dump\Bosses>`); `TrueSkin` wears it at runtime; `BoneWyrmFight.Run` spawns the IceBoss prefab as host, with `VariantMark` Necro on her attacks and `BoneWyrmKit` on top. The 96px drawing and rival host are retired (`NecroArt.Wyrm` is unused).
   - **2.4.80, the user's notes on 2.4.79** ("distinct enough from her"; "only necro, and not laugh like her"):
     - Her ice crown is erased and replaced by a bone brow with two ridged dragon horns sweeping out and back. The wings are slimmer.
     - Her own attacks are refused; the Wyrm's kit casts necromancy only, using her casting poses.
     - Her laugh is silenced, and her laughing frames show her standing frame.
   - **The target:** "think about how Freiya looks, but an anthro bone-dragon lich". A tall, elegant, upright Council figure: Freiya's silhouette and poise, with a dragon's skull for a head, bone for skin and hands, a lich's robe in place of her gown, and bone wings folded behind like a mantle. Not a winged monster.
   - **The method:** draw it on Freiya's own frames (the IceBoss sheet, dumped from its prefab by Alt+D into `hb_dump/Bosses`), part by part like the Ossuary's enemies. The host becomes the IceBoss itself, spawned as Ouroboros spawns Members: her AI and moveset, her attacks recoloured to green grave-fire, plus the Wyrm's own (bone dragons, legions).
   - **Its 2.4.77 notes:** (2.4.77, `BoneWyrm.cs`, its sprite `NecroArt.Wyrm`). It's a Council special: on a tier whose stage was the Ossuary it takes the Master's place in its room. Test with Alt+W.
   - **Its body:** a drawing of our own, 96px, with 11 frames: hover with wing beats, cast with the staff raised and jaws on green fire, hurt, and death into a heap of bones. It hovers over a ground shadow, faces you and flashes when hit, while its rival-wizard host (AI, health, hitbox, intro, bar) stays hidden.
   - **Its kit:** the Necromancer's spells, plus grave-fire (five telegraphed bursts racing at you), skeletal bone dragons weaving at you, and legions of Grave Knights and Bone Mages from green portals (four at most).
   - **Phase 2 at half health:** it rises higher, and everything comes faster: two dragons, bigger legions.
   - **Its reward:** a necromancy arcana, besides the room's chest.
8. **Then `Rolls` turns on,** and the GhostSkin placeholders retire for the stage (GhostSkin stays for your Revenants).
   - **The user's plan (after 2.4.74):** once the boss is done, the Ossuary sometimes **fully replaces the Earth stage** (the Earth tier's stage slot becomes the Ossuary), rather than any stage. When building the switch, roll it on Earth stages (`Level.element` Earth / the Earth tileset) instead of any slot.

### Revenants as a stage enemy 💬
*The user's idea (2.4.60).* Raise Dead's giant Revenant (a Super Knight raised in a spectral helm) is the first step. On the Ossuary stage, hostile Revenants (ghost copies of the stage's enemies, and Revenant giants) are a common enemy type (✅ 2.4.69). *2.4.62 update:* the look is now `GhostSkin` (NecroGhost.cs), a frame-by-frame repaint that works on any palette enemy on its own: add it to a hostile spawn for a stage ghost, with `Giant = true` for horns. See NECROMANCY.md sections 3 and 5.

### The Ossuary stage's Council-style boss: the Bone Wyrm Magus 💬
*The user's idea (after 2.4.59). Build it in phase 3b (Ossuary v2).*

**What it is:** a skeletal dragon mage, the Ossuary swap's Council-style boss.

**Look:**
- A robed mage body with a dragon's skull for a head and wings of bare bone.
- **It hovers** above the ground instead of walking: a floating bob, a floor shadow, the robe's hem trailing.
- Green necrotic fire throughout, against bone and violet-black.
- **Art:** drawn as a full custom sprite set (FrameSkin, F3) on a Council boss's skeleton and timing, the same way the custom Council versions are planned.

**Kit (summon-focused):**
- **Summons:**
  - **Skeleton enemies:** the game's Skeleton Mages, plus the Ossuary stage's derived types (Grave Knight, Bone Mage, Wraith, Bone Hound...).
  - **Skeletal dragons:** its own bone-dragon minions, built from the Two Dragons' segmented serpent tech and repainted in bone.
- **Green-fire dragon arcana:** its versions of the game's dragon arcana (Dragon Arc and the fire dragons), recoloured to green necrotic fire. They follow the Council's pattern of borrowing elemental attacks, as FinalBoss borrows FireBoss's DragonLine state.
- **Necromancy:** it Dooms you or its own summons. For example, it detonates its skeletons in Corpse Bursts.

**Reuses:**
- the Council boss framework (BossRoomEventHandler, the Council fight flow);
- NecroArt and the Doom, Corpse Burst and Revenant systems;
- the Two Dragons' segmented bodies;
- recoloured game dragon art;
- NecroPorts' hostile kit.

**Open questions:**
- Does it replace the shifted Council member on a Ossuary tier, or appear as a separate event?
- How many phases? For example, phase 2 could take wing for aerial dives.

---

## 5. The shifted Council (XL)

**2.4.89:** the shifted Masters' portraits on the loading board are their shifted look (medallions); the custom bosses' portraits are medallions too.

**2.4.94: every giant drawn for its stage** (`GiantSkins.cs`):
- **Elemental stages:** the giants on the six mapped sheets wear the element's design (ThemedCast Fire / Water / Earth / Air / Lightning). Each has its own materials and motif: flame crowns and embers, frost rims and droplets, stone plates, moss and stone points, wind bands and a whorl, bolts and a spark.
- **The school and variant stages** keep their own drawn giants (Bone / Athanor / Void Colossus, the Radiance / Prism casts).
- **Every other giant sheet:** a palette sheet (the Super Coffin, the Super Lancer, blobs) has its whole palette remapped onto the theme; a full-colour one (the giant golem, the Giant Cyclops) is redrawn on the theme with its motif.
- Each giant gets an outline in the theme's colour.

**2.4.93: the unlock ladder** (`TierUnlocks.cs`, the user's "revise the unlocks for all this content"). Each new tier joins the run's pick once the step before it is beaten:
1. **The Athanor:** the Alchemy page open (the Primordial Alchemist beaten).
2. **The Ossuary:** the Necromancy page open (the Necromancer beaten).
3. **Chaos:** the Golem or the Wyrm beaten once.
4. **Radiance:** the Herald of Sura beaten once.
5. **Prism:** the Dawn Seraph beaten once.
6. **Shifted school tiers:** three different school bosses beaten.

New steps are announced on Hub arrival, with the next step's hint. The modifiers menu shows "Tiers open N / 6 · next: …" and an "Unlock all tiers" toggle (`StageVariants.UnlockAllTiers`). The all-robes test key opens everything too.

**2.4.92: the bosses speak, and the school tiers shift** (the user's "give the bosses dialogue like the Council has, and shifted versions so all bosses and their stages can be any of the other versions, and they comment on it").
- **Dialogue:** each of our five bosses speaks in the game's own dialog box (its bust and name in it): an intro before the fight, and parting words after it.
- **Shifts:** a school tier rolls a shift at `SchoolShiftChance` (0.35): one of the five elements, or another school (Chaos, Radiant, Prism, Pure, Necro, Alchemy). Then:
  - its stage's drawn tiles take the shift's colours on their accents;
  - its enemies' designs take the shift's colours;
  - its title says so ("The Burning Ossuary");
  - its boss is drawn in the shift (ShiftedCouncilArt "Generic" over its design) and remarks on it in its intro.

  Necro and Alchemy are ShiftedCouncilArt themes now, so the Masters can wear them too.
- **Still to do here:** a shifted stage's tiles are its school's atlas in the shift's colours, not yet their own atlas designs (the note below).
- **Next (the user's plan):** every giant drawn to match the stage it spawns in.

**The road ahead for spritework (the user's notes after 2.4.89):**
- **Shift the existing Masters into Alchemy and Necromancy too:** an alchemical and a necromantic shift for each of the five Masters (ShiftedCouncilArt themes: marble, brass and gold for Alchemy; bone, violet and grave-green for Necromancy).
- **Shift the custom bosses into the other elements:** the Philosopher's Golem, the Bone Wyrm Magus and the Herald of Sura, each drawn in each element (Fire, Water, Earth, Air, Lightning) and variant, as the Masters are.
- **Shifted stages get their own atlas designs in every aspect:** a shifted stage isn't a recolour any more. Each shift of a stage needs its own drawn tileset (floors, walls, caps, bases, pits, platforms), its props and its enemies, as the Ossuary, the Athanor, Chaos, Radiance and Prism have.

**2.4.90: Radiance and Prism are stages of their own** (tiers in the pick: `RadianceWeight`, `PrismWeight`), and work with or without WoL Arcanos (Arcanos only adds its arcana to their pools).
- **Radiance** plays on the Air scene, never with Air. **Its tileset (`RadiantArt`):** white marble on a gold grid with sunbursts, gold-leaf coping, a frieze of halos, stained-glass windows, gold plinths, and drops that open onto bright sky.
- **Prism** plays on the Fire scene, never with Fire. **Its tileset (`PrismArt`):** dark faceted glass crossed by refracted rays with prism inlays, rainbow-edged coping, crystal clusters in every hue, faceted panels, a glowing spectrum strip, and aurora in the drops.
- **Their casts (`ThemedCastArt.cs`, one engine for both):**
  - Radiance: ivory and gold, halos, glints, and light-feather wings on the Knight.
  - Prism: dark crystal and pale glass with a spectrum rim, and a floating prism shard over each head.
- **Their Councils** are the shifted Masters (Radiant / Prismatic, drawn by ShiftedCouncilArt). Random variant stages are Infused / Pure only now.
- **2.4.91, their bosses, giants and casting:**
  - **The Dawn Seraph** (Radiance; `SeraphArt` on the Lancer ×1.9, Alt+T): gold and ivory armour, a sky-blue tabard, a spear of sunlight, a halo with sun-points, six wings of light. It keeps its own lunges. Its kit: sun spears falling in a line toward you, crosses of judgement on you, rings of dawn rolling out, and feather rain in phase 2. Between cycles it kneels (×1.3).
  - **The Prism Eye** (Prism; `PrismEyeArt` on the Cyclops ×2.2, Alt+U): faceted crystal with spectrum bands, a rainbow iris in its one eye. It keeps its own beam. Its kit: prisms round the room that split its light into fans of coloured beams (each a different element), a sweeping spectrum ray, and bursting shards. Between cycles it cracks (×1.3).
  - **Their giants:** the stage's cast designs on the giant bodies, with a gold or white outline.
  - **Their enemies' casting:** every element's arcana. Radiance casts become Thunder damage with the Radiant look; Prism casts cycle the five elements, each with its look (as infused arcana do).
  - Both bosses are on the loading board as medallions.

**Next (the user's plan, after 2.4.89):** Radiance and Prism as custom stages of our own. The dependency on WoL Arcanos becomes an interaction with it (its arcana and elements when it's there), and we develop our own content in those elements where it fits.

**2.4.88, built (`ShiftedCouncilArt.cs`):** every Master can be drawn shifted, on its own frames:
- **Who's shifted:** a Master infused with another element, or fighting as a variant (Radiant, Prismatic, Pure, Infused, Chaos).
- **What changes:** each Master's own colours are told apart: its element's garment (Zeal's reds, Freiya's teals and ice crown, Atlas's green coat, Wind's grey robes, the Thunder Master's yellow and greys), the shared gold trim, skin, the dark, its magic. Only the garment, the trim and the magic change.
- **The motifs, per theme:**
  - Fire: flames from the upper edges, embers;
  - Water: a frost rim, droplets;
  - Earth: stone plates, moss;
  - Air: wind bands, wisps;
  - Lightning: zigzag bolts, sparks;
  - Chaos: stars, a violet rim;
  - Radiant: glints;
  - Pure: gold filigree;
  - Prism: hue bands.
- **Worn in place of the old recolour:** CouncilCorruption.CorruptBoss adds a TrueSkin per Master and theme.
- **Preview:** `drawn_true_preview.ps1 -Member <id> -Theme <theme> -Art ShiftedCouncilArt.cs -Sheet <id sheet> -Dump hb_dump/Bosses`.

- **What it is:** for each swap (Chaos, Ossuary, Athanor), each of the five Council members gets a **shifted** version: custom, element-specific sprites derived from their own frames (F3, on GhostSkin's engine), not a tint. For example:
  - **Ossuary:** a skeletal crown and tattered robes for the Flame Empress, a wraith Frost Queen;
  - **Athanor:** gold-plated, brass and glass;
  - **Corrupted:** cracked void stone, Chaos horns.
- **Lines and movesets:** their own lines per swap (Chaos has them; Ossuary and Athanor need theirs), plus one new attack each matching the swap.
- **Workload:** each boss has many frames, so the derivation carries most of it, with key poses touched up by hand.
- **Tilesets:** the swaps gain repainted tilesets too (F2): Chaos cracked void stone, Ossuary crypt stone, Athanor marble and brass.

---

## 6. Order of work

| Phase | What | Why this order | Size |
|---|---|---|---|
| **0. Prototypes** | F3 FrameSkin on one enemy (a Knight with a hood overlay); F4 one Revenant (a raised Knight fighting for you); F2 one repainted tile class (floors only) on one stage. | Proves the three risky pieces before any content depends on them. | M |
| **1. Necromancy core** ✅ built in 2.4.59 (the Revenant prototype included) | Doom, Corpse Burst, Revenants; the 2 basics, 2 dashes and 6 headline arcana (Raise Dead, Corpse Bloom, Grave Hands, Skeleton Legion, Death's Toll, Nigredo); the Nigredo page; the Necromancer as a rival-style fight. | The school is playable early and doesn't wait on stage tech. | L |
| **2. Necromancy complete** | The other 18 arcana and 4 relics; icons; unlock counters. | Content on proven systems. | L |
| **3. The Ossuary swap** ✅ v1 in 2.4.69 | Stage swap, derived enemies (GhostSkin styles), Revenant Colossi, hostile ghosts, the Necromancer as its rival. | The user's pick to start; GhostSkin was already proven on Revenants. | L |
| **3b. Ossuary v2** | A repainted tileset (F2), props and particles, new enemies (Banshee, Bone Hound), the Bone Wyrm Magus, its board icon. | Deepens the first swap before copying the pattern. | XL |
| **4. The Athanor swap** | The same package for alchemy: derived enemies, giants, its rival, rewards. | Reuses everything from phase 3. | XL |
| **5. Chaos as an official swap** | Derived Chaos enemies and a Chaos colossus on the same engine. Radiant / Prism leave the roll. | Unifies the three swaps. | L |
| **6. The shifted Council** | Element-specific shifted sprites for every member per swap, their lines and attacks; swap tilesets. | Most art-heavy; built last on mature tools. | XL |

---

## 7. Open questions
1. **Where custom stages appear:** *decided (2.4.68):* as stage swaps of any regular stage (section 0).
2. **Music:** pitch-shifted or filtered versions of existing tracks at runtime, or keep the host stage's music.
3. **Hazards:** they were set aside for variant stages. Real stages could have their own (bubbling vats, crypt traps); yes or no?
4. **The Necromancer gate:** *v1:* the Ossuary stage can roll from the start, and its rival portal always holds the Necromancer (beating it opens the necromancy page).
6. **Radiance:** retire it, or bring it back as the mod's own swap with Arcanos only patched for compatibility?
7. **The Bone Wyrm Magus:** the Ossuary swap's Council-style boss. Does it replace the shifted Council member on a Ossuary tier, or appear as a separate event?
5. **Revenant limits:** a cap on living Revenants (say 4) so screens don't flood, and the frame rate holds on the Steam Deck.

**2.4.95: roster, hazards, props, Master schools, overlay.** Lancer / Coffin / Blob slot maps and Necro / Alchemy / Chaos themes in ThemedCast; Dress fallback for every other enemy on special stages; StageHazards (graves, vents, rifts, sunbeams, mirrors); StageProps (drawn decorations per stage); Necromantic / Alchemical Masters; Alt+I overlay; TESTING.md. Shifted-stage redraws were dropped by the user's call: shifts stay recolours.
