# WOL Alchemical Fusion: Roadmap

Released: **1.0.0** on Thunderstore (developed as "Hybrid Bosses"). In development: **1.1.0** (built, ready to test). Technical details (game internals, file layout, pitfalls, per-version notes) live in `CLAUDE.md`.

Legend: ✅ tested in game · 🧪 built, needs more play · 💡 idea · ⏸ set aside · size **S** (an evening) / **M** (a few sessions) / **L** (a big update)

---

## 1. Visual identity (locked)

These are the looks the mod already uses in game. Treat them as fixed: new features, key art, screenshots and store pages should match them, so everything reads as one mod.

### Principles
- **Re-use the game, never redistribute it.** Bodies, attacks, rooms and UI come from Wizard of Legend's own assets at runtime. New looks are recolours (the recolour engine), never new sprite art shipped in the package. The only original art is the mod icon and the key art.
- **One colour per element, everywhere.** An element looks the same on an infused arcana, an elemental enemy, a Council member, a card frame and a UI title.
- **Recolour by brightness.** Every element look is a gradient map: dark pixels take the element's shadow tone, bright pixels its highlight. That keeps the game's shading and pixel detail intact.
- **Duals show both.** Two-element things split diagonally: the first element bottom-left, the second top-right, blended softly across the middle.
- **Chaos is dark.** A near-black, deep purple. Never a light lavender.
- **The game's voice.** UI text uses the game's own pixel font, with upbeat, friendly lines in the game's tone.

### Element palette
Ramp = the recolour gradient, from shadow to highlight. Identity = the colour used for titles, outlines, frames and portals.

| Element | Ramp (shadow → highlight) | Identity colour | Character |
|---|---|---|---|
| Fire | `#590A05` `#D9380A` `#FF8C1A` `#FFD959` `#FFFAD9` | `#FF731A` orange | hot-headed |
| Water | `#0D144D` `#144DBF` `#4099FF` `#A6E0FF` `#EBFAFF` | `#4099FF` blue | cool, composed |
| Ice | `#406699` `#80B8E6` `#BFE6FF` `#F2FAFF` `#FFFFFF` | `#D4EEFF` white / light blue | crisp |
| Earth | `#2E1A0A` `#613819` `#946633` `#C79E61` `#EDD9A8` | `#A87C45` brown | steady |
| Thunder | `#403808` `#99850D` `#FAD926` `#FFF58C` `#FFFFEB` | `#FFE633` yellow | loud |
| Wind | `#0D4038` `#338C73` `#80D9B3` `#CCFAE0` `#F7FFF7` | `#99FFD9` mint | playful |
| Chaos | `#140524` `#4D147A` `#9E59F2` `#D9B8FF` | `#7A33C7` deep purple (tiles: near-black purple) | gleeful, unhinged |
| Radiant (Arcanos) | `#8C611F` `#F2B840` `#FFEDA6` `#FFFFF5` | `#FFE68C` pale gold | noble |
| Prism (Arcanos) | cycles Fire → Water → Earth → Wind → Thunder | `#FF8CE6` pink / rainbow | whimsical |

### UI kit
- **Bands and boxes:** a dark band `#0A0812` at about 85% opacity, a thin gold edge `#F2CC73`, cream text `#FFF7E6` with a dark drop shadow, in the game's font.
- **Accent colours:**
  - titles: pale gold `#FFE699`
  - gold and bounty text: `#FFD973`
  - the Echo: lavender `#B8A8D9`
  - armour: pale blue outline `#BFD9FF`
- **Cards:** an infused card's frame takes a 55% tint of its element's identity colour; a dual's frame takes the mix of both.
- **Outlines:**
  - elements and elites: a coloured outline that pulses gently
  - armoured bosses: the pale blue outline, back to their element outline while stunned
- **Dialog box:** a dark box at the bottom with the speaker's name in their element colour, a coloured left edge, and the line typed out.
- **Announcement cards:** a centred title in the element colour, a subtitle with " · " separators, and icons revealed left to right.

### Logo and icon
- The icon is a ring of six element arcs (Fire, Water, Earth, Wind, Thunder, Chaos, clockwise from the top) around a dark centre, with a cream "AF" monogram (`#FFE8AA`). The background is a dark purple gradient (`#1E0E30` → `#08050E`), with "ALCHEMICAL FUSION" in gold underneath.
- Keep the ring and the monogram as the logo. The ring is the mod's symbol: six elements fused into one.

### Key art brief (for you to make)
- **Mood:** the alchemy of elements. Two elements colliding into a new one, framed by the six-element ring.
- **Strong subjects** (all already in the mod):
  - a wizard at Tomi with a card splitting into two element colours
  - a rival wizard and your Echo facing off
  - the Elemental Conclave's five Zoners around the Archon
  - a Chaos-corrupted Council member
- **Style:** match the game's pixel art and the palette above. Dark backgrounds, so the element colours glow.
- **Sizes worth having:**
  - Thunderstore icon: 256×256 (done)
  - README banner: 1280×400 or 1920×600
  - GitHub social preview: 1280×640
  - a few in-game screenshots or GIFs for the README

---

## 2. Expansion roadmap

Expansions are themed updates built on the systems already in place. Each section lists its ideas with a size.

### 1.1.0 (built, ready to test, folded into 1.1.1) 🧪
- **Nocturne overhaul.** Her shuffle is free (config `Nocturne.Free`), and talking to her opens a preset menu:
  - Full shuffle
  - Arcana only
  - Robe and relic
  - Element build: every arcana from one random element
  - Alchemist: lands on your unlocked infused and dual versions
- **The Primordial Alchemist** (named the White Alchemist until 1.1.1). A godlike manifestation of the essence every element flows from. A new final champion: a pure-white wizard with a permanent aura, every arcana dual-infused, and a "Transmuted" second phase.
  - Beating it always teaches one new infused version of an arcana you carry.
  - The first win gives the **White Mantle**, a new robe in the wardrobe (through LegendAPI, which most mods use for robes): your wizard turns white with the aura, and infused and dual arcana hit 15% harder and cool down 15% faster. Without LegendAPI installed it's worn from the modifiers menu instead.
- **Rival League.** Each element's rival is a named wizard who remembers your record (shown on the intro, and in their greeting) and always wears the same robe.
  - Wins give league points and a rank (Novice → Adept → Duelist → Champion → Grandmaster), shown in the Hub.
  - Higher ranks make Hard rivals likelier and pay a gold bonus per win.
  - The rivals: Ember Vex (Fire), Mira Frostwhisper (Water), Gravel Thorne (Earth), Zephy Quill (Wind), Volta Brash (Thunder), Nyx Havoc (Chaos), Sol Aurelian (Radiant), Iris Spectra (Prism).
- **Tournaments.** A rival portal sometimes holds three rounds against three elements, one difficulty step apart, with a breather and some health between rounds. The prize is a gold chest, and half the time a pre-infused arcana.
- **Team matches.** You and an allied wizard (another league rival, on your side) against two rivals.
- **Bestiary** (in the special mini-boss pool, now 11 fights):
  - **Golem Gauntlet:** the Crush Colossus shakes Golems loose.
  - **Turret Fortress:** a great turret with a ring of four that rebuilds.
  - **Summoner Coven:** coven summoners shield their leader.
  - **Lancer Phalanx:** each armour break sends the phalanx charging.
  - **Archer Volley:** Blinking archers keep repositioning.

### 1.1.1 (built, ready to test) 🧪
- **The Primordial Alchemist** (renamed): introduces itself before the fight with one comment on your arcana (a dual infusion, else an infusion, else your main element or a nudge toward fusion), and speaks at half health and in defeat.
- **Final room on champion runs:** Sura never appears. The torches light, the champion arrives on the empty throne and speaks (Archons as their element), and the whole castle (walk-up, throne room, cosmic arena, lights) takes the champion's colours. NPCs and their wares keep theirs.
- **Archons** look primordial: the whole body in their element's colours, with a permanent aura. The loading board shows a matching recoloured Sura (white for the Alchemist).
- **Team matches:** the biggest arena, a real ally (fights the rivals, the rivals fight it), and all four wizards introduced before anyone moves.
- **Rival League board** at the Hub's wizard statue (Interact, or F2).
- **Bounties** as centred cards; **portal labels** under every mod portal.
- **Nocturne** skips her gem pitch when free. **Drops and the merchant** roll each arcana's version (v2.3.13): regular 75%, fused 15%, dual 7%, Pure 3% once unlocked (config FusedVersionChance / DualVersionChance / PureVersionChance). Tomix choices only go with the starting loadout.
- **LegendAPI** is required; WoL Arcanos recommended.
- **Testing:** Alt+1-6 keys (tournament, team, Alchemist final, Archon final, Archon portal, instakill); with the hotkeys on, nothing unlocks for good.
- **Fixes:** the final victory after a champion (softlock), Tomi's book in your house, the bounty on the title screen, robe icons in loadouts, red boxes on elite ghosts and after-images.

### Also in 1.1.1 🧪
- **Primordial robes.** Beating an Archon (in the final room or behind a Hard portal) unlocks its element's robe in the wardrobe. Wearing one gives the Archon's look and aura, and that element's arcana (infused or dual halves count) get stronger:

  | Robe | Arcana | Damage | Cooldown | Status chance |
  |---|---|---|---|---|
  | Primordial Flame Robe | Fire | +20% | −20% | burn +15% |
  | Primordial Tide Robe | Water and Ice | +15% | −20% | slow / freeze +20% |
  | Primordial Stone Robe | Earth | +25% | −15% | poison +15% |
  | Primordial Gale Robe | Wind | +15% | −25% | slow +10% |
  | Primordial Storm Robe | Thunder | +25% | −15% | shock +15% |
  | Primordial Chaos Robe | Chaos | +20% | −20% | chaos +15% |
  | Primordial Dawn Robe | Radiant (Arcanos) | +20% | −20% | |
  | Primordial Prism Robe | Prism (Arcanos) | +20% | −20% | |
- **Grandmaster's Robe.** Reaching the league's top rank (Grandmaster) unlocks it: +30% damage to wizards (rivals, the Echo, Archons, the Primordial Alchemist, the Council and Sura), with a gold aura.
- **Alternate endings.** Sura keeps the standard ending. After an Archon or the Primordial Alchemist, its last words play in the recoloured castle, followed by an ending card of its own ("The First Fire Returns", "The Primordial Return"...). Then the exit portal and the game's ending scene as usual.

- **Primordial true form.** With every Primordial robe (the six base elements, plus Radiant with Arcanos), the Alchemist gets a third phase at 25% health: it heals to 60% and cycles through each Archon's colours, aura and two of its arcana, one form every 9 seconds.
- **Tomix, the Mixing Tome** (1.1.2). Tomi's gold cousin, a recoloured spellbook with his own lines: beside Tomi in the Hub (versions, and his journal with one page per element: infused versions and dual pairs) and at the merchant in runs (infusing). Tomi's book is the game's again.
- **1.1.3 polish:** Water infusions freeze (slow is the game's wind status), infused lightning lines and lightning art take their new colour, Tomix breaks his planter tree and gets Tomi's arrival beam.
- **Skippable conversations** (1.1.2). Champions stay put, you're paused, Confirm / Interact or Space / Enter advances.
- **Gear reactions.** Rivals (after their greeting), Archons and the Alchemist (in their intro) comment on your Primordial robe, the White Mantle, the Grandmaster's Robe or your Grandmaster rank.
- **Hit flair.** Elemental ghouls, blobs and golems (and elemental Coffin Knights / Cyclops) throw a small burst of their element when they hit you.
- **Council portraits** on the loading board are recoloured onto their element's or variant's ramp.

### To be discussed 💬
Future ideas, none scheduled. Sizes are rough (S / M / L).
- **Fused signatures (M).** Firing a dual arcana's signature triggers both elements together for one big effect. (Everyday element combos are already covered by WoL Arcanos' ailments.)
- **Rival League extras (M–L):**
  - a standalone league / tournament mode in the game's PvP arena (today the league ranks up from every rival fight inside runs: duels, tournaments, team matches)
  - rival duos that fuse attacks
  - Echo upgrades (inherits your most-killed elite trait)
- **Council Reforged (L):**
  - Council members summoning a special you beat this run
  - fused Council phases
  - Sura cycling the elements you infused most
- **Bestiary extras (M):**
  - elite pairs at high loops
  - Zoners, Golems and Turrets taking stage variants
- **Records and presentation (M):**
  - fight records in the Hub
  - a run summary card
  - modifier presets
  - support for translations
- **Relic fusion at Tomi (L)** and an **alchemist's journal (S)**.

### Expansion: Magnum Opus 💬
*The alchemist's "Great Work", in three parts: the end of the infusion collection (**Albedo**, the white stage, built in 2.0.0), the world it changes (**the Unbound Elements**, built in 2.1.0), and the Alchemist's answer to a Pure wizard (**Rubedo**, the red stage that completes the Work: concept below, waiting for a go-ahead).*

**Decisions so far:**
- Infused stages share the Chaos stage roll: once unlocked, a variant stage can come out Infused, alongside Chaos / Radiant / Prism.
- Their loading-board squares show both element icons.
- Pure versions are a generalist, not the best pick everywhere, and rare; details below. Two linked additions for players who have mastered infusion: **Pure versions** of arcana (the end of the infusion collection) and **infused stages** (the world changed by the Alchemist's defeat). Sizes are rough.

#### 1. Albedo: Pure versions (M) — built in 2.0.0 🧪
**The idea:** an arcana with every dual version unlocked can become alchemically **Pure**: white, shot through with every element, and on each hit it strikes with whatever element the target is weakest to.

- **Unlock rule:** every base element (Fire, Water or Ice, Earth, Wind, Thunder, Chaos: Water and Ice count as one since 2.3.3) unlocked as a single version of that arcana, its own element aside (5 for an elemental arcana, 6 for a neutral one). Every dual pair then exists, since pairs come from singles. Radiant and Prism count as a bonus, not a requirement, so players without WoL Arcanos can finish. Per arcana, not global.
- **Look:**
  - The White Mantle's "Pure" colour scheme on the arcana's art, icon and card.
  - A rotating mix of small accents from every element (the 1.1.5 accent effects, cycling).
  - A soft white aura on the caster while it's cast (as the White Mantle's).
- **On hit:** the game can report an enemy's damage multiplier for any element (`Health.GetElementalDamageModifier`, plus per-enemy resistances). The hit takes the element with the highest multiplier, along with its status, and plays that element's hit accent so the player sees which element exploited the weakness. Ties go to a cycle, so it doesn't always pick the same one.
- **Signature:** a burst that hits with the target's two weakest elements (reusing the 1.1.13 dual-signature split), or every element for a small share each (to decide).
- **Choosing it:** a new option in Tomix's book at home ("Pure", after the duals), and in Nocturne's Alchemist preset. It can't be infused further in a run, and un-infusing it in a run works as for any version.
- **Balance (decided): the adaptive generalist.** Strong anywhere, never the best specialist:
  - **No flat infusion bonus:** its only extra damage is the target's own weakness. Against an enemy with no weakness, a Pure hit is a plain hit, while a single infusion still gets +10% and full status.
  - **Status at 60% of the usual chance:** a single infusion out-statuses it on its own element.
  - **No Primordial robe bonus:** it has no fixed element. A robe plus a matching single infusion beats it on that element.
  - **Rare:** all seven singles of one arcana, per arcana.
  - **Unique:** it's the only version that adapts to each enemy, so it shines on mixed stages (infused stages above all) and against bosses with a clear weakness. Specialists win on stages whose element you know.
- **Guidance:**
  - Tomix's book shows progress per arcana ("Pure: 5 / 7 elements") in the version line.
  - The element page counters could show "N pure" at home.
  - A card and a Tomix line when the first Pure version unlocks.
  - A glossary entry, and a run-summary line when one unlocks during a run.
- **Reuses:** InfusionUnlocks (one more option), the "Pure" ramp, InfusionAccents, DualSignature, the card description patch.
- **Open questions:** should a Pure version ever drop in a run, or only be chosen at home? Does the White Mantle stack with it (probably yes, it's the Alchemist's robe)?

#### 2. The Unbound Elements: infused stages (L) — built in 2.1.0 🧪
**The idea:** beating the Primordial Alchemist's true form (every Archon robe owned) ends with him saying something like *"...and now the elements are free to roam and merge as they wish."* From then on, stages can be **infused**: two elements merged, with enemies, giants and rivals built from both.

- **How often (decided):** the variant stage roll, which today picks Chaos / Radiant / Prism, gains an Infused outcome once unlocked, with its own share in the modifiers menu.
- **Unlock:**
  - The true-form victory sets a progress flag (`elements.unbound`).
  - The epilogue gets the extra line, and the ending card names the change ("The Unbound Elements").
  - Back in the Hub, a card announces it, and Tomix and the League board each get a line.
  - The modifiers menu gains an "Infused stages" chance row, and the glossary an entry.
  - Until it's unlocked, the glossary can tease it ("Beat the Alchemist's true form to find out what happens when the elements are freed").
- **The stage:** a pair per stage, for example Fire + Ice or Earth + Thunder, picked from the run seed like Chaos stages. Never the stage's own element twice; the stage's own element is usually one half.
  - **Tiles:** the 1.1.13 two-tone colours (first element in the shadows, second in the highlights) over the stage, using the variant-stage tile recolour.
  - **Title and board:** "Infused Fire / Ice Ruins". The loading board square shows both element icons side by side, on a two-tone square.
- **Enemies:**
  - Humanoids and giants get both elements' looks and skills: giants install both elements' skill sets, regular enemies take one arcana of each.
  - Attacks alternate between the two elements, the way dual infusion does, using the existing per-attack conversion.
  - Elemental blobs, ghouls, coffins and cyclops show the two-tone look and switch element per attack.
  - The Infused elite trait could become "Fused" here: both elements at once on its hits.
- **Rivals and fights:**
  - The stage's rival is a dual wizard with dual arcana (the Archon dual kit exists).
  - Special mini-bosses match the pair.
  - That section's Council member can be dual-infused (the infused Council exists for one element).
- **Rewards:**
  - Arcana drops and the merchant lean toward dual versions of the stage's pair, which unlock both singles.
  - Better gold, like Chaos stages.
  - Clearing one could count toward a bounty kind ("Clear an infused stage").
- **Hints and states:**
  - A stage-entry card explaining the pair: "Infused stage: Fire and Ice merged. Enemies use both elements; drops lean toward Fire / Ice versions."
  - A run-summary line, a League board record ("infused stages cleared"), and a glossary entry.
- **Reuses:** the variant-stage pipeline (plan, tile recolour, enemy arming, rewards, board marks), ElementalGiants, ElementalNeutrals, Grudges.DualKit, the infused Council, EliteMark, the two-tone ramp.
- **Open questions:**
  - How often per run (one per run at most to start)?
  - Do Radiant and Prism ever join a pair?
  - Should a later step let the player choose a pair, for example at the League board?

#### 3. Rubedo: True Fusion (L) — built in 2.2.0 🧪
**Decided:** the Mirror asks for every equipped arcana Pure, signature included (signatures can now be infused); the Pure board square shows the Chaos symbol mirrored, in white; enemy Pure attacks cycle the elements. Final reward: the **Philosopher's Robe** (crimson and gold; Pure arcana get full status chance and the +10% bonus). Built in 2.3.0 too: Purified Council members on Pure tiers, Pure comments from rivals and Archons, Rubedo looks for Pure arcana in the Philosopher's Robe, and **the Philosopher** (the true final boss) with its reward, **the Philosopher's Stone** relic.
*In alchemy, Rubedo (the reddening) is the last stage of the Great Work: the Philosopher's Stone, opposites fully united. Here it's the Alchemist meeting a wizard who has mastered Pure arcana, and the world that follows.*

**The idea:**
- The Primordial Alchemist notices Pure arcana.
- A wizard who comes to it carrying only Pure arcana, in its own robe, makes it answer in kind: a fourth phase where it fights with Pure arcana too.
- Beating that phase makes it declare that the elements have achieved true fusion. That unlocks **Pure stages**, where enemies can use any arcana.

**A. The Alchemist notices Pure arcana (S)**
- Its intro monologue already comments on one dual or infused arcana and your main element (WhiteAlchemist.Monologue). It gains Pure lines, chosen in order:
  - **Some Pure arcana:** "You've made something white of it. Let's see if it holds."
  - **Every equipped arcana Pure, but no White Mantle:** "All of it purified... yet you hide it under someone else's robe."
  - **The Mirror** (every equipped arcana Pure *and* the White Mantle worn): "You wear my robe. You carry my work. Then you'll face all of it."
- Gear reactions get a White Mantle + Pure line, and rivals and Archons get one passing Pure comment each.

**B. The Mirror: its fourth phase (M)**
- **Condition (decided below):** every equipped arcana that can be Pure is Pure, and the White Mantle is worn. Signatures don't count; basic and dash do. That makes it a real collection goal.
- **When:** after the true form (third phase, at 25%), at about 10% health, it stops, speaks, and becomes **the Pure Alchemist**:
  - its true form's element cycling ends and its look goes fully white, with a brighter aura;
  - it heals to about 45%;
  - the arena turns white, then gold-red as the phase goes on (the ArenaTint pass).
- **Its arcana become Pure:** white attacks, and each hit strikes with the element *you* are weakest to (the same weakness pick, run against the player's health). Robes and resistances matter: a Primordial robe makes you resist its element, so it picks another. It also uses Pure signatures (the two weakest elements at once).
- **From then on:** once the Mirror has been triggered, every later true-form fight also gets the fourth phase, whatever you carry (as you asked). The Mirror lines only play when the condition is met again.
- **Victory:** last words ending "...and so the elements have achieved true fusion." The ending card reads **"True Fusion"** and unlocks Pure stages (progress flag `elements.fused`). The first such victory could also count on the League board and the run summary ("The Great Work is complete").
- **Hints:**
  - After the true-form victory, a Hub card or a Tomix line points at the next step ("It watched your Pure arcana. Bring it nothing but Pure, in its own robe...").
  - The glossary teases it until unlocked.

**C. Pure stages (L)**
- **Roll:** like Infused stages, a share of the variant stage roll once unlocked (modifiers menu row, config share).
- **Look:**
  - Tiles, decorations and lights on the Pure ramp: pearl white with soft shadows, a little of the original kept.
  - Titled "Pure ...".
  - The loading-board square is white with the Chaos symbol recoloured onto the Pure ramp (or a small ring of every element's icon, to decide).
- **Enemies:**
  - Humanoids get one arcana from *any* element, giants two.
  - Their attacks are Pure: each picks the element the player is weakest to, with that element's status at a reduced chance. Without a weakness they cycle through the elements.
  - Two-tone looks don't apply: bodies and attacks are white with a touch of the element they last used (the Pure tint from 2.1.0).
  - Elemental blobs, ghouls, coffins and cyclops cycle elements per attack.
- **Rival:** a Pure wizard: all its arcana Pure, wearing a white robe.
- **Council:** that section's member is **Purified**: white, its attacks Pure, and its echoes drawn from every element.
- **Rewards:** the best of the variants. Chaos-level gold and drops, and infused drops twice as common in any element. Each infused pickup also gets you closer to Pure versions, since it unlocks that element's version for that arcana.
- **Balance knobs:** status chance on enemy Pure attacks (start at 50% of normal), and arcana cooldown for regular enemies (x1.6, as Chaos). How often Pure stages appear sits below Infused by default.

**Decisions to confirm:**
- **Mirror condition:** all equipped non-signature arcana Pure (basic and dash included) plus the White Mantle (my recommendation), or only your three standard arcana Pure plus the Mantle (easier).
- **Pure stage board icon:** the Pure-coloured Chaos symbol, or a ring of every element's icon.
- **Enemy Pure picks:** against the player's weakest element (my recommendation, so robes matter), or always cycling.

**Reuses:**
- WhiteAlchemist.Monologue, GearReaction, ChampionPhase and AlchemistTrueForm (the phase pattern), ChampionEpilogue, ArenaTint.
- Albedo's weakness pick and DualSignature for enemy-side Pure, the "Pure" ramp and Pure tint.
- The variant pipeline from Infused stages (Split share, tiles via RampKey, CastPool, TintBody, board marks, Council hooks).

**Size and order:** A is small; B is medium (one more phase on the existing true form); C is large but mostly mirrors Infused stages. Order: A and B together (one release), then C.
#### How they fit together
Pure versions are the personal goal (finish an arcana's collection). Infused stages are the world-changing reward (finish the Alchemist). The two feed each other: infused stages drop dual versions of their pair, which speeds up Pure unlocks. Together they make the post-game loop: collect, master, then face a world where the elements mix freely. Suggested order: Pure versions first (self-contained, mostly reuse), then infused stages (larger, touches stage generation).

### Alchemy arcana: next steps 💬
*Written for 2.4.50, updated for 2.4.51. Today there are nine Alchemy arcana: Transmutation Circle, Element Theft, Great Work, Distillation Flask, Homunculus Mimic, Decomposition, Citrine Absorption, Rebis Tether and Echo of the Last Run. Each has its own unlock: a boss, a trial count, Tomix versions, a relic, the Echo. Only Great Work needs Azoth.*

**Built in 2.4.51:** the Alchemy page opens with the first win over the Primordial Alchemist (its arcana sit on the Chaos page until then). The Alchemist rival is in, with enemy versions of six alchemy arcana (AlchemyPorts.cs), including a new one, Projection.

#### 1. Gate them behind Azoth? Recommendation: no. Gate their Rubedo forms instead.
- **Why not gate the arcana:**
  - Azoth is the deepest post-game fight: Rubedo, the Mirror, Pure arcana everywhere. Gating all nine there means most players never see the Alchemy page.
  - Several unlocks are the reward for a specific fight (Citrinitas, the Rebis, the Homunculus, the Echo). They lose that meaning if they all wait for Azoth.
- **What fits the lore better:**
  - **The page (built in 2.4.51):** the Alchemy page appears once you first beat the Primordial Alchemist ("you learned alchemy from the one who invented it"). Before that, its arcana are filed on the Chaos page.
  - **Each arcana:** keeps its own unlock.
  - **Rubedo forms (M):** beating Azoth unlocks a crimson-and-gold upgrade for every Alchemy arcana, chosen at Tomix like a version. It's stronger, and it adds one rule, listed per arcana below. This is the "only after the Philosopher" layer, and the Philosopher's phase previews it (part 4).
- **Rubedo forms, one line each:**
  - **Transmutation Circle:** your hits inside it are also Pure (they strike each enemy's weakness).
  - **Element Theft:** the stolen element also becomes a resistance for you while it lasts.
  - **Great Work:** each element's burst leaves its status field on the floor.
  - **Distillation Flask:** the flask splits into three smaller flasks on landing.
  - **Homunculus Mimic:** the hand's copies inherit your infusions and Pure.
  - **Decomposition:** an enemy it kills drops an essence (part 3) or a gold shower.
  - **Citrine Absorption:** absorbed projectiles come back as gold orbs in their original element.
  - **Rebis Tether:** linked enemies also share statuses.
  - **Echo of the Last Run:** the Echo uses your last run's signature once.

#### 2. A visual boost for Pure versions (S–M). Recommendation: yes, cheap with AlchemyArt.
Pure versions today: a white recolour, cycling element accents, an aura while casting. Add pixel alchemy that only Pure versions have:
- **Cast:**
  - A small one-ring circle (AlchemyArt.Circle, Node design, about 0.5 units) flashes under you.
  - Its centre glyph is the element the arcana last exploited, so you can read what it's adapting to.
- **Hit:**
  - That element's glyph pops over the enemy for a moment.
  - Pixel sparks in that element's palette (AlchemyArt.Motes with Of(element)).
  - Weak hits (multiplier above 1) also get a short crack line, like the game's crit feedback.
- **Projectiles:** a faint white-gold mote trail, one mote every 0.08s at most.
- **Signature:** a two-glyph circle for the target's two weakest elements, with an arc between them on the hit.
- **Rubedo (the Philosopher's Robe):**
  - All of the above in crimson and gold (AlchemyArt's Rubedo palette, already the default).
  - Plus a rare "Stone" glint: a 4-point star on about one hit in five.
- **Performance:**
  - At most one cast circle per cast and three hit pops per second.
  - Nothing at all while more than about 40 AlchemyArt effects are alive (Steam Deck).

#### 3. More ideas for the Alchemy element
**What Alchemy means as an element (the design rule):**
- Every Alchemy arcana **transmutes** something you can see change: the floor into a weapon, an enemy into gold, their attacks into yours, two elements into one.
- And it's **flashy**: each has one showpiece moment drawn in pixel art (AlchemyArt), where the change happens on screen. The circle always draws itself first: that's the warning on the enemy side, and the wind-up on yours.

**Built in 2.4.52 (ExpansionWave4.cs, TransmuteArt.cs):** Projection, Chrysopoeia, Stone Fist, Conjunction, Sublimation, the Red Lion, and Tria Prima. Tria Prima took Reversal Circle's place: Reversal was too close to Ice Bulwark (reflects projectiles) and Citrine Absorption (absorbs them).
- **Tria Prima:** salt, sulphur and mercury orbit you, freezing, burning and slowing what they touch, then form a triangle and detonate.

The designs below were the brief.

**New arcana (2.4.51 rework: transmutation first, each with its showpiece):**
- **Projection (M; enemy version built for the Alchemist rival):**
  - **Transmutes** enemies into gold.
  - The Stone's dust thrown in a widening cone. Enemies hit are gilded for about 2s: gold, slowed, taking +20% damage. One that dies gilded bursts into coins (the game's gold drop).
  - **Showpiece:** a glint sweeps down each gilded sprite.
  - **Signature:** a coin-shaped array slams down. Everything in it is a gold statue for 1.5s, then shatters into coins.
- **Chrysopoeia (M, cast twice):**
  - **Transmutes** lead into gold, in two claps.
  - The first cast turns enemies in a circle to lead: grey, heavy, slowed.
  - Casting again within 3s turns the lead into gold: each leaded enemy bursts in a gold nova, chaining from one to the next.
  - **Showpiece:** grey creeping up the sprites, then the chain of gold flashes.
- **Stone Fist (M):**
  - **Transmutes** the floor into a weapon (the classic hands-to-the-ground clap).
  - A giant pixel stone hand rises out of a circle where you aim and slams down; the floor cracks into a line of spikes from the impact.
  - **Signature:** two hands rise on either side of the target and clap together.
- **Reversal Circle (M):**
  - **Transmutes** enemy attacks into yours.
  - A circle at your feet for 3s. Enemy projectiles that cross it stop mid-air, flash white, take the element of your strongest arcana, and fly back.
  - **Showpiece:** the projectiles hanging in a ring of arcs, recolouring, then launching together.
- **Conjunction (M):**
  - **Transmutes** your last two elements into one.
  - A beam of two element colours braided in a helix, hitting with both statuses.
  - **Signature:** a third strand in your third element.
- **The Red Lion (L, a summon):**
  - **Transmutes** your fire into a beast (the Red Lion is sulphur, in alchemy).
  - A crimson lion drawn in flame arcs leaps along a line of three circles, mauling what's in each, and roars a fire field where it lands.
- **Sublimation (M, a dash):**
  - **Transmutes** you into vapour.
  - You turn to white mist (invulnerable, passing through enemies) and re-form further on. Enemies you passed through take the status of your last element.
  - **Signature:** the mist rains that element behind you.
- **The Four Colours (L, a signature-only showpiece):**
  - Each cast advances a stage for the run: Nigredo (black: decay, slow), Albedo (white: cleanse and a small heal), Citrinitas (yellow: gold orbs), Rubedo (red: a large crimson blast).
  - The stage resets at the start of each run.
- **Smaller ones:**
  - **Prima Materia (S, a basic):** a white-gold stream in the element of your last arcana.
  - **Alkahest (M):** a solvent beam that strips shields and armour.
  - **Athanor (M):** a furnace your hits feed; it releases one blast per element fed.

**Systems:**
- **Essences (L):**
  - Elemental enemies you kill sometimes drop an essence of their element: a small orb, shown as pips by your HUD, holding up to 6.
  - Alchemy arcana can spend them for a stronger cast (Distillation uses your essences instead of your build's elements; Great Work bursts once per essence).
  - This gives Alchemy a resource of its own. It's the biggest of these ideas, and the most "alchemist".
- **Alchemist's Journal (S, already in the backlog):** a page per Alchemy arcana with a line of lore, its unlock hint, and its Rubedo form once known.
- **Relic set (S):** carrying two or more of the alchemy relics (Catalyst, Mercury Vial, Retort, Salt of Saturn, Sal Ammoniac) gives Alchemy arcana −15% cooldowns.
- **The Alchemist rival (built in 2.4.51):**
  - **When:** once the page is open, a Medium or Hard rival portal sometimes holds an adept who read the Alchemist's notes (config `RivalWizards.AlchemistRivalChance`, 0.1; test key Alt+M).
  - **Look:** a white-and-crimson robe with the philosopher's stone on its back.
  - **Kit:** Projection and the Great Work (its signature) always, plus two of Decomposition, Transmutation Circle, Distillation Flask and Citrine Absorption.
  - **Prize:** a chest and an Alchemy arcana you've unlocked.
  - **Next:** beating it could teach Projection as a player arcana.

#### 4. Groundwork for an Azoth phase that only uses Alchemy arcana
**The blocker:** every Alchemy arcana is written for the player.
- Its cast takes a `Player`.
- It finds targets with X.Around / X.Nearest, which return enemies.
- It deals damage through AlchemicalArcana.Hit(p, …), owned by the player.

**Steps 1 and 2: done in 2.4.51, as separate enemy ports.** Rather than rewriting the player's versions, AlchemyPorts.cs rebuilds them for enemies (the way ArcanosArts rebuilds Arcanos' arcana). Rivals, allies and bosses cast them through the shared cast state; their hits go through EnemyArcana.ReOwn, so an ally's land on enemies.
- **Ported:** Projection, Decomposition, Transmutation Circle, Distillation Flask, Citrine Absorption, Great Work.
- **Their tells:**
  - Decomposition follows you for about 1s, then locks for 0.45s before breaking.
  - Great Work's six nodes burst in turn, with gaps to step through; its heart bursts last.
  - Transmutation Circle traces for 0.8s before the floor turns.
  - Flasks land on small circles drawn during their flight.
  - Citrine Absorption shows its gold circle while it eats your projectiles.
- **Still to port for the full phase:** Element Theft (sealing one of your arcana), the Homunculus copies with a Rebis tether, and Echo of the Last Run fighting for Azoth.

**Step 3: the Magnum Opus phase (M).**
- **When:** between Solve (50%) and Coagula (20%), at 35%. Azoth stops, draws a giant array across the arena (AlchemyArt, Hexad design) and says something like *"Let me show you the Work itself."*
- **Its rotation**, in the four colours:
  - **Nigredo:** Decomposition marks on you, and Element Theft, which seals one of your arcana for 4s ("it stole your Fire").
  - **Albedo:** Transmutation Circles that turn a third of the floor into an element field. Citrine Absorption punishes projectile spam: it eats them and throws back gold orbs.
  - **Citrinitas:** Homunculus copies of Azoth, Rebis-tethered to it. Damage to a copy is shared with Azoth; kill the copies to break the tether.
  - **Rubedo:** a Great Work finale, then Echo of the Last Run: your own last run's wizard, fighting *for Azoth*.
- **After that:** Coagula as today.
- **Reward:** the first win with the phase unlocks the Rubedo forms (part 1), so the fight teaches what you're about to get.

**Step 4: polish.**
- Phase title cards ("Azoth: Nigredo"…).
- A League board record.
- The Alchemist rival (part 3) already uses the same enemy versions.

**Suggested order (after 2.4.51):**
1. Pure visual boost: small, standalone, ships fast.
2. The Magnum Opus phase, on the ports that exist (plus Element Theft).
3. Projection as a player arcana, taught by the Alchemist rival.
4. Rubedo forms.
5. More new arcana (Stone Fist and Chrysopoeia first: the flashiest transmutations), and essences.

### Gilded arcana ✅ built in 2.4.56 💬
*All ten arcana and the three relics below are in (Midas Touch and Auric Cleaver as basics, Quicksilver Lance and Mint Step as dashes). Written for 2.4.55. Aurification today: the gold arcana's hits (and any arcana gilded at Tomix) turn an enemy silver at 3 stacks and gold at 6. A gold enemy that's frozen or a statue is brittle: the next hit shatters it for double damage, and triple gold on a kill.*

**Arcana that build stacks fast:**
- **Midas Touch (a basic):** a gold-gloved three-hit combo. Each hit adds 2 stacks, and the third shatters a brittle enemy.
- **Gold Leaf Storm:** a whirl of gold leaf orbits you. Every leaf that touches an enemy is a stack.
- **Crucible:** a pool of molten gold. Enemies inside gain stacks every second, and a gold enemy that walks out hardens into a statue.

**Arcana that make enemies brittle (hold gold enemies still):**
- **Golden Cage:** gold bars rise round a zone and trap the enemies inside. A caged gold enemy counts as frozen.
- **Quicksilver Lance (a dash):** you pass through enemies, leaving 3 stacks on each. Gold ones are flash-frozen.

**Arcana that cash in gold enemies:**
- **Philosopher's Hoard:** every gold enemy on screen collapses into coins at once, and the damage grows with how many there are.
- **Electrum Arc:** electrum is gold and silver alloyed. A shatter arcs lightning to every silver and gold enemy nearby, spreading stacks.
- **Golden Rain (signature-heavy):** ingots fall over an area, each adding stacks. They shatter brittle enemies in a chain.
- **Auric Cleaver:** a curved gold blade that boomerangs, shattering brittle enemies along its path and refreshing stacks.

**Relics:**
- **Gold Leaf:** silver at 2 stacks and gold at 5.
- **Electrum Coil:** every shatter also bursts the nearest gold enemy.
- **Touchstone:** gilded arcana also gain +10% damage on silver enemies.

**Synergies already working:** ice arcana freeze gold enemies into brittle ones, Tria Prima's salt included. Projection's coin and the Aurum Fist's giant slam make statues.

### Far future: necromancy 💬
*Superseded by the full plan in [EXPANSION_PLAN.md](EXPANSION_PLAN.md) (2.4.58): custom stages (the Athanor Works, the Ossuary), the 28-arcana Nigredo school with Doom, Corpse Bursts and Revenants, and custom Council art. The notes below are the first sketch.*

**The bridge into the mod:** Nigredo, the blackening. In alchemy, death and putrefaction come before every rebirth, so necromancy can come in as the dark first stage of the Great Work.

**What the existing tools already allow:**
- **Fallen enemies risen as allies:** XAllies and the minion setup handle allies. RecolorEngine twins give their sprites bone and ectoplasm palettes.
- **Bone and soul effects:** AlchemyArt and TransmuteArt can draw them as pixel art.
- **A Necromancer's robe:** RobeArt can repaint it.
- **A Necromancer rival or boss:** built like the Alchemist rival.

**Arcana ideas:**
- **Raise Dead:** the last enemies to die stand back up as ghostly allies.
- **Corpse Bloom:** corpses burst.
- **Bone Lance.**
- **Soul Harvest:** kills fill a soul gauge that empowers your next cast.
- **Ossuary:** a summoned bone wall.

**Ties to what exists:** the Homunculus and the Echo are already "life made by alchemy". A Nigredo page could sit beside Alchemy, opened by beating a Necromancer.
### Set aside ⏸
- Variant stage hazards (stages are built around their own hazards).
- An ailment bridge to WoL Arcanos (its ailments are tied to specific arcana, not elements).

---

## 3. To confirm in play
- Special mini-bosses count for clearing the stage (especially the Conclave's hidden Archon); the five new Bestiary fights behave (turrets and golems as bosses, Blinking archers).
- The Eye Court's orbs circle smoothly; the Large Mimic behaves outside chest rooms.
- Gold economy: elite gold, thieves, specials, bounties, trials, league bonuses and tournament prizes, against infusion costs.
- Anchored's pull feels fair; rival voice lines' timing; dual icons read well at small sizes.
- Real relics on rivals all activate cleanly (watch the log for "could not wear").
- 1.1.x checks:
  - **Nocturne:** the menu opens straight away when free; each preset changes the shuffle as described.
  - **Primordial Alchemist and Mantle:** white body and aura; one comment in its intro; the Mantle whitens your wizard and its cooldown bonus takes effect.
  - **Final room:** no Sura or Sura bar at any point; the castle recolour looks right (white floors not too bright) and doesn't hitch (log `ARENA tint ... ms`); the victory and ending play after a champion (log `FINAL victory declared`).
  - **Team match:** the ally attacks and is attacked; the intro shows all four before the fight.
  - **League board:** the prompt shows at the central statue.
  - **Robe icons:** in the robe's colours (log `ROBE icon from ...`).
  - **Elite ghosts / after-images:** no box, and they still fade.
  - **Primordial robes:** unlock after an Archon (log `ROBES unlocked`), appear in the wardrobe, recolour you with an aura; the element's arcana cool down faster and hit harder.
  - **Grandmaster's Robe:** in the wardrobe at Grandmaster; extra damage on rivals, the Council and Sura only.
  - **True form:** at 25% after the Transmuted phase, only with every robe (Alt+7 to test); forms change every 9s with their colours and arcana (log `ALCHEMIST form:`).
  - **Tomix:** appears beside Tomi in the Hub and at the merchant in runs (log `TOMIX is here`), gold, name over his head; his book infuses / switches versions, Tomi's doesn't; the journal opens with J / pad Interact and pages work on a pad.
  - **Conversations:** you're paused, Confirm skips; no attacks during the Alchemist's intro.
  - **Epilogues:** the last words and the ending card after a champion (log `FINAL epilogue`), then the exit portal works.

---
## 4. What shipped in 1.0.0

- **Enemies:**
  - ✅ elemental giants
  - 🧪 elemental Coffin Knights, Cyclops, blobs and ghouls
  - 🧪 twelve elite traits with gold by risk
  - 🧪 six special mini-bosses (Giant Cyclops, Mimic King, Cyclops Eye Court, Elemental Conclave, Hive Mother, Gravewarden) with armour and stun phases, matching the stage
  - 🧪 enemies casting real player arcana
- **Stages:**
  - 🧪 Chaos stages
  - 🧪 Radiant and Prism stages with WoL Arcanos
  - 🧪 the tier's Council member corrupted to match
- **Rivals:**
  - ✅ rival wizards in starting-room portals, with difficulty that scales with the run
  - 🧪 the Echo of your last run
  - 🧪 rematches
  - 🧪 Archons and dual-infused arcana
  - 🧪 every relic, cursed included (holder-only ones run for real)
  - 🧪 voice lines
- **Final boss:**
  - 🧪 elemental Archons and the Chaos Sovereign in place of Sura
  - 🧪 corrupted and infused Council members
- **Infusion:**
  - 🧪 Tomi at the merchant, with shelf sacrifices
  - 🧪 dual infusion
  - 🧪 permanent unlocks with original-element pairs
  - 🧪 random run duals and Nocturne's shuffle
  - 🧪 rare pre-infused drops and stock
  - 🧪 infusion trials
- **Run extras:**
  - 🧪 bounties
  - 🧪 the modifiers menu (F1 in the Hub)
- **WoL Arcanos (optional):** Radiant and Prism content, enemy versions of its arcana, its unlock rules respected, its icons and effects reused.

---

## 5. Test hotkeys (config Debug.Hotkeys = true)

Turning the hotkeys on also turns on **test mode**: nothing is saved this session (mod progress files, the game's arcana unlocks, the final Chaos arcana), and every mod robe is in the wardrobe. Most keys work only inside a run. The jumps need a regular stage (not a boss floor).

### Always available (not debug keys)
| Key | What it does |
|---|---|
| F1 (Hub) | Modifiers menu |
| F2 (Hub) | Rival League board (also: Interact at the big wizard statue) |

### Final room (jumps there from a run)
| Key | Who you fight |
|---|---|
| Alt+3 | The Primordial Alchemist |
| Alt+7 | The Primordial Alchemist with every Primordial robe (its true form) |
| Alt+4 | An Archon (or the Chaos Sovereign) |
| Alt+P | Azoth, the Philosopher |
| Alt+C | Citrinitas, the Yellowing |
| Ctrl+Shift+F12 | Whatever this run rolled (Sura or a champion) |
| Alt+O | During a final fight: the champion to just under its next phase (second phase, true form, the Pure Alchemist / Azoth's Coagula); after the last, 1 HP |

### Council (jumps to this section's Council from a regular stage)
| Key | What it does |
|---|---|
| Ctrl+F12 | Jump to the Council fight (its variant if it has one, else Chaos) |
| Shift+F12 | Cycle the Council mode for every fight (normal / Chaos / Radiant / Prism / Purified / infused) |
| Alt+S | The Shade in the Master's place |
| Alt+Y | Ouroboros (normally only the last Council fight, the third section's) |

### Rival portals (open beside you)
| Key | What it does |
|---|---|
| F11 | A rival duel (cycles elements) |
| Alt+1 | Tournament (Alt+F9 does the same, but NVIDIA's recorder often takes it) |
| Alt+2 | Team match (also Alt+F11) |
| Alt+B | The Rebis |
| Alt+M | An Alchemist rival (2.4.51) |
| Alt+5 | A Hard portal that always holds an Archon |
| Alt+F5 | A rematch |
| Alt+F10 | The Echo of your last run |
| Ctrl+Shift+F11 | Record your current loadout as the Echo |

### Mini-bosses, giants and elites (beside you)
| Key | What it does |
|---|---|
| Ctrl+F5 | The next special mini-boss (cycles all twelve) |
| Alt+H | The Homunculus |
| Alt+K | This tier's Council fight, plain (from a stage of a run): test the Council arcana and Echoes against the real Master |
| F8 | The next giant (ends with the Giant Cyclops) |
| F10 | Re-roll the nearest giant's element |
| Ctrl+F7 | Make the nearest enemy an elite (traits in turn) |
| Ctrl+F6 | An infusion trial portal (elements in turn) |

### Stages
| Key | What it does |
|---|---|
| Shift+F11 | Cycle this stage's variant (off / Chaos / Radiant / Prism / Infused / Pure) |
| Ctrl+F11 | Skip to the next stage |
| Alt+- | The Unbound Elements on / off (Infused stages possible) |
| Alt+= | Rubedo on / off (the Alchemist's fourth phase always on, Pure stages possible) |

### Infusion, versions and robes
| Key | What it does |
|---|---|
| Alt+0 | Pure pack: every equipped arcana Pure (signature too) |
| Alt+A | Drop every expansion arcana (the 22 from EXPANSION_COMPENDIUM.md) around you; Alt+R unlocks them in Tomi's book for the session |
| Alt+L | Drop every infusion relic around you |
| Alt+8 | Dual signature pack: a dual arcana of each element whose signature you own, as cards around you, with the meter full |
| Alt+9 | Fill the signature meter |
| Alt+F8 | Infusion pack: a random version unlocked for each equipped arcana, then Nocturne's shuffle |
| Ctrl+F8 | Tomi beside you |
| Ctrl+F10 | Infusion look preview on your own arcana (cycles elements) |
| Alt+R | Every mod robe in the wardrobe on / off (on by default in test mode) |

### Run helpers
| Key | What it does |
|---|---|
| Alt+6 | Instakill on / off (every enemy at 1 HP) |
| Alt+F7 | +500 gold |
| Alt+F6 | One step of this run's bounty |

### Developer dumps (log)
| Key | What it does |
|---|---|
| F5 | List the enemies |
| F6 / F7 / F9 / Ctrl+F9 | Palette cycle, nearest enemy, element palettes, arcana visuals |

### Suggested test order for the newest content
1. Alt+0 (Pure pack) or Alt+F8 (infusion pack) so you have versions to drain.
2. Alt+S from a stage: the Shade. Stand in a purple pool: your arcana should hit plain, the HUD icons go back to normal and you pulse violet. Beat it: the Master's chest and the exit appear, plus a fused / dual arcana.
3. Alt+Y from a stage: Ouroboros. Three members in turn, then two trading elements every 8s. Beat it: a gold chest, the Master's chest, the exit.
4. Alt+C: Citrinitas. Hit it with two elements twice each: two orbs, two cards. Beat it: its last lines close on their own or with Confirm, then the ending card.
5. Alt+H: the Homunculus (extra chest and a guaranteed version). Alt+B: the Rebis.
## Bosses built in v2.3.18
The Shade (Council replacement, poison pools drain infusions), Citrinitas (final room, absorbs elements, orbiting ring) and Ouroboros (the Council members in turn, the last two trading elements) are in. Check in game: the Shade's transparency and pools, Ouroboros' members leaving their intro (log `OUROBOROS nudged`), Citrinitas' orb ring.

## Game modes: how they meet the mod (Alchemical Rush and Hard Work built in v2.4.1)
The game has two modes beside normal runs (wiki: Category Game modes): **Boss Rush** (Sir Goodspeed, 10 gems after 3 Council wins: 11 floors, mini-boss and Council member alternating, Sura last, fixed shop rooms around each mini-boss floor) and **Hard Mode** (Mah-Linda, 10 gems: every enemy acts as if on the third floor; Council members chain more attacks).

### Today
- **Boss Rush:** most of the mod stands down (`Level.isBossRushMode`): no variant stages, no variant / infused Council members, no Shade or Ouroboros, no rival or trial portals, no elites, no special mini-bosses, no Echo recording, no elemental Coffins / Cyclops. Still on: elemental giants on the mini-boss floors, your infusions and Tomix choices (starting loadout), Tomix at Iris' shop, the version roll on drops, the final-champion roll on floor 11, robes.
- **Hard Mode:** nothing reads it. The game's own harder enemies apply to ours too (giants, coffins, borrowed skills), but the mod's own rolls (rival tiers, Council variants, elites, versions) follow the section, not the mode.

### Built in v2.4.1 (toggles in the modifiers menu; not built: the Boss Rush bounty, the Hard Mode cosmetic, and Citrinitas / Azoth odds in Hard Mode, since the final champion is rolled in the Hub before Hard Mode starts)
- **Boss Rush, "Alchemical Rush":** the mini-boss floors draw from the special mini-boss pool (each one once, the Homunculus included); the Council floors can be variant, infused or the Shade, and the last Council floor can be Ouroboros once the elements are free; floor 11 rolls the final champions (Citrinitas, Azoth...). Iris sells versions on the rarity roll. A League bonus for clearing it, and a bounty that only appears in Boss Rush.
- **Hard Mode, "Hard Work":** the mod's rolls lean harder to match: rival tiers one step up, elites x1.5, variant stages and Council variants more likely, the Shade and Ouroboros more likely, Citrinitas / Azoth more likely in the final room. In return the version roll pays more (fused / dual / Pure shares x1.5) and League points +1. A Hard Mode win could count toward a cosmetic (a gilded trim on the Grandmaster's Robe).
- Main runs stay the main runs: both modes only borrow systems that already exist, with their own toggles in the modifiers menu.
