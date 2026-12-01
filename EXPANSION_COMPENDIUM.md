# WOL Alchemical Fusion: Expansion Compendium (draft)

A catalogue of possible new arcana, written after going through the game's ~210 arcana and WoL Arcanos' 192.

**43 are built (2.4.35 to 2.4.38, and three more in 2.4.42: Ground Transmutation, Spark Line, Decomposition); Thunder Drum Duet was dropped (too much in one arcana).** A few changed in the building: Frost Familiars are two small frost wizards (the friendly team-match AI), Hive Brood's blobs are crawling poison bursts rather than live blobs, Coffin Bulwark became Coffin Volley (thrown bouncing coffin blocks), Homunculus Mimic echoes your casts as element bursts, and Ice Bulwark reflects projectiles. Some unlock counts were eased (10 elites rather than 25, 3 Tomix versions rather than 5). The element-shifting ones have white and crimson (Rubedo) art; and their own Alchemy page in the books (with WoL Arcanos installed). Test them with Alt+A; custom icon file names are in ICONS.md.

## How to read this

- **Goal:** fill gaps rather than repeat existing arcana. Arcanos already covers most generic niches (a fire whirlwind, a volcano, geysers, animal summons, a time stop, a mimic chest, a railgun...). The ideas below lean on what only this mod has:
  - the **Council Masters', Sura's and special enemies' own attacks**, as player arcana;
  - the mod's **systems**: infusion, dual and Pure versions, elites, rivals and the League, the Pact, and the new bosses (the Shade, Ouroboros, Citrinitas, the Rebis, the Homunculus, Azoth);
  - the mod's **progress**, used as unlocks.
- **Execution difficulty**, from what we've learned building the Council arcana:
  - 🟢 **Easy:** reuse a working system as it is (a hidden Master cast, a recoloured prefab, existing elite or summon code).
  - 🟡 **Medium:** a port. Rebuild a boss attack as a true player arcana, as Dragon Line was done, because the live boss state moves its caster or the camera. Or combine several systems.
  - 🔴 **Hard:** needs a game object researched first, its behaviour is unknown, or it carries a known risk (it moves the player, it's arena-wide, it uses a partner).
- **Arcanos coverage** is read from its arcana names only (Spanish), not their code, so "covered by Arcanos" is a best guess.
- **Unlocks** reuse progress the mod already records (Council wins in a changed fight, Purified wins, Pact levels, Sura's Pact, the League) or add simple counters (elite traits slain, bestiary fights won, trials cleared).

## What already exists (by element)

| Element | Vanilla game | WoL Arcanos (by name) | Gaps this compendium targets |
|---|---|---|---|
| Fire | Fireball, Dragon Arc, Fire Wall, Meteor Strike, Fire Bombard, Flame Wolf, Flame Leap, Blazing Blitz, Combustion Wave | Embers, combustion, magma lance, eruption, furnace, **fire whirlwind**, volcano, lava trail, firebreak, fire wheel, flamethrower, insatiable bonfire, phoenix kicks, salamander | Zeal's ultimate and her vacuum blast, Volatile-style chain deaths, Zeal's fire wings |
| Water / Ice | Aqua Beam, Frost Fan, Ice Sword, Ice Lance, Blizzard, Snowman, Shark, Water Bounce | Crystal shards, ice track, glacial break, winter heart, ice mirror, snowball, tidal bond, deluge, blizzard, hail, tide surf, tide harpoon / trident, shark form, bubbles | Freiya's Water Barrage and Ice Dash, a riptide pull, frost minions |
| Earth | Earth Drill, Boulder, Grasping Earth, Earth Wheel, Rock Throw, Spike Ring | Basalt wall, sinkhole, mud, quicksand, spores, stone skin, resonant geode, seismic hammer, giant steps, fault, mole, termite, hidden spikes, carnivorous plant, **mimic chest** | Atlas' Leap and Wall Wave, the Golem's slam, the Coffin Knight's blocks, the Hive Mother's brood |
| Air | Tornado, Wind Falcon, Air Wave, Vortex Wave, Twister, Sonic Boom, Whirlwind, Tornado Kick | Zephyr step, wind calligraphy, horizon cut, pressure darts, wind tunnel, gale, updraft, wind boomerang, cyclone dance, hurricane eye, wind dragon, mini-tornadoes, repelling wind | Shu's Air Rail and Pressure Wave, his Twister Slide, the Haunting and Thief elites |
| Lightning | Thunder Drop, Shock Nova, Lightning Storm, Thunder Wave, Shock Dragon, Ion Spike, Lightning Fist | Polarity, EMP, short circuit, spark jump, high-voltage grid, lightning rod, conductor net, ball lightning, **railgun**, thunder cage, thunder hook, storm pillars, overload, condenser, dynamo, static cat | The twins' Tele Strike, a proper Sky Javelin, the Overcharged elite, the Giant Cyclops' beam |
| Chaos | Chaos Ball, Beam, Cluster, Eraser, Lunge, Mortal Coil, Sword Storm, Scythe | Singularity, void, paradox, transposition, deferred pact, void tentacles, chaos dice, phantom cut, **time stop**, chaos storm, dimension step, abyss chain, soul harvest, master's shadow | Sura's Grab and Barrier, the Shade, Ouroboros, Citrinitas, the Rebis, the Homunculus |
| Alchemical (any element) | none | Catalyst, elemental dance, fire and ice, prism | Arcana built on **infusion** itself, and the Echo of your last run as an ally |

## 🔥 Fire

| Name | Mechanic | Unlock | Justification | Execution |
|---|---|---|---|---|
| **Zeal's Fire Cyclone** | Summons a boss-sized fire vortex that drifts toward enemies, pulls them in, drags a fire trail, spits embers, and grows when your fire arcana pass through it. It bursts when it ends. **Signature:** three smaller cyclones that spread out. | Beat both Zeal and Shu in changed fights; Pact 9 | Arcanos' fire whirlwind is a projectile. This one is a summon that pulls enemies and rewards fire builds. | 🟡 Shu's vortex prefab (AirBossVortex) recoloured onto the Fire ramp. Its gravity pull is limited to enemies (we already block it on you). Zeal's Fire Wall as the trail (as in Dragon Line), fireballs as embers, the Fire Barrage blast as the finale. Pool resets as for the signatures. |
| **Heel Drop** | Zeal's ultimate: you leap out of reach, then slam down while meteors rain around the landing. **Signature:** a longer meteor rain. | Beat Zeal Purified; Pact 12 | No vanilla or Arcanos arcana has a meteor rain plus leap slam. Arcanos' meteor fall is a single meteor. | 🟡 A port (it moves its caster): the player leaps (invulnerable, wall-checked like Dragon Line), and the meteors come from FireBossHeelDropState's MeteorRain recipe. |
| **Vacuum Burst** | Zeal's Vacuum Explosion: a point that sucks enemies in for a second, then detonates. **Signature:** two implosions in a row. | Beat Zeal in a changed fight; Pact 11 | A pull-then-blast combo for fire, which has none. | 🟢 A hidden Master cast of FireBossVacuumExplosion (check that the boss stays put). Fallback: the giant Poison Bomb's pull logic plus a Fire Barrage blast. |
| **Kindling Seal** | Marks enemies. A marked enemy that dies explodes and marks everything around it, so kills chain. **Signature:** marks every enemy on screen. | Slay 25 Volatile elites | Turns the mod's Volatile elite into a player tool. Fire has damage over time, but no death chain. | 🟢 The Volatile elite's EliteBlast (casting circle, explosion, one-frame hitbox) re-owned to you, plus a mark component with a death hook. |
| **Ember Wings** (dash) | A dash that leaves Zeal's fire wings behind you, each loosing a Fire Arc at the nearest enemy. **Signature:** wings on both sides. | Unlock Zeal's Echo | Fire dashes exist, but none summon her wings. | 🟡 FireBoss's FireWings object attached to the player for the dash, recoloured as needed, with Fire Arcs launched the way the player's Dragon Arc launches them (known from the Dragon Line port). |
| **Calcination** | A stance: for 6s, burning enemies take extra damage from your infused arcana, and burns spread on hit. **Signature:** 10s, and it also spreads freeze and poison. | Unlock 5 Fire infused versions at Tomix | An alchemy-flavoured fire buff that rewards the infusion system. | 🟢 A timed flag read in Infusion.ApplyToAttack (as the Catalyst relic is), plus a status spread on hit. Visual: Zeal's hair-flame particles recoloured over you. |

## 💧 Water / Ice

| Name | Mechanic | Unlock | Justification | Execution |
|---|---|---|---|---|
| **Water Barrage** | Freiya's ultimate: a volley of water orbs rains across the area in front of you. **Signature:** a second volley, frozen. | Beat Freiya Purified; Pact 13 | Water has no area rain of orbs. Arcanos' hail is ice and small. | 🔴 Research IceBossWaterBarrageState first (ultimates can move the boss). If it moves her, port it: spawn its projectiles from the player. |
| **Glacier Dash** (dash) | Freiya's Ice Dash: a long slide leaving an ice trail that slows and then freezes enemies crossing it. **Signature:** the trail explodes into icicles. | Beat Freiya in a changed fight; Pact 8 | A dash that controls the area behind you. Arcanos' ice track is a placed spell. | 🟡 A port: the player slides (as in Dragon Line), with the SnowTrail object the greatsword uses as the trail, and icicles from IceBossIceLance on the signature. |
| **Undertow** | A wave that rolls out, then drags enemies back toward you. **Signature:** two waves crossing. | Reach League rank Duelist | A pull for water: crowd control that sets up melee and basics. | 🟢 The player's water wave prefab, re-owned, plus the enemy-pull logic proven by the giant Poison Bomb (enemies moved by transform steps, wall-checked). |
| **Frost Familiars** | Summons two frost summoner minions that fight beside you for 15s. **Signature:** three, and they freeze on hit. | Win the Summoner Coven fight | Ice has the Snowman, but no fighting minions; this reuses the mod's bestiary. | 🟡 The game's Summoner minion recipe (already reimplemented in Summons) made friendly, using the Azoth's Mirror ally setup (allies list, targets enemies). |
| **Congelation** | Your next three arcana turn their slow into freeze, and frozen enemies shatter for bonus damage. **Signature:** five arcana, and the shatter spreads. | Unlock 5 Water or Ice versions at Tomix | An alchemical water combo that cares about status, which infusion already moves around. | 🟢 A counter read in Infusion.ApplyToAttack (it already converts statuses), plus a shatter burst on frozen hits using the game's IcicleBreakEffect pool. |
| **Ice Bulwark** | Raises a Frost Knight's ice shield in front of you that reflects projectiles for 3s. **Signature:** a full ring. | Slay 40 Frost giants or Frost Knights | Water has no reflect. Arcanos' ice mirror is a decoy. | 🔴 FrostKnight's IceShield state is typed to its own class, so its object needs research. Fallback: a hitbox that re-owns enemy projectiles it touches and reverses them. |

## 🪨 Earth

| Name | Mechanic | Unlock | Justification | Execution |
|---|---|---|---|---|
| **Atlas' Leap** | The Earth Master's ultimate: you leap to the target and slam down, raising a ring of pillars that shatters outward. **Signature:** a bigger ring that shatters twice. | Beat the Earth Master Purified; Pact 13 | A gap-closer with a crowd-control ring. Arcanos' giant steps are a stomp. | 🟡 A port: leap like Heel Drop, then EarthPillar objects spawned in a ring (they're player-safe now) and broken with the Earth Clap shatter. |
| **Wall Wave** | Rows of rock walls rise in sequence ahead of you, carrying enemies with them. **Signature:** two rows that converge. | Beat the Earth Master in a changed fight; Pact 14 | A moving terrain attack. Arcanos' basalt wall is static. | 🔴 Research EarthBossWallWaveState (it may be arena-wide). Spawn its wall objects from the player, aimed. |
| **Golem Slam** | A heavy ground slam with a visible shockwave ring, which stuns giants briefly. **Signature:** three slams walking forward. | Win the Golem Gauntlet | A bestiary enemy as an arcana; earth slams exist, but none can stun giants. | 🟢 The Golem's slam recipe (Explosion.Explode plus a hitbox, already used by the Volatile elite and Fire Barrage), plus the giant Cyclops' armour-stun logic. |
| **Coffin Bulwark** | Drops three Coffin Knight blocks around you as cover; they burst when enemies hit them. **Signature:** five, and they chase enemies. | Beat the Gravewarden | Cover plus a counter-attack. Earth has stone skin, but no placeable cover. | 🟡 The Coffin Knight's CreateCoffinBlock object made friendly, with a hit counter, then an Explosion. |
| **Hive Brood** | Releases four friendly blobs that crawl to enemies and burst in poison. **Signature:** eight, and the bursts leave pools. | Beat the Hive Mother | A poison swarm summon; Arcanos' spores are a cloud. | 🟡 The Hive Mother's brood spawns (BlobMini / BlobRoller), made friendly like the Mirror ally, moved toward enemies (her brood code already does this), and burst with the Earth Master's poison pool. |
| **Coagulation** | Petrifies enemies in a circle: briefly stunned, they take double damage, then crack. **Signature:** a bigger circle, and the cracks shatter into rocks. | Slay 25 Anchored elites | Hard control for earth, built on the Anchored elite's immunity switches, reversed. | 🟢 Hurt-state lock (the giant Cyclops stun code) plus a grey stone tint (the recolour engine), and a damage multiplier like the Overcharged elite's. |

## 🌪 Air

| Name | Mechanic | Unlock | Justification | Execution |
|---|---|---|---|---|
| **Air Rail** | Shu's ultimate: rails of wind sweep across the screen in volleys. **Signature:** volleys from two sides. | Beat Shu Purified; Pact 13 | Screen-wide sweeping volleys; Arcanos' horizon cut is a single slash. | 🔴 Research AirBossAirRailState (it uses a CreateRailVolley coroutine and probably arena positions). Port the volley spawns relative to the player. |
| **Pressure Wave** | An expanding ring that pushes enemies; those slammed into walls take impact damage. **Signature:** two rings. | Beat Shu in a changed fight; Pact 15 | Rewards positioning. The game already has wall-impact knockback (KnockbackWall) that no arcana uses fully. | 🟢 A hidden Master cast of AirBossPressureWave (check that it doesn't move him), with the game's KnockbackWall wall damage. |
| **Twister Slide** (dash) | Shu's Twister Slide: you slide inside a twister that drags enemies along. **Signature:** two twisters. | Unlock Shu's Echo | A dash that drags enemies with you; wind dashes exist, but none carry enemies. | 🟡 A port like Dragon Line, with AirBossTwisterSlide's twister object following the player and an enemy pull limited to it. |
| **Slipstream** | Draws a wind lane. You move faster inside it; enemies inside move slower and take extra damage from wind. **Signature:** a longer lane that follows your path. | Reach League rank Champion | Area control for movement; Arcanos' favourable wind is a buff, not a lane. | 🟢 Gale Blast's suction and rail effects as the visual, a speed modifier on the player (the elite Hasted code), and an enemy slow. |
| **Wandering Spirits** | Releases three pale wind spirits that drift through walls to enemies and burst. **Signature:** five, homing harder. | Slay 25 Haunting elites | The mod's Haunting elite reversed; Arcanos' wandering gust is a projectile. | 🟢 The Haunting elite's EliteGhost code (it already drifts through walls and bursts), re-owned, recoloured onto the Wind ramp. |
| **Pickpocket Gust** | A gust that pulls in gold, health and dropped arcana from across the room, and slows enemies it passes. **Signature:** it also steals a little gold from each enemy hit. | Slay 10 Thief elites | A utility arcana that plays with the mod's economy (Thief elites, Tomix costs). | 🟢 A vortex visual, with loot pickups moved toward the player by transform steps; the Thief elite's gold steal reversed. |

## ⚡ Lightning

| Name | Mechanic | Unlock | Justification | Execution |
|---|---|---|---|---|
| **Tele Strike** | The twins' ultimate: you blink between up to five enemies, striking each with lightning. **Signature:** eight blinks, each with a burst. | Beat the twins Purified; Pact 18 | A multi-target blink assault; Arcanos' spark jump is a chain hit. | 🟡 A port: player blinks with the teleport effects (the Echo blink code), invulnerable, plus the LightningStrike or LightningBurst prefab at each target. |
| **Sky Javelin** | You leap up and crash down as a javelin of lightning at the target. **Signature:** three strikes. | Beat the twins in a changed fight; Pact 16 | The hidden cast dragged you; a proper port makes it a real arcana. | 🟡 A port like Heel Drop: player leap, then LightningBossSkyJavelin's javelin and strike objects at the landing point. |
| **Overcharge** | Charges you: your next three hits deal double and chain to a nearby enemy. **Signature:** five hits, and the chains fork. | Slay 25 Overcharged elites | The mod's Overcharged elite reversed; Arcanos' overload is likely self-damage. | 🟢 The Overcharged elite's damage-double logic on your attack infos, plus a chain using the twins' LightningStream. |
| **Cyclops Beam** | Channels the Giant Cyclops' wide beam, sweeping where you aim, charged with lightning. **Signature:** a longer, wider beam. | Win the Cyclops Eye Court | A channelled sweeping beam; vanilla beams are fixed. | 🟡 The Cyclops' Laser (charge and shoot colours, thickness scaling already worked out for the Giant Cyclops) spawned on the player, re-owned, recoloured onto the Thunder ramp. |
| **Thunder Drum Duet** | Both twins appear as ghosts, beating the drum together for a longer, aimed sequence of thunder waves. **Signature:** a double-time beat. | Unlock the twins' Echo | Rhythm-based sustained area damage; it showcases the partner. | 🔴 Hidden cast with the partner shown as a ghost (ShowPartner, from earlier versions). The waves come from the partner, so recognising her attacks needs care. |

## 🌀 Chaos (Sura and the mod's bosses)

| Name | Mechanic | Unlock | Justification | Execution |
|---|---|---|---|---|
| **Chaos Grab** | Sura's coil orbs seize enemies and drag them to you. **Signature:** they also explode on arrival. | Beat Sura at Pact 12 | A Chaos pull; Arcanos' abyss chain is a link. | 🔴 Research FinalBossChaosGrabState (ChaosCoilOrb, ChaosCircle); it grabs "the target", so it must never grab you. |
| **Sura's Aegis** | Her chaos spirit as a shield: it absorbs damage for 6s, then shatters, blasting enemies around you. **Signature:** 9s, and a bigger blast. | Beat Sura at Pact 8 | Chaos has no barrier; it reuses the spirit you liked from Chaos Ascension. | 🟢 The ChaosBarrier object we already spawn, given a real shield on the player's own health (it breaks when the shield runs out), plus the break blast. |
| **Shade's Pools** | The Shade's draining pools under enemies: they sap their shields and heal you slowly. **Signature:** pools that follow enemies. | Beat the Shade | The mod's own boss mechanic turned into a support arcana. | 🟢 ShadePools (PoisonCircle with the violet tint, the play-two-frames-later fix) re-pointed at enemies, plus a heal tick. |
| **Ouroboros Coil** | Two ghost Masters circle you, swapping elements each time one attacks. **Signature:** three Masters. | Beat Ouroboros | A rotating multi-element summon; Arcanos has an elemental dance, but no Council Masters. | 🟡 Two Echoes at once (the summoning system supports it), each with OuroborosCoil's element swap applied to their attacks. Cost: two bosses alive. |
| **Citrine Absorption** | For 3s you absorb enemy projectiles around you, then release them as golden orbs. **Signature:** 5s, and the orbs home. | Beat Citrinitas | A defensive absorb-and-return; Arcanos' ice mirror reflects, but doesn't absorb. | 🟢 CitrinitasCore's absorb and orb logic (already written for the boss) re-owned to the player. |
| **Rebis Tether** | Links two enemies with the Rebis bond: damage dealt to one is copied to the other. **Signature:** links three. | Beat the Rebis | A damage-sharing tool for elites and bosses. | 🟢 The Rebis LineRenderer bond and damage patch, applied to two enemies instead of the Rebis halves. |
| **Homunculus Mimic** | A small Homunculus copies the last arcana you cast, once, as a weaker echo. **Signature:** it copies your last two. | Beat the Homunculus | A copy mechanic tied to the mod's mini-boss; Arcanos' master's shadow is likely a clone of you. | 🟢 The Azoth's Mirror ally plus EchoRecorder's knowledge of your loadout; the copy is cast through the enemy arcana caster made friendly. |

## ⚗ Alchemical (any element; built on infusion)

| Name | Mechanic | Unlock | Justification | Execution |
|---|---|---|---|---|
| **Transmutation Circle** | Draws a circle. Arcana you cast from inside it take the element of the last enemy you hit. **Signature:** a bigger circle that lasts longer. | Unlock 10 infused versions at Tomix | The core fantasy of the mod (borrowing elements) made into an arcana. | 🟢 A CastingCircle visual, plus Infusion.ForcedElement (already used by Trials) while you stand in it. |
| **Element Theft** | Hit an elemental enemy: your next three arcana become that element, with its status. **Signature:** five, and it also steals that enemy's element (it turns neutral). | Slay 100 elemental enemies | Interacts with the mod's elemental giants and enemies everywhere. | 🟢 Infusion.ConvertEnemyInfo in reverse on your attacks, plus a counter; un-elementing an enemy reuses ElementalNeutrals in reverse. |
| **Distillation Flask** | Throws a flask that soaks up status effects near it (yours included), then bursts them onto enemies. **Signature:** two flasks. | Own the Mercury Vial relic (Pact 6) | A status-interaction tool that fits the Mercury Vial and dual infusion. | 🟡 A thrown item (Poison Bomb's throw recipe), plus status checks on nearby entities and a burst with the stored statuses. |
| **Echo of the Last Run** | Summons your previous run's build as an ally for 15s: its robe, its arcana and its infusions. **Signature:** 25s. | Beat your Echo three times in Rival portals | Turns the mod's Echo feature into a companion; no one else can do this. | 🟢 EchoRecorder plus FriendlyWizard (Azoth's Mirror's ally), given the recorded arcana (the Echo rival setup, made friendly). |
| **Great Work** | Casts every element you've unlocked a version of, in sequence, around you. **Signature:** includes your Pure arcana's version. | Complete the Great Work (Azoth unlocked) | A capstone reward for full infusion progress. | 🟢 AlchemicalArcana.Hit with each unlocked element's ramp and explosion (AlchemicalFx). It's simple, but it shows off your collection. |

## Picks to build first

1. **Sura's Aegis:** reuses the chaos spirit you liked, and the system is already in place.
2. **Zeal's Fire Cyclone:** the idea that started this; it's distinct from Arcanos' whirlwind.
3. **Echo of the Last Run:** a unique, flashy use of the mod's own systems.
4. **Kindling Seal** and **Wandering Spirits:** elite traits reversed, with code that already works.
5. **Atlas' Leap** and **Heel Drop:** ultimates as ports; together they set up a leap-and-slam template the others can reuse.

## Open questions

- **Unlocks:** should these be new unlock tracks (elite tallies, bestiary wins) or tied to the Pact like the Council arcana?
- **How many per release:** a handful per release is easier to balance and test.
- **Your own art:** any new icons or sprites you'd like to draw? The icon override folder and runtime-loaded sprite sheets would let your art replace the recoloured placeholders.
