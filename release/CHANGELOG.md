# Changelog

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
