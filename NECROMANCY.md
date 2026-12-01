# Necromancy: theme and building guide

The reference for anything necromantic: new arcana, the Ossuary stage (necromancy's stage swap), its enemies, giants and bosses. It covers the theme, how the systems fit together, the art rules, and the traps already found. Alchemy's theme is summed up at the end for contrast, so the two schools stay distinct.

---

## 1. The theme

**Necromancy is the Nigredo:** alchemy's first stage, the blackening. Matter has to die and rot before it can be remade. In the lore it's the shadow of the Great Work: the Necromancer (Vesper) studied under the same masters as the Alchemist, and stopped at death.

**It plays as a cycle:** you mark the living, they die, and death works for you.

| Pillar | Means | In play |
|---|---|---|
| **Doom** | the mark of death | Necromancy hits stack Doom. At 3 stacks (2 with Grave Dust) an enemy is Doomed: a skull floats over it. |
| **Rise** | death serves you | A Doomed enemy you kill comes back as a **Revenant**, a ghost of itself on your side for a few seconds, then it bursts. This is the default. |
| **Burst** | death spreads | Some arcana make a Doomed death a **Corpse Burst** instead: a necrotic blast that Dooms what's round it, so packs chain. |
| **Rot** | corruption of what's pure | Gold and silver (the alchemy arcana's marks) rot under necromancy for extra Doom. Fusing at Tomix rots an arcana: it turns green and its hits Doom. |

**Tone:** regal and grim, not gory. Bone, iron and gold trim; green soul-fire; violet dark. Death here is a power you command, not a horror you suffer.

### Colours (always these)

| Name | Use | Values |
|---|---|---|
| **Violet / Doom** | darkness, smoke, Doom, circles | `NecroArt.VioletRamp`, the `Necro.Doom` palette, `Necro.Violet` |
| **Ecto green** | soul-fire, eyes, souls, Revenants, sparks | `NecroArt.EctoRamp`, the `Necro.Ecto` palette, `Necro.Green` |
| **Bone** | skulls, hands, scythe, horns | `NecroArt.BoneRamp`, the `Necro.Bone` palette, `Necro.BoneWhite` |
| **Iron / steel** | bells, helms, gates | `NecroArt.SteelRamp` |
| **Old gold / bronze** | regal trim only (bands, crests) | `NecroArt.BronzeRamp` |
| **Rot green** | rotted (fused) arcana | the "Rot" ramp in `ElementRamps` |
| **Spectral teal** | ghost bodies (`GhostSkin`) | the `GhostSkin.Ramp` |

**Rule:** green is life-after-death (souls, eyes, fire); violet is death itself (Doom, smoke, the dark). A necromancy effect should carry both. Never use plain red blood or the Chaos purple-pink.

### Motifs
Skulls (eyes always burn green), grasping bone hands, tombstones and grave dirt, bells (the death knell), scythes, chains, candles, tar and black ooze, green portals, the black sun (the eclipse is Nigredo's emblem), horns on anything regal.

---

## 2. The systems (code map)

| What | Where | Notes |
|---|---|---|
| Arcana definitions | `ExpansionWave6.cs` `Defs` | `ExpansionArcana.D(id, name, element Chaos, state type, cooldown, icon base, "Chaos", unlock, unlock text, 0, desc, sig desc)`. IDs are `AlchemicalX<Name>` (the `Alchemical` prefix is required). |
| The ID list | `ExpansionWave6.Ids` | Membership: Doom, the page, the hidden list. Add every new arcana here. |
| What each arcana does | `X6.Cast` → one static method or coroutine per arcana | Chained after the gilded wave (`X5.Cast` default → `X6.Cast`). |
| States | `XState` (spell), `XBasicState` (basic), `XDashState` (dash) | One small class per arcana. |
| Doom | `Necro.OnHit` (from `ExpansionDamagePatch`), `NecroDoom.Add(e, n, fate)` | Any hit whose skillID is in `Ids` adds 1 Doom. Arcana in `Necro.bursters` set Burst; all others set Rise (the last hit decides). |
| Death | `NecroDeathPatch` → `Necro.OnDeath` | Records a corpse, then Rise (up to `Necro.Cap` = 6 Revenants) or Burst. |
| Corpse Burst | `Necro.Burst(p, id, at, r, dmg, big)` | The game's explosion (Chaos), a skull puff, sparks, hit-stop. It's a player hit, so it Dooms too. |
| Corpses / souls | `Necro.Corpses`, `Near`, `Take`; `SoulWisp` | Kept 20s. Souls are shown while an arcana in `soulUsers` is equipped. |
| Revenants | `Necro.Raise` (a corpse), `RaiseKey` (any prefab key; the horde, outside the cap, up to 14), `RaiseGiant` (a Super Knight) → `Necro.Spawn` → `Revenant` | `Revenant`: `Owner`, `Until`, `Elite` / `Weak` / `Giant`. |
| Ghost look | `GhostSkin` (`NecroGhost.cs`) | Repaints any palette-indexed enemy's frames as a ghost. It works on its own: put it on a **hostile** enemy for stage ghosts. |
| Who Revenants hit | `RevenantCollisionPatch` (`Necro.cs`) | See the traps in section 4. |
| Skeleton allies | `Necro.Skeleton(p, at, secs, sig)` | The game's own SkeletonMinion prefab, set up like Summon Skeleton. |
| Rot (Tomix) | `NecroInfusion`, `NecroRotIconPatch`, `NecroRotAttackPatch` | Cleared with `Infusion.Clear`. |
| Relics | `AlchemyRelics.cs` (Grave Dust, Black Candle, Bone Charm; `Necro` flag), `NecroRelics.Holds` | |
| Robe | `NecroRobe` (LegendAPI outfit), `RobeArt.Necromancer` | Revenants last ×1.4; any kill rises 15% of the time. |
| Book page | `NecroElement` (a LegendAPI element), `AlchemyPage` / `AlchemyBook` | It opens with `Necro.Open` (necromancer.wins > 0). |
| The enemy side (rival kit) | `NecroPorts.cs` ("N:" ports: Darts, Hands, Raise, Toll), routed in `AlchemyPorts` | **This is how stage enemies get necromancy attacks.** |
| The rival | `NecromancerRival`, `NecromancerBanter`, `RivalMode.Necromancer` | |
| Progress counters | `ExpansionProgress.Count("necro.doomkills" / "necro.bursts" / "necro.revenants")` | Unlocks read them with `P("...")`. |

### Making a new necromancy arcana (checklist)
1. **Theme check:** does it Doom, Raise, Burst or Rot? It needs at least one of the four. Pure damage with a skull on it isn't necromancy.
2. **Definition:** add a `D(...)` to `ExpansionWave6.Defs`, the ID to `Ids`, an `X...State` class, and a `case` in `X6.Cast`.
3. **Fate:** if its Doomed kills should burst, add the ID to `Necro.bursters`.
4. **Hits:** use `Hit(p, id, at, r, S(dmg))` (`X.Hit`: a player circle, gentle knockback, 1.2× radius). Use `Doom(e, n)` for direct stacks. Never call `NecroDoom.Add` on a Revenant (it refuses anyway).
5. **Art:** in `NecroArt`'s `#region pure`, add a getter through `Make` (lazy, cached), and a row in `tools/necro_preview.ps1`. Preview before wiring.
6. **Icon:** in `AlchemyIconArt` (use the necromancy ramps), plus a line in `ICONS.md`.
7. **Unlock:** use a necromancy counter (Doom kills, bursts, Revenants) or the Necromancer.
8. **Description:** one or two short sentences: what it does, and what Doom, Rise or Burst does. The signature line is a few words ("Bigger, stronger, lasts longer."). No flavour paragraphs.
9. **Enemy version:** if stage enemies should cast it, add an "N:" port in `NecroPorts`.

---

## 3. Art rules (match the game)

- **Style:** pixel art drawn in code, at the player's pixels-per-unit (`AlchemyArt.PPU`). Soft 7-tone ramps with dark same-hue edges, **never black outlines**. Light comes from the upper left, with dithered mid-tones (`Lit`, `EdgeDistance`, `Glow` in `NecroArt`).
- **Effects:** use the game's own white effect sheets, tinted, through `GildedFx` (`Slash`, `Sparks`, `Burst`, `Play`, `HitStop`, `Ghost`). Use pooled game effects through `X.Emit` (for example "ChaosGeiser", "FloorCraterMed").
- **Sorting:**
  - normal effects: `TransmuteArt.Sort` (player ± 6);
  - a whole-screen spectacle: `sortingOrder` 32000+ (Nigredo's darkening sits at 32000, its effects above);
  - floor decals: -32000.
- **Big moments** follow Nigredo's pattern:
  1. Anticipation (darken, gather, rise).
  2. A collapse.
  3. Hit-stop.
  4. Release (rings, geysers, shake).
  5. Something left behind (a pool, souls).
- **Performance:** sprite strips are built lazily (`Make(key, () => pixels, ...)`). Building a strip on every call lagged Grave Leap.
- **No copied game art is shipped.** Recolouring or repainting game sprites at runtime is fine (`GhostSkin`, `RobeArt`, `RecolorEngine`).

### Enemies drawn by us (`GraveKnightArt` is the template)
- **The recipe:** dump the enemy (Alt+D), find which palette slot is which body part (render each slot group lit on a frame), then write a design: new colours per slot, and per-frame edits that work in slot space (a skull face inside the visor's rim, torn hems, notches, rust patches, cracks).
- **Why slot space:** the frames stay the game's poses, so the animator, hitboxes and hit flash keep working, and every pixel is ours.
- **Tools:** `DrawnSkin` wears it. Preview every frame, original against the new, before wiring it (`tools/drawn_preview.ps1 -Art <X>Art.cs -Sheet <dump sheet> -Dump <folder>`).
- **Legibility:** keep the design readable on the crypt floor. Cold, lighter iron; bone highlights; green only for fire and glows.

### Derived enemies: repainting a game enemy (`GhostSkin`, now the placeholder and your Revenants' look)
- **How the sheets work:** enemy sheets are palette-indexed. A pixel's **red** channel is a colour slot; the material's `_Palette` holds the colours (2 px per slot). Change only the red channel and keep the others.
- **A new palette** recolours the whole enemy, while keeping the game's shader (hit flash, outline).
- **Repaint each frame** the first time it shows, and swap it in from `LateUpdate`, after the animator. Cache per sprite.
- **Slots:** most sheets use every slot, so new parts (eyes, rims, horns) borrow the existing slot closest in brightness. Unused slots, when there are any, get their own colours.
- **Styles (2.4.69):** a `SkinStyle` picks one ramp by brightness (ghosts) or three by material: `Metal` for greys, `Skin` for warm skin tones, `Ramp` for cloth. It also picks the new parts' colours and the repaints: `Fade` (no feet), `Rim` (glowing outline), `Ragged` (torn hem), eyes always. The styles are Ghost (your Revenants), Wraith, Shade, GraveKnight, BoneMage, Gravecaller and Plague. Add a style to `SkinStyles` for a new derived enemy. Per-enemy additions (a skull helm, chains) are the next step: add them as more repaint passes keyed by the style.

---

## 4. Traps already found

- **Mind Control and FFA:** the game's `Enemy.SetAffiliation(false)` gives an enemy the "EnemyOnly" category. Those attacks hit enemies **and every FFA hurtbox**, and every switched enemy wears one, so allies hit each other. `RevenantCollisionPatch` stops Revenants hitting each other, you and your summons, and stops your side hitting them. Any future switched or allied enemy needs the same guard.
- **Stale attack infos:** attacks set up before the switch (a state constructor, `InitComponents`) keep the "Enemy" target list, which hits you. The collision patch adds the enemy hurtboxes to such lists.
- **Summons on switched enemies** come back hostile. Revenants drop every "Summon" skill.
- **No damage numbers:** enemy-category hits show no numbers. Revenant hits turn `showDamageNumber` on.
- **Training dummies** reset their health, so test damage on a real stage. The log's `NECRO revenant blow / claw: ... its health A -> B` lines show whether damage landed.
- **Never Harmony-patch in Awake** (the project-wide rule).
- **Super Knight spawns** must set `GiantCyclops.Pending`, or the mini-boss swap may replace them (`Necro.RaiseGiant` does).

---

## 5. The Ossuary (necromancy's stage swap)

The plumbing was built in 2.4.69 (`NecroStage.cs`), with placeholder looks. It's test only (`NecroStage.Rolls` is false, Alt+G) until its custom art lands; the art plan is in `EXPANSION_PLAN.md` section 4. Alt+D dumps the stage's tile atlases and enemy sheets to draw against. It's a `StageVariant` (Necro), so the tiles, lights, title, board and rewards come from the variant framework; the swap's own file adds:
- **Arming** (`NecroStage.Arm`, from `ChaosEnemies.Arm` / `ArmRegular` and the late-spawn patch): a GhostSkin style by enemy class (`StyleFor`) with `OwnTint` on, plus one "N:" port (`PortFor`: Grave Hands for knights, Bone Darts for casters and archers).
- **Giants** (`NecroStage.ArmGiant`, from `ChaosGiants.Apply`): the Wraith style with horns, plus Death's Toll and Grave Hands.
- **Hostile ghosts** (`NecroStage.OnDeath`, from `NecroDeathPatch` before `Necro.OnDeath`): `NecroStageGhost`. Your Doom wins: a Doomed kill never comes back hostile.
- **The rival:** `RivalEvent` forces `RivalMode.Necromancer` on the stage.
- **The Council:** `ChaosRun.TierVariant` skips Necro, so the Council stays normal until the shifted Council exists.
- **Testing:** Alt+G makes the current stage Ossuary (`ChaosStages.ForceHere`). Shift+F11 cycles Chaos → Ossuary → ...

**Next:** the custom art in `EXPANSION_PLAN.md` section 4: the crypt tileset, props, enemies drawn by us (the Grave Knight first), the Bone Colossus, the Banshee and Bone Hound, and the Bone Wyrm Magus.

**Doom on the player?** Not built. If enemies should Doom you, use a separate player-side mark. `NecroDoom` assumes enemies.

---

## 6. Alchemy, for contrast

| | Alchemy (the Great Work) | Necromancy (the Nigredo) |
|---|---|---|
| **Idea** | transformation, perfection, union of opposites | death, decay, return |
| **Marks** | gilding, silver / gold (Aurified), transmutation | Doom, rot |
| **Colours** | gold, silver, white (Albedo), crimson (Rubedo), citrine | violet-black, ecto green, bone |
| **Motifs** | circles and glyphs (sulfur, salt, mercury), dragons, lions, coins, hands of gold | skulls, hands of bone, bells, scythes, portals, the black sun |
| **Payoff** | combos (silver → gold → shatter), infusion and dual versions | Revenants and chain bursts |
| **Shared** | both draw `AlchemyArt.Circle` circles: alchemy in gold, necromancy in Doom violet | |

When the two meet, necromancy **rots** alchemy: gold turns to Doom (Nigredo bursts gilded enemies). Keep that relationship one-way.
