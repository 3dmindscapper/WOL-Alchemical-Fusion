# Wizard of Legend 1 mod: Hybrid Bosses and Elemental Giants

Handoff from a chat session to code mode. Read this first, then `reference/`.

## Goal (the user's words, condensed)
- Make the **giant/large versions of regular enemies** have **elemental variants**. Currently, on normal difficulty they are always gray and non-elemental. The elemental variants should appear **on normal difficulty too**, not only on higher difficulty or in elemental zones. Variety is the point.
- Add **rival-wizard bosses** that reuse the player's assets and arcana, the way the final boss does. Sprinkle them through a run as events, and maybe add new final bosses.
- Everything uses assets already in the game ("clever re-use", asset flipping). The mod ships code only, no copied assets.
- User is new to modding and wants either working code or very specific steps. Casual, direct tone; push back honestly.

## Environment (confirmed)
- Windows. Game: Steam, `C:\Program Files (x86)\Steam\steamapps\common\Wizard of Legend` (not yet confirmed by a successful build, but the decompile header showed `...\Wizard of Legend\WizardOfLegend_Data\Managed\Assembly-CSharp.dll`).
- Mod manager: **r2modman**. BepInEx profile: `C:\Users\migne\AppData\Roaming\r2modmanPlus-local\WizardOfLegend\profiles\Default`. Log: `<profile>\BepInEx\LogOutput.log`.
- BepInEx 5.4.21, Unity 5.6.7, Mono CLR 2.0, so the plugin targets **net35**. HarmonyX is available (`0Harmony.dll` in `BepInEx\core`). LegendAPI 2.2.1 is installed (items, outfits, skills/arcana, elements, music; **nothing for enemies or bosses**).
- Project: git repo `Desktop\WOLHybridBosses\WOL-Hybrid_Bosses\` (GitHub `3dmindscapper/WOL-Hybrid_Bosses`) with `WolHybridBosses.csproj`, `Plugin.cs`, `ROADMAP.md`. `dotnet build` there copies the DLL into the profile's `BepInEx\plugins`. Builds confirmed working. The parent `Desktop\WOLHybridBosses\` only holds old bin/obj. v0.0.6 compiled cleanly; not yet run in game.
- `ROADMAP.md` is the user's feature plan (elemental mini-bosses, rival-wizard portal events, chaos stages, Arcanos/Radiance compat, final-boss pool, modded arcana). Keep it updated.
- Useful log filter (PowerShell): `Get-Content "$env:APPDATA\r2modmanPlus-local\WizardOfLegend\profiles\Default\BepInEx\LogOutput.log" | Select-String "Hybrid Bosses" | Out-File "$HOME\Desktop\hb.txt"` (output is UTF-16; convert before reading).

## Findings so far

### Player-clone approach is a dead end (for now)
Cloning the player GameObject and driving it from script failed:
- `Player.Start()` claims the HUD (`GameUI.ClaimLowerHUD` -> `StockSkillUI.RefreshUI` NRE).
- After spawning a clone, **the real player's** `TransitionToSkill` threw NREs (arcana charged but did nothing); `lowerHUD` and `inputDevice` were null on the real player. Cause not fully pinned down.
- Player arcana are nested `Player.SkillState` classes (204 of them, `Player+UseFireBeam` etc.) held in `skillIDs`, `skillsDict`, `skillStates`, `assignedSkills[6]`, fired via `Player.TransitionToSkill(int skillNo, bool checkButtonHeld)`. They are tightly coupled to player input and HUD.
- Decision: **build bosses on the enemy side** instead.

### The game already has the hybrid-boss pattern (from the decompile)
- Class chain: `Entity` -> `Enemy` -> `Boss` / `MiniBoss`. Elemental bosses: `FireBoss`, `IceBoss`, `EarthBoss`, `AirBoss`, `LightningBoss`; `FinalBoss : Boss`.
- `FinalBoss` defines states that **subclass other bosses' attack states**, e.g. `FinalBossFireBossState : FireBoss.FireBossDragonLineState`, `FinalBossWaterBossState : IceBoss.IceBossAquaBeamState`, `FinalBossEarthBossState : EarthBoss.EarthBossRockThrowState`, `FinalBossAirBossState : AirBoss.AirBossGaleBlastState`, plus a custom lightning state. They override timing (`StdWindupTime`, `StdExitTime`) and animation names (`animOption0 = "Forehand"`, `slideAnimName = "SlideRight"`) so the borrowed attacks fit the final boss's animator.
- `FinalBoss.InitFSM()` registers all states with `fsm.AddState(...)`, and builds dictionaries: `skillRangeDict` (state -> range), `skillEleDict` (state -> `ElementType`), `bossSkillDict`. Before each attack it calls `EmitElement(skillEleDict[name])` for an element-coloured particle burst. `TransitionToNextState()` picks the next attack name from `standardPatternList`/`superPatternList` and routes through a dash state.
- `Boss`: `attackPatternList` (List<List<BossSkillState>>), `attackPatternIndex/Index`, `attackIndexCurrentMax`, `TransitionToNextState()` does `fsm.ChangeState(attackPatternList[i][j].name, allowSelfTransition: true)`. HP is set in `InitComponents` via a `NumVarStatMod("BossHP", 1500 + 125 * difficulty, ...)`. Uses `EnemyHealthBar`, `bossDisplayName`.
- `MiniBoss : Enemy` (HP 750 + 75*difficulty) sets `_PaletteIndex = miniBossPaletteIndex (3)` on its sprite material.
- Risk: borrowed attacks need each source boss's animations, so hybrids will need animation-name adaptation like `FinalBoss` does.

### Enemy recolouring is a shader palette (confirmed in-game)
- Regular enemies use shader `Chaos/Palette Swap` with `_PaletteIndex` / `_PaletteCount` = **9**. Pressing F6 cycled Archer and Lancer through 0..8: the user saw their enhanced palette and the elemental palettes.
- `Enemy` has `Dictionary elementToPalette` (6 entries) and `_enemyElementCount = 6`. **F9 (dump element->palette mapping) has not been run yet.** Do this first to map element -> index.
- Some enemies don't use palette swap: Dove and ThunderZoneEnemy use `Chaos/Sprite Diffuse Outline` (no palette); EnemyTurret uses `Sprites/Default`.
- A live `ThunderArcher` (element Lightning) had `paletteIndex 8`, which suggests **index 8 = lightning**. Unconfirmed.

### Enemy prefab keys (74, from `Enemy.enemyPrefabPaths`, spawnable via `Enemy.Spawn(key, ...)`)
- Base: Blob, BlobMini, BlobSpitter, BlobRoller, Ghoul, **GhoulLarge**, Coffin, MovingStatue, EnemyTurret, PoisonPlant, LaserOrb, Cyclops, MimicEnemy, **MimicEnemyLarge**, Spider, SpikeSpider, Archer, Knight, SkeletonMage, Rogue, Lancer, Summoner, Orb*Familiar.
- Elemental sets (Archer/Knight/Mage/Rogue/Lancer/Summoner) for **Frost, Earth, Flame, Wind, Thunder**, plus `*ZoneEnemy` for each.
- **Super\***: SuperKnight, SuperMage, SuperRogue, SuperArcher, SuperLancer, SuperSummoner, SuperCoffin, SuperBlob, SuperMovingStatue. These are probably the "giant" enemies the user means. **Unverified.** Which keys are the gray giants is the first thing to settle (F8 spawns candidates).
- Other: Contestant (PvP), Dove, Rat, Eagle.
- Elemental variants are separate prefabs and classes (e.g. `ThunderArcher`), not a field flip.

### PvP code exists (unread)
`BossRoomEventHandler+<StartPvP>`, `PvpEnemySpawner`, `Contestant`. Possible foundation for rival-wizard encounters. Read before designing rivals.

### Other types seen in the F10 dump (not yet decompiled)
`ZoneEnemy` (+ Flame/Frost/Earth/Wind/Thunder subclasses), `EnemyFactory` (spawns via `Enemy.Spawn(prefabKey, pos, parent, dropLoot, alerted, spawnCard, autoAlert, disableCountDeath)`), `ElementalPrefabSpawner`, `SpawnRandomPrefab`, `MiniBossSummonState`, `EndingRoomEventHandler` (spawns all five element bosses), `BossRoomEventHandler`, `FinalBossRoomEventHandler`.

### Settled by reading the DLL's IL (session 2, no decompiler needed)
- **Giants = `Super*` classes, all `: MiniBoss`** (SuperKnight/Mage/Rogue/Archer/Lancer/Summoner/Coffin). SuperBlob : Blob, SuperMovingStatue : MovingStatue, GhoulLarge : Enemy are not MiniBoss.
- `Enemy.Spawn(string key, Vector3 pos, Transform parent, bool dropLoot, bool alerted, bool spawnCard, bool survivalMode, bool overrideCountDeath)` (static; also an `EName` enum overload).
- Palette: `Enemy.Start -> InitElement -> SetPaletteIndex`: index = `elementToPalette[element]`; Neutral enemies on difficulty > 0 get `Clamp(difficulty, 0, 2)` (enhanced looks). **`MiniBoss.Start` then always overwrites with `miniBossPaletteIndex` (3) — that's why giants are always gray.** `Entity.Start` sets `element = Level.element` if `elementFromTileSet`.
- Elemental regular enemies (e.g. FlameKnight : Knight) differ only in `InitFSM`: different `attackSkillID` plus extra nested `SkillState`s. `Enemy.SkillState` ctor `(name, fsm, ent, reqDifficulty, priority, minRadius, maxRadius, cooldown[, auto])` calls `RegisterSkill` -> `availableEnemySkillsDict`; `HandleExtraSkills` picks by difficulty >= req, range, LOS, IsReady, highest priority. Then `fsm.AddState(IState)`.
- ~40 elemental skills take a plain `Enemy` in their ctor, so they can be transplanted onto giants. Ones typed to their own class (FrostKnight IceShield/IceBash, all WindKnight, ThunderKnight, Archer arrow attacks, FlameLancer etc.) can't. Table is in `Plugin.cs` (`ElementalGiants.Skills`). Some rows had computed args (e.g. `attackRadius * x`), so I hand-fixed min/max and Install() sanity-checks ranges.
- IL tooling (scratch, may be gone): a PowerShell `ReflectionOnlyLoadFrom` + IL opcode walker. Easy to recreate; or install ILSpy.

- Stage element: `NextLevelLoader.SetLevelInfo(name)` sets `Level.element`/`Level.tileSetName`: Forest->Earth, Earth->Earth, Ice->**Water**, Fire->Fire, Air->Air, Lightning->Lightning, PlayerRoom->Neutral (Home), else Neutral (CastleBase). ElementType order: Fire, Water, Air, Lightning, Earth, Neutral, Chaos, Ice, Plant, Poison.
- Giant `Start` overrides: SuperMage/Archer/Lancer/Summoner/Coffin call `MiniBoss.Start` then do more. **SuperLancer resets paletteIndex to 3 and recolours lance/attack sprites; SuperCoffin recolours `coffinRenderer` to 3; SuperArcher copies paletteIndex onto LeftArm/Bow/Arm.** So the element must be applied after the most-derived Start, on all child palette-swap renderers.

## In-game results
- v0.0.6 tested by user: stage matching works (Wind stage: every giant Wind). Element->palette confirmed: Neutral 0, Water 4, Fire 5, Earth 6, Air 7, Lightning 8. No mod errors in the log.
- SuperCoffin moveset: JumpAttack (stomp), BlockBounce (`CreateCoffinBlock`, the "block"), Summon "Coffin", Ready/Hurt/Dead. There's no elemental coffin, so v0.0.7 gives it hand-picked "Coffin" SkillDef rows with `CastAnim = "Ready"`.
- Non-MiniBoss giants (not handled yet): SuperMovingStatue : MovingStatue (Start calls Enemy.Start, no palette code), SuperBlob : Blob (Start forces miniBossPaletteIndex itself), GhoulLarge : Enemy, MimicEnemyLarge : MimicEnemy.

- v0.0.7 tested: summon swap works (logged EarthKnight, FlameLancer etc.). SuperCoffin goes **pink** on palettes 4–8, so its sheet has no elemental rows: keep palette 3 and tint or outline it (MiniBoss uses `_OutlineColor`/`_OutlineColor2`). The user wants the coffin (and rivals) to cast **player arcana** instead.
- Arcana research: `Contestant : Enemy` (PvP wizard) reimplements Tornado/SwordThrow/Fireball as its own states (ctor typed to Contestant). Its FireballState instantiates the prefab and calls `Attack.SetAttackInfo("Player", "ShootFireball", level, isUltimate)`, the same call player arcana make (e.g. `UseFireBeam.CreateFireBeam`: `FireBeam.Prefab` + `ChaosInst` + `SetAttackInfo`). There are 100 `Player+Use*` arcana. Plan: our own data-driven `ArcanaState : Enemy.SkillState` (skillID, prefab, delivery type). See ROADMAP "Enemy Arcana".

## v1.1.0: Nocturne overhaul, White Alchemist + Mantle, Rival League, tournaments, team matches, Bestiary (built, not yet run in game)
- **Progress.cs:** `BepInEx/config/osi.wol.hybridbosses.progress.txt`, key=value lines (`GetInt`/`SetInt`/`AddInt`/`GetBool`/`SetBool`). Keys:
  - `league.points`, `league.<Prefix>.wins` / `.losses`
  - `alchemist.wins`, `mantle.unlocked`, `mantle.on`
- **Nocturne.cs:** the game's flow:
  - `RandomBuildNpc.HandleConditionalInteraction` checks `Player.platWallet` against its `cost` field, withdraws, and adds `GameController.runModifier` "RandomRun".
  - `RandRunMod.Activate` then calls `Player.RandomizeBuild(randOutfit = outfitID != "Pride", randRelic, randArcana)`.
  - `RandomizeBuild` builds the arcana pool with `UpdateRandSkillsDict(ElementType)`: Neutral (5) means all elements, and the Seven Flush relics pass an element. It returns false if the pool can't fill the slots, and then the game rerolls relics and falls back to Neutral.

  Our patches:
  - Interact prefix sets `cost` to 0 (`Nocturne.Free`). The postfix opens `NocturneMenu` when "RandomRun" is active (1.5s debounce).
  - `RandRunMod.Activate` prefix/postfix/finalizer set `NocturneShuffle.Shuffling`, plus `ForcedElement` (preset 3, a random one of the 5 base elements) and `PreferInfused` (preset 4).
  - `RandomizeBuild` prefix (`Priority.First`, ref `__0..__2`): preset 1 = arcana only, preset 2 = no arcana.
  - `UpdateRandSkillsDict` prefix swaps Neutral for the forced element. Its postfix retries with Neutral via reflection (`retrying` guard) when the element can't fill the slots.
  - `InfusionShufflePatch` skips when arcana weren't shuffled (`__2`) and passes `PreferInfused` to `RollShuffled(p, preferInfused)` (picks options[1..]).
  - The menu (Hub; keys / pad like ModifiersMenu) writes `Nocturne.Preset`.
- **Alchemist.cs:**
  - `FinalRun.Alchemist`: `Pick` rolls `FinalBoss.AlchemistChance` (0.25) first, giving prefix "Chaos" with the title `WhiteAlchemist.Name`. `ForceAlchemist()` is the Alt+F12 test.
  - Board: white portrait/ring, ChaosIcon hidden.
  - `FinalChampion.Swap` sets `RivalMarker.Alchemist` before Start. `Grudges.DualKit` chance is 1 for it. The end of `MakeHostile` calls `WhiteAlchemist.Setup`: `RecolorBody(e, "Pure", false)` (new `Pure` ramp in ElementRamps) plus `WhiteAura.Attach`, which is `OverdriveEffects` with `Initialize` and `ToggleAura(true)`.
  - `ChampionPhase`: the Alchemist branch "…, Transmuted" adds 2 arcana and re-runs `DualKit`.
  - `FinalChampion.Finish` calls `WhiteAlchemist.Rewards`:
    - `TeachInfusion` unlocks a random not-yet-unlocked element (not its own) for an equipped non-signature arcana.
    - It counts `alchemist.wins`; the first win sets `mantle.unlocked` and `mantle.on`.
  - **`WhiteMantle`** (on the runner via `EchoRecorder.Ensure`) checks once a second while worn:
    - The player's palette-shader materials get `PaletteTwin(_, "Pure")`, with originals kept and restored.
    - It adds a white aura on the player.
    - Infused equipped skills get `StatManager.GetSkillData("Player", id).ModifyMod(StatData.cdStr, ×0.85 mod, add)`, removed when no longer infused or when the mantle comes off.
    - `Infusion.ApplyToAttack` gives ×1.15 damage when `WhiteMantle.Active`.

    It's toggled from a ModifiersMenu row. No game Outfit is added: a modded wardrobe entry could break save data if the mod were removed.
- **MantleRobe.cs (wardrobe robe via LegendAPI, optional):**
  - Setup: the csproj references `LegendApi.dll` (Private false), and Plugin has a soft `BepInDependency` on `xyz.yekoc.wizardoflegend.LegendAPI`.
  - Registration: `MantleRobe.TryRegister()` runs in Awake (data only; `Outfit` has no static constructor, so it's safe early). When LegendAPI is loaded (`Chainloader.PluginInfos`), `RegisterWithLegendApi` builds `new Outfit("AlchemicalWhiteMantle", 0, [OutfitModStat(LegendAPI.Outfits.CustomModType, …)], false, false)` and calls `LegendAPI.Outfits.Register(OutfitInfo { name "White Mantle", unlockCondition = Progress mantle.unlocked, customMod sets MantleRobe.Wearing, customDesc })`. The method is only JIT-compiled when LegendAPI is present.
  - Effect: when registered, `WhiteMantle.Worn` = robe equipped, the modifiers row is read-only, and the reward card says "a new robe in the wardrobe". Otherwise the old menu toggle applies.
  - Wardrobe preview: colour row 0. The white look comes from our palette recolour while it's worn.
- **League.cs:** named rivals per prefix, with `LeagueRival` (`Wins`/`Losses`/`Record`) and `League.For(prefix)` (config `RivalWizards.League`).
  - Points: Easy 1, Medium 2, Hard 3, Final 4, +1 in a tournament. Ranks Novice/Adept/Duelist/Champion/Grandmaster at 0/6/16/32/55.
  - Rank effects: `RecordWin` gold bonus = rank × 10 × (min(tier, 2) + 1), with a rank-up card. `HardWeightBonus` = rank × 6 is added to `RivalEvent.RollTier`'s Hard weight.
  - Looks and lines: `OutfitFor` is a deterministic robe from `Outfit.OutfitList` by name hash; `MakeHostile` uses it when `mk.League` is set. `Greet` depends on the record.
  - Duel integration: `league` is set for non-Echo, non-Archon rivals (rematches included). The title is "Name, Element Rival[, rematch]" and the subtitle adds the record. A loss is recorded if the player is down while the rival lives; a win after it dies.
  - The Hub shows rank, points, next rank and mantle status under the bounty.
- **RivalEvent modes (`RivalMode` Duel / Tournament / Team):** rolled in `Open` for non-Echo, non-rematch portals (`TournamentChance` 0.12, `TeamMatchChance` 0.12), with their own portal colours and announcements. `OpenModeHere` handles the Alt+F9 / Alt+F11 tests.
  - **`RunTournament`:** 3 rounds of `Challenger` (spawn, `mk.NoChest`, league, intro, greeting, banter), with tiers Down/base/Up and elements base plus 2 others. Each win records a league win (+1) and a bounty report; between rounds the player heals 20% of max over a 5s breather. The prize is `RivalRewards.SpawnChest(gold)` plus a 50% `PrizeArcana` (pre-infused, unlocked, not held).
  - **`RunTeam`:** `SpawnAlly` is a plain "Contestant" with no RivalMarker, so it stays the game's friendly AI. It gets an element palette, `BossEventEnemy` (never elite) and Hard tier HP. Two rivals one tier down follow, each introduced. Every rival patch checks `Rivals.IsRival`, so the ally's spells aren't re-owned. The ally is removed after the win.
- **BossFights.cs Bestiary** (`MinibossFight` is now 11): Golem Gauntlet ("SuperMovingStatue"), Turret Fortress ("EnemyTurret"), Summoner Coven / Lancer Phalanx / Archer Volley (`ElementKey(kind)` = stage prefix + kind, plain on neutral and variant stages; the variant conversion arms them).
  - Shared helpers: `TopUp(list, key, max, …)`, `AnyAlive`, `Charge` (phalanx +40% speed for 4s), and Blinking elites on archers via `Elites.Make`.
- **New config:** `Nocturne.Free`, `Nocturne.Preset`, `FinalBoss.AlchemistChance`, `RivalWizards.League`, `RivalWizards.TournamentChance`, `RivalWizards.TeamMatchChance`. Modifiers menu rows were added for these and for the White Mantle.
- **Test keys:** Alt+F9 tournament, Alt+F11 team match, Alt+F12 Primordial Alchemist final.

## v1.0.0 rename: released as **WOL Alchemical Fusion**
- **What changed:** the Thunderstore package name (`WOL_Alchemical_Fusion`), the BepInPlugin display name ("WOL Alchemical Fusion"; the log source shows it), the startup log lines, the modifiers menu title, the README / ROADMAP / CHANGELOG titles, and the icon ("AF" / "ALCHEMICAL FUSION"). The zip is now `release/WOL_Alchemical_Fusion-1.0.0.zip`.
- **Kept on purpose:** the plugin GUID `osi.wol.hybridbosses` (so the config file, the unlocks file and the Echo file carry over), `WolHybridBosses.dll`, the namespace, the internal `HybridBosses_*` object names, and the GitHub repo name.

## v1.0.0: first public release
- **TestKeys.cs (Alt + F-keys, only with Debug.Hotkeys):**
  - Alt+F5: rematch portal (`RivalEvent.OpenRematchHere`)
  - Alt+F6: bounty step
  - Alt+F7: +500 gold (`Wallet.Deposit`)
  - Alt+F8: infusion test pack (unlock a random version per equipped arcana, then `Infusion.RollShuffled`)
  - Alt+F10: forced Echo portal (`RivalEvent.OpenEchoHere`; records one first if none; `Open(..., forceEcho)`)

  `Plugin.Update` routes Alt to `TestKeys` before the other keys.
- **Release defaults:** `Debug.Hotkeys` now defaults to false (existing cfgs keep their value). Stale config descriptions were refreshed (Infusion, Archon chance, Relics, Rival portal, and the two unused entries marked "No longer used").
- **ROADMAP.md** was rewritten for 1.0.0: a feature summary by area, what to confirm in play, ideas, and the full hotkey table.
- **release/:** `manifest.json` (Thunderstore; depends on `Modding_Council-BepInExPack_of_Legend-5.4.2100`), an original `icon.png` (256×256, drawn with System.Drawing, no game art), a player `README.md` (also copied to the repo root), `CHANGELOG.md`, and `Hybrid_Bosses-1.0.0.zip` (the zip and DLL are gitignored).

## v0.9.21: real relics on rivals where safe; cursed relics
- **Relics work on any entity:** `Entity.InitComponents` gives every entity an `Inventory`. `Inventory.AddItem` sets `Item.parentEntity` and calls `Activate`.
- **But most relics aren't holder-only.** An offline IL scan of all 367 relic classes (their own and base methods) flagged 326 as unsafe: they read `parentPlayer`, call into Player / LootManager / GameController / Wallet / GameUI, touch those classes' statics or Enemy statics, or call `StatManager` (category-wide stat data). The flagged set includes, for example, `DamageUp` → `StatManager.ModifyAllStatData(parentSkillCategory, ...)`. Rivals use the shared enemy category and cast arcana loaded from the "Player" category, so running these on a rival would buff every enemy or the player.
- **Real relics (`RivalLoadout.RealOnRival`):** 29 classes only touch `parentEntity`; 27 of them are used (`HealthUp` / `HealthUpWithDefRelics` are left out because the rival's HP Override mod would cancel them). Those go into the rival's own inventory via `EquipReal(e, mk.RelicIDs)` (`AddItem(id, false, false)`), called at the end of `MakeHostile` after stats and HP. They aren't also translated to stats.
- **Everything else** keeps the stat translation (`RelicEffects`, else name pattern, else category).
- **Cursed relics:** now in the pool (`cursedIds`), with an extra trade-off of ×1.15 damage and ×0.88 HP, on top of their effect.
- **Intro and loadout:** `RivalMarker.RelicIDs` holds every relic it carries (the Echo up to 4, from `UseRelics`, which now returns the list). The intro row lists them all, with "(cursed)" where it applies.

## v0.9.20: rivals use every relic; rival voice lines; no ailment bridge
- **Ailment bridge: not added.** The user's condition was "only if Arcanos always applies them with its arcana". Arcanos' own descriptions show the ailments are per-arcana design (e.g. one geyser arcana: "of water: soaks"; Refraction: "the reflection of that element"), not every arcana of an element, so the condition isn't met.
- **Relics (RivalLoadout.cs):** `BuildRelicTable` now admits every relic that isn't cursed, `hubOnly`, `combineOnly` or `isGroupItem` (not just the 29 with a stat match).
  - `relicEffectById` stores each relic's effect. The exact `RelicEffects` stay; others get `EffectFor(class, category)`:
    - Resistance / Armor / Defense / Shield / Guard / Immune → +8% armour
    - Evade / Parry / Invulnerable → +8% evade
    - Crit → +10% crit
    - Health / HP / Regen / Heal / Vampire / Resurrect → ×1.1 HP
    - Cooldown / CD / Overdrive / Charge / Combo → ×0.92 cooldowns
    - Speed / Dash / Move → ×1.08 speed
    - Damage / Aura / Chance / Level / Explosion / Bomb / Stanza → ×1.08 damage
    - anything else, by category: Offense ×1.06 damage, Defense ×1.08 HP, Misc ×0.95 cooldowns
  - `PickRelic` / `UseRelics` (random rivals and the Echo, whose relics now all count) go through `ApplyRelic`. `RivalBonus.Clamp` still caps the totals.
- **RivalSpeech.cs:** `RivalSpeech.Say(speaker, line, colour)` draws a typed-out dialog box at the bottom of the screen (game font, element-coloured edge, one at a time).
  - `RivalLines` holds 3 lines × greet / half-health / defeat for each prefix (Flame, Frost, Earth, Wind, Thunder, Chaos, Radiant, Prism), plus Echo and Archon sets, rematch greetings and rematch promises.
  - `RivalEvent.Run` says the greeting after the intro card and adds `RivalBanter`, which says the half-health line once and the defeat line on death.
  - `Grudges.MaybeRecord` now returns bool. Its "This isn't over" card was replaced by a spoken promise 3s after the defeat line.

## v0.9.19: original element pairs, no Prism pairs, Nocturne's shuffle rolls versions
- **Pairs:** `InfusionUnlocks.Pairs` now pairs the arcana's own element with each unlocked infused version (Stone Fist + Fire-infused = Earth / Fire), plus every pair of infused versions.
  - Prism is excluded from pairs (it already cycles the five elements); it stays a single version.
  - `OwnElement`: the player's `skillsDict` element, else the catalog prefix; null for Neutral / Prism.
  - Tomi's bar shows "N dual" whenever any pair exists.
- **Nocturne the Cardist's paid shuffle** is `Player.RandomizeBuild` (called by `RandRunMod.Activate`). The `InfusionShufflePatch` postfix → `Infusion.RollShuffled`: each assigned arcana with unlocked versions picks uniformly among `Options` (original, singles, pairs) into `runPick`, shown on a "Shuffled versions" card.
  - Lookup order: `runPick` wins over the Tomi choice and the rolled run dual (`TryGet`, `TryGetSecond`).
  - Cleared on Hub arrival with the run duals. `RollRunDuals` skips shuffled arcana.
- **Arcanos ailments (research):** Soaked (`Empapado`), Magnetized (`Magnetizado`), Cracked (`Agrietado`), Swirled (`Arremolinado`), Muddied (`Embarrado`), Spored (`Esporado`), Burns (`Quemaduras`), Encased (`EncerradoEnHielo`), Rusted (`Oxidado`), plus `Alteraciones` (slow / electrocute).
  - They're applied only by Arcanos' own arcana, relics and robes (`Empapado.Empapar` has about 43 callers, all Arcanos skills), never by element type, and only to enemies.
  - Their payoffs are stat mods on the enemy (Soaked: `modificadorRayo`; Magnetized: `masPiedra` / `masRayo`) and a freeze prefix (`ParcheEmpapado.AntesDeCongelar`). Hits of those elements from any source, including our infusions and elemental attacks, should benefit (unverified in game).
  - We never apply them ourselves, and enemies never apply them to the player.

## v0.9.18: permanent dual versions (built, not yet run in game)
- **Unlocks (`InfusionUnlocks`):** once an arcana has 2+ unlocked single versions, every pair of them is a dual version (`Pairs`). The chosen version in osi.wol.hybridbosses.infusions.txt is now "Fire" or "Fire+Ice"; old files still read. Helpers: `SelectedRaw`/`SelectRaw`, `Selected` (first element), `SelectedSecond`, `Options` (original, singles, pairs), `Label` ("Fire / Ice dual"), and `FromName` (now internal).
- **Hub, Tomi:** [I] / pad buttons cycle through all `Options`. The hint bar shows the choice and "N versions, M dual", or "unlock one more for duals".
- **In runs:** `Infusion.TryGetSecond` reads, in order:
  1. this run's dual infusion (`second`);
  2. nothing, if the arcana was infused this run (a run infusion overrides the Hub choice);
  3. the Hub-chosen pair;
  4. a rolled run dual.

  `ApplyToAttack` alternates through `TryGetSecond`.
- **Random duals:** on leaving the Hub, `BountyBoard` → `Infusion.RollRunDuals`. Each unlocked arcana with pairs and no Hub choice has a 15% chance (`RunDualChance`) of a random pair for the run (`runDual`, read by `TryGet` and `TryGetSecond`), announced on a "Dual versions this run" card. They're cleared on Hub arrival. `Infusion.Any` counts them.
- **Enemies:** `Grudges.DualKit` (in `MakeHostile`, not the Echo) makes each arcana dual at 20% for Archons / final champions (`Tier == Final` or `ArenaArchon`) and 7% for Hard rivals: two different `RandomOther` elements in `EchoInfusions.Map` / `Second`.
  - `EchoInfusions.TryNext` alternates per attack (`MakeEnemyAttack`).
  - The intro row reads "Fire / Ice dual X" (`RivalMarker.InfusedSecond`).
- **Looks:**
  - `RecolorEngine.DualTwin(src, keyA, keyB)`: rect sprites, with A's ramp bottom-left and B's top-right, smoothstep-blended across 0.4–0.6 of the diagonal. Named "(A+B)" so `KeyOf` returns the pair. Tight sprites fall back to A.
  - The icon patch uses it when `TryGetSecond` gives a second element.
  - Card frames, the stock frame and Tomi's card tint use `Infusion.ShownColour` / `ElementRamps.MidOf`, the mix of both elements' colours.

## v0.9.17: grudges become rematches (no more stealing)
- The v0.9.16 flee-and-steal is gone (`RivalGrudge` removed; `RivalEvent.Fled` is unused).
- **Recording a rematch:** after a non-Echo, non-Archon rival dies, `Grudges.MaybeRecord` rolls `RivalWizards.GrudgeChance` (0.3). It records `Pending` (prefix, tier + 1, capped at Hard), with a "This isn't over" card.
- **The return:** each later generated stage opens the rematch portal with a 60% chance (`Grudges.OpenChance`), with the card "A rival wants a rematch".
- **The rematch rival:** `RivalMarker.Grudge` triggers `Grudges.InfuseKit` in `MakeHostile`, giving each arcana a 40% chance of `Infusion.RandomOther`. It's stored in `EchoInfusions` (`MakeEnemyAttack` converts and recolours, as for the Echo) and in `RivalMarker.Infused`, so the intro row reads "Fire-infused X" via `EchoRival.Named`.
- **Drops on its death (`GrudgeReturn`):** 12% an infused arcana (its infused element, via `SetPending`), else 35% a regular one. Picked from its arcana that are unlocked and not held.
- **Limits:** one pending at a time, and it ends with the run. The menu row is now "Rival rematches".

## v0.9.16: dual infusion, bounties, rival grudges, modifiers menu (built, not yet run in game)
- **Dual infusion (Infusion.cs):**
  - From the third section (`tierCount >= 2`) or any later loop (`Infusion.DualAllowed`), infusing an arcana already infused this run adds a second element: `SetSecond`, stored in `second`, double cost (`TomiInfusion.Dual` / `TotalCost`). Infusing a dual one replaces its second element. Earlier in a run, re-infusing replaces as before.
  - `ApplyToAttack` alternates the two elements per cast. The pick is decided once per AttackInfo (`dualPick`, `dualCount` per skill), then the usual status, recolour and +10% (once) apply.
  - Same-element checks cover both elements. Dual versions are run-only, but the added element's single version unlocks. Cleared in the Hub.
- **Bounties.cs:**
  - `BountyBoard` (added by `EchoRecorder.Ensure`) rolls one bounty on Hub arrival, only from systems that are on: Elite (a given trait), Elites ×5, Special mini-boss, Rival, Trial, Infuse ×2.
  - Shown top left in the Hub; during a run, for 6s at the start and 5s after each step. Completion drops 60 + 30/tier gold with a card.
  - Reports come from: `EliteMark.OnDeath`, `MinibossRunner.Gold` (only when the boss actually died), a plain Giant Cyclops's death, `RivalEvent.Run` (not if the rival fled), `TrialEvent.EndTrial(true)` and `TomiInfusion.Infuse`.
- **Grudges.cs:**
  - **Flee:** a Medium/Hard rival (not the Echo, not an Archon, no grudge pending) rolls `RivalWizards.GrudgeChance` (0.3) to get `RivalGrudge`. At ≤30% HP it flees: it steals a random equipped standard arcana (`p.RemoveSkill`; else 60 + 30/tier gold) and records `Grudges.Pending` (prefix, tier → Hard). It's removed via `BossKit.Remove`, so no chest, and `RivalEvent.Fled` is set.
  - **Return:** the next generated stage forces the rival portal (`OnLevelGenerated` → `Open(..., grudge)`): the same prefix, no Echo or Archon, "The rival who fled is back". `RivalMarker.Grudge` puts the stolen arcana first in its kit (if castable).
  - **Settle:** `GrudgeReturn` drops the stolen arcana on its death (its infusion is still in the run map), or double the stolen gold.
  - A grudge ends with the run (`BountyBoard` on Hub arrival → `Grudges.EndRun`).
- **ModifiersMenu.cs (Hub only):**
  - Opens with F1, or with `Modifiers.Button` (default Skill4) while Tomi's spellbook is open (`TomiInfusion.MenuOpen`, using `TomiInfusion.Device` for input). Tomi's own [I] handling pauses while it's open.
  - Rows are config toggles, or chances stepped through presets (0 = Off). Writes go straight to the `ConfigEntry` (BepInEx saves) and apply from the next roll.
  - Keys: Up/Down (W/S), Left/Right/Enter/Space to change, F1/Esc to close. Pad: Skill1/Skill2 move, Skill3 changes, Modifiers button or Cancel closes.
- **New config:** `Bounties.Enabled`, `RivalWizards.GrudgeChance`, `Modifiers.Button`.

## v0.9.15: polish-pass fixes; trial portal in the start room
- **Rewards no longer duplicate held arcana.** Trials, variant chests (`VariantRewards.PickUnlocked`) and the Council's variant / infused drops (`PickVariantArcana`) checked `LootManager.currentPlayerSkills`, which the game never fills. They use `TomiInfusion.HeldIds()` now: equipped plus stock, without the shop shelf (`OwnedIds(p, includeShelf: false)`).
- **Giant Cyclops on Chaos stages:** `ChaosEnemies.IsChaosType` excludes giant cyclops. Since Cyclops joined `ChaosTypes`, `ChaosRegularEnemyPatch` armed the giant as a regular (1 arcana, purple row) one frame before its own setup, so `ChaosGiants.Apply` was skipped.
- **Vengeful souls** skip `MiniBoss`, giant cyclops, `BossEventEnemy` and anything with `BossArmour`. Before, an escort elite could heal a mini-boss +50% three times and grow it.
- **Split copies** keep their parent's element. `EliteSplitChild.InheritPrefix` / `InheritVariant` are set in `Split`, and `ElementalNeutrals.TryApply` applies them instead of rolling again.
- **Outlines:**
  - `BossArmour` remembers the outline it found at Start (the element outline) and shows it while stunned, instead of black.
  - `ConclaveCore` no longer overwrites the outline while the armour is up (`BossArmour.Armoured`); it shimmers only while stunned.
  - The Giant Cyclops restores the outline it had before its first armour (it showed grey on Chaos stages).
- **`OutlineCache.cs` (Steam Deck):** per-frame outline writers (EliteMark pulse, Vengeance glow, ConclaveCore shimmer, plus BossArmour and the Giant Cyclops) keep the enemy's outline materials, the same instances `sr.material` returns, and refresh the list every 2s. Before, they called `GetComponentsInChildren` and `sr.material` every frame.
- **Colours:** `ElementalGiants.ElementColor` Earth is now `ElementRamps.Mid("Earth")` (brown, was green) and Chaos is (0.48, 0.2, 0.78) (dark purple, was light lavender). `Infusion.ColorOf(Chaos)` uses the same purple.
- **Trial portal:** opens in the start room. It uses `RivalEvent.StartRoomSpot` and avoids the rival portal; its settle waits 3 physics steps so the rival portal is placed first. The announcement says "In the starting room" and stays up 7s. `PickSpot` was removed.

## v0.9.14: elemental blobs and ghouls
- **Which enemies:** `ElementalNeutrals.IsBeast` covers `Blob` (and its subclasses `BlobRoller`, `SuperBlob`; the mini blob is a Blob prefab), `BlobSpitter` (Blob Barrager), `Ghoul` and `GhoulLarge` (Macho Ghoul). They're added to `IsKind`.
- **Elemental stages:** they roll `ElementalCoffinCyclopsChance` and get `Apply(e, prefix, 0)`: recoloured body and elemental attacks, no arcana.
- **Chaos / Radiant / Prism stages:** they aren't in `ChaosEnemies.ChaosTypes` (that would give them an arcana). Instead `TryApply` calls `MinibossFights.MatchStage(e, false, 0)`: `VariantMark`, the look, and converted attacks. `TryApply` now skips enemies that already have a `VariantMark`.
- **`ConvertExisting(e, el, v)`:** converts hitboxes whose info was set before the element applied (contact / body attacks set in their own Start). With v = None it uses `Infusion.ConvertEnemyInfo`, otherwise `Variants.Convert`. It's called from `Apply` and from `MatchStage`'s escort variant path, so it covers Coffin, Cyclops and the fights' escorts too.

## v0.9.13: special mini-bosses match the stage
- **Before:** only the Giant Cyclops (and so the Eye Court's giant) took the stage element or variant (its own `Start`). The Mimic King, Hive Mother and Gravewarden aren't `MiniBoss` bodies, so `ElementalGiants` never touched them, and the Conclave's Archon ignored variant stages.
- **`MinibossFights.MatchStage(e, boss, arcana, followPrefix)`:**
  - **Variant stage:** a boss → `ChaosGiants.Apply` (variant look, 2 variant arcana, `VariantMark`), and its `GiantIntro` is destroyed because the fight shows its own card. An escort with arcana that is a Chaos type (the Gravewarden's Coffin Knights) → `ChaosEnemies.ArmRegular`. Other escorts → `VariantMark.Set` plus the look (Chaos: element Chaos + `RecolorOrTint("Chaos")`; else `Variants.TintBody`).
  - **Elemental stage:** `ElementalNeutrals.Apply(e, stagePrefix, arcana)`.
  - **Neutral stage:** the boss rolls `ElementalGiantChance` for a random element; escorts follow the boss's prefix.
- **Per fight:**
  - Mimic King, Hive Mother, Gravewarden: the boss gets 2 arcana. The Mimic adds, the brood and the Ghouls follow via `Follow()`, two frames after their Start.
  - Eye Court: the orbs follow the giant's `ElementalNeutral.Prefix`, or the variant.
  - Gravewarden knights: the warden's element, else random (always elemental); on variant stages, armed as humanoids.
  - Conclave: on variant stages the Archon also becomes the variant giant, and Chaos joins its element cycle. Zoners 1–4 stay their own elements.
- **Intro cards** show the element ("Mini-boss · Fire · …") in its colour (`Sub`, `TitleColour`).

## v0.9.12: Hive Mother and Gravewarden (6 special mini-bosses)
- `MinibossFight` gained `HiveMother` ("SuperBlob") and `Gravewarden` ("GhoulLarge"). `MinibossFights.Count` = 6 is used by the swap roll and Ctrl+F5.
- **Hive Mother:** ×1.3 scale, 1000 + 380/tier, `BossArmour`. Each break spawns 4 brood (BlobSpitter, BlobRoller, BlobMini, BlobSpitter) tagged `BroodBlob`. After 6s, a living brood moves straight to her at 3 u/s (overriding its AI). On contact it heals her 8% of max (`healthStat.CurrentValue`) and is removed. On her death the brood is orphaned (stays as normal enemies).
- **Gravewarden:** ×1.35 scale, 1100 + 400/tier, plus 2 Ghouls at the start.
  - Raises a "Coffin" every 9s while fewer than 3 stand. Each is made elemental after two frames: the stage prefix, else random, via `ElementalNeutrals.Apply`, 1 arcana.
  - New `BossArmour.CanBreak` (`Func<bool>`): the armour can't break while any of its knights lives. The first refusal shows a hint card.
  - Leftover knights are removed when it dies.

## v0.9.11: the special fights join the mini-boss pool (no portal)
- **What changed:** the v0.9.10 `BossEvent` (portal plus arena) is gone. `MinibossSwap` (ElementalNeutrals.cs) replaced `GiantCyclopsSwap`. A giant spawn (Super Knight / Mage / Archer / Lancer / Summoner / Coffin) rolls `BossFights.MinibossChance` (0.3) and becomes one of four specials, picked evenly: Giant Cyclops, Mimic King, Cyclops Eye Court, Elemental Conclave. It happens in the stage's own mini-boss room, with the game's escort.
- **Config:** `Enemies.GiantCyclopsChance` and `BossFights.Chance` are no longer bound.
- **Swap:** `MinibossFights.KeyFor(f)` gives the replacement name: "Cyclops", "MimicEnemyLarge", or a random elemental Zoner (the Archon). The Spawn postfix calls `MinibossFights.Begin(enemy, f)`.
- **The enemy returned to the game is the one that must die last,** so the room's mini-boss logic holds:
  - Conclave: the Archon is `SetActive(false)` while `MinibossRunner` spawns the other four Zoners one at a time. Those use `Setup(..., chest: false)`. Then it reactivates the Archon at the spot, with armour and cycling elements.
  - Eye Court: `GiantCyclops.Mark`, plus orbs spawned by the runner. `GiantCyclops.Break` calls `MinibossFights.OnCyclopsBreak` directly (the static event was removed). The Giant Cyclops skips its own `GiantIntro` when tagged `BossEventEnemy`.
- **Helper spawns** go through `MinibossFights.Spawn`, which sets `GiantCyclops.Pending` so they're never swapped themselves.
- **Ctrl+F5:** `MinibossFights.TestHere` spawns the four in turn beside you.

## v0.9.10: boss fights from regular enemies (superseded by v0.9.11: no portal any more)
- **Roster:** checked against the wiki's enemy list (Archer, Blob, Blob Barrager, Chaos/Laser Cyclops, Coffin Knight, Ghoul, Golem, Knight, Lancer, Macho Ghoul, Mage, Mimic, Rogue, Roller Blob, Summoner, Turret, Zoner). Rats, doves and eagles in `Enemy.EName` are critters, not enemies. Laser Orbs aren't a listed enemy but are the mini-bosses' summon (`MiniBossLaserSummonState`). `MimicEnemyLarge : MimicEnemy` exists in code.
- **BossFights.cs, `BossEvent`** (shaped like `TrialEvent`):
  - Config `BossFights.Chance` (0.12), hooked in `LevelGenPatch.Generated` after the trial.
  - Portal: gold, in the start room. `RivalEvent.StartRoomSpot` is now internal with an `avoid` list, so it stays 4+ units from the rival portal. Settle waits 3 physics steps so the rival portal is placed first.
  - Arena: `BuildRoom` at start + (0, -1500).
  - Flow: the fight starts on arrival (the entrance portal is removed). On a win: gold, the boss's mini-boss chest (`BossKit.Setup` sets `dropLoot`, `dropLootChest`, "TreasureChestMiniBoss"), then the way back.
  - Ctrl+F5 opens one beside you, cycling the three fights; plain F5 still lists enemies.
- **The three fights:**
  - **Mimic King:** "MimicEnemyLarge" (fallback "MimicEnemy"), ×1.4 scale, 1100 + 400/tier. Each armour break: 3 gold drops and 2 Mimics (spawned with loot off). Gold ×1.6.
  - **Cyclops Eye Court:** `GiantCyclops.SpawnAt` plus 4 "LaserOrb"s with `allowRoam` false, orbited by `OrbitCourt` at radius 4.5. `GiantCyclops.ArmourBroken` (new static event) removes one orb per break via `BossKit.Remove`: out of `GameController.enemies` and destroyed, no loot.
  - **Elemental Conclave:** the 5 elemental Zoner classes in random order, one at a time. Zoners 1–4 have growing HP (260 + 100/tier × (1 + 0.25i)), size and speed. The fifth is the "Elemental Archon": ×1.7, 900 + 300/tier, `BossArmour`, and `ConclaveCore`, whose attacks cycle the absorbed elements (in `VariantAttackPatch`, before the elite and neutral conversions) with a shimmering outline.
- **`BossArmour`:** a generic copy of the Giant Cyclops armour cycle: threshold, stun seconds, `OnBreak(breaks)`. Enemies with no "Hurt" state (the Mimic) are slowed to 15% while stunned instead.
- **`BossEventEnemy`** tags every spawn of a fight, so they're never elites or re-elemented.

## v0.9.9: giants always elemental on elemental stages; recoloured Coffin / Cyclops sheets
- **Giants:** `ElementalGiants.TryMakeElemental` and the Giant Cyclops no longer check `MatchStageElement`. On any elemental stage (`StagePrefix() != null`) the giant takes the stage element. The setting is kept but described as unused.
  - The user's cfg already had it true. If a neutral giant shows up on an elemental stage, the log line "stays neutral (stage X …)" will show `Level.element` read Neutral there.
- **`ElementalGiants.RecolorOrTint(e, rampKey, outline)`:** `RecolorEngine.RecolorBody(e, key, restorable: false)` maps the palette texture onto the element ramp, then sets only the outline colours. It falls back to the flat `Tint` when 0 parts were recoloured. Log: `RECOLOR <type> body on the <key> ramp (N part(s))`.
  - Used for the Super Coffin (`NoElementPalettes`), for elemental Coffin / Cyclops / Giant Cyclops (`ElementalNeutrals.Apply`), and by `ChaosGiants.Apply` when a giant has no purple row (key "Chaos").
  - `RecolorBody` got `restorable = true` by default (Council). With false, the material isn't registered in `origPalettes`, so `CouncilCorruption.End` → `RestoreBodies` won't undo it.

## v0.9.8: elemental Coffin Knights / Cyclops; the Giant Cyclops (built, not yet run in game)
- **ElementalNeutrals.cs:** the game only has neutral `Coffin` and `Cyclops` (no elemental subclasses).
  - `TryApply` runs from `EliteSpawnPatch.Later`, before the elite roll, so an Infused elite sees the new element. On an elemental stage it rolls `Enemies.ElementalCoffinCyclopsChance` (0.6).
  - `Apply`:
    - `ElementalNeutral` mark and `e.element`.
    - `ElementalGiants.Tint`, because their sheets have no usable elemental rows (the Super Coffin's render pink).
    - One arcana from `GapArcana` ("Knight" families for the Coffin, "Mage" for the Cyclops), cooldown ×1.6.
    - The cyclops beam colours: `Laser.chargeColor0-2`/`shootColor0-2`, mapped on the element ramp. The laser re-applies them on every `SetTargetLineVars`, so tinting the line renderer wouldn't stick.
  - Their attacks are converted in `VariantAttackPatch` (`ElementalNeutrals.ConvertAttack`: `Infusion.ConvertEnemyInfo` plus `TintAttack`).
  - On Chaos / Radiant / Prism stages, "Coffin" and "Cyclops" were added to `ChaosEnemies.ChaosTypes`.
- **Giant Cyclops** (no Super Cyclops in the game):
  - **Spawning:** `GiantCyclopsSpawnByName` / `ByEnum` prefix both `Enemy.Spawn` overloads. A Super Knight / Mage / Archer / Lancer / Summoner / Coffin spawn rolls `Enemies.GiantCyclopsChance` (0.15) to become "Cyclops"; never the Super Rogue (its clones use Spawn), Hub, boss levels or `BossRoomEventHandler` rooms. The postfix calls `GiantCyclops.Mark`: ×1.9 scale, `dropLootChest` + `chestLootTableID = "TreasureChestMiniBoss"`. `Pending` guards nested overload calls and is cleared even when the spawn fails. F8's test cycle now ends with "GiantCyclops" (`GiantCyclops.SpawnAt`).
  - **Setup** (`GiantCyclops.Start`, two frames in): HP override (900 + 350/tier, ×1.5 from loop 1).
    - Element: the variant giant via `ChaosGiants.Apply` on Chaos stages; otherwise the stage element (MatchStageElement) or random by `ElementalGiantChance`, through `ElementalNeutrals.Apply` with 2 arcana at cooldown ×1.
    - `GiantIntro` with kind "Cyclops" (`GiantName` → "Giant Cyclops").
  - **Stun phases:** MiniBoss's armour is `bossIgnoreMod` on `ignoreHurtVarStat` / `ignoreKnockbackVarStat`, toggled by `AllowHurtState`. The giant does the same with its own `BoolVarStatMod` (`VarStat.Modify(mod, on)`) and a pale outline while armoured.
    - After 20% of max HP lost since the armour went up: break, with "ArmorDissipateEffect" (`PoolManager.GetPoolItem<ParticleEffect>` + `Emit(15, pos, …)`) and a camera shake.
    - Stun lasts 3.5s: every 0.25s it re-enters "Hurt" (`fsm.ChangeState("Hurt", true)` if `HasState`, skipping Dead/Frozen/WolArcanos states) and the laser is `Deactivate()`d.
    - Then the armour comes back. `GiantWatchdog` isn't attached.
  - **Beam:** `Cyclops.InitLaser` postfix scales `shootThickness0-2` ×2.4, `chargeThickness0-2` ×2 and `randomSizeRange0-2` ×2.4. `Laser+ShootState.Update` sizes the `BoxCollider2D` as line thickness × `atkVisualRatio`, so the hitbox widens with it. `maxRange` becomes 26, and the parent's ×1.9 scale is undone on the laser transform. `GiantCyclopsDamagePatch` makes its hits ×1.5 (undone in the postfix).
  - Not an elite candidate (`Elites.Eligible`).

## v0.9.7: seven more elite traits; gold by risk
- **Elites.cs:** `EliteTrait` now has 12 traits (`Elites.TraitCount`), and the Ctrl+F7 test key cycles through all of them.
  - **Volatile:** `EliteBlast.Spawn` (radius 2.4, 30 + 12/tier, its element, 0.9s delay). The warning is the game's `CastingCirclePool.Spawn("Draw", …, useCastTime, delay, size, CastingCircle.enemyColor)`, the same call `ArrowShower` makes. Then `Explosion.Prefab` + `Explode(scale)` (as `SuperMovingStatue`'s ground slam does), the "MeteorExplosion" sound, a camera shake, and one frame of `Attack.CirclePrefab`. Its info is `NeutralKnightAttack` re-owned by the elite (entity null if the body is gone), with damage and element status set (`Infusion.SetStatus`, now internal).
  - **Vengeful:** `EliteSoul` flies to the nearest living enemy within 12 units. `Vengeance.Empower`: +20% speed, heals 50% of its current HP, ×1.12 scale, red outline; up to 3 stacks.
  - **Haunting:** `EliteGhost` is a pale copy of the sprite. It rises for 0.6s, then drifts at 3.4 u/s through walls for about 6s and bursts on contact (radius 1.5, 20 + 8/tier).
  - **Anchored:** `BoolVarStatMod` on `health.ignoreKnockbackVarStat` and `ignoreHurtVarStat` (the Earth Knight shield's switches), plus ×1.1 scale. `Pull()` moves the player 1.3 u/s toward it within 1.6–7 units, unless a Wall/Pit/Obstacle linecast blocks it.
  - **Overcharged:** while `Charged`, its next hit on a player deals double. The `TakeDamage` prefix doubles `info.damage` and the postfix restores it, because infos are reused. `Discharged()` → recharges after 8s. Fast yellow flicker plus spark after-images while charged.
  - **Infused:** `InfusedElement` is a base element other than its own (Chaos 15%). `Elites.InfuseAttack` runs in `VariantAttackPatch` before variants: `Infusion.ConvertEnemyInfo`, then `TintAttack` with the element's ramp. Outline and label use the element's colour ("Fire-infused Knight"). No arcana drop.
  - **Thief:** each landed hit steals min(balance, 8 + 4/tier), up to 60 + 20/tier in total. It blinks about 7 units away 0.35s later. The label shows what it carries, and it drops double that on death.
- **Gold:** `Elites.GoldFor(trait)` = (15 + 10/tier) × trait multiplier × 1.25 from loop 1.
  - ×1.4: Overcharged
  - ×1.25: Shielded, Vengeful, Infused, Anchored
  - ×1.15: Hasted, Draining, Blinking, Volatile, Haunting
  - ×1: Splitting (its copies drop too), Thief (pays back its theft)
- `EliteDrainPatch` now handles Draining, Overcharged and Thief in one prefix/postfix pair (state struct).

## v0.9.6: sacrifice from the merchant's shelf
- **Why:** a run holds one basic and one dash, so buying a basic or dash only to sacrifice it was pointless.
- **What shows:** `TomiInfusion.Shelf(p)` collects `SkillStoreItem`s within 20 units of the player. It skips:
  - `signatureOnly` and platinum items
  - cards already used this way (`consumed`)
  - anything outside a run

  `OwnedIds` adds their IDs, so they appear in Tomi's run menu. Locked arcana on the shelf don't appear, because Tomi's book only lists unlocked ones.
- **Keep or sacrifice:** `ShelfOnly(p, s)` means "on the shelf and not held". Such a card can only be the sacrifice; pressing [I] on it as the keep explains why.
- **Element given:** `GiveOf` uses the card's pending pre-infused element, else its base element.
- **Cost:** `TotalCost` = infusion cost + `item.Cost` (shelf price, sale included).
- **Taking the card:** `Consume` does what `SkillStoreItem.Buy` does: price marker "x", `Destroy` the card. It also clears the pending infusion.
- **Hint bar:** under the cursor, a shelf card gets the line "on the merchant's shelf · sacrifice only · +N gold".
- **Log:** `INFUSION <keep> took <El> from <sac> (from the shelf) for N gold`.

## v0.9.5: Tomi's card view filtered too
- The element pages were filtered in v0.9.4 (log: "5 owned arcana shown, 275 others hidden"), but the card view uses its own list: "view all arcana", or opening one of your arcana.
  - `LoadInfoSkills` walks `player.skillsDict` (every unlocked arcana) and adds each through `AddSkillToInfoSkills` into `infoSkillList` and `infoEleSkillTupleList`.
- `TomiRunInfoListPatch` (an `AddSkillToInfoSkills` prefix) skips arcana not in `OwnedIds` during runs. The owned set is cached per frame.

## v0.9.4: enemy Mortal Coil fixed; Tomi's run list really filtered
- **Mortal Coil (the "loud Chaos trail" bug, also the v0.7.4 one blamed only on Chaos Ball):**
  - Cause: `ArcanaFinisher`'s generic `Initialize` step guessed the 7 arguments: the target as the start point, range 1, and `Enemy.globalEnemySkillCategory` for both skill category and skill ID. `SetAttackInfo` found no stats, so `atkInfo` was null. `MortalCoil.Update` threw in `Projectile.UpdateCalculatedDamage` every frame before setting `attackCreated`, so the coil respawned its projectile, `ChaosLightningTrail`/`ChaosWireTrail` and the `ChaosFormLong`/`ChaosBeamStart` sounds each frame. With no parent, the projectile also logged "has no parent, but is set to boomerang".
  - Fix: new **EnemyMortalCoil.cs** wires it the way `Player+UseMortalCoil.InitMortalCoil` does: `Initialize(start, aim, "Player", skillID, signature, caster.transform, 8 / 14 signature)`, `delayStopwatchTime` 0.125.
  - Postfixes on `MortalCoil.InitAttackBox` (the line attack) and `CreateMortalCoilProj` (the returning projectile, then `UpdateCalculatedDamage(true)`) run `EnemyArcana.MakeEnemyAttack` on the attacks it makes later, so they hit the player. The coil returns to its caster.
  - Removed from `ArcanaFinisher.Steps`; enemies still cast it.
- **Tomi's run list:**
  - Cause 1: `LootManager.currentPlayerSkills` is never filled by the game (only `ResetAvailableSkills` touches it). The run's arcana are `assignedSkills` plus `stockSkill`, which is what the equip menu shows. `OwnedIds` uses those now.
  - Cause 2: **LegendApi** hooks `SpellBookUI.LoadEleSkillDict` (MonoMod) and refills `eleSpellDict` after our postfix.
  - Fix: the filter (`TomiRunListPatch.Filter`, also covering `eleOverdriveDict`) runs as a LoadEleSkillDict postfix at `Priority.Last`, a `LoadSpellPage` prefix and an `Activate` postfix. Debug log line: `INFUSION Tomi list: N owned arcana shown, M others hidden`.

## v0.9.3: weighted rival difficulty; portal in the start room
- **Difficulty:** `RivalEvent.RollTier(atLeastMedium)` rolls from `TierWeights` (Easy/Medium/Hard %), indexed by `tierCount` 0–2, or 3 from loop 1:
  - tier 1: 60/30/10
  - tier 2: 30/45/25
  - tier 3: 15/40/45
  - later loops: 5/30/65

  The Echo rolls with Easy's weight dropped (at least Medium). With `ScaleWithProgress` off it's an even roll. `ScaledTier` is gone.
- **Portal placement:** the stage's rival portal opens at `Level.startPosition + (4, 0)`. After two physics steps, `Settle` moves it to `StartRoomSpot`: the most open floor 3.5–6 units from the arrival, along 16 directions, keeping only spots with an unblocked linecast from the arrival so it stays in the start room. If nothing has 1+ clearance, it falls back to `Roomy`. `PickEntrance` (a random checkpoint elsewhere on the stage) is no longer used by the event. F11 still opens it beside the player.
- **Announcement:** stays up 7s (`AnnounceSeconds`, was 4s) and says "In the starting room".

## v0.9.2: no selector room; the rival portal leads straight to the arena
- `RivalEvent` builds only the arena now. The stage portal carries the `RivalPortal` tag and teleports straight to `arenaArrival`. Entering it calls `Choose`, and `Run` works as before: it moves any player left behind, spawns, shows the intro, then opens the way back.
- What the portal holds is rolled in `Open`:
  - The Echo, when `EchoRecorder.Available` and the `RivalWizards.EchoChance` roll passes (new config, default 0.35). Its tier is `EchoTier`.
  - Otherwise a rival at `ScaledTier`, or a random tier when `ScaleWithProgress` is off.
- The portal colour shows which: pale `EchoColor` for the Echo, the element colour otherwise. So does the announcement ("The Echo of your last run has opened a portal" / "A rival's portal has opened · <element> rival · <tier>").
- Removed: selector room, difficulty portals, the selector's way back, `PortalOffsets`.

## v0.9.1: fixes from the first Echo / Hub test
- **Hub duplicate Tomi:** `TomiAtMerchantPatch` also fired on the Hub shop's `SkillStoreItem`s and spawned a second Tomi at (4.5, 6.2) beside the Hub's own. It's now limited to runs (`TomiInfusion.InRun`).
- **Doubled hint text:** `GameFont.Shadowed` drew the shadow pass with the same rich text, so `<color>` words (the element-memory line) drew a second coloured copy 2px off. The shadow pass now strips `<color>` tags.
- **Echo fight, player invisible:** the record's dash was the plain default `Dash`, and `EchoRival.Def` skipped the `Castable` check every other rival pool applies (`ArcanaCatalog.Filter`), so the Echo got the player's own dash as an "arcana". In the test the player vanished while the Echo fought on. `Def` now rejects `Dash` and non-castable defs, so the Echo falls back to its element's dash pool. This is the likely cause; not confirmed in game.

## v0.9.0: Echo of your last run; rivals scaled to the run (built, not yet run in game)
- **Echo.cs, recording:** `EchoRecorder` sits on the ChaosStageRunner object (DontDestroyOnLoad). Every 4s during a run it notes the loadout:
  - `assignedSkills` with role basic/dash/signature/standard, plus `Infusion.TryGet` names;
  - `equippedOutfit.outfitID`, `inventory.GetItemIDList()`, and tier/stage/loop.
  - Arriving in the Hub commits it to `BepInEx/config/osi.wol.hybridbosses.echo.txt`, if it has at least 2 arcana. `Last` is the previous run, and `FoughtThisRun` resets in the Hub.
  - Ctrl+Shift+F11 records the current loadout now (test).
- **Echo.cs, the fight:** `RivalMarker.Echo` (an EchoRecord) is set right after `Rivals.Spawn`, before Start. MakeHostile then uses:
  - `RivalLoadout.UseOutfit` (robe colour row plus mods) and `UseRelics` (stat relics, up to 4; the first one is shown);
  - `EchoInfusions` (skillID → element);
  - the record's basic/dash if castable, and `EchoRival.Arcana` (the record's castable standard arcana, topped up from its element).
  - `EchoRival.Prefix` is the record's main element. Intro names read "Fire-infused X" (`EchoRival.Named`).
  - `MakeEnemyAttack` converts and recolours its infused arcana (`ConvertEnemyInfo` plus the ramp) before the variant pass. The Echo reward is a gold chest.
- **Selector:** with `RivalWizards.ScaleWithProgress` (default true) there's one rival portal at `ScaledTier` (tier 0 Easy, tier 1 Medium, tier 2+ Hard, Hard from loop 1). With `EchoOfLastRun` there's also an Echo portal when available, coloured pale lilac, at `EchoTier` (at least Medium). `RivalPortal.IsEcho` leads to `Choose(tier, echo)`.
  - The Echo has no Archon roll and is titled "Echo of your last run" with the subtitle "You reached tier N". Setting `ScaleWithProgress = false` brings back the three difficulty portals.

## v0.8.2: rivals hunt the player; element memory at Tomi (built, not yet run in game)
- **Rivals:** `Contestant+ContestantChaseState.Update` only looks for a target within `Enemy.escapeRadius`. With none, it calls ChangeState("GoBack") (the PvP leash back to its post), so a player sniping from range was never chased.
  - RivalAttackRedirectPatch turns "GoBack" into "Chase" for rivals.
  - `RivalUnstuck.Start` raises escapeRadius / alertRadius / maxAlertDistance to 60 and sets `forceChaseState`.
  - `RivalUnstuck.GapClose`: if the player stays at 7+ units for over 2.2s while the rival is chasing, it does `CalculateDashVector(player)` then Dash. It has a 3.5s cooldown and logs `RIVAL closing in`. Champions get it too, since they're rivals.
- **Element memory:** in the Hub, Tomi's hint bar adds a second line, `TomiInfusion.Memory`: every element the arcana can take (Fire, Water, Ice, Earth, Wind, Thunder, Chaos, plus Radiant/Prism with Arcanos, minus its own). Collected versions show in their colour, missing ones in grey, as "Collected n / m".

## v0.8.1: trial spawns; Council body recolour (built, not yet run in game)
- **Trials:** the v0.8.0 wave keys were raw object names ("FrostMage(!)", "Knight (1)", "OrbChargeFamiliar (3)", "FrostZoneEnemy(!)"). Only "Summoner" spawned, and an empty wave counted as cleared.
  - Keys now come only from humanoid kinds (`ChaosEnemies.IsChaosType`), using `CleanName` (cut at "(") and the type name, plus a Fallback list (Knight, Archer, Rogue, Mage, Lancer, Summoner).
  - `SpawnWave` drops a key that fails and tries another (up to count×4 attempts), returning the number spawned. If a wave spawns 0, the trial is cancelled with no reward ("The trial fizzles out").
- **Council bodies:** `RecolorEngine.RecolorBody(body, key)`.
  - Palette-shader sprites get `PaletteTwin` (the `_Palette` texture gradient-mapped; strength 0.25 + 0.7 × saturation, so robes recolour fully and skin and greys only partly), set on the instance material, with originals kept for `RestoreBodies` (called from CouncilCorruption.End).
  - Other sprites go through `RecolorSprites` with `AllowBodies`.
  - `CorruptBoss` uses it for infused (element ramp), Chaos and Radiant; Prism keeps PrismCycle. The multiply tint only applies as a fallback.
- **ToggleForce** inside a Council room re-runs CorruptBoss/PickEchoes on the boss already there.
- **Freiya's lines in the test:** the variant was switched to Infused while in her room, after her intro, so only her victory lines could change. Test by choosing with Shift+F12 first, then Ctrl+F12 from a stage.

## v0.8.0: infused Council, elite enemies, infusion trials (built, not yet run in game)
- **Infused Council (CouncilCorruption):**
  - **Activation:** `Infused` (ElementType?), `BeginInfused(room, el)` (uses Begin with Chaos internally), `InfusedFight`, and `CurrentInfo` (an infused VariantInfo built per element: title "<El>-infused", ramp colours, `InfusedTiles` = target-hue tiles per element).
  - **Choice:** `CouncilInfusion(tier, bossKey)` is deterministic (seed hash): tier ≥ 1, 15% / 25%, +20% from loop 1, never when the tier has a variant member. The element is one of Fire/Water/Earth/Air/Lightning minus the boss's own (`OwnElement` from "FireBoss…", "IceBoss…" → Water, and so on). The board marks the portrait in the element colour (plan shows "Fire-infused").
  - **Attacks:** `Variants.Apply` diverts to `InfuseAttack` (`Infusion.ConvertEnemyInfo`: element plus moved status, no bonus; recolour with the element ramp). Covers VariantAttackPatch, MakeEnemyAttack and the runner scan. TintTree uses the element ramp when infused.
  - **Fight content:** echoes from `ArcanaCatalog.Pool(prefix)`. Lines: `InfusedLines` per boss with `{el}`. Chest: half the time an arcana of the borrowed element, half the time one of the boss's own element pre-infused with it (unlocked only).
  - **Rules:** Shift+F12 cycles … → Prism → Infused (random other element) → off. Config `Infusion.InfusedCouncil`.
- **Elites.cs:**
  - **Roll:** EliteSpawnPatch (Enemy.Start, 2 frames later) calls `Elites.TryMake`. Eligible means not MiniBoss/Boss/rival/our summons/split copies, not on boss floors or in BossRoomEventHandler rooms. Chance 4% + 3%/tier, +4% from loop 1, × config.
  - **Look:** `EliteMark` gives a pulsing trait-colour outline (`_OutlineColor`) and an OnGUI label "<Trait> <Name>" in the game font.
  - **Traits:**
    - Shielded: `health.CurrentShieldValue` = 40% max HP.
    - Hasted: `movement.moveSpeedStat` ×1.35, anim speed 1.3, `FadeOut` after-images.
    - Draining: `EliteDrainPatch` (Health.TakeDamage prefix/postfix; the victim is a player from playerScripts) heals the attacker half the health lost.
    - Blinking: every 3.5–5s, a teleport 3.5 units from the player via GetAvailableNearbyLocation, not through walls, skipped in hurt/frozen/Arcanos states.
    - Splitting: on death, `Enemy.Spawn(gameObject name, then type name)` ×2 with `EliteSplitChild`, 0.75 scale and 40% HP.
  - **Death:** `DropGold(15 + 10×tier)`; `EliteInfusedDropChance` (0.12) calls `DropSkill` with `InfusionDropPatch.ForceNext`.
  - Ctrl+F7 makes the nearest enemy the next trait.
- **TrialEvent.cs:**
  - **Opening:** `OnLevelGenerated` (called after RivalEvent from LevelGenPatch.Generated) with `Trials.Chance` 0.12. The portal goes on a checkpoint 12–80 units from the start, 15+ away from the rival portal.
  - **Room:** `RivalEvent.BuildRoom` (its helpers are now internal) at startPosition + (0, -1140). In Settle: Roomy arrival, a way-back portal from the start, and enemy keys taken from the stage's enemies (gameObject names).
  - **Run:** on entering, `Infusion.ForcedElement` is set (ApplyToAttack converts every player attack, no bonus). Three waves of 2/3/4 + tier `Enemy.Spawn` around the arrival; a 120s guard per wave.
  - **Clear:** gold, plus an unlocked arcana of another element, not owned, set pending with the trial element and dropped via `DropSkill`. Leaving the room ends the trial (forced element cleared, also on destroy).
  - Ctrl+F6 opens a trial beside you.

## v0.7.4: final-fight hotkey; Tomi hint overlap; Chaos Ball and Chaos accents (built, not yet run in game)
- **Ctrl+Shift+F12 → `Debug.JumpToFinal`:** sets tierCount = 3 and stageCount = 0, then `GameController.LoadLevel("FinalBossLevel")` (Sura, or the run's champion). It only works from inside a run.
- **Tomi hint:** in the Hub the switched version was shown twice (the bar line plus a status message), and two lines didn't fit the fixed 70px band. The message is dropped, and the band moved to the top of the screen (the game's prompts sit at the bottom), sized with `CalcHeight`.
- **Chaos noise/trail:** `UseChaosBall` is a player charge arcana (`ProjectileChargeAttackState` with sub-balls, lightning and Chaos pillars) that enemies never release. It's now in `EnemyArcana.Broken` at startup.
  - `Variants.Apply` skips attacks that already are Chaos on Chaos stages, since recolouring them onto the Chaos ramp made a murky blob.
  - `Accent` fires once per attack object (`accented`) and at most every 1.5s per caster. Attacks that re-set their info in flight had left spark trails and repeated sounds.

## v0.7.3: controller infusion; game font on mod UI (built, not yet run in game)
- **Controller:** the game reads input through `ChaosInputDevice.GetButtonDown(actionName)` (Rewired). Every action name the game uses: Cancel, Confirm, EquipMenu, Interact, Menu, Skill, Skill0–Skill5, Slide, Slot. SpellBookUI.Update only reads Confirm and Cancel; navigation is directional.
  - `TomiInfusion.PadPressed` reads `SpellBookUI.inputDev` (fallback `player.inputDevice`). Any action in config `Infusion.Buttons` (default `Skill1,Skill2,Skill3`) acts as [I]. A press that's also Confirm/Cancel on the same frame is ignored.
- **GameFont.cs:** `Get()` picks the font most of the game's `UI.Text` use (`Resources.FindObjectsOfTypeAll`, retried every 2s until found, logged as `UI using the game's font`).
  - `Style()` builds GUIStyles in it (bold dropped, since the pixel font has none), `Changed(ref seen)` rebuilds styles when the font turns up, and `Shadowed()` draws text with a drop shadow.
  - It's used by IntroUI (all announcement cards: rival portal, Council, intros), SignatureMeter labels, the champion overlay, and Tomi's hint bar (now a dark band with gold edge lines instead of Unity's box skin).
- `IntroUI.DrawSprite` falls back to `sprite.rect` for tightly packed sprites (textureRect throws).

## v0.7.2: Tomi placed at the merchant; infused cards tinted everywhere (built, not yet run in game)
- **Bug:** `SkillStoreItem.SpawnTomi` hard-codes (14, 8), his Plaza spot in the Hub. In runs he spawned out of sight, even though the log said he came.
- **Fix:** `TomiAtMerchantPatch` spawns him itself at the left end of the shop's arcana row (SkillStoreItems within 12 units) plus 2.2 up, with Arcanos' "Teletransporte" effect. It skips if a Tomi is already within 15 units.
- **Infused cards:**
  - `InfusionIconPatch` logs each icon request once: `INFUSION icon <id> -> <ramp> (recoloured / could not recolour)`.
  - `InfusionCardFramePatch` (Card.SetSkillIcon) tints the frame and back renderers (via Traverse) in the element's colour on dropped/world cards, and resets pooled cards.
  - `InfusionStockFramePatch` tints the merchant card's "Frame" renderers.
  - `TomiCardTint` (after SpellBookUI LoadSpellPage / LoadInfoPage / SetEquipSlots) tints the card image wherever the paired icon is one of our twins (`RecolorEngine.KeyOf`, which reads the ramp from the twin's name). It covers the spell page (iconArray/cardImgArray), loadout (spellIconArray/cardBGArray) and info page (iconArray/cardArray).

## v0.7.1: real attack recolour; infusion moved to Tomi; persistent infused versions (built, not yet run in game)
- **Bug:** the icon was recoloured, but attacks weren't. There were two causes:
  - effect sprites are tightly packed in atlases, so `textureRect` throws, the twin failed and only a weak tint was applied;
  - `RecolorSprites` skipped any sprite with an Entity anywhere above it, which includes effects parented to the player.
- **Fix:**
  - `RecolorEngine.TightTwin`: a whole-atlas recolour (`AtlasTwin`, cached per atlas + ramp), `Sprite.Create` over the original's UV box, then `OverrideGeometry` with the original mesh. The pivot comes from vertex 0.
  - `BodyWithin` only skips bodies inside the recolour root.
  - `PreviewRecolor` (player attacks) climbs up to 3 parents (stopping at an Entity, more than 8 children, or names containing "Pool") so the whole effect is covered.
- **Tomi (`SpellBookNpc`) replaces the crystal altar:**
  - `TomiAtMerchantPatch` (SkillStoreItem.Start, once per stage) calls the merchant's own `SpawnTomi` 0.5s later unless he's already there. The fallback is `ChaosInst(SpellBookNpc.Prefab)`.
  - `TomiRunListPatch` (SpellBookUI.LoadEleSkillDict postfix): in a run, the `eleSpellDict` lists are filtered to `LootManager.currentPlayerSkills` plus equipped. During runs, `Player.skillsDict` holds every unlocked arcana, so v0.7.0's altar listed arcana the player didn't own.
  - `TomiInfusion` (follows SpellBookUI Activate/Deactivate) handles [I] presses on `currentSkill`: keep, then sacrifice, then confirm. It pays gold, calls `RemoveSkill`, removes the id from currentPlayerSkills, calls `Infusion.Set`, then refreshes (LoadEleSkillDict, LoadSpellPage(false), SetEquipSlots, LoadInfoPage). An OnGUI hint bar sits at the bottom.
- **InfusionUnlocks:** stored in `BepInEx/config/osi.wol.hybridbosses.infusions.txt` as `skillID|Fire,Water|Fire`.
  - `Infusion.Set` unlocks the version (altar, Tomi, or picking up a pre-infused arcana).
  - In the Hub, [I] at Tomi cycles the arcana under the cursor: original → each unlocked version.
  - `Infusion.TryGet` falls back to the chosen version, so it applies in runs and on icons. Run infusions override it, and Clear keeps the choices.
- Ctrl+F8 now spawns Tomi beside you.

## v0.7.0: arcana infusion (built, not yet run in game)
- **Infusion.cs state:** `infused` (skillID → ElementType) and `pending` (pre-infused drops/stock until `Player.PickUpSkill`). Cleared in the Hub (ChaosStageRunner.Update).
- **Applied in VariantAttackPatch first** (`Infusion.ApplyToAttack`). It counts as the player's attack only if there's no OwnerContext and no `OwnerOf`, and the entity is the Player (or null, category "Player", and not under an Enemy).
- **Once per AttackInfo:**
  - damage ×1.10, so re-infusing never stacks;
  - the element switches, and the strongest existing status chance (min 0.15) moves to the new element's status: Fire burn, Water/Wind slow, Ice freeze, Earth poison, Thunder shock, Chaos chaos;
  - Radiant uses `ArcanosBridge.SetElement` (Arcanos' element on a player attack, as its own arcana do);
  - Prism cycles base elements via `Prism.Next(player)`;
  - the look comes from `CouncilCorruption.PreviewRecolor` with the element's ramp.
- **Icons:** `IconManager.GetSkillIcon` postfix returns `RecolorEngine.Twin(icon, ramp)` for infused/pending ids, which covers HUD, spellbook, cards and shop.
- **Drops:** the `LootManager.DropSkill` prefix rolls `Infusion.InfusedDropChance` (0.04). `GetSkillID` postfix keeps only the latest candidate pending.
- **Stock:** the `SkillStoreItem.Initialize` postfix rolls `InfusedStockChance` (0.08). It adds a ×1.25 `costStat` mod, then calls `SetCardSprite` again.
- **Altar:** `SkillStoreItem.Start` postfix → `InfusionAltar.EnsureNear` places one per scene at the first shop item + (-4.5, -1.5), on open floor.
  - It uses Arcanos' `cristal_prisma` sprite (fallback: Fireball icon) with a shifting glow. Proximity is 2.2 units; F or E opens it.
  - The OnGUI picker pauses the game (timeScale 0). Steps: keep → sacrifice → confirm.
  - Sacrifice rules: not the signature, not the same current element, not an equipped basic/dash.
  - Cost is `80 + 40×tier` gold from `Player.goldWallet` (static). `Player.RemoveSkill(sacrifice)`, then `AnnounceSkillChanged(keep)`.
- **Test keys:** Ctrl+F8 spawns an altar beside you (Debug F8 stays the giant spawn). Config section `Infusion`: Enabled, InfusedDropChance, InfusedStockChance.
- **Not done yet:** "Fire-infused X" names in the game's own UI (spellbook/HUD text); controller input for the altar (keyboard F/E and mouse only).

## v0.6.5: recolour engine (gradient maps) for variant attacks; Ctrl+F10 infusion preview (built, not yet run in game)
- **RecolorEngine.cs:**
  - `ElementRamps`: ramps for Fire / Water / Ice / Earth / Thunder / Wind / Chaos / Radiant. `Map(key, colour)` maps a colour by brightness (70% luminance, 30% max channel, slight contrast stretch).
  - `RecolorEngine.Twin(sprite, key)`: a recoloured copy of the sprite's textureRect, built from the atlas read once by GPU blit + ReadPixels (last 2 atlases cached). Twins are cached per (sprite, key). Tightly packed sprites throw on textureRect, so they're marked failed and tinted instead.
  - `RecolorEngine.PaletteSprite`: renderers whose material has `_Palette` are never recoloured (their pixels are palette indices).
  - `RecolorSprites` (MonoBehaviour on the attack's visual root): in LateUpdate it swaps each frame the Animator sets for its twin. Static sprites are restored on removal. It removes itself when `Source.atkInfo` changes (pooled re-setup), and `RestoreAll` comes from `CouncilCorruption.RestoreTints`.
- **CouncilCorruption.TintTree:** when a ramp key exists (Chaos, Radiant, or a Prism cycle element via `ElementRamps.ForElement`), `RecolorTree` uses the engine for sprites, particles (`RecolorEngine.Map(MinMaxGradient)`: all modes), lights (ramp mid), trails and lines. A pooled root whose RecolorSprites removed itself can be tinted again.
- **Variants.Apply** passes the Prism element's key and adds `Accent`: Arcanos effects at the attack (ChispasCaos / Destellos / per-element), at most once per caster every 0.35s.
- **InfusionPreview (Ctrl+F10)** cycles a ramp onto the player's own attacks (VariantAttackPatch → `CouncilCorruption.PreviewRecolor`). It's look only; off restores.

## v0.6.4: variant stages always get tinted; arcana visuals dump (built, not yet run in game)
- **Bug:** a Prism Ice stage was planned (`CHAOS stage planned: Prism ... IceTileSet`) but never tinted. ChaosStageRunner gave up 6.5s after the scene change, and big stages finish generating (which is when PlanCurrentStage runs) later than that.
- **Fix:** the runner now applies whenever `Planned && Active == null` (from 1.5s after the scene change), with no time limit.
- **Ctrl+F9 → `Debug.DumpArcanaVisuals`** logs each castable arcana prefab's sprites and shaders, animators, particles (start colour mode/colour, texture), trails/lines and lights as `VISUALS ...`, plus a per-element summary. It's for the infusion research (ROADMAP 6a).
- **Research:** vanilla arcana visuals are Animator-driven, hand-coloured sprite sheets with particle accents on a few. The `_Palette` shader is only used for cards, enemies, outfits and some enemy projectiles (EnemyFireball.SetColor, FlameLance/TremorLance.SetPaletteIndex). The card frame/back palette row is rarity (Card.InitCardBack); the element look is the icon art.

## v0.6.3: Arcanos Radiant/Prism arcana rebuilt for enemies; Prism cycle; Arcanos ailments respected (built, not yet run in game)
- **ArcanosArts.cs** has 7 ports, registered through ArcanaCatalog (they replace any prefab entry). Each has `ArcanaDef.Port`, and ArcanaCaster.Cast dispatches ports before the prefab lookup.
  - Radiant: LanzaDeLuz, FogonazoDeLuz, HaloSagrado, LatigoDeLuz, AlasDeLuz (feathers).
  - Prism: PrismaElemental, Triada.
- Each port uses:
  - Arcanos sprites via `ArcanosBridge.Sprite` (= `Recursos.Sprite(name, 16)`; names without .png);
  - its effects via `ArcanosBridge.Fx` (`Efectos.<name>(Vector2, ...)`, args converted by reflection) and `Sound` (`Efectos.Sonido`);
  - the game's hitbox: `Globals.ChaosInst<Attack>(Attack.CirclePrefab)`, radius, `MakeEnemyAttack` (Arcanos stat data, re-owned), then `EnableForOneFrame(true, false)`. This is the same recipe as Arcanos' `ManiquiAtacante.Tajo`. Without stat data it falls back to enemy "NeutralKnightAttack".
- **Port elements are always base ones.** Radiant ports deal Neutral damage plus Flashes; Prism ports use the cycle element and its status.
- **Prism** (Arcanos `Prismatico.Ciclo`): `Prism.Next(caster)` cycles Fire → Water → Earth → Air → Lightning. Every Prism attack is converted once per AttackInfo (`prismDone`): element plus burn / freeze / poison / slow / shock at 25%. It's tinted with the element's colour (`TintTree(root, v, elementColor)`). `Variants.Apply` is the single convert-plus-tint entry, used by the patch, MakeEnemyAttack and the Council runner.
- **RadiantFlash** is the controlled player-side version of Arcanos' Flash → Blind. A Radiant port hit that really lowers the player's health adds Flashes, which are forgotten after 6s. At 3, the player is Dazzled for 2.5s: an OnGUI glare that fades. Controls are untouched.
- **Arcanos ailments:** `ArcanosBridge.Incapacitated(e)` = `Ceguera.Ciego || ParcheEstadosEnemigos.SinControl`.
  - ArcanaState.IsReady, the SignatureMeter forced cast and RivalUnstuck all skip while it's true.
  - GiantWatchdog treats it, and any state named "WolArcanos*" (its stun "WolArcanosAturdidoPorPulso"), as free.
  - Arcanos' elemental ailments (EstadoPropio: Calor, Empapado, Agrietado, Remolino, Magnetizado, Maldicion) need nothing from us: they apply to our enemies through Arcanos itself.
- **Rivals can't use player versions:** Contestant is an Enemy, while Arcanos' states are Player.SkillState (they need a Player: input, inventory, HUD).

## v0.6.2: Radiant look rebalanced; infused arcana (built, not yet run in game)
- **Finding:** the catalog had 0 castable Radiant and 1 castable Prism arcana. Almost all of Arcanos' arcana derive from its own `ArcanoDeEstado` / `EstadoDeLanza` state classes, which have no prefab EnemyArcana can fire. Only TriadaEstado (Prism) is a ProjectileAttackState.
  - Arcanos unlock rules (Desbloqueo.Vigilar text): Fulgor = beating bosses without taking damage; Prisma = the board's challenges.
  - ArcanaCatalog.LogVariantArcana logs each Radiant/Prism id with the reason it's castable or not.
- **Radiant tiles** keep more of the stage's colours (HueSpread 0.35, Saturation 0.55, ValueLift 0.18).
- **Radiant attacks:** TintTree remaps their sprites onto a brighter ramp (gold core 0.95/0.7/0.22 to pearl white, never dim) instead of a faint multiply.
- **EnemyArcana.MakeEnemyAttack** applies Convert/TintAttack after ReOwn. At SetAttackInfo time the arcana still reads as the player's, so VariantAttackPatch skipped it.
- **Variants.Named:** intros (rivals, Council echoes, giants) show infused base arcana as "Radiant X" / "Prismatic X".

## v0.6.1: never write Arcanos' element values onto enemies (built, not yet run in game)
- **Bug:** a Prism giant Coffin took no damage. Arcanos' ElementType values are huge numbers (log: Radiant 2115412493, Prism -1896111776), and setting `e.element` to one broke the game's damage lookup.
- **Fix:** ChaosGiants.Apply changes the body element only for Chaos.
- **Fix:** Variants.Convert now changes damage type only for Chaos. Radiant/Prism enemy attacks keep their own element and only get the variant's tint. ArcanosBridge.SetElement is no longer called on enemy attacks.
- **Rule:** don't put Fulgor/Prisma ElementType values on enemy bodies or enemy attacks. Arcanos' own arcana keep whatever element Arcanos gives them.

## v0.6.0: stage variants Chaos / Radiant / Prism (built, not yet run in game)
- **Variants.cs** holds the shared layer:
  - `StageVariant` {None, Chaos, Radiant, Prism}, with a `VariantInfo` per variant: prefix, titles, colours, ramp, board colours and tile recolour.
  - `Variants.Split` (shares from config), `Ramp`, `CastPool`/`DashPool`, `Convert` (damage type), `AttackVariant`, `TintBody`.
  - Components and patches: `VariantMark` (on casters; Radiant health drop), `PrismCycle` (hue-cycling bodies), `VariantAttackPatch` (SetAttackInfo postfix; replaces the old ChaosStageAttackPatch and CouncilAttackTintPatch), `VariantChest` with `VariantRewards`, and `Archons.MaybeVariant`.
- **ArcanosBridge** reads WoL Arcanos (`wolarcanos.arcanos`) by reflection; the plugin declares it as a SoftDependency.
  - `Desbloqueo.ElementoDe/IdsDe/Desbloqueado` (Arcanos' element names "Fulgor"/"Prisma").
  - `ElementosNuevos.Fulgor/Prisma` (ElementType values), `Icono(ElementType, Uso)`, `Elemento(Attack, ElementType)`. All of these are static on internal classes.
- **Plan:** ChaosRun.IsChaos is still the 15% "variant stage" roll. `VariantOf(tier, stage)` picks the variant from a second hash of the same seed, and `TierVariant` gives the Council its tier's first variant. Without Arcanos the split always returns Chaos.
- **ChaosStages:** `PlannedVariant`/`ActiveVariant`; `Apply(visualOnly, which)`.
  - `ChaosVariant` is now target-hue / rainbow recolour. The old relative hue shift turned grass red.
  - Rewards per variant. Title uses `StageTitle`. Board squares get the variant's colour and icon; plan letters C/R/P. Shift+F11 cycles off → Chaos → Radiant → Prism.
- **Enemies/giants:** humanoids and giants get a VariantMark. Chaos uses the purple row; Radiant a tint; Prism PrismCycle. They cast from the variant's pool. A Radiant/Prism giant's element is set to Arcanos' element type.
- **Catalog:** `ElementOf` returns "Radiant"/"Prism" for Arcanos' arcana via `ArcanosBridge.PrefixOf`. `Pool("Chaos")` still means every element, so the Sovereign and Chaos rivals can roll them too.
- **Council (CouncilCorruption rewritten):**
  - `Variant`, `CouncilVariant(tier)`, and line sets per variant (`ChaosLines`/`RadiantLines`/`PrismLines`). Titles are Corrupted/Radiant/Prismatic; echoes come from `CastPool`.
  - Shift+F12 cycles a forced variant.
  - **Chest:** only unlocked arcana of the variant (`ArcanosBridge.Unlocked`: the game's private lockedSkillList plus Arcanos' Desbloqueado), and lockedRate is set to 0. With none unlocked, the chest keeps its normal drop.
- **Rivals:** Radiant/Prism rivals get a VariantMark, `CastPool` arcana and `DashPool`. A Chaos melee is used as their basic if they have none, converted when swung. Own spells: Prism all, Radiant none. `StagePrefixOrRandom` gives a variant stage's rival its variant, and the off-element rival roll uses the split.
  - Their chests are `VariantChest`: unlocked arcana of their element only.
- **Archons:** `FinalRun.Pick` and the arena Archon may become Radiant/Prism (`StageVariants.ArchonChance` 0.25). ChampionPhase gives them an Ascendant/Refracted phase instead of a hybrid.
- **New config section `StageVariants`:** ChaosShare 0.5, RadiantShare 0.35, PrismShare 0.15, ArchonChance 0.25, RadiantHealthDrop 0.15.

## v0.5.15: board / stage Chaos plan agree and stay stable (built, not yet run in game)
- **GameController.stagesPerTier is 1.** NextLevelLoader goes to the boss once stageCount > stagesPerTier, so a tier has stagesPerTier + 1 = 2 regular stages, with stageCount 1 and 2.
  - Before, the board used regular = 1, giving every square its own tier, and IsChaos rejected each tier's 2nd stage.
  - Now ChaosRun.RegularStages (= stagesPerTier + 1) is used everywhere: IsChaos, board, IsCorrupted, JumpToCouncil. The board cross-checks against curMaxStagesPerTier - 1.
- **Seed:** FinalRun.Tick rolls the run once on arriving in the Hub. It used to roll on leaving, after the first board had already drawn the previous run's plan. ChaosStageRunner.Update calls Tick every frame.
- **Ctrl+F11 fallback** now uses the game's rule (stageCount > stagesPerTier → boss).

## v0.5.14: Chaos stages actually apply; all humanoids turn Chaos (built, not yet run in game)
- **Planned but never tinted:** the log had `CHAOS stage planned` but no `CHAOS stage on`. ChaosStageRunner required Level.levelContainer and gave up silently.
  - It now applies as soon as Planned, and keeps checking for 5s.
  - It logs `CHAOS stage was planned for X but this stage is Y` if the stage key never matches.
  - Apply falls back to all scene sprites when levelContainer is null.
- **Enemies:** ChaosEnemies.ArmRegular no longer rolls, so every Knight/Rogue/Archer/Mage/Summoner/Lancer turns Chaos. The ChaosStages.EnemyChance config is now unused.
- **Attacks:** ChaosStageAttackPatch (SetAttackInfo postfix, Chaos stage only, not during a corrupted Council fight) chaosifies and tints enemy attacks that carry an element.
  - It uses CouncilCorruption.TintAttack(atk, stage: true). RestoreTints is now internal, and Revert calls it.
- **Ctrl+F11:** finds an inactive NextLevelLoader via Resources.FindObjectsOfTypeAll. Otherwise it loads directly: the boss floor after the tier's last stage, else the tier scene again.

## v0.5.13: Ctrl+F11 skips to the next stage (built, not yet run in game)
- Debug.SkipToNextStage finds the floor's NextLevelLoader (the exit portal) and invokes LoadNextLevel. That picks the next regular stage, the Council floor after a tier's last stage, or the next tier, then calls GameController.LoadLevel.
- It does nothing (logs `SKIP: no exit`) on a floor without a NextLevelLoader.

## v0.5.12: Council board tint fixed (built, not yet run in game)
- The lavender Air tier (squares, icons, ring, portrait) was ours. ChaosBoardPatch tinted every Image under a corrupted Council circle, and on the wrong tier: the Earth tier had the Chaos stage, but the Air circle got the tint.
- **Fix:** Council circles are counted in board order, skipping start, final and null entries, using the same tier numbering as the squares. Only "Portrait" images are tinted (fallback: non-circle, non-dimmer images that aren't inside a stage square).
- Logs `CHAOS board plan: squares ..C... | council <circle>=corrupted(<images>)`.
- GameController.tierCount is 0-based during stages (NextLevelLoader: tier 3 after a boss → FinalBossLevel), so CouncilRoomStartPatch's IsCorrupted(tierCount) was already right.

## v0.5.11: rival room props, spacing, arrival spots; darker Chaos squares (built, not yet run in game)
- v0.5.10 in game: the rooms work, the portals spread partly, and the rival fight works.
- **Props:** rooms keep their props and run the breakable pass (randomInteractables = true; Room.Generate → Decorator.DecorateByTileSet). Clearing interactables had left black holes on obstacle tiles.
  - After Generate, any new scene-root objects are adopted under the room before it moves.
  - Chests, portals, enemies and shop/NPC/pedestal/relic components are removed.
  - Logged as `RIVAL room ...: N breakables, ...`.
- **Spot checks:**
  - The mask is limited to Wall/Pit/Obstacle/Destructible/Environment.
  - Blocked uses a real LinecastAll that ignores colliders containing the start point.
  - Clearance() measures distance to the nearest wall. Roomy() picks the most open reachable floor within 6 units, inside the room's mesh bounds minus 2.
- **Placement:**
  - Roomy() picks the selector/arena arrival points and the stage entrance, after 2 FixedUpdates.
  - Portal offsets are ±5, with 4 units minimum spacing and clearance ≥ 1; the leave portal is at (0,-5).
- **Board:** Chaos squares are almost black purple (0.17,0.06,0.26). The Air tier's own squares are lavender, which the user mistook for Chaos.

## v0.5.10: open-spot mask from the player's collision matrix (built, not yet run in game)
- The v0.5.9 log showed every linecast hitting "LowerWalls": the arrival checkpoint sits inside one, so that layer is walkable.
- WallMask is now built from Physics2D.GetIgnoreLayerCollision for the layers of the player's solid colliders, minus the player and Enemy layers. It is logged as `RIVAL open-spot check blocks on layers: ...`.
- The path check walks the line with OverlapPointAll from 1 unit out, since a linecast starting inside a collider counts it.
- Run() moves any player still more than 40 units from the arena into it. A portal spawned on the player registered the choice without teleporting them.

## v0.5.9: open-spot check uses wall layers only (built, not yet run in game)
- v0.5.8 confirmed in game: the rooms render in place, with matching collision.
- But RivalEvent.Blocked counted every solid room collider and rejected every spot. All portals stacked on the arrival point, and the rival fell back into a wall.
- Now only colliders on the "Wall"/"LowerWall" layers (WallGenerator) and BottomlessPit-tagged ones count, and linecasts use that mask.
- On failure it logs `RIVAL no open spot ... (last block: ...)`. The rival's checkpoint fallback also skips blocked spots.

## v0.5.8: rival rooms generated at the origin, then moved (built, not yet run in game)
- v0.5.7 rendered, but the art sat near (0,0) over the real stage while the room's own colliders were far off-map.
  The game's generators create parts with `new GameObject()` at the world origin and `SetParent(room)` keeping that
  spot, and `MeshGenerator.GenerateMeshes` static-batches the meshes in place.
- RivalEvent.BuildRoom now generates with the room at (0,0,0) (`RivalEvent.Building` flag), then moves it to its spot.
- RivalRoomMeshPatch (GenerateMeshes prefix, only while Building) runs the same steps without StaticBatchingUtility.Combine, so the meshes follow the root.

## v0.5.7: real room instances (built, not yet run in game)
- **Root cause of the black rival rooms:** `Room.Load(name, instantiate, parent, pos)`: with `false` it returns the PREFAB ASSET's Room (`ChaosBundle.GetWithComponent`), only `true` does `ChaosInst` + SetParent + position. 0.5.4-0.5.6 passed false, so Generate ran on the prefab asset in memory: nothing in the scene rendered, SetActive/position "didn't stick" (0.5.6 log: root active False, meshes still at asset coordinates). Now `true`, plus a `scene.IsValid()` guard. Earlier builds polluted those prefab assets for that game session (generated children added to them): restart the game after updating.

## v0.5.6: rival rooms visible
- 0.5.5 diagnostics: both built rooms sat at **(0,0,0)** (the Room.Load position didn't stick) and every generated MeshRenderer was **inactive** ("OFF": Wall 720 verts FireTileSet, layer Default/0), so the selector/arena was a black void with working colliders. Now: `transform.position = at` before and again after `Generate`, then `Activate` sets every GameObject in the room active (except EnemiesTrans/InteractablesTrans) and enables MeshRenderers (sprites keep their own state). Diagnose also logs root active state, parent and how many meshes are on.

## v0.5.5: fixes from the 0.5.4 test
- **Giant boss bar had two names:** `MiniBoss.InitComponents` already creates and claims an `EnemyHealthBar` (`MiniBoss.healthBar`, name from `bossDisplayName`). `BossBar.Attach` now borrows it for MiniBoss (renames it, sets `bossDisplayName`, never shows/destroys it) instead of stacking a second bar.
- **Chaos stages / champion changed between stages:** `FinalRun`'s run key included `GameController.levelNameList`, which the game reshuffles during a run, so it re-rolled the seed mid-run. Key = `loopCount` only; a new run is still detected by passing through Hub/Tutorial.
- **Board marks off by one:** `stagesInOrder` starts with the Start circle (square layout log: `StartCircle[...root]`). `startCircle` is now skipped along with `bossesInOrder` and `finalBossCircle`.
- **Spawned outside the start room / blue portal off-centre:** the selector was built from a **Start** room prefab, which brings the start setup with it. Start/Exit rooms are never used now, and every `Portal` inside a built room is destroyed after Generate.
- **Rival rooms (sky + invisible walls, stacked portals):** 0.5.4 rooms had walls (colliders) but no visible floor, and only 4 checkpoints, so snapping put every portal on the same spot. Now: the arena prefers Survival/RandomSurvival, then Challenge rooms (the game's fight rooms), else the largest Standard; the selector uses the smallest Standard (>= 120 tiles). `MatchStageSorting` copies the stage floor meshes' sorting layer/order onto ours (fix attempt) and `Diagnose` logs mesh count/bounds/verts/material/sorting layer, colliders and checkpoints per room (`RIVAL room ...`). Portals and the rival use `OpenSpot`: arrival + offset, rotated/shortened until no BottomlessPit-tagged or room collider is within 0.7 and no linecast hit from the arrival, one portal per 2 units; placed 2 FixedUpdates after building so colliders are registered.

## v0.5.4: own rival portal + rooms, board marks that stick
- **Rival event no longer uses the misc room** (user request). `RivalEvent` (RivalEvent.cs): at the end of stage generation (`LevelGenPatch` adds a one-shot handler to the static `LevelGenerator.levelGeneratedEventHandlers`, invoked at the end of `Generate` after SetStartPosition/SetExitAndStorePositions), with `RivalWizards.Chance`, a Portal opens on a random stage `Checkpoint` 15-70 units from `Level.startPosition` (any checkpoint >= 6 if none), with an "A rival's portal has opened" card. It leads to a **selector room** (3 tier portals tagged `RivalPortal.Event` + a white portal back) and then the **arena**; 3s after the rival dies a white portal leads back next to the entrance. The entrance and selector portals are destroyed once a tier is picked (one fight per portal). F11 = the same event beside the player (element cycle kept).
- **Rooms:** `Level.LoadedRoomDict` (name -> Room template of this stage's tileset). `Room.Load(name, false, null, pos)` instantiates `Room.prefabPath + name + ".prefab"` from the bundle; `Room.Generate()` builds the room's own floor ("Meshes", then StaticBatchingUtility.Combine), walls ("Colliders"), pits, decorations and checkpoints under its own transform (`Globals.FindOrCreateGameObject(name, parent)` = parent.Find, so nothing global is touched; `CheckpointGenerator.DestroyOldCheckpoints` is local too). Arena = largest Standard room (>= 120 tiles), selector = a Start room, else the smallest Standard. Before Generate: randomEnemies/randomInteractables/randomPits off, generateCheckpoints on, enemy/factory/interactable lists cleared, EnemiesTrans/InteractablesTrans children destroyed. Placed at start + (0,-420) and (0,-780). The camera isn't clamped to the level (only `Level.AvgTileGridPosition` reads min/max). Checkpoints = safe floor spots: arrival = checkpoint nearest their centroid; portals and rival snapped to checkpoints.
- The misc-room hook (`TryReplaceMiscRoom`, `RivalArena`) and the Ctrl+F11 `ArenaLab` experiment are removed.
- **Board marks that stick:** the board recolours reached squares after Enable, so `BoardMarks` (component on the board) re-applies marks every LateUpdate (keeping the board's alpha) and restores originals on the next Enable. A Chaos square = root Image dark purple (0.32,0.12,0.5) + its element icon swapped for `finalBossCircle/ChaosIcon`'s sprite, tinted (0.85,0.6,1). Corrupted Council portrait images lerped 0.6 toward purple. `ChaosBoardPatch` has `[HarmonyPriority(Priority.First)]` (it clears the marks; the champion patch adds Sura's portrait mark after it). Logs the square layout once.
- **Empty final circle on champion runs:** the game keeps Sura's `BossPortrait` disabled (the circle shows the Chaos symbol). Champion runs now enable it (kept enabled through a `show` mark) and tint it in the element colour.

## v0.5.3: Chaos stage fix, Sura board tint, friendlier voicelines, arena experiment
- **Chaos stages never triggered naturally (bug since 0.4.2):** `GameController.stagesPerTier` = 2 regular stages (the boss floor is its own "<X>BossLevel" scene, loaded when `stageCount >= stagesPerTier`), and `stageCount` is 1-based during a stage (`LoadLevel` adds 1 when a tier scene loads). `IsChaos` rejected `stage >= per - 1`, i.e. every in-game stage. Now canonical = 0-based regular index: `IsChaos(tier, idx)` valid for 0 <= idx < stagesPerTier; in game idx = stageCount - 1 (no Chaos on BossLevel scenes / boss rooms). The board walks `stagesInOrder` skipping `bossesInOrder` + `finalBossCircle`: k-th square = tier k / stagesPerTier, idx k % stagesPerTier (`curMaxStagesPerTier` is 3 because it counts the boss). Council markers go on `bossesInOrder[t]`. The user's screenshot showed every tier's 2nd square purple: the old Council marker (i % per == per - 1 with forcing stuck on).
- **Ctrl+F12 = one fight only** (`ForceOnce`, consumed by the next Council room); Shift+F12 stays the lasting toggle.
- **Board icon for champions:** no more overlay arcana icon. Sura's `BossPortrait` multiplied toward the element colour (lerp 0.7), `BossCircleInner` element darkened, the ring multiplied, `ChaosIcon` kept only for the Chaos Sovereign. Originals cached per Image and restored on Sura runs.
- **Voicelines:** rewritten in the game's upbeat mentor tone (each member dabbled in Chaos and wants to drop their element; when beaten they come back to it). No glitching any more (`Corrupt()` unused; whispers dropped from dialog).
- **Arena experiment (Ctrl+F11, `ArenaLab`):** copies every renderer/collider within 14 units of `Level.miscRoomPortalInPosition` (skipping bodies/UI/objects bigger than 60 units) to 400 units below, opens a Portal beside the player to it (`createReturnPortal`), logs scene roots, the level container's children, what was copied and what was skipped as whole-level. Purpose: decide whether a dedicated rival portal can lead to our own copied arena room in the same scene (stage progress untouched) instead of borrowing the misc room.

## v0.5.2: Corrupted Council polish
- **Dialog fix:** the 0.5.0/0.5.1 glitching never showed. `DialogManager.GhostWrite` types `DialogMessage.message` directly (ParseMessage's result isn't what's typed), and the first Council line has both portraits active (`left FireBoss (True), right Player0 (True)`), so the one-speaker check skipped it. Game data (`core` asset, dialog JSON): Council dialogs `<Boss>-Intro` / `<Boss>-Win` are 2 messages, all spoken by the member (left), player portrait silent; later messages inherit speakers. Now `CouncilDialogPatch` (Activate prefix) rewrites `__0.message` with a custom line (`CouncilCorruption.Lines[FireBoss|IceBoss|EarthBoss|AirBoss|LightningBoss][intro=0|win=1][index]`, index from `dialogDict[id].messages`), lightly glitched; originals kept in `rewritten` and restored in `End()`. Postfix tints the left portrait and the text. The ParseMessage patch is gone.
- **Echo aim fix:** Chaos Beam (AtTarget) landed beside the Flame Empress: bosses' `closestTargetInfo` can be empty, and `ArcanaCaster.Cast` fell back to `origin + dir*4`. `ArcanaCaster.TargetOf(caster)` = target info if its `hurtBoxTransform` is set, else the nearest living player; used by Cast, Chain re-aim, the finisher's late re-aim and the echoes.
- **Room tint:** `ChaosStages.Apply(visualOnly: true)` 1.6s into the corrupted room (after ChaosStageRunner's scene-change revert); no rewards/arming; boss floors with no "Meshes" container take every non-body mesh, and every scene sprite (not Entity/Canvas) as decoration when there's no `Level.levelContainer`. Reverted in `End()`.
- **Darker Chaos tint:** attacks multiply (0.46,0.2,0.72); particles/trails/lines remapped by brightness onto a ramp from near-black (0.16,0.03,0.28) to violet (0.72,0.32,1) (`ChaosRamp`); lights (0.45,0.15,0.8); boss body (0.62,0.42,0.85). Effects without an Attack: baseline of all renderers/particles when the boss is found, then every 0.2s anything new that isn't UI, an Entity body, or under a root carrying a player Attack gets `TintTree`. All originals recorded and restored in `End()` (pooled effects outlive the room). PoolManager.GetPoolItem is generic, so it isn't patched.

## v0.5.1: Corrupted Council gameplay + jump key
- **Reward = a Chaos arcana.** The Council chest: `BossRoomEventHandler.ActivateExitPortal` instantiates `TreasureChest` with `lootTableName = BossRoomEventHandler.bossTreasureChestID` (static). `TreasureChest.Break` -> `LootManager.DropLoot(table, pos)` -> `DropSkill(pos, amount, skillID, lockedRate, sigRate, elementSet, bool, bool)` (an explicit skillID is used as is). `CouncilChestPatch` (Break prefix/finalizer) sets `CouncilChestOpening` for the corrupted room's chest; `CouncilChaosArcanaDropPatch` (DropSkill prefix) swaps `__2` for a `LootManager.chaosSkillList` entry not in the private `currentPlayerSkills` (amount at least 1), once.
- **Chaos damage:** `Chaosify(AttackInfo)` on every non-player attack in the fight (SetAttackInfo postfix + the 0.2s scan): `elementType = Chaos`; the strongest of burn/slow/poison/shock/freeze chance becomes `chaosChance` (level kept, min 1), the elemental ones zeroed.
- **Chaos echoes** (instead of replacing a move: boss patterns are `Boss` states in `attackPatternList`, driven by `Boss.TransitionToNextState`): 2 Chaos-element arcana (no melee/dash/summons/wards) picked when the boss is found. `CouncilEchoPatch` (TransitionToNextState postfix): 45% per attack end, 5s cooldown (first after 6s), outline flash white -> purple over 0.6s, then `ArcanaCaster.CastAll(boss, def, aim)` (can roll enhanced). Intro card once `bossSpawned` and the dialog is closed: "Corrupted <name>", echo icons, "Chaos echoes · Chaos damage · drops a Chaos arcana".
- **Ctrl+F12** `JumpToCouncil`: on a regular stage of a run, `Forced = true`, `stageCount = stagesPerTier`, `GameController.LoadLevel(bossLevelNameDict[Application.loadedLevelName])` (the scene NextLevelLoader loads after a tier). Shift+F12 turns forcing off again.

## v0.5.0: Corrupted Council
- Rule: a tier's Council member is corrupted when any regular stage of that tier is Chaos (`CouncilCorruption.IsCorrupted(tier)` over `ChaosRun.IsChaos`, same seed, so board and fight agree). Config `ChaosStages.CorruptedCouncil`. Test: Shift+F12 toggles `Forced` (every Council fight; applies to the current room too; all boss circles purple on the board while on).
- Council fights = `BossRoomEventHandler` (fields boss, bossIntroDialogID, bossVictoryDialogID, playBossDialog...; `BossIntro` coroutine instantiates `bossPrefab`, `DialogManager.HandleDialog(bossIntroDialogID)`, `Boss.ExitIntro`; `BossOutro` -> victory dialog). **`FinalBossRoomEventHandler` derives from it**: the Start postfix skips it.
- `CouncilRoomStartPatch` (Start postfix) -> `Begin` + `CouncilCorruptionRunner`: polls `boss`, then `CorruptBoss` (SpriteRenderer colour x (0.78,0.55,1), purple `_OutlineColor`, boss bar `SetName("Corrupted " + BossDisplayName)`), and every 0.2s tints all active non-player `Attack`s (pooled boss attacks get their info before we see them). `CouncilAttackTintPatch` (SetAttackInfo postfix) tints new ones at once. `TintAttack`: visual root = parent Projectile, else the attack's parent if it's not an Entity and has <= 6 children, else the attack; sprites x purple, ParticleSystem `main.startColor`, Lights, Trail/LineRenderers; once per root.
- Dialog: `DialogManager.ParseMessage` postfix corrupts the text when `currentDialogID` is the room's intro/victory ID and the active speaker isn't a player (`*Player*` speakerID; logs the speaker IDs once): plain-text glitches (`#%&*`, stutters), tags left intact, 50% a whisper suffix, seeded by the line. `Activate` postfix: boss portrait tinted, message text lerped to purple while the boss speaks (restored otherwise). No custom rich-text tags (lines are ghost-written char by char).
- `ChaosBoardPatch` also tints the boss circle (`i % per == per - 1`) of corrupted tiers.
- Visual/dialog only; moves and stats unchanged.

## v0.4.13: rival rewards, arena Archons, stun-safe watchdog
- **Rewards (user spec):** Easy 1 standard chest, Medium 2 standard, Hard or arena Archon 1 gold, the champion replacing Sura none. `e.dropLootChest = false` (the game's drop is always gold `TreasureChestMiniBoss`); `RivalRewards` spawns `Globals.ChaosInst<TreasureChest>(TreasureChest.Prefab, null, pos, null)` 1s after death, side by side via `Entity.GetAvailableNearbyLocation`, `preventMimic = true`. Standard = the prefab's own loot table; gold = `lootTableName = "TreasureChestMiniBoss"` (`TreasureChest.SetChestType`: "MiniBoss" -> MiniBoss, "Boss" -> Boss, "TreasureChestSmall" -> Mini, "TreasureChestElemental" -> Elemental, else Standard).
- **Arena Archons:** `RivalArena.Run`, Hard portal: `RivalWizards.ArchonChance` (0.25) -> `Rivals.Spawn(..., RivalTier.Final, arenaArchon: true)` ("Fire Archon" / "Chaos Sovereign" on Chaos stages), full champion kit incl. phase 2; `mk.ArenaArchon` -> gold chest.
- **Watchdog vs stun:** giant stun = "Hurt" (MiniBossHurtState: armour break, each combo hit re-enters Hurt and `HandleDurationIncrease` extends it, combo counter/achievement on exit), then "Ready" (MiniBossReadyState, 0.5-0.75s, `AllowHurtState`). Free list now also has Ready/Regen/Stealth, any name containing Hurt/Frozen, any state whose class derives from *HurtState; the timer resets while free. Recovery goes through "Ready" (the giant's own recovery), Chase only if there's none.

## v0.4.12: champion phase 2
- `ChampionPhase` (ChampionPhase.cs), attached at the end of `Rivals.Intro` when tier == Final and `FinalBoss.Phases`. Once, at `health.HealthPercentage <= 0.5`: enabled=false for 2.2s, invulnerable, ShakeCamera(2), `OverdriveEffects` burst (temporary instance, destroyed after 3s).
  - Archon: second element = random other prefix. Keeps its 2 highest-priority arcana; the rest are removed from `availableEnemySkillsDict` (FSM keeps the states); +3 `PickVaried` of the second element's pool via `EnemyArcana.Give` (tier cooldown/windup). `mk.SecondPrefix` set (SignatureAllowed then also allows that element's own Contestant spells; Blizzard stays removed since MakeHostile already dropped it). `mk.GapMultiplier` 0.85 (used in `Rivals.MarkCast`). Title "Fire–Water Archon".
  - Sovereign: +2 arcana from any element, gap x0.7, title "Chaos Sovereign, Unbound".
  - New signature arcana among the gained ones if the old one was dropped (`SignatureMeter.SkillID` updated, hits kept). BossBar renamed, IntroUI "... awakens" card with the gained arcana. Log `FINAL phase 2: ...`.

## v0.4.11: giant intro icons + giant watchdog
- "?" icons: `IconManager.GetSkillIcon` returns a placeholder for unknown IDs (borrowed enemy skills like EarthKnightPoisonBolas have none), so the intro's null-icon tint fallback never kicked in. `IntroUI.SkillIcon` now compares against the placeholder (`GetSkillIcon("HybridBossesNoSuchSkill")`) and returns null. `IntroUI.EnemySkillIcon`: hand map `EnemyIconMap` (FlameShield->FlameShieldDash, IceBeam->UseAquaBeam, DrillCharge->UseEarthDrill, ...), else the shortest catalog SkillID ending with the skill's core name (PoisonBolas->UsePoisonBolas, FireWall->SummonFireWall...), else an element-coloured tile.
- Crash (giant) Knight stuck in its charge on an Earth giant, cause unknown. Suspects: borrowed `EarthKnightExplosionShieldState` (plays "ChargeAlt" then "Charge", sets invulnerable + floorCollider trigger + ignore knockback until OnExit; IsReady needs HP < 62.5%), or the giant's own Ready -> Dash charge. `GiantWatchdog` (all giants): same non-free state > 6s -> EndMovement + ChangeState("Chase") (runs OnExit), logs `GIANT <class> stuck in '<state>'`. Use that log line to find the real cause.

## v0.4.10: giant skill gaps filled
- `ElementalGiants.Apply`: when a giant isn't an arcana giant and installed fewer than `ElementalGiants.MinElementMoves` (2) borrowed SkillDefs, `GapArcana(kind, prefix, missing)` gives player arcana of its element. Families by style (`GapFamilies`): Knight Spell/Jump/Ward, Archer Projectile/Spell, Mage Projectile/Spell, Rogue Projectile/Jump/Spell, Lancer Spell/Projectile; one per family first, then any non-melee/non-summon arcana of the element. Uses the giant cast gap (`EnemyArcana.CastGap`) and enhanced rolls; no dash arcana, no signature.
- Counts from the Skills table: 0 borrowed = Wind/Thunder Knight, Fire/Thunder Archer; 1 = Fire Mage, Water Knight/Mage/Archer, Wind Archer, Lancers have 2 (Fire Lancer 0). The log line `GIANT ... skills added N, arcana M` shows the top-up.

## v0.4.9: boss health bars
- The game's boss bar is `EnemyHealthBar` (`Assets/Prefabs/UI/EnemyHealthBar.prefab`, static `Prefab`). `Boss.InitComponents`: `Globals.ChaosInst<EnemyHealthBar>(Prefab, null, null, null)` (no parent: the prefab has its own canvas), `Claim(this)`, `SetActive(false)`, `SetName(bossDisplayName)`; `BossIntroState.OnEnter` -> `FadeIn()`. It updates health/shield itself; its `Release` is private.
- `BossBar` (BossBar.cs) does the same for our enemies: `Attach(e, title)` hidden at the start of `Rivals.Intro` (rivals + champions), `Show()` when the intro ends; `ShowFor` for giants when `GiantIntro` shows. One shown at a time (newest wins), destroyed 1.5s after death. Fallback parent = first root screen-space Canvas if the prefab has none (logs "BOSSBAR parented to canvas ..."). Config `BossBar.Enabled`, `BossBar.Giants` (both true).

## v0.4.8: player-style signature, axe/water-arc fixes
- **Signature rework (user rule: only a signature arcana can spend it, and it fires that arcana's different signature version).** From `Player.HandleOverdrive` IL: meter full -> overdriveReady (OverdriveEffects aura `ToggleAura(true)` + `Burst(10,true,false,true)` = "PlayerOverdrive" sounds, outline, the signature skill's `cooldownRef.Reset()`), decays and expires ("PlayerOverdriveExpire"). Casting the signature skill while ready: `isUltimate = true`, `TimeScaleController.StandardFreezeIntoEaseOutTimeScale()`, invulnerability, `Burst(40,false,true,true)`, ShakeCamera(1). Signature-capable arcana = states whose ctor sets `hasSignatureVariant` (list in `Signature.SignatureStates`, from `tools/fieldwriters.ps1 "Player+SkillState" hasSignatureVariant`; matched to catalog rows by `GenArcana.ClassName`).
  - Rivals: `RivalMarker.Signature` = highest-priority capable arcana in its loadout, else the last arcana is swapped for a capable one of its pool. Intro shows "(signature)". `SignatureMeter`: hits -> Ready (aura via `OverdriveEffects.Prefab` + `Initialize(color*1.6, transform, sprite material)`), Ready for `TierSignatureSeconds` (now 8/10/12/14) then expires; while Ready it forces the signature ArcanaState out of Chase/Idle every 0.5s if `IsReady()` (gap bypassed in `ArcanaState.IsReady`). `Signature.Consume` in `ArcanaState.ExecuteSkill` fires the cue and returns true -> `CastAll(..., signature: true)`.
  - The old timed "everything empowered for N seconds" window (the random glow the user saw) is gone, and so is the cast-gap halving.
  - Enhanced vs signature split: `ArcanaCaster.SignatureCast` (static, set in SafeCast) -> `SetAttackInfo(..., isUltimate: SignatureCast)` and `isUltimate` field only on signature casts; `empowered` (enhanced: isEmpowered, extra shots, +30% dmg) can now roll for rivals too (`EnhancedArcanaChance`). Log tags ", SIGNATURE" vs ", enhanced". Finisher int args use the signature level (+1).
- Earth Axe basic floated: `EarthAxeBasic.InitThrow(Vector2, bool)` (spins out, starts `StartTimer`) added to the finisher. `EnsureLifetime`: any `MeleeAttackObject` with neither `useAnimTime` nor `useLifeTime` after launch gets a life timer (lifeTime or 1.2s).
- Water Arc NRE: `Projectile.CreateProjectile` needs the Projectile on the prefab root; WaterArc keeps it on a child -> instantiate the prefab and wire the child. Finisher `Defaults`: WaterArcProjectile arcRange 5 / flyTime 0.25 (from `CreateWaterArc`). `InitPrefabFields` now also fills parentTrans/followTrans/orbitTrans (only if empty), targetVector/atkVector/attackVec/attackVector, spawnPos.

## v0.4.7: arcana finisher
- User: a Chaos Sovereign's Hammer Throw left the hammer floating. We never run the player's skill state, only spawn its object, and many states keep driving that object: `Player+UseHammerThrow` creates the `EarthHammer`, spins it, then `ThrowHammer` -> `InitThrow(isUltimate ? 5 : 4)` (sets `updateVelocity`, starts the hit bursts) + FireProjectile. Without that it never moves.
- `tools/driven.ps1` lists, for every `Player+*` state, the calls/field writes on its prefab classes. `ArcanaFinisher.Finish` (called at the end of `ArcanaCaster.Cast`) runs a table of launch steps by prefab class (Init/Initialize/InitStrike/InitBounce/InitJavelin/Activate..., args filled by type: int level, bool empowered, Vector2 dir, Transform/GameObject/Entity caster). "Late" steps (InitThrow, ThrowAxe, ReleaseBolas, FrostWing Release, EarthCascade.SetReleaseVars, AquaBlitzBall.Activate) run 1 frame + 0.1s later, re-aimed at the target, then `updateVelocity = true` + `RefreshFlightTime`. Charge shots (any `released` bool + currentCharge/maxCharge) are released at full charge, again after Start. Runs inside OwnerContext. Logs `ARCANA finisher <Class.Method>: ran/failed/not found` once each (DebugKeys).
- `EnemyArcana.Set` uses a quiet field lookup (`ArcanaFinisher.Field`); AccessTools.Field logged a warning per missing field per cast.

## v0.4.6: rival boomerang + walking in place
- The "cyclone" every rival had (user: "Cyclone_Boomerang") is the Contestant's own `SwordThrowState` (`Assets/Prefabs/Projectiles/SwordThrow.prefab`, a spinning boomerang). `SignatureAllowed` treated it as neutral; now SwordThrow = Wind (like Tornado), unknown own spells = false, Chaos keeps all.
- `RivalAttackRedirectPatch`: an off-theme own spell (Fireball/Tornado/SwordThrow) is rewritten to "Chase" (`ref string __0`) instead of cancelled, so a finished state is never left running; skipped only when already in Chase.
- Walking in place, root cause from `ContestantChaseState.Update` IL: `MoveToTarget` returns true in attack radius -> ChangeState("Attack"); we skip it while the basic cools down, so the rival stood in Chase with Run looping (Chase replays Run only on facing change). `RivalUnstuck.FixAnimation`: in Chase, still > 0.15s -> play "Idle"+facing; moves again -> "Run"+facing.
- Also: `ArcanaState.PlayCastAnimation` ("Cast"/"Attack"+facing, logs `ARCANA <class> <id> animation: ...` once with DebugKeys), basic cooldown 0.5.
- Contestant FSM states (InitFSM): Idle, GoBack, Chase, Attack (ContestantWindSlashBasic), Hurt, Dead, Fall, Frozen, Dash, Tornado, SwordThrow, Fireball, FrostMageSummonBlizzard.

## v0.4.5: rival fixes + chaos enemy chance
- Chaos: Lancer added to `ChaosEnemies.ChaosTypes`; per-enemy roll `ChaosStages.EnemyChance` (0.5), rolled once (ChaosArmed added either way).
- Rival "walking in place": `Enemy+AttackState.OnEnter` does `attack.SetAttackInfo(skillCategory, attackSkillID="ContestantWindSlashBasic")`; with our `skillCategory = globalEnemySkillCategory` that data doesn't exist, so the basic swung for nothing in a loop. Now each rival gets `mk.Basic` (a Melee-family arcana of its element, `ArcanaDef.Basic`: windup 0.3, cd 0.9, range 0-4, registered with auto=false, exempt from the cast gap). `RivalAttackRedirectPatch` (prefix on `FSM.ChangeState(string,bool)`): for a rival FSM (`RivalBasics` map), "Attack" -> its basic state (looked up in `FSM.states`) if ready, else skip; the built-in basic never runs. Melee arcana are removed from the regular loadout. `RivalUnstuck`: in Chase, moved < 0.2 for 1s, player > 3.5 away -> `CalculateDashVector(player)` + ChangeState("Dash"), 2.5s cooldown.
- Signature rework (`RivalKit.cs`): `SignatureMeter` activates when full -> outline, `CameraController.ShakeCamera(1.5, true)`, DelayCasts(0), a window of `TierSignatureSeconds` (4/5/6/7) where `Signature.Active` = every arcana empowered and `MarkCast` gap ×0.5. It forces its highest-priority non-basic, non-dash ArcanaState via `Transition(false)` once it's in Chase/Idle. OnGUI: draining bar + "SIGNATURE!" burst. `Signature.Consume/Ready` were removed.
- Audit logs: `RIVAL kit (everything it may cast): ...` after MakeHostile; `RIVAL own spell: <state>` for the Contestant's Fireball/Tornado/SwordThrow.

## v0.4.4: chaos versions of the elemental enemy types
- User: Knight, Rogue (thief), Archer, Mage (wizard), Summoner have elemental versions on other stages, so on Chaos stages they get 1 chaos arcana + their purple palette row. `ChaosEnemies.IsChaosType` walks the class chain (covers FlameKnight etc.); not MiniBoss or rivals. `ChaosRegularEnemyPatch` (Enemy.Start postfix) arms one frame later via coroutine (`ArmRegular`: PurpleRow / tint, 1 arcana at ×1.6 cooldown). Lancers were not asked for.

## v0.4.3: chaos stage corrections (user dev notes)
- Regular enemies on Chaos stages get NO chaos arcana. Giants (MiniBoss) become Chaos giants: `ElementalGiants.TryMakeElemental` -> `ChaosGiants.Apply` when `ChaosStages.Planned` (no stage element, no SkillDefs, no summon swap). element = ElementType.Chaos, 2 arcana from `ChaosEnemies.Pool()` (PoolExact "Chaos", minus Minion/Seeker/Ward), GiantIntro with prefix "Chaos".
- Purple palette: `ChaosGiants.PurpleRow` reads the material's `_Palette` texture (RenderTexture readback), one row per `_PaletteCount` (rows along Y if height == count, else columns). Row order (direct or flipped) is chosen so the Water row is bluish and the Fire row reddish. Picks the most violet (hue ~0.78) non-element row; score < 0.25 -> tint fallback. Cached per texture. Config `ChaosStages.GiantPalette` (-1 auto) overrides.
- The Enemy.Start chaos hook was removed: it ran inside MiniBoss.Start before the palette-3 reset. Late giants go through GiantStartPatch. `ChaosStages.Apply` still calls `ChaosEnemies.ArmAll` (giants only) for the Shift+F11 toggle.
- ROADMAP.md was tidied by the user's request; their dev notes are tagged 💬 there (dedicated rival portal on X-2 stages, PvP arena, evil echo of the last run, Radiant/Prismatic stages, Arcanos safekeeping copy = ask the author).

## v0.4.2: CRASH FIX + chaos stages (built, NOT yet run in game)
- **Bug in 0.4.0/0.4.1 ("borked the game", Compass.LateUpdate NRE spam, WoL Arcanos patch failures):** `PatchAll` ran in Awake. Harmony makes Mono compile each original; Mono runs static constructors of classes the method touches. `FinalBossRoomEventHandler.Start` reads `LootManager.chaosSkillList`, so patching it ran `LootManager..cctor` before the asset bundles were loaded. That cctor builds items (`DamageUpAtLowHealth.get_Prefab` -> `ChaosBundle.Get`) -> NRE -> TypeInitializationException -> LootManager dead for the session (no loot, broken level setup, Compass NREs). Our Awake also aborted, so no "loaded" line.
- **Rule from now on: never patch in Awake.** `Plugin.PatchWhenGameReady` coroutine waits for `ChaosBundle.bundleLoaded` (+1 frame), then PatchAll, DiscoverModded, ownership patches and runners. ChaosBundle's own cctor is harmless (dictionary + fields). WoL Arcanos (installed, v0.57.0, 192 arcana, Spanish logs) defers its patches the same way.
- Chaos stages, scoped by the user: purple tiles/lights + enemies with Chaos arcana; the rival arena on that stage = Chaos rival; better rewards; "Chaos" title; board marker. Council corruption (tinted attacks, sprites, dialogue) is future work.
  - `ChaosRun.IsChaos(tier, stage)` = hash(FinalRun.Seed, tier, stage) < `ChaosStages.StageChance` (0.15, new key); never the last stage of a tier, Hub/Tutorial/PvP/boss rush/final room.
  - `ChaosStages.PlanCurrentStage` runs in the LevelGenerator.SetExitAndStorePositions postfix, before TryReplaceMiscRoom (StagePrefixOrRandom -> "Chaos"; MakeHostile uses `ArcanaCatalog.PoolExact("Chaos")` first). `Planned` is only valid for the stage key it was made for. The runner applies 1.5s after load.
  - Apply: atlas recolour (single "Chaos" variant), decoration tint, lights, `LootManager.globalGoldModifier` / `itemDropModifier` ×RewardMultiplier (mods HB_ChaosGold / HB_ChaosDrops, removed on Revert), `ChaosEnemies.ArmAll` + `Enemy.Start` postfix (1 Chaos arcana for regular enemies at ×1.6 cooldown, 2 for MiniBoss; skips Boss, rivals, critters).
  - `get_StageTitle` postfix -> "Chaos " + title. `ChaosBoardPatch` (GameProgressBoard.Enable postfix): stagesInOrder[i] with IsChaos(i / perTier, i % perTier) tinted purple (dimmers skipped).

## v0.4.1: loading-screen champion icon + chaos stage prototype (broken by the Awake patching bug; fixed in 0.4.2)
- User clarified: the placeholder icon belongs on the **loading screen**'s progress board (3 stage bosses, then Sura's Chaos icon), not in the room.
- `GameProgressBoard` (LoadingScreen.gameProgressBoard): per-element `*BossCircle`/`*Dimmer` fields plus `finalBossCircle` (RectTransform) and `finalBossDimmer`; `Enable()` -> InitializeTierOrders, SetPlayerColors, ToggleFade, SetPlayerPiece.
- `FinalRun` (FinalBossPool.cs): per-run decision. Reroll when in Hub/Tutorial (flag), or when the key `GameController.loopCount|levelNameList` changes. `FinalChampion.Roll` reads it. `ProgressBoardPatch` (postfix on Enable): tints the circle's own Image, disables its child Images (except the dimmer), adds child "HB_ChampionIcon" Image (sibling index at the dimmer). Logs the circle layout once (`FINAL board circle layout: ...`) for tuning. Config `FinalBoss.RoomBadge` (off).
- Chaos stages: `TileSet.material` = one atlas; `MeshGenerator.GenerateMeshes` builds the meshes under "Meshes", then `StaticBatchingUtility.Combine`. `ChaosStages.cs`: RenderTexture readback -> HSV remap (per-colour cache) -> cloned Material on every MeshRenderer under "Meshes"; SpriteRenderers under `Level.levelContainer` without an Entity parent get tinted; all Lights blended. `ChaosStageRunner` (DontDestroyOnLoad) resets on stage change and rolls `ChaosStages.Chance` (default 0) 1.5s after load. Shift+F11 cycles.
- Check: whether tile shaders sample `mainTexture` (if no visible change, find the shader's texture property), gamma vs linear on readback (washed-out colours = use the Linear readwrite), cost in ms, the board layout log.

## v0.4.0: final-stage boss pool (built, NOT yet run in game)
- User wants: champions sometimes instead of Sura, a placeholder icon showing "you won't face Sura", and the normal ending plus Chaos arcana unlock when the champion is beaten.
- Game flow: Sura is a scene object "FinalBoss"; `FinalBossRoomEventHandler.Start` sets `boss` = it. `Update`: when boss fsm "Dead" and not all players dead and !bossDefeated: if finalBoss.chaosMode && !secondFormStarted -> ChaosIntro; if superModeAvailable && superMode && !thirdFormStarted -> SuperIntro; else bossDefeated -> AnnounceVictory -> `BossOutro` (`LootManager.GetLockedChaosArcana` -> `Player.HandleSkillUnlock`, achievement) -> `ActivateExitPortal` (RunData timestamp, RunHistoryEntry.Save, DeathSummaryUI, LevelSummary "Ending"). `FinalBossDeadState.OnEnter` with chaosMode=true takes the final ("DeadHoodless") branch.
- `FinalBossPool.cs`: postfix on `FinalBossRoomEventHandler.Start` -> `FinalChampion.Roll` (config FinalBoss.Enabled/Chance 0.35/ChaosSovereignChance 0.3). Component polls room `bossSpawned` -> HideSura (enabled=false, invulnerable, renderers and colliders off, every EnemyHealthBar hidden) -> `Rivals.Spawn(pos, prefix, RivalTier.Final)` + `Rivals.Intro` (shared intro, refactored out of RivalArena). On champion down -> Sura chaosMode=true, superMode=false, room secondFormStarted=thirdFormStarted=true, `sura.fsm.ChangeState("Dead", false)`.
- `RivalTier.Final` (TierHP 2600+200*diff, 5 arcana, gap 1.1, no mini-boss chest). `FinalChampionBadge` OnGUI top-right placeholder.
- F12 debug. Encoding note: PowerShell `Get-Content -Raw` without `-Encoding utf8` mangles UTF-8 ("·" -> "Â·"); use the Edit tool or pass -Encoding utf8.
- Risks to check: Sura's lamps/orbs or BossIntro leftovers during the champion fight; whether her death state's time-freeze or "DeadHoodless" anim is visible (she's hidden); badge timing (room Start may run at floor load).

## v0.3.2: rival fall protection
- User: v0.3.x "working great". Asked for player-like fall protection on rivals.
- Player: `Fall.Update` keeps `preFallPos` (last ground position); `Player+PlayerFallState` on finishedFalling -> `TakeFallDamage` (AttackInfo "Pit", `Player.FallDamage` stat) -> after fallDelay 1s respawn at `Entity.GetAvailableNearbyLocation(preFallPos, false, false)`. `ContestantFallState.Update` calls base `FallState.Update`, then teleports to `myOrigin` and goes to Chase.
- `RivalFallPatch` (RivalKit.cs): postfix on `Entity+FallState.Update`; for rivals, once per fall: myOrigin = safe spot (restored next frame), HP -= max(player FallDamage, 5% max HP) (never below 1), 1s invulnerability.

## v0.3.1
- User rule: **signatures only for the player, rivals and the Council members** (the Council has its own signatures in its movesets; leave them alone). Everyone else can use *enhanced* arcana. Giants no longer get a SignatureMeter. `ArcanaState.ExecuteSkill`: with a meter -> `Signature.Consume`; without -> roll `EnemyArcana.EnhancedChance` (0.2) for an enhanced cast (same empowered path).

## v0.3.0: dash arcana, signature, summons, wards (built, NOT yet run in game)
- User asks: rivals dash and charge a signature from hits like the player (so dash arcana work), and summon arcana + wards must be in ("the Summoner already summons elemental agents").
- Game recipe found: `Summoner+SummonerMinionState.SummonEnemy` (ChaosInst minionPrefab, name += skillCategory, `parentTrans`, scale 1.25, `isEnemy = true`, `SetSkillInfo(cat, "<El>SummonerMinion", 1, false)`, useSummonDuration false, useBurst if diff>0, startingHealth 35) and `SummonerSeekerState` (SetTransforms(parent, parent, null), SetThrowPosition, isEnemy, `attack.SetAttackInfo(cat, "<El>SummonerSeeker")`, health 5). All 5 elements have both stat IDs. Ctors need `Summoner`, so the recipe is reimplemented in `Summons` (ArcanaCaster.cs). Summons run WITHOUT OwnerContext (that would invert their native enemy targeting).
- Catalog: `tools/gencatalog.ps1` now emits families Minion / Seeker / Ward and kinds Minion / Seeker / Ward (Excluded = buffs + heal only). `ArcanaDef.EnemyStatID` and `Castable` (summons need enemy stats). `ArcanaCatalog.Pool` excludes Dash; `DashPool` holds them.
- New files: `ArcanaCaster.cs` (`ArcanaCaster.CastAll/SafeCast/Cast`, `Summons`, `SummonLeash`, `ArcanaState` moved here), `RivalKit.cs` (`DashArcana` + patch on Contestant+DashState / Enemy+DashState OnEnter/OnExit; `Signature`/`SignatureMeter` with OnGUI bar and outline; `Attack.ExecuteAttack` postfix counts hits on Player colliders).
- Ward: Delivery.Ward = AtSelf + `MakeHostileObject` (Ally* names -> Enemy*, layers) + Ward.spawnPosition.
- Empowered: `SetAttackInfo(..., isUltimate: true)`, isEmpowered/isUltimate bool fields set on prefab MBs, shots up, scale 1.2, damage ×1.3, windup ×1.4.
- Config: `EnemyArcana.ExcludeFamilies` (new key, so existing cfg files don't block new families).
- Check in game: `RIVAL <el> pool: N arcana, dash <id> (of N), signature after N hits`, `ARCANA ... summoned ...`, `SIGNATURE ... ready/unleashed`, whether minions/seekers attack the player, ward hurtbox breakable, dash effects placement.

## v0.2.0: Enemy Arcana v2 (built, NOT yet run in game)
- User goal: rivals and giants get ALL thematically relevant player arcana (no limiting variety). No off-element arcana (no fire on a thunder rival), but keep a "jack of all trades" rival. Also pull in modded arcana.
- Files: `ArcanaCatalog.Generated.cs` (generated, 233 rows; regenerate with `tools/gencatalog.ps1 -OutFile ArcanaCatalog.Generated.cs`), `ArcanaCatalog.cs` (runtime build: element via `StatManager.GetSkillData("Player", id)` + `AttackInfo.GetInfoFromData(player...)` `.elementType`; family -> Delivery defaults; `EnemyArcana.Tuned` overrides; modded discovery + `IlScan`), `OwnerContext.cs` (dynamic Harmony prefix+finalizer on Awake/Start/OnEnable/Update/FixedUpdate/LateUpdate/OnTrigger*/OnCollision* and iterator MoveNext of every prefab class in the catalog, plus Projectile/Wave/ThrownItem; swaps `GameController.enemies` and `players` while owned code runs; tags spawned objects; `Attack.Awake` tagging; `SetAttackInfo(AttackInfo,int)` handling).
- `EnemyArcana.cs` rewritten: Delivery Projectile/Wave/AtTarget/AtSelf/Melee; Shots/Spread/ShotDelay; `InitPrefabFields` by name; each shot runs inside `OwnerContext.Enter(parent, true)`. The `Risky` list is gone (ownership replaces it). Config `EnemyArcana.Families`.
- Rivals: `ArcanaCatalog.Pool(prefix)` ("Chaos" = all elements) + `PickVaried` (spread over Delivery, or Element for Chaos). `SignatureAllowed`: Fireball only Flame, Tornado only Wind, Blizzard only Frost, Sword Throw all; Chaos keeps all (enforced in the HandleCooldowns postfix and Blizzard removal). Config `RivalWizards.ChaosChance` 0.15. F11 cycles 6 pools.
- Log lines to check: `ARCANA catalog: N castable arcana (Flame x, ...)`, `ARCANA ownership patches: N methods on M prefab classes (ms)`, `RIVAL <el> pool: N arcana`, `ARCANA ... cast <id> [element, family/delivery xN, attacks k]`, `disabled for this session`.
- Known risks: swapping enemies/players inside owned code may confuse arcana that summon allies; Melee basics spawned unparented may look odd (remove "Melee" from Families); Dash family spawns at self only (no dash movement); ownership patching cost at startup (logged ms).

## v0.1.2 (not tested; superseded by v0.2.0)
- User test of 0.1.1 (Thunder Medium): the rival "used wind cyclone and thunder dragon, hurt himself, never tried to kill me". Log: SummonLightningStorm `attacks 0` (spawns strikes later via its own skillCategory/skillID fields + validTargets = enemies). ShockDragon targets `GameController.enemies` via GetClosestTarget. Robe Vigor logged "HP -40%".
- Only one attack layer exists (`ChaosCollisions` "Attack"), so targeting is purely attack info (targetNames / IsAllyCheck / IsSkillOriginator), not physics.
- Scratch tool `risk.ps1` (IL scan per class: SPAWNS / SETINFO / TARGETS / PLAYERREF) produced `EnemyArcana.Risky` (19 skill IDs, off unless `EnemyArcana.IncludeRisky`).
- `ArcanaOwned` component on every spawned arcana root. The SetAttackInfo postfix re-owns "Player" calls under an ArcanaOwned parent. `Attack.CheckCollision` prefix: if the attack is ArcanaOwned, or atkInfo.entity is a rival, and the target collider's Entity is an Enemy -> false.
- `ContestantSpellStates`: prefix/postfix on Fireball/Tornado/SwordThrow `OnEnter` + `Update` set `Rivals.CurrentCaster` (saved and restored).
- Robe fix: `isIncrease` is private (FieldRef). Factor: |v|<=1 -> 1±v, <=3 -> v, else flat/500. Each robe mod is logged (`RIVAL robe mod ...`) for tuning. `ARCANA <type> targets: ...` is logged once per caster.

## v0.1.1 (tested: Blizzard gated, but self-hits; see v0.1.2)
- User test of 0.1.0: robes look great. Problems: arcana "static" (log: Wind rivals always rolled from the same 3; the Hard rival never cast any; Medium cast once) and an unannounced Blizzard at fight start. Relic pool logged only 8 stat relics.
- Cause: `Contestant.InitFSM` registers `BlizzardState` "FrostMageSummonBlizzard" (windup 0, cd 10, extra skill). `ContestantChaseState.Update` calls `HandleExtraSkills(true,false,false)` before its own spell logic, so Blizzard bypassed the gap and won on priority.
- Fix: `Enemy.HandleExtraSkills` prefix (rivals: skip while the gap runs) and postfix (on true: `Rivals.OnSkillUsed` -> MarkCast + reshuffle every skill's `priorityLevel`, the used one to 0). Blizzard is removed from `availableEnemySkillsDict` unless Frost. Intro shows "SummonBlizzard" for Frost.
- Catalog grew to ~40 (see EnemyArcana.Catalog). `EnemyArcana.Broken` blacklists any arcana whose Cast throws. Tier arcana counts 2/3/4.
- Chest: `EnemyDeadState.EnemyDropLoot` instantiates `TreasureChest.Prefab` and calls `LootManager.DropLoot(chestLootTableID...)` when `dropLootChest`. Contestant's chestLootTableID is already "TreasureChestMiniBoss", so MakeHostile sets `dropLootChest = true`.

## v0.1.0: pacing, intro reveal, robes and relics (tested: robes look great)
- User test of 0.0.9: rivals work (F11 arena, tiers, MakeHostile) but "insta-cast everything". Cause: Contestant ctor cooldowns (tornado 6, swordThrow 5, fireball 8, dash 1.2 with 4 charges), ready flags true at spawn, casts after AnimPlayed(0.2). Plus full player damage. The Thunder rival logged no ArcanaState casts at all (unknown why; check).
- Pacing: `Rivals.CanCast/MarkCast/DelayCasts` (per-enemy next-cast time). `ArcanaState.IsReady` also checks CanCast, and OnEnter does MarkCast. `Contestant.HandleCooldowns` postfix forces tornado/sword/fireball ready=false during the gap; OnEnter postfix on its 3 spell states does MarkCast. Tier tables in `Rivals` (TierCastGap, TierDamage, TierWindup, TierCooldown). Giants use config `EnemyArcana.CastGap` (2.5).
- `IntroUI.cs`: OnGUI title, subtitle and icons revealed left to right (0.55s apart, pop-in); returns its duration. Sprites drawn via `GUI.DrawTextureWithTexCoords` on `sprite.textureRect`. Lookups: `IconManager.GetSkillIcon/GetItemIcon/GetWizardSprite`, `TextManager.GetSkillName/GetItemName/GetOutfitName` (all fail soft).
- `RivalLoadout.cs`: `Outfit.OutfitList` -> random robe; `outfitColorIndex` -> `_PaletteIndex` on the rival sprite (Contestant.InitElement uses 24, i.e. the player sheet; unverified it's the same sheet). `OutfitModStat` (modType + add/multiModifier.modValue) -> `RivalBonus`. Relics: `LootManager.availableItemIDList` (private, via Traverse) -> `Item.CreateItem(id)` class name -> `RelicEffects` table (29 classes). Bonus: Hp/Damage/Cooldown/Speed multipliers, Armor/Evade via stat AddMod, Crit via ReOwn. Config `RivalWizards.Robes/Relics`.
- `GiantIntro.cs`: attached in `ElementalGiants.Apply`; shows the giant's installed SkillDefs and arcana within 9 units, once. Config `ElementalGiants.Intro`.
- Check in game: robe colour (pink = wrong sheet), relic pool size in log (`RIVAL relic pool: N`), icons null for enemy skills (they fall back to coloured squares), outfit stat magnitudes (log line `bonuses:`).

## v0.0.9: Rival wizards (tested by user: works, needed pacing)
- `RivalWizards.cs`. Postfix on `LevelGenerator.SetExitAndStorePositions` -> `Rivals.TryReplaceMiscRoom`: find the `RoomType.Misc` room via `Level.GridRoomTupleList` (Tuple `.Second` = Room component), hide `Interactables/*` except `Portal`, then `RivalArena.Create(Level.miscRoomPortalInPosition, stage prefix or random)`.
- RivalArena: 3 `Portal.Prefab` instances (fields set via Traverse: targetLocation, targetSpawnOffset, color, createReturnPortal) tagged with `RivalPortal`. A `Portal.OnTriggerEnter2D` prefix calls `Choose(tier)`. Coroutine: wait 1.2s, `Enemy.Spawn("Contestant", ...)` + `RivalMarker` (added before Start), wait 2 frames, `enabled=false`, invulnerable, camera override, OnGUI banner, wait IntroSeconds, enabled=true.
- `Contestant.Start` postfix -> `Rivals.MakeHostile`: rename AllyHurtBox/AllyFloorContact back, layers Player->Enemy and AllyFloorContact->EnemyFloorContact, `skillCategory = Enemy.globalEnemySkillCategory`, allies->enemies lists, `targetGroup = GameController.players`, HP via `NumVarStatMod("RivalHP", hp, 10, Override, true)` on `health.healthStat`, arcana via `EnemyArcana.Give(e, defs, cdMult)`.
- Contestant's own states use "Player" stats: a prefix/postfix on `Contestant.Update` sets `Rivals.CurrentCaster`; an `Attack.SetAttackInfo(string,string,int,bool)` postfix calls `EnemyArcana.ReOwn` while it's set. `ReOwn` is idempotent (the damage multiplier is applied once per AttackInfo). The target-list template falls back to `NeutralKnightAttack` in `globalEnemySkillCategory`.
- Config `RivalWizards.Enabled/Chance(0.3)/IntroSeconds(4)`. F11 opens an arena at the player.
- Risks to check: misc-room NPCs might spawn after generation (then still visible); portal colours applied in Awake before our fields are set; portal/rival offsets vs room size; rival palette; Contestant states that SetAttackInfo outside its Update (coroutines) won't be re-owned; whether the dodge logic still makes sense when hostile.

## v0.0.8: Enemy Arcana (built, NOT yet run in game)
- New file `EnemyArcana.cs`: `ArcanaDef` (element, player skillID = arcana `staticID`, prefab class with static `Prefab`, Delivery Projectile/AtTarget/AtSelf, windup/cd/range/prio) and `ArcanaState : Enemy.SkillState`. OnEnter: base + `movement.EndMovement` + `windupStopwatchID = ChaosStopwatch.Begin(windup,...)`. ExecuteSkill: base (queues exit, `exitTime` 0.4) + spawn. Projectiles go through `Projectile.CreateProjectile(parent, prefab, pos, rot, null)`, then set parentObject/parentEntity/moveVector; others use `Instantiate`. Every child `Attack` goes through `MakeEnemyAttack`.
- **Team fix:** `Attack.SetAttackInfo("Player", id)` gives real stats, but `GenerateAttackInfo` credits a "Player" category to `GameController.playerScripts[0]` and uses the player's `targetNames`. So we overwrite skillCategory, entity, gameObject and targetNames (from `StatManager.GetSkillData(enemy.skillCategory, enemy.attackSkillID)` + `AttackInfo.GetInfoFromData`). `IsAllyCheck` only skips when the category starts with "Player". `ExecuteAttack` uses atkInfo as-is (no regeneration).
- Arcana catalog dump: all `Player+*` skill states with staticID and prefab classes; regenerate with an IL scan of `get_Prefab` calls and `.cctor` strings. ~200 entries (including Basic/Dash variants).
- SuperCoffin: `GiantKind` "" (no borrowed enemy skills), `UsesArcana` and `NoElementPalettes`, so it keeps palette 3 and gets `Tint` (sr.color, _Color, _OutlineColor/_OutlineColor2). Config `EnemyArcana.DamageMultiplier` (1.0) and `EnemyArcana.AllGiants` (false).
- Things to check in game: projectiles hit the player and not enemies; AtTarget prefabs (BoulderDrop, Tornado, WaterBlast, LightningStrike) may need init that the player state normally does; some prefabs may follow the player or a cursor; tint/outline visibility; whether MiniBoss armor flashes clear the outline.

## v0.0.7 (coffin skills + summon swap)
- Coffin skills as above. `SwapSummonMinions`: the giant's "Summon" SkillState `enemyPrefabKey` is swapped to `<Prefix><Key>` if that prefab exists (SkeletonMage -> Mage). F10 rerolls add skills cumulatively (debug only).

## Current plugin (v0.0.6 base)
- Feature: Harmony postfix on `MiniBoss.Start` plus every giant's own `Start`; applies only from the most-derived one. On an elemental stage the giant always takes the stage element (`MatchStageElement`, default on). On neutral stages `NeutralStageChance` (0.5) picks a random element. Sets `element`, palette on all child palette-swap sprites, and adds that element's matching enemy skills (Knight->Knight set, Summoner->Mage set, Coffin colour only). Config in `BepInEx\config\osi.wol.hybridbosses.cfg`.
- Hotkeys: F5 grouped enemy list + giant skill lists, F6 cycle palette, F7 field dump, F8 spawn next Super* giant beside player, F9 dump element->palette, F10 cycle nearest giant through the five elements.

## Next steps
1. In a run: F8 to spawn each giant, F5 to see `GIANT ... -> element, palette, skills added N` and `GIANTSKILLS`, F9 for the palette table, F10 to try every element. Watch the log for `Failed to add` / exceptions while giants use borrowed skills (likely failure: missing animation names on the giant's animator, or a skill casting `ent` to its own class).
2. Fix whatever breaks; consider giving giants the element's `attackSkillID` damage element, an element-coloured aura/outline, and covering Wind/Thunder Knight (no transplantable skills yet) by borrowing Rogue/Lancer skills.
3. **Hybrid mini-boss/boss:** subclass `MiniBoss` or `Boss`, register states in `InitFSM` the way `FinalBoss` does, borrowing attack states from `FireBoss`/`IceBoss`/`EarthBoss`/`AirBoss`, with a phase list (element, states, palette) and an element particle/palette change as the telegraph. Read `FireBoss` (simplest) first.
4. Rival wizards and extra final bosses: after studying the PvP classes and `FinalBossRoomEventHandler`.

## Files
- `Plugin.cs`, `WolHybridBosses.csproj`: current plugin and build
- `reference/decompiled_FinalBoss_Boss_MiniBoss_EnemyFactory.cs.txt`: **missing from the folder** (never saved, as was the earlier v0.0.5 draft). Re-export from ILSpy if needed. Was: ILSpy output (FinalBoss ~lines 1-3200, Boss ~3210, MiniBoss ~4103, EnemyFactory ~4502). Strip CRLF before grepping.
- Decompiling: ILSpy -> expand `Assembly-CSharp` -> `-` namespace -> right-click class -> Save Code.

## v1.1.1: centred bounty cards, the Primordial Alchemist (built, not yet run in game)
- **Bounties:** BountyBoard.Announce queues a centred IntroUI card (waits while IntroUI.Busy or a menu is open): Hub arrival (2.5s delay, 6s), run start (1.5s, 5s), each progress step (3s). The in-run top-left line is gone; the Hub keeps its line.
- **Primordial Alchemist:** WhiteAlchemist.Name is now "The Primordial Alchemist" (class names unchanged). WhiteAlchemist.Monologue runs in FinalChampion.Swap before Rivals.Intro: a self-introduction, a line on the player's dual-infused arcana (else single infused, else none), a line on the most-carried element (Infusion.CurrentElement over assignedSkills), and a challenge; boss frozen, invulnerable, camera on it. Then a RivalBanter with RivalVoice.Primordial gives half-health and defeat lines.
- **LegendAPI** is a hard dependency (manifest + BepInDependency); Arcanos stays soft (README: recommended). MantleRobe keeps its no-LegendAPI fallback.
- **Nocturne:** NocturneInteractPatch prefix (Free on, not yet signed up) sets CurrentDialogIndex to 2 (Traverse property) so lines 0-1 (the 10-gem pitch) are skipped; line 2 signs up at cost 0, then line 3 (Thanks) and the preset menu.
- **Team match ally:** Contestant.targetEnemyGroup = true right after Enemy.Spawn (Contestant.Start reads it: Ally hurtbox/floor names and layers, skillCategory EnemyOnly). AllyHealth then sets targetGroup = enemies, currentGroup = allies, moves it from GameController.enemies to allies. EnemyArcanaFriendlyFirePatch lets enemy-vs-enemy hits through when exactly one side is in GameController.allies. The 1.1.0 ally was hostile (log: ARCANA Contestant targets AllyHurtBox...).
- **Team match flow:** BuildRoom(..., largest) picks the biggest Survival/Challenge/Standard room. Ally and both rivals spawn at once, frozen; Rivals.IntroCard (freeze, card, camera, invulnerable for card + extraHold) per rival, then Rivals.Release for all. Rivals.Intro = IntroCard + wait + Release.
- **League board:** LeagueMenu (on the Echo host object) finds the Hub statue as the largest enabled SpriteRenderer whose name / sprite / parent name contains "statue" (logs `LEAGUE statue: ... candidates` once); Interact within 2.8 of its bounds opens it, F2 anywhere in the Hub. BountyBoard.OnGUI is gone.
- **Test mode:** Plugin.TestMode (latched once Debug.Hotkeys is seen on): Progress.Save and InfusionUnlocks.Save skip; NoTestUnlocksPatch skips Player.HandleSkillUnlock(SkillState, bool) (picked-up arcana, final Chaos arcana); NoTestChaosUnlockPatch makes LootManager.GetLockedChaosArcana return empty. The game's relic / robe unlocks are not covered.
- **Test keys:** Alt+1 tournament, Alt+2 team, Alt+3 ForceAlchemist + JumpToFinal, Alt+4 FinalRun.ForceArchon + JumpToFinal, Alt+5 RivalEvent.OpenArchonHere (forceArchon). Alt+F9 is NVIDIA ShadowPlay's record key, the likely reason it did nothing.
- **Ally attacks now:** the Contestant prefab has onlyTargetPlayers = true, and Entity.GetClosestTarget then skips any target not tagged "Player"; AllyHealth clears it.
- **InRun is a whitelist:** Fire / Ice / Earth / Air / Lightning (+ "BossLevel") and FinalBossLevel. PlayerRoom (your house, where Tomi's book was filtered to held arcana), PvP, PvPArena, menus count as home. BountyBoard's home/run switch uses !InRun.
- **Final room on champion runs:** FinalChampion.Roll sets the room's playBossDialog = false (BossIntro then skips the walk-up, torches and dialog block). Update hides Sura's renderers as soon as the room's boss is known. Swap: HideSura, LightTorches (regularModeTorches + every Torch, Toggle(true), staggered with MageFireballRelease), camera on the throne, Arcanos "Teletransporte" flash, spawn, Monologue (Alchemist: WhiteAlchemist.Monologue; Archons: ChampionSpeech.Monologue with ArchonLines.IntroLines), Rivals.Intro, then RivalBanter (Primordial / Archon voice).
- **Archon look (Archon.cs):** ArchonLook.Setup at the end of MakeHostile for Tier Final (not Alchemist, not Echo): RecolorBody with the prefix's ramp (Prism keeps its own look) + WhiteAura.Attach(owner, mat, colour) in the element colour.
- **Portal labels (PortalLabel.cs):** OnGUI text under rival / trial / way-back portals within 14 units.
- **Alt+6 instakill:** TestKeys.Tick (from Plugin.Update while hotkeys are on) sets every GameController.enemies member above 1 HP to 1 HP every 0.2s.
- **Loading board, Alchemist runs:** Sura's portrait and ring are multiplied by WhiteAlchemist.White (about 0.96-1.0), so they look almost unchanged; only the Chaos icon is hidden.
- **Sura hidden from the start:** FinalChampion.HideSuraEarly runs every frame until the swap (room boss, else finalBoss, else FindObjectOfType<FinalBoss>): renderers off, Boss.healthBar inactive, no damage numbers. Doing it once let her intro states and the bar's FadeIn turn them back on.
- **Arena tint (ArenaTint.cs):** called in Swap after LightTorches with "Pure" (Alchemist, bright lights) or the prefix ramp (Prism: lights only). MeshRenderers outside entities, UI and our objects get mainTexture = RecolorEngine.PaletteTwin(texture, key). Torches and the FinalBossArena / FinalBossStageObjects / FinalBossWalkup roots go through RecolorBody (inactive children too). Lights are lerped to the colour, and the camera background is shifted.
- **Board portrait:** ProgressBoardPatch swaps BossPortrait's sprite for RecolorEngine.Twin(original, "Pure" or ArchonLook.RampForPrefix), restoring the original sprite each Enable; it falls back to the old tint.
- **Final victory fix:** FinalBossRoomEventHandler.Update returns early while finalBoss.chaosMode is true (waiting for the Chaos form) and only then declares bossDefeated. Finish set chaosMode = true for the DeadHoodless branch, so the room waited forever. Now, a frame after ChangeState("Dead"), chaosMode = false and the room's superModeAvailable = false; the log says `FINAL victory declared`, or warns.
- **Castle tint:** ArenaTint.ApplyFor runs at FinalChampion.Roll (+2 frames, TintSoon) and again in Swap. One pass over scene roots: palette sprites get a PaletteTwin palette, others a Twin sprite (else a Mid tint), meshes a PaletteTwin texture, lights a lerp (once; torch lights every pass). Instance ids are tracked per scene so nothing is recoloured twice. The log line includes the ms it took.
- **Merchant:** InfusionStockPatch first offers one of InfusionUnlocks.Versions(skillID) at UnlockedStockChance (0.5, ×1.1 price), then the old random InfusedStockChance roll.
- **Robe icon:** IntroUI.RobeIcon(row): IconManager.GetWizardSprite takes a pose name (the old call passed an outfit id and got a random raw pose). It takes the private WizardSprites table (Traverse), a front pose, and maps each pixel's red channel to a column of the player's wizard _Palette at the robe's row (mk.RobeColor), cached per row.
- **Copied enemy sprites (ghost, after-images, soul):** EliteGhost.UsePalette gives the copy a new Material(src.material) and tints/fades through _Color; FadeOut sets _Color too.
- **Tint skip list:** ArenaTint.Skip also leaves alone anything under a component named like Npc / Store / Shop / Merchant / Item / Pickup / Loot / Chest / Portal / Pedestal / Price / Gold / Gem / Interact / Prompt / Emote (cached per transform, cleared per scene).
- **Home:** TomiInfusion.AtHome = Hub or PlayerRoom. BountyBoard waits on any other non-run scene (title, loading, PvP), and a queued card is dropped there. ModifiersMenu opens only AtHome and not over the League / Nocturne menus.
- **Team match targeting:** after Release, both rivals get targetGroup = GameController.allies and onlyTargetPlayers = false, so they fight the ally too.
- **Cleanups:** WhiteAlchemist.Monologue calls ChampionSpeech.Monologue; Bounties.Reward is shared (BountyBoard, LeagueMenu); Bounties.ShowUntil is removed.
- **Roadmap:** a "Planned" list: alternate endings per champion, primordial robes from Archons, league rank rewards, choosing your ally, a bounty choice.
- **Primordial robes (PrimordialRobes.cs):** 8 LegendAPI outfits (AlchemicalPrimordial<Prefix>), unlocked by Progress robe.<Prefix>, set by PrimordialRobes.Unlock from FinalChampion.Finish (non-Alchemist) and RivalEvent.Run (an arena Archon beaten). The customMod callback sets the worn prefix. PrimordialRobeWearer (Echo host) recolours the player's palette sprites to the ramp (Prism: aura only), adds an aura in the element colour and a cdStr mod (robe Cooldown) on equipped arcana whose current element (or second element) matches. PrimordialRobeAttackPatch (SetAttackInfo postfix, Priority.Last, after the infusion) applies Damage and Status once per AttackInfo on matching player arcana (looked up in Player.skillsDict).
- **Grandmaster's Robe:** a LegendAPI outfit, unlocked at League.RankIndex >= TopRank (dynamic). GrandmasterRobeHitPatch on Health.TakeDamage raises the AttackInfo damage ×1.3 for that hit and puts it back in the postfix, when the attacker is the Player and the target Entity is a Contestant or Boss. Gold aura through PrimordialRobeWearer. The rank-up card announces it.
- **Epilogues:** ChampionEpilogue.Play runs at the end of FinalChampion.Finish after the victory (playBossDialog = false already skips Sura's victory dialogue in BossOutro): it waits for cards, speaks three last lines (per element, or the Alchemist's), then shows an "Ending: ..." card. The game's Ending scene is unchanged.
- **Hit flair (HitFlair.cs):** HitFlairPatch on Health.TakeDamage (player only). A landed hit means health went down or the method returned true; it returns true only on a killing blow. Attacker = info.entity ?? the Entity argument. It flairs for ElementalNeutral-marked enemies, blobs, ghouls and MovingStatue (golems). The element is info.elementType, else the mark's element, else Enemy.element (Neutral: nothing). A ParticleSystem built in code (Sprites/Default + white texture) bursts per element, at most once every 0.12s.
- **Council board portraits:** ChaosBoardPatch marks corrupted / infused members' portraits with RecolorEngine.Twin(sprite, ramp) (ForElement / ForVariant; Prism falls back to the old 60% blend).
- **README** brought up to 1.1.1 (eleven specials, champions and endings, tournaments, league, robes, merchant, progress file).
- **True form (AlchemistTrueForm.cs):** WhiteAlchemist.Setup first calls RememberPalettes, which keeps each palette sprite's original _Palette, then turns white. At HealthPercentage <= 0.25 with Earned (every robe in Forms(): the 6 base, + Radiant with Arcanos): freeze 3s, a line, a card, heal to 60%, gap ×0.65, then NextForm every 9s: PaletteTwin(original, ramp) per sprite, the aura swapped, the previous form's two arcana dropped (mk.Arcana + availableEnemySkillsDict "Arcana" + id), two of the new element given (EnemyArcana.Give). Alt+7 sets every robe (TestMode: memory only) and jumps to the Alchemist final.
- **Gear reactions (GearReaction.cs):** ForRival / ForArchon / ForAlchemist pick a line from the worn Primordial robe (same element or another), White Mantle, Grandmaster's Robe, or the Grandmaster rank. Rivals: FollowRival 3.6s after the greeting (duel, tournament and team Challenger; not the Echo). Arena Archon: SayLater. Final Archon / Alchemist: a line before the challenge in their intro.
- **Journal:** LeagueMenu page 1 (Tab / Left / Right / A / D / pad Skill3 switch; Up / Down / W / S / pad Skill1 / Skill2 scroll, 10 rows): InfusionUnlocks.UnlockedIds with Versions > 0, sorted by name, each with its icon, the coloured versions, the pair count and Tomi's selection (Label). Page 0 says when the true form is earned.
- **Release:** 1.1.1 is the Thunderstore update (CHANGELOG 1.1.0 is folded into it). The zip holds manifest.json, icon.png, README.md, CHANGELOG.md and WolHybridBosses.dll at the root, like 1.0.0.
- **Tomix (Tomix.cs), v1.1.2:** TomiInfusion.SpawnAt(at, makeTomix = true) returns the SpellBookNpc, and Tomix.Make adds TomixMark (a name label over him), renames him HB_Tomix and does RecolorBody "Radiant" (gold). Runs: TomiAtMerchantPatch spawns him. Hub / house: BountyBoard starts Tomix.BesideTomi on each home scene change (+2.6 x from the first SpellBookNpc). TomixInteractPatch (SpellBookNpc.Interacted prefix) skips Tomi's dialogue for him: a line in RivalSpeech, openedByTomix = true, the "Straighten" anim, PlayerRoomUI.CurrentUI.OpenSpellBook(player, pos). TomiInfusion.Opened consumes the flag into `infusing`; Update / OnGUI do nothing unless infusing, so Tomi's book is vanilla. TomixJournal (on the TomiInfusion object), Hub only: J / pad Interact toggle; Left / Right / pad Skill1-2 for the element page; Up / Down / pad Skill3 to scroll (wraps). Entries are singles of that element and pairs containing it. [I] handling pauses while it's open. The League board journal page is removed.
- **Conversations:** ChampionSpeech.Converse(speaker, lines, colour) pauses players (GameController.PauseAllPlayers(true / false)), says each line with a long timer, and advances on Space / Enter / E / F or pad Confirm / Interact. The first press calls RivalSpeech.ShowAll (finish typing), the next one moves on; it auto-advances after 4.5s + 0.06s per character. RivalSpeech.Skippable draws a blinking "Confirm ▶". Monologue (Archons, Alchemist) freezes the boss with 600s invulnerability for the whole conversation, cleared after. The epilogue uses Converse too.
- **True form fix:** it started during the intro because health right after spawning is still the base wizard's (well under 25% of the real max), and Awaken re-enabled the boss mid-monologue. It now needs ChampionPhase.Shifted (phase 2 finished), owner.enabled, and health seen above 27% first. The card lists the element names (no null-icon squares).
- **Version 2.3.9** (Magnum Opus; versions are 2.x from now on). TestKeys.AllRobes (default = Debug.Hotkeys, Alt+R toggles) makes every robe's Unlocked true (WhiteMantle, PrimordialRobe, GrandmasterRobe, PhilosophersRobe). The Stone is no longer auto-granted: PhilosophersStoneUnlockPatch (Item.IsUnlocked(id, false) postfix) reports it unlocked once Philosopher.Defeated, so the RelicChestUI (LootManager.completeItemDict, IsUnlocked) offers it. Its listing is logged once ('RELIC chest:'). PhilosophersStone.GrantForRun at run start (BountyBoard) adds the relic once Philosopher.Defeated. Philosopher.Rewards also unlocks the PhilosophersRobe. PureStages / InfusedStages ApplyAttack also run Infusion.PaletteFx. Reminder: in test mode Progress isn't saved (unlocks last only for the session). Exposure < 1 for dark art (mean brightness < 0.3); Map then lifts t into [DarkLift 0.35, 1]. The anim effect log lists each renderer's sprite / shader / palette / twinned state. Alt+O = TestKeys.NextPhase (AlchemistTrueForm.Started / PureStarted / Cycling). The Shift+F12 cycle includes Pure (Purified). InfusedAnimEffectPatch (AnimEffect.Play prefix) recolours pooled sprite animations near infused casts (RecolorSprites with no source, plus palette twins), undone on the next plain play. On RampKey stages (Infused / Pure) decorations get Twin sprites (origDecorSprites restored on Revert), and skipped textured meshes are logged. Pure progress counts groups (Water and Ice are one): InfusionUnlocks.PureGroups / PureMissing. Azoth and the Primordial Alchemist are both "it" in all text. Lore lives in LORE.md (the Chronicle page tells it in game). Every new zip gets the next patch number (the user's rule, 2026-11-23); never repackage an old number.
- **Tomix's book filter:** TomiInfusion.BookFilter(p): in a run, OwnedIds; at home with Tomix's book open, or opening (Tomix.Opening: the flag is still set while the game builds the lists inside Activate), only ids with InfusionUnlocks.Versions > 0; otherwise null (Tomi's book is vanilla). It's used by TomiRunListPatch.Filter (eleSpellDict / eleOverdriveDict) and the AddSkillToInfoSkills prefix.
- **Tomix 1.1.2 look and place:** TomixMark keeps his original palettes (at Start) and every 1.6s maps them onto the next ramp (Fire, Water, Earth, Wind, Thunder, Chaos, Radiant). Plain sprites go through RecolorSprites. A HitFlair burst of that element plays when the player is within 14. BesideTomi waits up to 10s for Tomi, then Opposite(): the largest non-entity sprite under Tomi (his planter), then the nearest sprite with the same sprite name 2.5–16 away at a similar height, at Tomi's offset. Fallback: +3 x. Log: `TOMIX placed in <scene> at ...`.
- **Tomix's book text (TomixBookText on the TomiInfusion object):** while TomixOpen at home, it scans the UI Texts under sbRef / the ui each second. "x/y" counts become "N infused": N = eleSpellDict[el] count after the filter, with the element read from a row label FIRE / AIR / EARTH / LIGHTNING / WATER / CHAOS / RADIANCE / PRISM (English only). Any "arcana" becomes "Infusions" / "INFUSIONS". Originals are kept and restored once it's not his book (Tomi shares the screen). Labels drawn as images (the book's "Arcana" title may be one) can't change. The hint bar copy was rewritten.
- **Tomix fixes (1.1.2):** Opposite() skips sprites named like arrow / pickup / shadow / prompt / icon / glow / light / halo / emote / cursor / card, plus entities and UI. It tries the stands under Tomi (area 1.2–30, within 2.5 x, 0.3 above to 4 below) from the largest down, until one has a same-sprite twin 3.5–18 away within 1.5 y. It logs the candidates ("TOMIX: Tomi floats over ..." / "no twin ... (candidates: ...)"). The old run picked ArcanaPickupFront / UpArrow. TomiRunListPatch.Filter now also trims infoEleSkillTupleList (the card view's element tabs, built in LoadEleSkillDict): unrelated basics leaked into Tomix's Earth cards. TomixJournal ignores toggles for 0.6s after his book opens (the opening Interact press popped it open). HubPress refuses when SpellBookUI.currentFocus is Player / Element / Tab, then refreshes the book and calls AnnounceSkillChanged (HUD icon), logging `INFUSION version <id> -> <label> (focus ...)`.
- **1.1.2 hotfixes:** reverted the infoEleSkillTupleList trim (the book keeps indices into those lists, and it crashed HandleInfoSelection with ArgumentOutOfRange). SpellBookEmptyTabGuard is a Finalizer on HandleInfoSelection that swallows ArgumentOutOfRangeException from empty filtered tabs (logged once). The Hub places Tomix at Tomi + (8.5, 0): the matching planter, measured from screenshots; the sprite search found no candidates there. Other scenes use Opposite() and +3 x. His look is now a soft tint on the original sprite colours, fading between element colours (Fire, Water, Earth, Wind, Thunder, Chaos, Ice) every 1.8s with a HitFlair burst per element. The full-ramp twin had flattened his plain sprite into a yellow blob.
- **Hub version switch refresh:** TomiInfusion.Refresh calls LoadEleSkillDict only in runs. At home, rebuilding it after [I] (outside the book's own tab flow) put a basic (EarthSpikeBasic) into the Earth spell grid as an unreachable card; LoadSpellPage / SetEquipSlots / LoadInfoPage redraw the icons. Tomix's Hub spot (Tomi + 8.5 x) is confirmed on the matching planter.
- Tomix book refresh: redraw with LoadSpellPage(currentFocus == Overdrive); the signature page and the normal page list different cards (the normal page includes basics such as EarthSpikeBasic). Shock Assault (TeleStrike) draws its bolt with a pooled SectionedTrailEmitter ("LightningLine"), outside the attack, so `InfusionTrailColourPatch` colours Emit's colour argument (__8) from `Infusion.RecentKey` in the same frame as an infused cast.
- Status mapping: slowChance is the game's Air status (Health.HandleAirStatusEffect); Water and Ice use freezeChance (Infusion.SetStatus, PrimordialRobes). ElementRamps.Map pulls saturated bright yellows (lightning art) into the ramp's middle, except for the Thunder and Radiant ramps. The infused lightning trail swaps its particle texture for RecolorEngine.AtlasTwin and maps its colour over lifetime, then restores both on the next emit that isn't infused (the pool is shared with enemies). Tomix in the Hub breaks the planter Tree he lands on (global::Tree.Break; UnityEngine also has a Tree class) and clones Tomi's TeleportEffect.
- **1.1.3 late fixes:** TomiRunInfoListPatch always lets through the SpellBookUI.currentSkill being opened (the card view indexes infoSkillList at IndexOf(currentSkill); with no infused arcana Tomix's filter left it out and UpdateInfoCards crashed at -1). ChaosStages.Apply skips decorations and lights by ArenaTint.Skip (now internal: entities, UI, NPCs, shop wares, chests, portals; lights carried by the player or NPCs), and keepCache is capped at 20000 entries.
- **MenuInput.cs (1.1.3):** Hold(menu, open) is called every frame by NocturneMenu, ModifiersMenu and LeagueMenu. The first open menu calls GameController.PauseAllPlayers(true); the last one closing calls PauseAllPlayers(false), except while a spellbook is open (TomiInfusion.MenuOpen keeps its own pause). Vertical/Horizontal read ChaosInputDevice.GetMoveVector with a 0.38s / 0.13s repeat. Inside a spellbook the modifiers menu keeps the arcana-button controls, because the stick would also move the book.
- **Chaos look for non-humanoid sheets (1.1.4):** ChaosGiants.EngineLook (SuperCoffin, Cyclops including the Giant Cyclops, Coffin) skips PurpleRow and uses RecolorOrTint("Chaos") plus ElementalNeutrals.TintLaser(cyclops, "Chaos"), in both ChaosGiants.Apply and ChaosEnemies.ArmRegular. A humanoid with no purple row now gets RecolorOrTint instead of a flat Tint.
- **InfusedFx.cs (1.1.4):** Infusion.Recent(key, atk) also calls InfusedFx.Note. ParticleEffect.Emit / Play prefixes (InfusedFx.Before) work out KeyNear(pos): within 0.6s of an infused cast and 3 units of the player, or within 1.4s and 2.6 units of a noted attack. They then swap the particle textures for AtlasTwin plus colour over lifetime (restored on the next use without a key), and pass startColor through the ParticleSystemOverride argument, because Emit reloads its snapshot first. The SectionedTrailEmitter patch uses the same helpers. SpellBookStuckGuard (finalizer on SpellBookUI.Update) logs up to 3 errors and calls Deactivate on Cancel / Esc. The infusing hint bar in runs shows step 1/2/3 text.
- **Exposure (1.1.4):** ElementRamps.Map(key, c, gamma) raises brightness to the power gamma. ElementRamps.Exposure gives gamma = log(0.45) / log(mean brightness) when the mean is above 0.55 (clamped 1 to 3.5). Twin and DualTwin use the sprite's own exposure for sprites of 32x32 or smaller (icons), else the sheet's (cached per texture). AtlasTwin uses the whole atlas's. PaletteTwin and particle colours are unchanged.
- **InfusionAccents (InfusedFx.cs, 1.1.5):** Infusion.Recent calls InfusionAccents.Cast(atk, key). It records infoKey[atkInfo] = key and plays CastFx[key] at the attack (once per skill per 0.6s). InfusionHitAccentPatch (Health.TakeDamage, non-player targets whose health dropped) plays HitFx[key] at the target (0.25s per target, 0.05s global). Effects come from PoolManager.GetPoolItem<ParticleEffect>(name).Emit(null, at, ...); InfusionAccents.Playing keeps InfusedFx from recolouring them. The fallback is HitFlair.Spawn (Radiant / Prism / Pure, or a missing pool item).
- **Tomix in the Hub (1.1.6):** the Hub's Tomi spawns only from NPCSpawner.OnTriggerEnter2D or SkillStoreItem.Buy (SpawnTomi: TeleportEffect AnimEffect.Play at (14, 8), SpellBookNpc.Prefab, then a one-frame CirclePrefab attack that breaks the tree), and it doesn't check for other spellbooks. BesideTomi in the Hub waits 6s, then uses (14, 8) + (8.1, 0) whether or not Tomi is there. Tomix.Beam plays the same TeleportEffect. CopyLight is removed.
- **Infusion guidance (1.1.7):** Progress keys guide.tomix.run (two spoken walkthroughs in runs), guide.tomix.home and guide.tomix.merchant (a card the first 3 times Tomix comes to a run's merchant). Tomix.Subtitle is his label; Tomix.AnyInfused checks the unlocks. The run hint bar's "Under the cursor" line previews the [I] result or the refusal reason; the home bar explains an empty book. RunPress messages name the arcana and elements, and the gold against the cost.
- **1.1.8:** TomixJournal was removed (the class, its host component and every hint / README mention).
- **1.1.9:**
  - Card text: InfusionDescriptionPatch (TextManager.GetSkillDescription postfix) appends Infusion.Describe. InfusionStockPatch re-writes the shelf card's StoreItem.descText (Redescribe).
  - Un-infuse: Infusion.plain (HashSet) beats TryGet / TryGetSecond. Unfuse(id) clears this run's maps and adds the id to plain. Set removes it again; Clear and ClearRunDuals empty it. TomiInfusion.UnfusePress is on U or Plugin.UnfuseButton (default Skill4), in runs only.
  - RunSummary.cs: Begin at run start (BountyBoard). Count comes from Bounties.Report (every report). Infused comes from TomiInfusion.Infuse, Unlocked from InfusionUnlocks.Unlock (new versions in a run), and Champion from the FinalBossPool victory. RunSummaryPanel draws on the right while DeathSummaryUI is active (its Activate / Deactivate), once per run.
  - LeagueMenu has two pages (page 1 = glossary entries, scroll): Left / Right or A / D, stick, pad Skill1 / Skill2.
- **MenuInput pause (1.1.10):** the game's SpellBookUI never calls GameController.PauseAllPlayers; only dialogs, cutscenes, loading and portals do. Hold re-checks on every call: want = any holder && !TomiInfusion.MenuOpen, and it pauses or unpauses only when that changes. The old "the book keeps its own pause" release left the player paused after a spellbook closed.
- **Element counts (1.1.11):** TomixBookText.ApplyCounts writes SpellBookUI.sbRef.elementPage.eleCounterDict (ElementType -> UI.Text) every LateUpdate while Tomix's book is open, in runs and at home. The counts are BookFilter ids per SkillState.element, without signatures, cached for 0.5s: "N to fuse" in runs, "N infused" at home. Originals are restored when the book isn't his. The old regex / row-label count guess is removed.
- **Tomix at the merchant (1.1.12):** TomiAtMerchantPatch.SpawnLater tries spots around the shop row (left / right at row height, then below, then above). It takes the first that RivalEvent.Blocked (now internal) says is reachable from the leftmost card and that has RivalEvent.Clearance >= 1; otherwise RivalEvent.Roomy below the row. The old fixed spot (left + 2.2 up) went past the top wall.
- **Dual signatures (1.1.13):** in ApplyToAttack, info.isUltimate plus a second element (no Prism) gives DualSignature.Mark(info, a, b) and the key "A+B" (ElementRamps.Has / Sample treat "A+B" as a two-tone ramp: A in the darks, B in the lights), so every recolour path takes it. Non-signature infos are Unmarked. DualSignatureHitPatch on Health.TakeDamage (prefix Priority.Last, postfix Priority.First, nesting inside the Grandmaster's Robe patch) scales the hit to 60%, restores it, then calls TakeDamage with new AttackInfo(info): element / status B, 40% damage, no knockback, canHitStun false. It is guarded against re-entry, 0.08s per target. InfusionAccents.Play splits "A+B" into both accents. Infusion.TestDual sets a run dual without unlocking (Alt+8); Alt+9 sets Player.OverdriveProgress = 100.
- **Albedo (Albedo.cs, 2.0.0):**
  - Unlock and lookup: InfusionUnlocks.PureRaw = "Pure", a chosen version like "Fire". It's offered (Options) once PureProgress covers every base element (Fire, Water, Ice, Earth, Wind, Thunder, Chaos) except the arcana's own; Unlock announces it through Albedo.Unlocked. Infusion.IsPure = chosen Pure (or Nocturne runPick "Pure") and not infused or plain this run. TryGet stays false for Pure.
  - Casts: ApplyToAttack sends Pure casts to Albedo.OnCast (records the info's chance and level, the White Mantle damage once, the "Pure" recolour, Recent("Pure") so InfusionAccents cycles element accents).
  - Hits: AlbedoHitPatch (Health.TakeDamage, prefix Priority.High, postfix Priority.Low, outermost) picks the element with the highest Health.GetElementalDamageModifier times elemModDict. With no weakness it uses the top attunement, else a cycle. It sets the element and status at 60% chance plus InfusionAccents.SetHitKey, and scales damage by attunement (+15% per stack, restored in the postfix). Signatures DualSignature.Mark the two weakest elements.
  - Robes: PrimordialRobes.Matches returns false for Pure. The White Mantle cooldown includes Pure.
  - Tomix: a Pure keep absorbs (Albedo.Attune, cleared with the run) instead of infusing, and Unfuse handles Pure. The home hint shows Albedo.Progress. Alt+0 is PurePack.
- **Infused stages (InfusedStages.cs, 2.1.0):**
  - Unlock: StageVariant.Infused. Progress elements.unbound is set by WhiteAlchemist.Rewards when AlchemistTrueForm.Earned. JustUnlocked adds the epilogue line and the ending "The Unbound Elements"; AnnounceIfNew shows a Hub card once. The Alt+- test key sets ForceUnlocked.
  - Rolls and stages: Variants.Split adds the config StageVariants.InfusedShare once unlocked. PairFor(tier, stage) is a seeded pair of prefixes; Current = this stage's pair. Variants.Info(Infused) = InfoFor(Current): title "Infused A / B", and Tiles is a ChaosVariant whose RampKey is the "A+B" two-tone ramp (Shift maps the tile brightness, 82%).
  - Enemies: Variants.Apply / Convert route Infused attacks to InfusedStages.ApplyAttack / ElementFor (A / B alternating per caster, once per AttackInfo, through ConvertEnemyInfo plus TintAttack with the element's ramp). TintBody runs RecolorOrTint with "A+B" (plus the cyclops laser). CastPool takes both prefixes; ChaosGiants sets element A and GiantPicks (one arcana per element).
  - Board: both element icons, taken from the board's hidden <element>Level0 squares; BoardMarks.Pair moves the icon left and adds a copy on the right, both restored on Clear.
  - Council: CouncilVariant ignores Infused; CouncilInfusion returns CouncilElement(tier) = the pair's B (any tier).
  - Rival: Grudges.DualKit uses InfusedKit (A / B on every arcana).
  - Drops and stock: chances x3 there, element from StageOrRandom / DropElement.
  - The stage entry card is shown from ChaosStages.Apply.
- **Rubedo (Rubedo.cs, 2.2.0):**
  - The Mirror: Rubedo.IntroComment (from WhiteAlchemist.IntroLines) sets MirrorThisFight = MirrorReady (every assigned skill IsPure, signature included, plus WhiteMantle.Worn) and gives the Pure comment.
  - Fourth phase: AlchemistTrueForm runs PureForm at 10% once the true form is cycling, if FourthPhaseAllowed (the Mirror this fight, Progress alchemist.mirrored, or ForceMirror). It stops the cycle, makes the palettes Pure, adds a bright aura, heals to 45%, and calls PureStages.MakePure (removes EchoInfusions, VariantMark Pure, Pure body) and ArenaTint.Retint("Rubedo"). Rubedo.Victory (from WhiteAlchemist.Rewards) sets elements.fused and JustFused (epilogue lines, the ending "True Fusion") and unlocks the PhilosophersRobe.
  - Pure stages: StageVariant.Pure (Split adds StageVariants.PureShare once Fused). PureStages.Info has a "Pure" RampKey for tiles and Prefix "Chaos" (rival pool = every element). ApplyAttack cycles the 7 elements per caster (status x0.5) with the tint "Pure~El"; CastPool = Pool("Chaos"); TintBody = Pure. The board shows the chaos icon white with BoardMarks.Mirror. Council: CouncilVariant ignores Pure. The rival gets MakePure (Grudges.DualKit). Drops x2.
  - Philosopher's Robe: LegendAPI outfit AlchemicalPhilosopher (Progress robe.Philosopher). PrimordialRobeWearer handles the "Rubedo" palette and a red-gold aura. Albedo: full status and +10% while worn.
  - Signatures are infusable (the RunPress block is removed).
  - Alt+= sets ForceMirror and ForceFused.
- **The Philosopher (Philosopher.cs, 2.3.0):**
  - Roll: FinalRun.Philosopher (prefix "Chaos") is rolled before the Alchemist when Rubedo.Fused (config FinalBoss.PhilosopherChance); ForcePhilosopher is Alt+P. RivalMarker.Philosopher.
  - Fight: Philosopher.Setup two frames after the spawn removes EchoInfusions, sets VariantMark Pure and PhilosopherMark, a Rubedo body and a red-gold aura, and PhilosopherFight (half-health line; the Stone at 20%: heal to 40%, gap 0.5, ArenaTint.Retint "Rubedo"). PureStages.ApplyAttack treats a PhilosopherMark owner as empowered: Convert(info, el, true) gives damage x1.25, full status and the tint "Rubedo~El". ChampionPhase has a Philosopher branch ("Projected"). The final room's arena tint, board portrait (Rubedo twin, no Chaos icon), Finish (Philosopher.Rewards) and epilogue (Philosopher.Last, ending "The Philosopher's Stone") branch on FinalRun.Philosopher.
  - The Stone relic: PhilosophersStoneRelic : Item (ID AlchemicalPhilosophersStone, Misc) is registered through LegendAPI.Items.Register; TextManager.ItemInfo is private, so it's built and set by reflection. The unlock is Progress philosopher.wins > 0. Activate sets Infusion.SetRunPick(id, "Pure") on a random equipped non-Pure arcana; Deactivate does ClearRunPick. The IconManager.GetItemIcon postfix returns a Rubedo twin of the first vanilla relic whose name says stone / gem / crystal / ruby / jewel / orb / rock / core.
  - Rubedo look: in the Philosopher's Robe, Pure arcana use "Rubedo" (casts, icon) plus HitFlair fire flares (InfusionAccents.Play).
  - Purified Council: CouncilVariant returns Pure for Pure tiers, with PureLines, ElementRamps.ForVariant(Pure) = "Pure", a PickVariantArcana Pure branch (an arcana infused with another element) and its own intro card text.
  - GearReaction: Pure comments for rivals and Archons come first.
- **2.3.1:** the Philosopher is named Azoth (Philosopher.Name / Short / SolveTitle / CoagulaTitle); the phases are Solve (ChampionPhase) and Coagula (PhilosopherFight); the ending is "Lapis Philosophorum". LeagueMenu has 3 pages; page 2 is Chronicle(), whose entries are gated by alchemist.wins, PrimordialRobes.UnlockedCount, any Pure unlocked, elements.unbound, elements.fused and philosopher.wins, with "???" shown while locked. LORE.md is the source.


## v2.3.10-2.3.12: robes into the wardrobe, robe colours
- **Wardrobe:** LegendAPI's `unlockCondition` only puts a robe up for sale at the Hub's robe merchant (`Outfits.OutfitForSale` hooks `OutfitMerchantNpc.CreateOutfitStoreItem`); `WardrobeUI` only lists outfits with `Outfit.unlocked`. `RobeWardrobe.Sync` (`WardrobeUI.LoadOutfits` / `UpdateOutfits` prefixes, and Alt+R) sets `unlocked` for every mod robe whose condition holds. Test unlocks (`Plugin.TestMode` or `TestKeys.AllRobes`) are tracked in `testOnly`: `GameData.PushOutfitData` postfix writes them back as false in `outfitDataDictionary`, and turning Alt+R off re-locks them. Real unlocks are saved by the game.
- **Colours:** every mod robe was registered on colour row 0 (the default red). `RobeWardrobe.AssignColours` (wardrobe load, `Player.EquipOutfit` prefix, once per session) reads the player's wizard `_Palette` (`IntroUI.ReadAll`), takes the robe columns (red on row 0), and gives each robe the vanilla robe row (rows used by vanilla outfits) closest to its target colour (element ramp mid, white, gold, Rubedo), one row each where possible. Log: `ROBES colours (...)`.
- `MantleRobe`'s unlockCondition now uses `WhiteMantle.Unlocked` (Alt+R aware).
- 2.3.12: release packaging only (README test-mode robe note, manifest description).


## v2.3.13: version rarity roll; Tomix choices only on the starting loadout
- **VersionRoll** (Infusion.cs): one roll per drop (`InfusionDropPatch` keeps the roll for re-picked ids) and per run stock card (`InfusionStockPatch`, runs only): Pure (config `PureVersionChance` 0.03, only if `InfusionUnlocks.IsPureUnlocked`), Dual (0.07), Fused (0.15), else Regular. Infused / Pure stage `DropBoost` multiplies the shares (capped at 90%); `ForceNext` (elite drops) scales them to 100%. Price ×1.25 / 1.5 / 1.75. `RawFor` uses `StageOrRandom` (two different elements for a dual, never Water+Ice).
- `pending` now holds a raw version (`Fire`, `Fire+Ice`, `Pure`); `SetPendingRaw`. `PickedUp`: Pure → `SetRunPick`; dual → `Set` + `SetSecond`. `TryGetShown` / `TryGetSecond` / `IsPure` read pending for cards on offer.
- **Hub choices:** `TryGet` / `TryGetSecond` / `IsPure` read `InfusionUnlocks.Selected*` only at home (`AtHomeChoices` = !`TomiInfusion.InRun`). At run start `RollRunDuals` copies the choices of the starting loadout (`assignedSkills`, falling back to `homeLoadout` noted by BountyBoard at home every 0.5s) into `runPick`; the random run duals only roll for that loadout.
- Old configs InfusedDropChance / InfusedStockChance / UnlockedStockChance are bound but unused.


## v2.3.14: random run duals removed
- `RollRunDuals` only copies the starting loadout's Tomix choices into `runPick` now; the 15% random dual per original arcana (`RunDualChance`, the 'Dual versions this run' card) is gone. `runDual` stays (always empty) so the lookups compile unchanged.


## v2.3.15: summoned bodies and Chaos bursts recoloured
- **InfusedSummons.cs:** `LookKey(skillID)` (Pure/Rubedo, dual `A+B`, single ramp key). `PhantomKnight.Start` postfix (skillCategory Player): `RecolorBody(knight, key, false)`; each knight is `ChaosInst`'d per cast (not pooled), so no restore. Log `INFUSION summon ...`.
- `ChaosBurst.Spawn` (both overloads; it `Instantiate`s / `ChaosInst`s `ChaosBurst.Prefab`, never the pool): prefix with `InfusedFx.KeyNear(pos)` maps the prefab's particle startColor and retextures it, postfix restores, so only the copy being made changes. Log `INFUSION chaos burst -> ...`.
- Other Phantom* classes (Archer/Lancer/Mage/Summoner/Orb) are not covered; add them the same way if a player arcana spawns them.


## v2.3.16: the Homunculus and the Rebis; special drops keep their versions
- **Homunculus.cs:** `MinibossFight.Homunculus` (Count 12); `KeyFor` = `Contestant`; `MinibossFights.Begin` calls `Homunculus.Prepare` before Start: `Rivals.Adopt` (new, split out of `Rivals.Spawn`: RivalMarker + rivalIds) with `mk.Echo = EchoRecorder.Snapshot()` (current loadout), tier Medium (Hard from tier 3 / loop 1), `NoChest`. `MinibossRunner.HomunculusFight`: scale 0.8, `Rivals.Intro` (card with its arcana), then the room's mini-boss chest fields, Echo-voice banter. At 50% HP: two `Homunculus.Lesser` (Easy rivals with the same Echo, scale 0.75, NoChest, BossEventEnemy); while any lives the boss gets `SetInvulnerabilityDuration(0.4)` every 0.25s and a pale-green pulsing `_OutlineColor` (`Shimmer`, restored after). Leftover lessers removed on its death. Test: Alt+H (`MinibossFights.TestFight`), also in Ctrl+F5's cycle.
- **Rebis.cs:** `RivalMode.Rebis` (`RivalWizards.RebisChance` 0.08, not Easy portals). `RivalEvent.RunRebis`: Sol (portal prefix; Prism → random base) and Luna (`Rebis.Opposite`) at the portal tier, NoChest, intro cards, `Rebis.Bind`. `RebisBond` on each; Sol draws a `LineRenderer` tether (Sprites/Default, element colours, bright while the bond heals, faded while both were hit within 2.5s, white pulse on heals). `RebisDamagePatch` (Health.TakeDamage prefix/postfix, Priority.Last): health lost → `Rebis.Wounded`: partner heals 60% unless it was hit within the window; HitFlair on the partner. First to fall → `Rebis.Enrage` the other (+25% speed, `GapMultiplier` ×0.7, ×1.12 scale, card, line). Reward: gold chest + 50% `RebisPrize` (a dual `A+B` pending version of the pair, on an unlocked arcana of neither element). Test: Alt+B.
- **Drops:** `InfusionDropPatch.Offer` skips ids that already have a pending version (special drops set theirs before DropSkill) and only removes pending versions it set itself (`ours`).


## v2.3.17: Homunculus rewards
- `HomunculusFight`: lesser copies drop 15 + 8/tier gold each when they die; the Homunculus `Gold(h, 2.5f)`, then `Homunculus.Rewards`: a standard chest (`RivalRewards.SpawnChest(.., false, None)`) and `DropSkill` with `InfusionDropPatch.ForceNext` (always a version).


## v2.3.18: the Shade, Ouroboros, Citrinitas
- **CouncilSpecials.cs:** `CouncilSpecialStartPatch` (BossRoomEventHandler.Start postfix, Priority.High, before CouncilRoomStartPatch, which returns early for `CouncilSpecials.Claimed`) picks Ouroboros (tier 2, `InfusedStages.Unlocked`, `Council.OuroborosChance` 0.25) or the Shade (any Pure unlocked, `Council.ShadeChance` 0.15); never with a variant member or in boss rush; `ForceNext` for test keys. Sets `playBossDialog` false. `CouncilSpecialRunner` hides the room's boss every frame (renderers, colliders, bar, invulnerable, disabled), runs the fight once `bossSpawned`, then puts the member into its Dead state so the room's Update plays the outro, chest and exit.
- **Shade:** `Rivals.Spawn` Hard of the member's prefix (`OwnElement` of the boss ID), NoChest. `Look`: `RecolorBody("Chaos~Pure")` + alpha 0.55 via sr.color and material `_Color`; `ShadeTrail` after-images (EliteGhost.UsePalette + FadeOut). `ShadePools`: every 3.5-5s a casting circle, then `PoisonCircle.Prefab` `Play(at, 2.2, PoisonType.Purple)` for 6s (max 4). Standing in one sets `Infusion.Drained` (TryGet / TryGetSecond return false; Albedo status 0) until 1.5s after stepping out; HUD refreshed with `AnnounceSkillChanged`. Reward `DropVersion`.
- **Ouroboros.cs:** members from `ChaosBundle.Get("Assets/Prefabs/Bosses/<Id>.prefab")` at the spawn point, HP override share 0.45 (pair 0.4), `ExitIntro`, and after 5s `TransitionToNextState` if still in an Intro state. Coiled at <=6% HP or Dead: `Vanish` (invulnerable, flash, destroy object and its bar). Pair: `OuroborosCoil` sets an `ElementalNeutral` (attack conversion) and recolours from the original palette; swap every 8s; the second member's bar hidden.
- **Citrinitas.cs:** `FinalRun.Citrinitas` (`Pick`: `InfusedStages.Unlocked` and `FinalBoss.CitrinitasChance` 0.2, prefix Chaos); `RivalMarker.Citrinitas` makes MakeHostile run `Citrinitas.Setup` instead of ArchonLook (`Radiant~Pure` body, gold aura, `CitrinitasCore`). `CitrinitasHitPatch` (TakeDamage prefix Low / postfix High): absorbed element damage x0.4; `Struck` counts hits per element and absorbs at 2 (orb ring of procedural glow sprites + HitFlair sparks, `Radiant~<El>` tint, +1 arcana of it); at 5: `Pure~Radiant`, sheds the oldest every 20s. Arena `Radiant`, board ramp Radiant, phase 2 `Citrinitas, Dawning`, epilogue `The Dawn`, Progress `citrinitas.wins`.
- Test keys: Alt+S / Alt+Y (`ForceNext` + `JumpToCouncil`), Alt+C (`ForceCitrinitas` + `JumpToFinal`).


## v2.3.19: special Council fights finish; Shade drain on hits; persistent epilogue
- `BossRoomEventHandler.BossOutro` (no dialog) waits until `boss == null` before `bossDespawned` (then the exit portal and chest). The hidden member is disabled, so its own outro never removed it: `CouncilSpecialRunner.Run` now waits for `bossDefeated`, then destroys the member (and its bar).
- Shade pools: `PoisonCircle.Play` is called again two frames after instantiating (its Start reset it). `ShadeDrainHitPatch` (Health.TakeDamage prefix Low / postfix High): while `Infusion.Drained`, a player hit from an arcana with a version (checked with the drain off) gets its own element (skillsDict), no status, damage / DamageBonus; Pure keeps its element. Player sprite pulses violet while drained (reset on destroy / disable).
- `ChampionEpilogue.Play` runs through `RivalSpeech.RunPersistent` (the RivalSpeech DontDestroyOnLoad object). `ChampionSpeech.Converse` calls `RivalSpeech.Pulse()` each frame; `RivalSpeech.Update` closes a skippable box and unpauses players if the pulse stops for 1.5s.
- ROADMAP section 5 regrouped by area.


## v2.4.0: release (hotkeys off)
- Homunculus rewards: gold flask chest, heal 33%, two `ForceNext` versioned drops. Rebis: gold + regular chest, 3 gold piles, guaranteed `RebisPrize` (+50% a second).
- `Debug.Hotkeys` default stays false; the user's profile cfg was set to false for the release (test mode stops progress saving).
- ROADMAP: "Game modes" section (Boss Rush / Hard Mode: what the mod does in each today, alignment ideas). Not built.


## v2.4.1: game modes; rewards toned down
- **GameModes.cs:** `BossRush` = `Level.isBossRushMode`; `HardMode` = `GameController.startingDifficulty > 0` (HardRunMod sets it); `AlchemicalRush` / `HardWork` gated by config `GameModes.*`; `HardScale` 1.5.
- Alchemical Rush: `MinibossSwap.Roll` in boss rush draws `GameModes.NextRushFight` (unused first) at `RushMinibossChance` 0.6 (no scene check, still none with a BossRoomEventHandler). `CouncilSpecials.Pick` → `RushCouncil` (counts Council floors; the 5th is Ouroboros if Unbound; else Shade at ShadeChance x1.5). CouncilRoomStartPatch in a rush: 35% variant (`Variants.RandomVariant`), else 35% infused, else plain. Tomix spawns at the rush shop. `RushVictoryPatch` (FinalBossRoomEventHandler.BossOutro prefix): +5 `league.points`, `rush.clears`. State reset at Hub arrival (`GameModes.ResetRun` from BountyBoard).
- Hard Work: `ChaosStages.IsChaos` chance, `CouncilInfusion` chance, Shade / Ouroboros chances, `Elites` chance and `VersionRoll` shares x`HardScale`; `RivalEvent.RollTier` one step up; `League.PointsFor` +1. Final champion odds untouched (rolled at Hub arrival, before Hard Mode applies).
- Homunculus reward: `ShadeFight.RandomVersion(null, 20% dual)` + `ShadeFight.DropVersion` (now internal, returns the id). Rebis: one chest (gold on Hard) + `RebisPrize`.
- Modifiers menu rows: Alchemical Rush, Hard Work. Glossary entries for both.


## v2.4.2: bug fixes, coffin blast, version borders
- `InfusedProjectileRecalcPatch` (Projectile / WindFalcon `UpdateCalculatedDamage` postfix): re-runs `Infusion.ApplyToAttack` on the fresh info (RecolorSprites drops itself when its source's info changes).
- `BugFixes242.cs`: `ThrownBlobPalettePatch` (BlobSpitState.CreateThrownBlob postfix: shooter's `_Palette` / `_PaletteIndex`, colour reset); `ShufflerVersionPatch` (ShufflerNpc.InitCardShuffle: after `shufflingInProgress` ends, roll a version for cards without one, `SetCardSprite` + `Redescribe`); `CoffinLandingBlastPatch` (CoffinAttackState.Update: isJumping true→false on an `ElementalNeutral` coffin → `EliteBlast.Spawn` radius 1.8 / 2.4, 10 + 5/tier).
- `CouncilCorruption.CustomLine`: falls back to matching the dialog ID's element stem (logs `COUNCIL no custom lines for dialog X` otherwise).
- `VersionBorders.cs`: `ColourFor(skillID)`; world / shop cards: `VersionBorderWorld` (GUI/Text Shader silhouette of the frame, x1.12, behind); HUD: `CooldownUI.LateUpdate` postfix outlines each `CooldownEntry.skillIcon`; Tomix's book: `VersionBorders.Book` from the icon's ramp key (Outline + Shadow for dual).


## v2.4.3: the Pact, infusion relics, the mod's own arcana
- **PactModifiers.cs:** `PactMod` (Progress `pact.<id>`), 11 mods, `Level` = heat sum (max 20), `Best` = Progress `pact.best`, raised in `RunCleared` (FinalBossRoomEventHandler.BossOutro prefix). Hooks: Thin Purse (TomiInfusion.TotalCost x2), Sealed Tome (Tomix spawn skipped on tier 0), Chaos Tide (IsChaos x2), Unstable (dual pick random), Elite Swarm (elite chance x2), Rival Season (portal chance x2 + RollTier step), Volatile (`PactVolatile` in VariantAttackPatch's plain path: Neutral enemy infos converted once), Glass (TakeDamage on the player x1.25), Shade-touched (`PactShadeRoom` adds `ShadePools` to the Council boss), Ascendant (CouncilRoomStartPatch: 50% variant else infused), Ouroboros Bound (Pick). Statue page 4 (`LeagueMenu.DrawPact`, Space / Enter / Confirm / Skill3 toggles).
- **AlchemyRelics.cs:** `AlchemyRelicDef` x5 (Catalyst, Mercury Vial, Retort, Salt of Saturn, Sal Ammoniac), Item subclasses calling `Activate`/`Deactivate` counters; LegendAPI Items + reflected TextManager.ItemInfo (as the Stone); icons = `IconOverride` PNG else a vanilla relic by name words, `Twin` onto a ramp; `Item.IsUnlocked` postfix by Pact level. `Infusion.DamageBonus` is now a property (Catalyst). `IconOverride`: `<dll folder>/icons/<ID>.png`.
- **AlchemicalArcana.cs:** LegendAPI `Skills.Register(SkillInfo)` with `stateType` = our `Player.SkillState` subclasses (`ctor(FSM, Player)`, base(ID, fsm, player), `hasSignatureVariant`, `SetAnimTimes`), `SkillStatsInfo` (6 levels, cooldown). Hits: `Attack.CirclePrefab` + `SetAttackInfo("Player", "ShootFireball", 1, false)` (vanilla targeting / ownership), then skillID / damage / element / status and `Infusion.ApplyToAttack`. Solve / Coagula / Athanor (Pact 5 / 10 / 18), Azoth's Mirror (`AzothMirror`: copies the player's sprite each frame at 0.65; `Player.SkillState.ExecuteSkill` postfix echoes casts), five `GhostState`s (`CouncilGhost`: the Master prefab's largest sprite with a copy of its material, faded) unlocked by `CouncilGhostUnlockPatch` (BossOutro of a Purified, non-infused Council room → Progress `ghost.<bossID>`). Icons: `AlchemicalArcanaIconPatch` (GetSkillIcon prefix) → override PNG, else DualTwin / Twin of a vanilla icon; ghosts: `AlchemicalIcons.Ghost` (element icon darkened + the Master's sprite palette-mapped, shrunk, pale).
- Untested in game: LegendAPI's skill module wiring (state construction, cooldown from our stats), the ghost sprites (palette), the Pact page input.


## v2.4.4: custom arcana opt-in
- The user got stuck unable to move at home on 2.4.3; no error in the log. Suspect: LegendAPI skill registration (stats loading during the player's skill load). `Arcana.CustomArcana` (default false) gates `AlchemicalArcana.TryRegister`; `extraStats` now an empty dictionary; `LegendSkillLoadGuard` (finalizers on LegendAPI.Skills LoadSkillData / CatalogToStats / CatalogToDict) logs and swallows errors. Unconfirmed which part caused it.
- Confirmed by the user: with `Arcana.CustomArcana` off (2.4.4) they can move again, so the LegendAPI skill registration caused it. To fix: turn the option on and read the `ARCANA LegendAPI ... failed` log line from `LegendSkillLoadGuard`.


## v2.4.5: HUD border on the slot frame; statue prompt band
- `VersionBorderHudPatch` now recolours `CooldownEntry.skillBorder` after the game's LateUpdate (half brightness when the game set `notReadyBorderColor`) and removes the 2.4.2 Outline from `skillIcon` (UI Outline redraws the icon offset and tinted: it smeared). Statue prompt: dark band + gold lines, font 17.


## v2.4.6: the 2.4.3 freeze fixed; pools; rewards page; drop keys
- Root cause (very likely): `Player.SkillState` ctor → `SetSkillData` indexes `Player.elementSkillDict[element]`; our non-ghost arcana were Neutral (no key) → exception inside the player's FSM setup → frozen wizard. Now Element = Chaos; `AlchemicalState` field initializer (runs before the base ctor) adds missing element keys; `AlchemicalStateCtorGuard` (finalizer on the base ctor, applied by hand after PatchAll) swallows and logs failures for `Alchemical*` IDs. `Arcana.CustomArcana` default true again (the user's cfg set back to true).
- `AlchemyRelicUnlockPatch` answers both `Item.IsUnlocked` forms (`LootManager.ResetAvailableItems` builds the run pool with it).
- Statue page 5 `DrawRewards` (icons via `AlchemyRelics.Icon` / `AlchemicalArcana.Icon`; icon builders no longer cache failures, retries throttled to 2s; relic icon search falls back to `completeItemDict` at home).
- Test keys Alt+A / Alt+L (`TestKeys.DropAlchemy`).


## v2.4.7: Echo icons and names, Mirror teammate, game effects
- `AlchemicalFx.cs`: `AlchemicalFx.Impact` (Explosion.Prefab recoloured with `CouncilCorruption.RecolorTree` (now internal) + `InfusionAccents.ImpactAt` (new, HitFx table) + small shake ≥ radius 2.2), used by `AlchemicalArcana.Hit`. `FriendlyWizard.Summon` (Azoth's Mirror): Contestant with `targetEnemyGroup`, then the team match's ally setup (targetGroup enemies, currentGroup allies, EnemyOnly, onlyTargetPlayers false), x0.75, player's robe row, Medium HP, removed when time is up. The old sprite-copy clone (`AzothMirror`) is unused. `CouncilArt.Portrait` (ChaosBundle.GetWithSubAssets<Sprite>("Assets/Sprites/UI/Portraits.png"), logs the names, matches by ID / words) and `CouncilArt.FirstName` (prefab Boss.bossDisplayName via Traverse, through GetUIText, first word). `AlchemicalArcanaNamePatch` (TextManager.GetSkillName postfix): "<First>'s Echo". Ghost icons use the portrait; the Mirror's icon is `IntroUI.RobeIcon(robe row)`.


## v2.4.8: Echoes summon the Master; distinct looks
- `CouncilEcho.cs`: the Master's prefab instantiated beside you with `FriendlyCouncil`; `MakeFriendly` (invulnerable, bar destroyed, out of `GameController.enemies`, targetGroup enemies, hurt / floor colliders off, x0.85), ghostly tint each frame; `Pick`: the named attack (DragonLine / AquaBeam / RockThrow / GaleBlast / SkyJavelin) or, as a signature, `attackPatternList[bossUltimateAttackPatternIndex][0]`; `fsm.ChangeState(state, true)`; vanishes 0.4s after leaving that state (8s cap). `CouncilEchoAttackPatch` (SetAttackInfo postfix, Priority.Last) re-owns its attacks (template player info's targetNames / category, entity = player, skillID, damage x0.6); `CouncilEchoNoFriendlyFire` (TakeDamage prefix, Priority.First) blocks its hits on the player. `GhostState.Cast` → `CouncilEcho.Summon`.
- `AlchemicalArcana.Hit(..., Fx)`: Explosion / Accent / None. Solve: `AlchemicalFx.Portal` (pooled ChaosPortal AnimEffect, RecolorSprites) + ChaosBurst + accent; Coagula: `AlchemicalFx.Pool` (PoisonCircle recoloured) + accents; Athanor: `AlchemicalFx.Burst` (pooled FlameCircleBurstEmitter with a startColor override). Icon bases: UseHammerThrow / UseEarthWard / UseFireWard; the Mirror: `AlchemicalIcons.Overlay` (RobeIcon cropped, corner colour dropped, over a darkened Rubedo UsePhantomKnights card).
- Unverified: whether each boss's attack state runs outside its room and aims at enemies; boss attacks set through other SetAttackInfo overloads aren't re-owned (they can't hurt the player, but may not hit enemies either).


## v2.4.9: Council arcana; Echo targeting fixed
- Solve / Coagula / Athanor removed from `AlchemicalArcana.All` (classes left unused). Five `AlchemicalCouncil<Master>` arcana (`CouncilCastState` subclasses → `CouncilEcho.Cast`, the Master hidden and glued to you), Pact 4/7/10/14/18, icon = `Card` (vanilla: ShootFireArc, UseAquaBeam, UseThrowBoulder, UseVortexWave, SummonLightningStorm), names "<First>'s <Attack>" (name patch).
- `CouncilEcho` rewritten: `CouncilAttack` table (normal / signature state substrings: DragonLine/FireBarrage, AquaBeam/WaterBomb, RockThrow/EarthPillar, GaleBlast/WindArrowBall, SkyJavelin/ShockNet; no ultimates). `CouncilEchoSwapPatch`: prefix/finalizer on the boss classes' Update / FixedUpdate / LateUpdate swaps GameController.players / enemies while a `FriendlyCouncil` runs (depth-counted). Re-own by entity OR boss skill category (boss attacks load from its pools under its category; entity isn't the boss). No-friendly-fire by owned set / entity / category. Vanish destroys `AirBossVortex` objects unless a real Wind Master is around.


## v2.4.10: Council arcana fixes
- `AlchemicalState.RefreshUnlock` sets `isUnlocked` / `signatureUnlocked` from the unlock condition (ctor + `SpellBookUI.LoadEleSkillDict` prefix): the books list by those flags. `CouncilEchoNoChainPatch` (Boss.TransitionToNextState prefix) stops friendly Masters chaining; `Run` vanishes as soon as the state changes. `HideBody` disables every sprite not under an Attack / Projectile / ParticleSystem. `CouncilAttack` has separate cast attacks (stationary: FireBarrage/VacuumExplosion, AquaBeam/WaterBomb, EarthPillar/EarthClap, GaleBlast/WindArrowBall, ShockNet/ThunderDrum) and cards; Echo Earth = LeapAttack / EarthPillar. Known open: Sky Javelin (Echo) may move things oddly; Dragon Line can't dash the player (would need a port).


## v2.4.11: Dragon Line port; Echoes as summons
- `CouncilPorts.DragonLine`: player lerp toward `Aim` (10 / 14 units, `Globals.GetLinecastVector` with `ChaosCollisions.layerAllWallAndObst`, invulnerable), `FireWall` wave (`SetSkillData(Player, SummonFireWall)`, spawnTransform = player) and fans of 5 `FireArc` (`Projectile.CreateProjectile(player, FireArc.Prefab...)`, `SetAttackInfo(Player, ShootFireArc)`, skillID ours + infusion, positiveApproach alternating, arcRange 5 ± 0.25i, moveSpeed 12 + 2i, `RecycleProjectile`) — the boss's `CreateFireArcs` recipe. `CouncilFireState.Cast` → port.
- `CouncilEcho.Echo`: 3 attacks (Normal, Signature, Cast; signature 4-5), cooldown 20s.


## v2.4.12: friendly Master fixes
- `MakeFriendly` sets the boss's `targetGroup` (property and field) to `GameController.enemies` and `currentGroup` to allies (the real cause of targeting the player; the list swap alone can't change the boss's stored reference). `CouncilEchoStateGuard` (FSM.ChangeState prefix): a friendly Master may only enter its `Allowed` states (and Dead); anything else is refused and sets `Done` (reset per attack). `CouncilEchoTimingPatch`: `StdWindupTime` / `StdExitTime` x0.35 for friendly Masters. `CouncilEchoCameraGuard`: camera overrides refused while friendly code runs. `CouncilEchoCollisionGuard` (Attack.CheckCollision, Priority.First): friendly Master attacks never collide with the player (no knockback). `FriendlyCouncil.LateUpdate` hides the body after the animator and glues it to the owner. Dragon Line: `inputVector` direction; arcs launched like `ShootFireArc.FireFireArc` (flyTime 0.75, moveVector, `RefreshFlightTime`), not `RecycleProjectile`.


## v2.4.13: friendly Masters non-solid, leftovers
- `MakeFriendly`: every non-trigger collider (and hurt / floor) off unless under an Attack, rigidbodies kinematic, the Lightning partner too (`Partner` = LightningBoss `lightningGirl`). `Vanish` destroys the partner, `MetalOrb`s and `EarthPillar`s (unless a real Master of that kind is around). `CouncilEchoLeftoversPatch`: `AirBossVortex` destroyed on Start/OnEnable while a friendly Wind Master is out; friendly `EarthPillar` solid colliders off. State guard allows states sharing the allowed attack's name prefix; refusals logged once (`ECHO refused X`).

## v2.4.14: Council Masters stop moving you
- 2.4.13's non-solid, kinematic bodies let visible Echoes slide through walls (off the map). LightningBoss.SetColliderStatus also turns its colliders back on in ShockNet's OnEnter, and a kinematic body teleported onto the player every frame launched them.
- Now `FriendlyCouncil.FixedUpdate` calls Physics2D.IgnoreCollision for every pair of (Master + partner) and owner colliders, every step. Only the hidden cast disables its solid colliders and goes kinematic; visible Echoes keep their walls, lose only their hurtboxes, and leave if they get more than 16 units from the owner.
- The AirBoss's only pull is the AirBossVortex GravityEffector (state AirBossVortex), which the state guard already refuses; the log never showed it being entered. Gale Blast's "vortex" was its chase: `AirBossGaleBlastState.FixedUpdate` runs MoveToTarget(targetPosition, chaseRadius) and only attacks once it arrives. A hidden Master is re-glued every frame, so it never arrived. `Rooted` sets chaseRadius 999 on the current state.
- `Run` now calls `fsm.ChangeState` inside SwapIn/SwapOut: OnEnter picks target spots (ShockNet GetTrackingPosition and others), and those ran unswapped when called from the coroutine.

## v2.4.15: departing Masters linger
- GaleBlast (spawned by AirBossGaleBlastState) creates its WindArcherChargedArrows after atkDelay, with SetAttackInfo(GaleBlast.skillCategory = the boss's category). The 2.4.14 leash ("strayed too far") destroyed the Echo first, AnyActive went false, and the arrows were plain boss attacks. A charged arrow that hits holds and spins its target (the "vortex" the user felt), and it hurt them.
- `Vanish` now retires the Master instead of destroying it at once. `FriendlyCouncil.Retired` is set; the body is hidden; colliders are off; Boss and movement are disabled; it is destroyed after 8s. It stays in `active` until then, so Source / the guards still own its leftovers. The Source range is now 30 units. Visible Echoes get chaseRadius >= 8 (`Rooted(b, false)`), and the leash is now 22 units.

## v2.4.16: no gravity pull on the player while a friendly Wind Master is out
- A scan of Air/Wind/Gravity/Movement classes for Rigidbody2D velocity, AddForce and MovePosition writes found that only `GravityEffector.FixedUpdate` pulls other bodies. It is used by AirBossVortex (from AirBossVortexState.OnEnter and Player+UseWhirlwind) and GravityVortex. Its OnTriggerEnter2D adds rigidbodies to `rbList`.
- How the friendly Master's vortex gets past the state guard is still unknown: the log never showed the vortex state or "vortex cleared". `CouncilEchoNoPullPatch` (a FixedUpdate prefix) removes Player rigidbodies from rbList while FriendlyOf<AirBoss> holds and no real AirBoss is present, logging "ECHO gravity pull on you blocked (<root>)" once. The state guard now logs every state a friendly Master enters, once each ("ECHO <master> enters <state>"), so the next log should show the path.

## v2.4.17: Thunder Drum's dash; the Wind Master's detached pieces
- ThunderDrum's OnEnter calls `LightningBoss.DashToPosition`. That sets dashState.queuedStateName and changes to "Dash"; the Dash state then changes into the queued state (DashToPosition skips the dash when previousStateName contains "Dash"). The guard now allows a state when the entity's `dashState.queuedStateName` is in Allowed, and adds it to `FriendlyCouncil.Transit`, which the Run loop treats as still inside the attack. Don't redirect Dash straight to the queued state: previousStateName wouldn't be Dash, so OnEnter would recurse.
- AirBoss `airBallAnim` and `readyEffect` (CouncilEcho.PieceFields) follow the boss but aren't hidden with its body. HideBody now disables their sprites, and Vanish deactivates and destroys them.

## v2.4.18: hiding covers every renderer; the drum stays visible
- `CouncilEcho.HideBody` is now the single hide routine (FriendlyCouncil.LateUpdate calls it too). It disables every Renderer (sprites, particle renderers, trails, lines) and stops every ParticleSystem in the boss and its Pieces, except those under an Attack or Projectile. Before, it only hid SpriteRenderers and skipped any with a ParticleSystem, so the AirBoss's hair and wind showed.
- Thunder Drum: ThunderDrumState.OnEnter calls `Partner.QueueMode("Drum", ...)`, and ExecuteSkill calls `partner.drumState.HitDrum`; LightningGirl is the drum. `FriendlyCouncil.ShowPartner` (set when a wanted attack contains "Drum") keeps the partner's renderers visible while the cast isn't retired.

## v2.4.19: Sura, more Council arcana, refined unlocks, ghostly Echoes
- **Sura:** spawned from `Assets/Prefabs/Bosses/FinalBoss.prefab` (listed in BossRoomEventHandler's ctor). Her setup is self-contained: Awake sets bossDisplayName from "enemyName-bossChaos" and chaosMode = true; InitComponents only Finds her own children. CouncilAttack "FinalBoss": Echo FinalBossChaosBeam, FinalBossChaosBall; cast FinalBossChaosWave (sig: Wave, then Ball). BossUltimateState.OnEnter only adds OverdriveBurst. FinalBoss is in the swap patch, and CouncilArt.FirstName returns "Sura". Her FSM also holds the borrowed names (FireBossDragonLine, ...) and her Super* final-form states.
- **Steps:** CouncilAttack.Cast / CastSig and def CastSteps / SigSteps are comma lists ("IceSword,IceSword"); `CouncilEcho.Cast(master, p, steps, skillID)` runs them in order. CouncilCastState reads its def's steps, so a Master can have several arcana (each needs its own state class, since the ID is set in the ctor). Ice: Cast IceSword. New defs: FireBossFireBarrage, IceBossWaterBomb, EarthBossPoisonBomb, AirBossWindArrows, plus AlchemicalCouncilFinalBoss and AlchemicalGhostFinalBoss. The name patch uses def.SpellName.
- **Unlocks:** Council = `Beaten(master)` (Progress council.<id>, set by any CouncilCorruption.Room win, or ghost.<id>) && Pact best >= PactLevel. Echo = ghost.<id> && Pact best >= 8. Sura (SuraUnlockPatch on FinalBossRoomEventHandler.BossOutro; only when ChampionPrefix is null and it isn't an Alchemist, Philosopher, Citrinitas or boss rush run): sura.wins and sura.bestpact; Chaos Wave needs Pact 5, her Echo Pact 10. `AlchemicalUnlocks.Announce` shows what newly unlocked. `def.How` feeds the gallery.
- **Balance:** FriendlyCouncil.Share is 0.5 for a cast and 0.4 for an Echo. Cooldowns: Council 10s, Sura's cast 12s, Echoes 32s, Sura's Echo 40s.
- **Ghostly:** every body sprite of the boss, its Partner and its Pieces gets colour and _Color (0.72, 0.9, 1) at alpha about 0.46, with a flicker.

## v2.4.20: signature modes, faster casts, Lightning and Sura arcana
- Repeated-step signatures ("X,X") waited out a second full wind-up. Defs now have CastMode / SigMode, passed through `CouncilEcho.Cast(master, p, steps, id, mode)` -> Run -> `SetMode` (FriendlyCouncil.Mode / Big).
  - `ReOwn` calls `ScaleUp` when Big > 1. It picks the first parent Projectile / ThrownItem / Wave / IceSword / ShockBurstOrb / ShockBox / LightningChain, else the attack, and adds `SigScaled`, which restores the original scale and removes itself OnDisable because of pools.
  - CouncilSignatures.cs holds the per-mode hooks:
    - Blast: a Fireball.PlayImpact postfix adds our big Fire hit.
    - Split: a WaterBomb.OnLanding postfix plays a ring of splashes.
    - MegaBomb: Tweak sets the state's maxSpawnCount to 1; ScaleUp multiplies PoisonBomb.attackRadius by Big; a PoisonBomb.OnLanding postfix pulls non-boss enemies within 8.5 by transform steps, clipped by a wall linecast, plus Earth impacts.
    - Volley: FinalBossChaosWaveState.CreateChaosWave args are recorded, then replayed twice 0.4s apart from an ExecuteSkill postfix (the `replaying` flag).
    - Orbs: Tweak doubles ShockNetState.orbCount.
    - Ascend: sets FinalBoss.superAuraObj active and adds it to FriendlyCouncil.Keep, so HideBody skips it.
- Timing: a hidden cast's wind-up and exit are ×0.15, an Echo's ×0.3.
- Earth pillars are destroyed at Start while a friendly Earth Master's Allowed has no "Pillar" or "Clap" (`FriendlyAllows<T>`).
- ShowPartner applies to Drum, Chain, Blender and Shrink casts; the partner is drawn ghostly with `Ghostly(b, partnerOnly)`.
- New defs: LightningBoss ThunderDrum (18), ShockBlender (19), ShrinkBox (20), ChainSpin (20), and AlchemicalCouncilFinalBossAscension (SuperCluster, SuperSpear; sig adds SuperBeam; Sura at Pact 15). The Lightning main arcana's signature is ShockNet with Orbs; the Echo keeps CouncilAttack.CastSig ThunderDrum.

## v2.4.21: signature hooks at the spawn methods; intro pillars; Sura's monster
- In 2.4.20, Split, Blast and MegaBomb never triggered: the bombs and fireballs don't go through the ReOwn/ScaleUp path. Hooks now sit on the state spawn methods (CouncilSigHooks.cs):
  - EarthBossPoisonBombState.ThrowBomb: the prefix skips throws after the first while MegaBomb is on (FriendlyCouncil.Thrown); the postfix marks currentPB.
  - IceBossWaterBombState.ThrowWaterBombs: the postfix marks wbList and currentWB.
  - FireBossFireBarrageState.ShootFireball(Fireball): the postfix marks the fireball.
  - `CouncilEcho.Mark(root, fc)` does the scaling and adds SigScaled. SigScaled.OnDisable fires a Blast or Split that never triggered.
  - Blast = Explosion.Explode(3) plus 4 smaller explosions, and a radius 3.2 hit.
- Poison Bomb's "stone pillars" were `EarthBoss.SpawnIntroPillars` (the intro of every Earth prefab we spawn). `CouncilNoIntroPillarsPatch` skips it for friendly Masters.
- Ice Greatsword: IceSwordState.FixedUpdate lerps the boss from startLocation to targetLocation, and the rotator and sword follow attackOriginTrans. While hidden, Rooted sets both locations to the owner every frame.
- Sura's monster: FinalBossIntroState.Update spawns a ChaosSwordSummon at her (enabled = false, anim "PowerUpIdle") when superMode; superAuraObj "FinalBossAura" didn't show. Ascend now spawns that ChaosSwordSummon over the owner (colliders off) as FriendlyCouncil.Monster, follows the owner in the Run loop, removes it in Vanish, and logs the aura's renderers ("ECHO Sura's aura ...").
- A hidden cast no longer shows the Lightning partner. Big < 1 now scales too (Shrink Box cast "Big:0.75"). The Volley replays rotate each wave ±22°. Sura's casts lost the portal.

## v2.4.22: summoned Masters' attacks recognised by real links
- `Enemy.Awake` sets every enemy's skillCategory to `Enemy.globalEnemySkillCategory`, bosses included. The old `Source` rule (same skillCategory, within 30 units; no distance check when atk was null) matched every enemy attack. As a result, `CouncilEchoNoFriendlyFire` made the player immune to all enemies while any FriendlyCouncil was active, and ReOwn re-owned enemy attacks near the summon.
- `Source` now matches only:
  1. info.entity has FriendlyCouncil;
  2. `CouncilEcho.Current` (the running stack: SwapIn(fc) from the swap patch, Run's ChangeState, the Volley replay, and `CouncilPartnerSwapPatch` on LightningGirl Update/FixedUpdate, via her `partner`);
  3. a FriendlyTag on the attack's root, added in an Attack.Awake postfix while Current is set and on re-owned roots, removed OnDisable because of pools; or the attack sits under the summon or its partner;
  4. Projectile.parentEntity / parentObject is the summon or its partner.
- ChaosInst is a generic method, which is why tagging happens at Attack.Awake.

## v2.4.23: no work inside callbacks
- 2.4.22 crashed (Windows APPCRASH c0000005, faulting module "unknown", nothing in the BepInEx log) right after the Fire Barrage signature's big explosion showed. That explosion ran Explosion instantiation plus AlchemicalArcana.Hit (Instantiate and EnableForOneFrame) inside Fireball.PlayImpact (a hit callback) and SigScaled.OnDisable (deactivation).
- All signature effects now go through `CouncilSignatures.Later(owner, mode, id, at)`, a coroutine on the Player that waits one frame. MegaBomb also waits a frame first. SigScaled.OnDisable fires only when gameObject.scene.isLoaded.
- Rule: never Instantiate, query physics or enable attacks from OnDisable, OnTrigger* or impact callbacks; defer to the next frame.
- Windows' event log (Application, id 1000/1001) is where a hard crash shows when BepInEx logs nothing.

## v2.4.24: removed the Attack.Awake and LightningGirl patches
- 2.4.22 and 2.4.23 crashed twice with the same fault (c0000005 at an address ending 0x19a8, module "unknown") in a FireBoss summon's first frames: the bar name was showing, and no "performs" line was logged. The 2.4.23 deferral didn't help. New code in those frames: the CouncilTagOnCreatePatch Attack.Awake postfix, which AddComponent'ed FriendlyTag during instantiation (FireBoss intro effects run while Current is set), and CouncilPartnerSwapPatch on LightningGirl.Update (16 bytes of IL). Both are removed.
- Tagging now happens in the spawn hooks (ThrowBomb, ThrowWaterBombs, ShootFireball) on every cast. Partner attacks are linked only by being under her or naming her as projectile parent.
- `Breadcrumb.Note` (test mode only) logs "ECHO step:" lines through the summon's first frames and flushes the BepInEx DiskLogListener writer by reflection.
- Avoid patching Unity message methods that run during Instantiate, and tiny methods.

## v2.4.25: no patches on boss state spawn methods
- The 2.4.24 breadcrumbs got through "intro over", then the game crashed (same fault offset ...19a8) as FireBossFireBarrage started. The 2.4.21 patches (FireBossFireBarrageState.ShootFireball, EarthBossPoisonBombState.ThrowBomb, IceBossWaterBombState.ThrowWaterBombs, EarthBoss.SpawnIntroPillars) are all removed.
- `CouncilSpawnWatch.Tick(b, fc)` runs from the Run loop every frame. It reads the current state's fbList / currentFB, wbList / currentWB and currentPB, then tags live objects with FriendlyTag and calls Mark for Blast / Split. MegaBomb keeps the first PB (FriendlyCouncil.FirstBomb) and destroys any other.
- Intro pillars: `FriendlyAllows` no longer treats "Allowed empty" as allowed, so EarthPillar.Start clears them.
- Breadcrumbs now also log "starting / started <state>" and "attack frame 1-3".
- The 2.4.20 patches (Fireball.PlayImpact, WaterBomb / PoisonBomb.OnLanding, ChaosWave CreateChaosWave / ExecuteSkill) ran in tests without crashing.

## v2.4.26: the real crash cause (AddComponent inside SetAttackInfo)
- The 2.4.25 breadcrumbs stopped at "FireBoss starting FireBossFireBarrage", i.e. inside fsm.ChangeState -> OnEnter, which builds the fireballs and calls SetAttackInfo -> our ReOwn postfix. Since 2.4.22, ReOwn AddComponent'ed FriendlyTag (plus SigScaled through ScaleUp) right there, while the attack was mid-instantiation. That was the crash (c0000005, module unknown, offset ...19a8) in every version from 2.4.22 to 2.4.25. The intro crashes had the same path through intro effects.
- ReOwn now only queues (`pendingMarks`), and `CouncilEcho.DrainMarks()` adds the components once per frame from FriendlyCouncil.Update / LateUpdate. The Attack.Awake, LightningGirl and spawn-method patches removed in 2.4.24 and 2.4.25 stay removed.
- Rule: never AddComponent (or Instantiate) inside SetAttackInfo / Awake / spawn hooks; queue it for the next frame.

## v2.4.27: ROOT CAUSE of the 2.4.22-2.4.26 crashes (the theories in the v2.4.23-v2.4.26 notes were wrong)
- `CouncilEcho.Template()` lazily builds a player attack (Attack.CirclePrefab + SetAttackInfo("Player", "ShootFireball")). That SetAttackInfo runs the CouncilEchoAttackPatch postfix -> ReOwn -> Source. Since 2.4.22, Source returns `Current` for any attack set up inside friendly code, so ReOwn called Template() again before `template` was assigned: infinite recursion -> stack overflow, which Windows reports as c0000005 in module "unknown". It hit the first Council cast of each session, at the first SetAttackInfo inside the Master's code: intro effects (2.4.22-2.4.23), then the attack's OnEnter (2.4.24-2.4.26).
- Fix: Template has a `building` guard; `Prewarm()` builds it at the start of Run, outside friendly code; ReOwn returns when reentrant (`reowning`), while building, or when info.skillCategory starts with "Player".
- Lesson: a Harmony postfix that can trigger its own patched method needs a reentrancy guard. "Access violation, module unknown, same offset every time, no managed exception logged" in Mono = suspect a stack overflow first.

## v2.4.28: created-object table; Sura's monster is her body; Alt+K
- Council arcana hurt the player in 2.4.27: attacks set up later by objects the Master spawned (outside its code, so `Current` was null) had no link once the Attack.Awake tag was gone. `CouncilCreatedPatch` (Attack.Awake postfix) now only records `created[instanceId]` for the attack and its root while Current is set (no AddComponent), and Source checks it. `CouncilEchoNoFriendlyFire` logs any unrecognised hit on the player while AnyActive ("ECHO you were hit while a Master was out: skillID (category, from entity)"). Enemy.globalEnemySkillCategory = "EnemyScaled".
- Sura's chaos monster: the FinalBoss chaos states only spawn ChaosWave / ChaosBeamOrb / ChaosCoilOrb / ChaosBall and play BeamWindup / PillarWindup / CoilWindup / BallWindup / OrbWindup on the body, so the monster is in her body animations. Ascension now uses "Ascend" -> `FriendlyCouncil.ShowBody`: HideBody skips, the body follows the owner at BodyOffset (0, 1.1) and is drawn Ghostly. Its steps are ChaosBeam, ChaosWave (sig: ChaosBall, Beam, Wave). Ascend() (aura plus ChaosSwordSummon) is no longer called.
- Alt+K is `CouncilCorruption.JumpToCouncilPlain()` (JumpToCouncil(false): ForceOnce off).

## v2.4.29: Sura's chaos spirit = ChaosBarrier; attacks matched by skill-ID prefix
- The user's reference art (a giant hooded chaos figure with hoodless Sura inside) is `ChaosBarrier`, spawned by FinalBossChaosShieldState (body anim "ShieldHoodless"). Ascend now calls `Barrier(b, fc)`: hidden Sura's health.CurrentShieldValue = 99999, ChaosInst ChaosBarrier at the owner, `Initialize(owner.transform, sura.health, sura)` (it follows followTrans in LateUpdate and breaks when the health is null or the shield hits 0), colliders off, stored in FriendlyCouncil.Monster. Vanish calls its private BreakShield (the Break anim) and destroys it after 1.5s. ShowBody is no longer set.
- `Source` rule 5, `ByName`: an info.skillID that starts with an active friendly's Master ("FinalBoss", "FireBoss", ...) is that friendly's, unless a real Boss of that type, or any real FinalBoss, exists; then the nearer one wins (real bosses cached per frame). The 2.4.28 log showed FinalBossChaosBall / FinalBossChaosWave hits from entity "nobody".

## v2.4.30: spirit collision, Echo cooldown 15s, damage numbers, ghost look
- The ChaosBarrier (FriendlyCouncil.Monster) dragged the player down because its animation re-enables its collider. FriendlyCouncil.FixedUpdate now IgnoreCollisions it against the owner's colliders every step, disables it, and makes its rigidbodies kinematic.
- Re-owned infos copy the template's showDamageNumber / showDamageEffect: boss attack data hides numbers, so Echo hits on the real Master looked like nothing. NoFriendlyFire logs an owned info's first hit per skill and boss type on a non-friendly Boss ("ECHO <skill> hit <Boss> for N").
- The 2.4.29 hits the player logged during the Alt+K Lightning fight (LightningBossTeleStrike, ShockNet, SkyJavelin, ThunderDrum, ShockStatus) were the real boss's; ByName correctly left them hostile.
- Ghostly: alpha about 0.74 with ±0.08 flicker, tint (0.78, 0.92, 1); _OutlineColor and _OutlineColor2 cleared, _OutlineSize 0. Echo cooldowns are 15s (Sura's too).

## v2.4.31: camera follows GameController.bosses; faster Echoes
- `GameController.GetPlayerPositionAverage` (which CameraController.Update follows) averages activePlayers plus every GameObject in `GameController.bosses`. A summoned Master was in it: that's the camera drag (Zeal now, Shu earlier). No boss code calls the camera except the room intros. MakeFriendly removes it from `bosses`, and FriendlyCouncil.Update keeps it out.
- Echo pace:
  - `Close(b, p)` blinks the Echo to 3 units from the nearest enemy within 16 of the owner when it's more than 5 away, before each attack.
  - chaseRadius is 999 for both modes.
  - The timing factor is 0.15 for both modes.
  - anim.speed is 1.3 when it's 1.
  - The per-attack cap is 3.2s (casts keep 6s).

## v2.4.32: unlock audit and tidy
- The unlock paths were verified in code:
  - BossRoomEventHandler.bossID values are "IceBoss", "FireBoss", "EarthBoss", "AirBoss", "LightningBoss" (ctor); they match the Masters.
  - CouncilCorruption.Room is set by Begin / BeginInfused for every changed fight and cleared only by End(): the room's OnDestroy, unchanged fights at Start, a Shade / Ouroboros claim (those don't count), or the Shift+F12 test toggle. So it's still set when the BossOutro prefix runs (when the coroutine is created).
  - Sura: FinalBossRoomEventHandler declares its own BossOutro (patched separately).
  - In test mode Progress.Save is skipped, so nothing earned with hotkeys on persists.
- RefreshUnlock sets isUnlocked / signatureUnlocked false again when the condition fails, but only outside test mode.
- Removed SolveState / CoagulaState / AthanorState, the GhostState Pattern methods and CouncilEcho.Ascend. The glossary has updated Pact and Council arcana entries and a new Echoes entry.

## v2.4.33: QuietLog
- `Plugin.Log` is now a `QuietLog` (QuietLog.cs) wrapping BepInEx's ManualLogSource, with the same method names. LogInfo / LogDebug write only when `QuietLog.Verbose` (config `Debug.VerboseLog`, default false, or Plugin.TestMode). LogWarning / LogError / LogMessage always write; the "loaded" line uses LogMessage. Breadcrumbs are test-mode only.
- `QuietLog.Declared(t, name)` replaces AccessTools.DeclaredMethod in TargetMethods / lookups (no HarmonyX "could not find method" warnings; about 40 per launch came from the swap patch's Update / FixedUpdate / LateUpdate lookups).
- When diagnosing a user's bug, ask them to turn on Debug.VerboseLog (or Hotkeys).

## v2.4.34: ownership patches gradual / on demand
- OwnerContext.PatchPrefabClasses used to Harmony-patch ~571 methods (Unity callbacks and coroutine MoveNexts of every catalog prefab class) synchronously: ~20.9s on the main thread at startup, about 36ms each (HarmonyX on old Mono).
  - It now only queues them: classes from rows that aren't Excluded and have a prefab (the same filter as EnsureBuilt), with Shared (Projectile / Wave / ThrownItem) first and patched immediately.
  - `OwnerContext.Gradually()` (started by Plugin) patches one method per frame while !TomiInfusion.InRun and waits 1s per loop during runs.
  - `OwnerContext.Ensure(skillID)` patches a skill's classes synchronously (classesBySkill); it's called from EnemyArcana.Give (after GetPrefab) and ArcanaCaster.CastAll.
- Pre returns at once when `ArcanaOwned.Live == 0` and the stack is empty. Live is counted by ArcanaOwned Awake / OnDestroy. The patched shared bases run Pre on every projectile, the player's included.

## v2.4.35: expansion arcana, first wave (ExpansionArcana.cs)
- `ExpansionArcana.Defs` (22) is appended to `AlchemicalArcana.All` (All = Join(CoreDefs(), ExpansionArcana.Defs)). IDs are "AlchemicalX<Name>". There's one XState subclass per arcana; X.Cast switches on the ID. def.CardRamp recolours the card art (Icon). Unlocks use `ExpansionProgress` counters ("elite.<Trait>" from EliteMark.OnDeath; "bestiary.<Fight>" from MinibossRunner.Gold when the boss died; "shade.wins" / "ouroboros.wins" from CouncilSpecialRunner; "rebis.wins"; "trials.cleared") plus League.RankIndex, InfusionUnlocks versions, Beaten / ghost / SuraBeatenAt, and Philosopher.Defeated. Count() announces newly unlocked arcana.
- Systems reused:
  - Hidden Council casts: Vacuum Burst (FireBoss "VacuumExplosion") and Pressure Wave (AirBoss "PressureWave").
  - The AirBossVortex prefab with skillCategory "Player", skillID ours, initialGravityForce 2 (vanilla 2.5), a `PlayerVortex` tag (CouncilEchoNoPullPatch strips the player from its rbList), RecolorTree "Fire", and `CouncilPorts.FireTrailOn`.
  - The ChaosBarrier with enabled = false (so its own code never breaks it); `Aegis` moves it and absorbs hits in ExpansionDamagePatch, then calls BreakShield via Traverse.
  - Infusion.ForcedElement through `Stance.Force` (never over a running trial).
  - Hit-time work (Overcharge arc, Rebis share) goes through the `Deferred` queue (next frame). Rebis shares carry the tether ID, so they don't recurse.
  - ExpansionStancePatch (SetAttackInfo postfix, once per info) applies Calcination and Congelation. ExpansionDamagePatch (Health.TakeDamage) handles Aegis absorb, Overcharge ×1.8, Petrified ×1.3, LastElement and the Rebis share.
- TestKeys Alt+A (DropAlchemy(true)) drops ExpansionArcana.Defs.

## v2.4.36: real effects for the expansion arcana
- Pooled effects the game spawns by name: AirWaveShockwave, ChaosGeiser, ChaosLightningBurst, EarthWaveEffect, FlameGeiser, FlameRing, FloorCrater(Small/Med/Large), FloorFlameBurstEffect, GenericSparkEmitter, GlassCircleBreakEffect, IceFloorBurst, IcicleBreakEffect, LightningAuraEffect, LightningChargeEffect, LightningHitEffect(Large), LightningStart, RockFormEffect, SnowEmitter, SparkleAura, SparkleEffect, SpinningAirBurst, WaterExplosion, WaterRingEffect, WindBurstEffect, WindBallSmallEffect, among others. AnimEffects: ChaosPortal, LightBeam, TeleportEffect, WaterBombExplosion. All ParticleSystemOverride fields are nullable, so `new ParticleSystemOverride()` keeps the effect's own colours. `X.Emit(name, at, tint)`, and `X.Effect(el, at)` maps elements to effects; X.Hit turns Fx.Explosion into Fx.None plus Effect.
- Sky Javelin: `ThunderJavelin` (ChaosInst at the target; baseFlightTime, delayTime, landRadius, useSecondaryBurst, playAudio; `InitJavelin("Player", skillID, level, isUltimate, startHeight, endHeight, target)`). Its landing calls LightningBurst.CreateBurst with that skill info.
- Atlas' Leap: the player's `throwScript` (ThrownItem): useCalculatedValues false, baseFlightTime, throwHeight, isFallingThreshold, then `ThrowToTargetVector(target)` (BaseJumpState's recipe; Flame Leap uses range 6, time 0.4, height 2.25, balance 0.625). The values are restored afterwards. The sprite goes on sorting layer "UI" while airborne, TogglePreventFallCollider is on, and the pose is the internal Player.GSlamAnimStr (read by Traverse) through Chaos.AnimatorExtensions.AnimationExtension.PlayDirectional(anim, name, -1, 0).

## v2.4.37: stuck book, Alchemy element, expansion wave 2 (ExpansionWave2.cs)
- **Stuck book:** SpellBookUI.LoadEleSkillDict fills eleIndexDict / eleSpellDict / eleOverdriveDict only for Fire 0, Water 1, Air 2, Lightning 3, Earth 4 and Chaos 6, then indexes `eleOverdriveDict[skill.element]`. A mod arcana with any other vanilla element (Ice 7, Neutral 5...) throws, and the book is left half-open. Congelation was Ice, now Water. Never give an arcana a vanilla element outside those six; use a LegendAPI-registered element instead.
- **Alchemy element:** `AlchemyElement.Register()` (from AlchemicalArcana.TryRegister, before the skills) calls `LegendAPI.Elements.Register(new ElementInfo { name, color, weakTo, isSubElement, impactAudioID })` and sets def.Alchemy (the Members set). Alchemy defs get Element = the registered value. EnsureElementKeys adds it to Player.elementSkillDict. `SetIcon()` (from Plugin once the bundles are in) sets icon / iconInk in LegendAPI.Elements.eleDict (icons/AlchemyElement.png, else the Babylon Scales card recoloured onto "Pure").
- **Wave 2 (19):** ExpansionWave2.Defs(), appended through ExpansionArcana.Defs = Join(Wave1(), ExpansionWave2.Defs()). X.Cast's default case goes to X2.Cast.
  - New game objects: MeteorStrike (ChaosInst, Initialize(pos, sig, false), its `attack` field via Traverse then SetAttackInfo("Player", id)); ThrownCoffinBlock (attack.SetAttackInfo, baseFlightTime, paletteIndexOverride, ThrowToTargetVector, targetPosition); PickupItem (Gold, HealthPowerup).
  - Hidden casts: IceBoss "WaterBarrage", FinalBoss "FinalBossChaosGrab", LightningBoss ThunderDrum + ShockNet together.
  - Allies: `XAllies.Spawn` (a Contestant made friendly as Azoth's Mirror is).
  - `CouncilPorts.FireArcsFrom` (fan under any ID). `X.Leap(p, null, ...)` jumps without hits.
  - XMimicPatch (Player.SkillState.ExecuteSkill postfix).
- **Icons:** a card with no art comes back as IconManager's placeholder (`GetSkillIcon("HybridBossesNoSuchSkill")`); Icon() then uses ElementCard(d). ICONS.md lists every icon file name and ships as icons/ICONS.md in the zip (the icons folder sits next to the DLL).
- **Version bumps:** replace only `public const string Version = "x"` and manifest "version_number". The old blanket Replace rewrote version numbers in comments.
- New counter: "echo.faced" (RivalEvent, where FoughtThisRun = true).

## v2.4.38: allies cast arcana; mimic; pillars; code-drawn cards
- **No Alchemy page:** LegendAPI files a custom element's skills into the book dictionaries (the LoadEleSkillDict hook b__1_25) but draws no front-page row or card tab. WoL Arcanos draws its own two in `WolArcanos.LibroElementos`: AmpliarPagina adds SBElementPageUI rows (eleIconDict, eleIconSelDict, eleTextDict, eleCounterDict, eleNewDict, eleTrans, with children ElementIcon / ElementSelIcon / ElementText / ElementCounter / NewMarker); AmpliarPestanas adds SBCardInfoPageUI tabs (eleTabs, eleSelTabs, eleTabDict, eleTabSelDict, eleNewTabDict, eleNewTabMarkers); AntesDeElegir handles element selection. It iterates only ElementosNuevos.Todos. `AlchemyElement.PageReady = false`: no registration, the Alchemy defs keep Chaos, and def.Alchemy only drives the DualTwin Pure / Rubedo art. An own page needs the same row and tab cloning.
- **Ally arcana:** OwnerContext.Enter doesn't swap targets for owners in GameController.allies; a parallel `swaps` stack keeps Exit balanced. An ally's arcana are re-owned with its "EnemyOnly" targets (enemies). `XAllies.DamageFor` (0.5 for the Homunculus' hand) multiplies into EnemyArcana.ReOwn. XAllySpellsPatch rewrites Tornado, SwordThrow, Fireball and Blizzard to Chase for XAllies.Marked.
- **Echo of the Last Run:** EchoRecorder.Last ?? Snapshot(); EchoRival.Def over r.Standard plus r.Basic; EnemyArcana.Give(ally, defs, 1.2).
- **Homunculus Mimic:** an FSM.ChangeState postfix on the player's fsm (state name = skillID in p.skillsDict, not basic or dash) runs `ArcanaCaster.CastAll(hand, ArcanaCatalog.Get(id), aim, origin, false)` 0.35s later. The hand is an invisible, invulnerable, AI-disabled Contestant ally glued to the player. Non-castable arcana fall back to an element burst. The old ExecuteSkill patch is removed (SkillState.ExecuteSkill is shared with boss states).
- **Wall Wave:** EarthPillar (ChaosInst; useWarnAnim, playAudio, autoDestroy, destroyDelay, spawnExplosionOnDestroy; attackBox.SetAttackInfo("Player", id)), with player IgnoreCollision each physics step for 3.2s.
- **Hive Brood:** the BlobMini prefab sprite and palette material (row 6 = Earth) as a hopping slime (`XLooks`, using Enemy.enemyPrefabPaths).
- **Cards:** `AlchemicalIcons.OnCard(basis, ramp, sprite, material, paletteRow, copies, name)` through def.IconFn (Coffin Volley: ThrownCoffinBlock; Hive Brood: blob; Wall Wave: 3 EarthPillars).
- Thunder Duet removed (its state class and X2 case remain, unused).

## v2.4.39: the Alchemy page through WoL Arcanos (AlchemyBook.cs)
- WolArcanos.ElementosNuevos holds `Todos` (a static ElementType[] in the "<Todos>k__BackingField" backing field). Everything that lists Arcanos' elements in the book loops over it: LibroElementos.AmpliarPagina (SBElementPageUI rows cloned as children named by element), AmpliarPestanas (card-view tabs), AjustarIconos (mini icons), CentrosDeFilas / Ampliar (layout), and AntesDeElegir (selection: index < 6 -> Globals.IntToElement, else Todos[index - 6]). Elsewhere only EsNuevo and Viento.AlGolpear read it.
- When Arcanos is present, `AlchemyElement.Register` (our Awake; Arcanos, a soft dependency, has already registered) registers Alchemy with LegendAPI and `AlchemyBook.AddToArcanos` appends it to Todos, which sets PageReady. (v2.4.40: without Arcanos the element registers anyway and AlchemyPage draws the page.)
- `AlchemyBook.Patch` (manual, after PatchAll) adds prefixes on ElementosNuevos.Icono(ElementType, Uso{Color, Tinta, Lista, ListaElegido, Mini}) (through object[] __args), Nombre and NombreVisible ("Alchemy"), and TonosPestana (Color32[3]: gold, crimson, dark crimson). Icons: icons/AlchemyElement_<Use>.png, then AlchemyElement.png, else `Glyph`: the philosopher's stone drawn in the same use's Prism icon's size, pivot and dominant ink (gold and crimson for Color, circle plus dot for Mini). LegendAPI's ElementInfo.icon gets AlchemyBook.PageIcon() in SetIcon.
- Unchecked: Arcanos' layout with three extra rows (CentrosDeFilas / Ampliar scale with Todos.Length, but untested).

## v2.4.40: the Alchemy page without Arcanos (AlchemyPage in AlchemyBook.cs)
- User rule: **no hard dependencies on other content mods** (LegendAPI, a library, stays the one required mod). AlchemyElement.Register now always registers with LegendAPI; PageReady = Arcanos ? AddToArcanos : true. AlchemyBook.Patch: Arcanos present -> its prefixes; absent -> AlchemyPage.Patch.
- **The vanilla page (IL):** SBElementPageUI.Awake finds eleTrans = "Elements" and selectionBGTrans = "Elements/SelectionBG", then InitElementIcons (new eleIconDict / eleIconSelDict from "<El>/ElementIcon", "<El>/ElementSelIcon") and InitElementTxt (eleTextDict / eleCounterDict / eleNewDict from "<El>/ElementText", "/ElementCounter", "/NewMarker"). SetElementEntries loops eleIconSelDict, indexing eleTextDict and eleCounterDict by the same key, and moves selectionBGTrans to the selected icon's parent. SetElementCounts loops eleCounterDict with Player.elementSkillDict[key] and NewSpellManager.GetUnlockCount(key) -> eleNewDict[key]. HandleElementSelection: Up (5+i)%6, Down (i+1)%6, else return without PostHandleSelection. Only it writes currentElementIndex / currentElement.
- **Card view (IL):** InitElementalTabs makes new eleTabDict (eleTabs.Find(name)), eleTabSelDict (eleSelTabs) and eleNewTabDict (eleNewTabMarkers' Image) for the six. UpdateTabs(ElementType, SpellBookUI.SkillEquipType) loops eleTabSelDict, SetActive(key == element), and indexes eleNewTabDict[key] with GetUnlockCount(type, key): a tab without a marker threw.
- **LegendAPI** already extends NewSpellHandler.elementUnlockCount (the vanilla ctor/Reset fill only the six) and the mini icons (InitMiniElementIndicator).
- **AlchemyPage:** postfixes on InitElementIcons / InitElementTxt find-or-clone the Chaos row as "Alchemy" (cloned once; the six rows respaced evenly over their old span with Alchemy 7th along the layout axis) and add its entries (text, counter and marker only as a set); SetElementEntries postfix keeps the label "Alchemy" (upper-case if Chaos' is), and a localiser component on the clone is destroyed. HandleElementSelection prefix: the same logic over 7 (index 6 = Alchemy). InitElementalTabs postfix: find-or-clone the Chaos tab / selected tab / marker one step past the last; UpdateTabs prefix: the same loop with TryGetValue. InitMiniElementIndicator postfix (Priority.Last): Alchemy's mini sprite = AlchemyElement_Mini.png or Glyph(Chaos mini, coloured, mini).
- **Icons:** row Tinta / Color, tab Lista / ListaElegido, mini Mini (PNG overrides first). Glyph on the clone's smallest image; a lone tab image is DualTwin(Pure, Rubedo) instead (keeps its shape).
- **Test mode** logs the clone's parts once ("ARCANA Alchemy row parts" / "tab parts": child names, positions, sprite names and sizes), for fixing the layout if it overlaps.
- Unchecked in game: row spacing (7 in the span of 6), the tab position one step past the last, the tab art.

## v2.4.41: pixel-art alchemy (AlchemyArt.cs)
- User request: the alchemical arcana should look like alchemy in the anime style the user named. Design rule: an original take (generic transmutation arrays, public-domain alchemical symbols); no copied arrays or character signatures.
- **AlchemyArt** draws everything into textures at the player sprite's pixelsPerUnit (fallback 16), point-filtered, cached per design / radius / palette. Floor art goes on the "Shadow" sorting layer (order 40+; ShockNova's floor trail uses it); air arcs and motes go on the player's layer +30. Effects are children of an "HB_AlchemyArt" root in the scene (dies with it). `AlchemyArt.Tick()` runs first thing in Plugin.Update.
- **Arrays** (`AlchemyArt.Circle(Design, at, radius, secs, palette, follow, bright, arcRate, glyph)`): the Canvas keeps a per-pixel trace time (midpoint rings traced clockwise from the top, Bresenham lines, polygons/stars edge by edge, 7x7 glyphs). Frames: n trace (7 if R >= 28px, else 4; 0.045s each; the newest part is white), lit (light lines plus a checker halo in dark), pulse (core lines, mid halo, dithered second halo, sparse deep fill at alpha 170), and 4 Bayer-dither dissolve frames (0.05s). No halo in a one-pixel gap between lines (Squeezed). Double rings only at R >= 26. Idle: pulse every 0.9s (0.3s while `bright`), and rim arcs at arcRate.
- **Designs:** Hexad (Transmutation Circle), Siphon (Element Theft), Squared (Great Work: circle, square, circle, triangle, circle, four element glyphs), Alembic (Flask), Vessel (Homunculus), Node (small ring plus a glyph; GlyphOf(element)).
- **Arcs:** per palette, one 400x400 atlas of 96 cells (16 directions x lengths 9/16/26 x 2 variants): zigzag (segments of L/4, jitter up to 3px), optional fork, white core with a mid halo (fork: light with a dark halo); pivot at the start pixel, end offset stored. A bolt lives 0.07s and turns to its mid colour halfway. `Chain(a, b)` lays bolts end to end, re-aimed each step. Also Motes (1-2px, stepping core, light, mid, dark), Stream (motes homing on a transform), Ripple (a widening ring), Clap (ripple plus three bursts of arcs plus motes), Nova (three waves of 16 chains), After(seconds, action).
- **Palettes** (deep, dark, mid, light, core): Rubedo (default) and Azure via the config `Arcana.AlchemyColour`; `Of(element)` derives one from Infusion.ColorOf.
- **Preview outside the game:** `tools/alchemy_preview.ps1 -Out <folder> [-Palette Azure] [-Scale 3]` compiles every `#region pure` block of AlchemyArt.cs with small Vector2/Color32/Mathf shims and writes PNG sheets (arrays' frames, the arc atlas). Keep the pixel code inside those regions free of Unity objects.
- **Wiring:** Circle (Clap, Hexad with bright = player inside, motes while inside; the game's casting circle only as a fallback), Theft (now a coroutine: Siphon under the target and sig targets, 4 chain flickers 0.06s apart, then the hit, Stream, Stolen crackles every 0.3s), GreatWork (Squared at the cast point, 0.3s draw, Node plus chain per element hit, hits now around the fixed cast point; sig Nova), Flask (Alembic, nodes per build element at 0.2s, chains into the middle at 0.5s), Homunculus (Clap plus Vessel on Open, Glow crackle at the hand, a Node plus chain on each Copy).
- Unchecked in game: layer order against floor decals, the size on screen, performance with many arcs on the Steam Deck (caps: 260 bolts, 220 motes).

## v2.4.42: hand-placed icons, three new arcana (AlchemyIconArt.cs, ExpansionWave3.cs)
- The game's arcana icons are 16x16 at 16 px/unit: Sprite "UseCircleBurner" in the core bundle has m_Rect 208,240 16x16. The core bundle (StreamingAssets/core, UnityFS 5.6.7f1) stores its data uncompressed. The Skills Texture2D (256x256 RGBA32) starts 72 bytes after its name record (at file offset 263229951 in this build). Palettes sampled from it are in AlchemyIconArt.Ramps.
- **AlchemyIconArt:** 16-row ASCII maps ('.' clear, '0'-'4' main ramp, 'A'-'E' second, 'a'-'e' third, w/k/g/G/h) or Paint delegates. AlchemicalArcana.Icon tries IconOverride, then AlchemyIconArt.Get, then IconFn, then the card. `tools/icon_preview.ps1 -Out <dir> [-GameSheet skills_rgba.bin]` renders a labelled sheet.
- **ExpansionWave3:** Ground Transmutation (AlchemyArt.Spike flipbooks), Spark Line, and Decomposition (Design.Sunder; an Alchemy member). Routed through X2.Cast's default case to X3.Cast.

## v2.4.43: allied casters, the mimic's hand, rebuilt Ember Wings / Flask / Aegis
- **Allies:** EnemyArcana.ReOwn gives an XAllies.Friendly owner (Marked or weak) CouncilEcho.PlayerTemplate()'s targetNames, skillCategory and number flags, with entity = player. Before, the Contestant's template targets were "AllyHurtBox, DestructibleHurtBox, FFAHurtBox" (log), so ally arcana only hit the player.
- **XAllies.Drive** casts the given defs at the nearest enemy (the team AI aimed them at the player). PoolFor(prefix, n) returns castable defs; PrefixOf(element) maps elements to prefixes. Echo: castable defs topped up to 4 from its prefix pool. Familiar: Marked, RecolorBody onto the Ice ramp, Frost pool.
- **XMimic:** the visible hand reuses AlchemyIconArt's Homunculus sprite: behind the shoulder away from facing, bobbing, flashing on cast. The invisible caster rides it. CopyOf(skill) is the same def if castable, else a hashed pick from its element's pool. The caster is spawned for 600s and destroyed by Follow when the mimic ends.
- **AlchemicalIcons.Decode:** a palette sprite to a plain sprite (palette row, or an ElementRamps fallback; "Slime" ramp added). Used for Hive Brood's slimes and Coffin Volley's icon (XLooks.Plain).
- **AlchemyArt additions:** BuildTornadoStrip (34x52x8), BuildBubbleStrip (9 levels x 6 turns), procedural wings (WingLift 8.5/4/-2.5/4, 15 px per wing, a 4 px gap), a feather, Loop() (a follower flipbook, y-sorted on the player's layer), and the Flame palette.
- **Aegis:** Health.shieldStat gets an Override mod "HB_Aegis", plus CurrentShieldValue (the HUD's playerShieldBar reads ShieldPercentage). If the value doesn't take, it falls back to the damage-hook absorb (Aegis.Fallback). The bubble level is shield / start.
- **X.Flourish(id, p):** every expansion signature opens with a Clap, a Hexad (r 2.2), a Nova, motes and a shake, in its palette (Main for alchemy, Flame for Fire, else Of(element)).
- Unchecked in game: everything in 2.4.42 and 2.4.43.

## v2.4.44: custom robes by repainting the wizard sheet (RobeArt.cs)
- **The wizard sheet:** "NewWizard" is 1024x1024 RGBA32, palette-indexed: the grey level (R) is one of 28 slots (value = slot*256/28 + 4). Slot 27 (255,0,0,255) is the opaque red background, made clear by the palette. "WizardPalette" is 56x64: 2 columns per slot, a row per robe colour (outfitColorIndex).
- **Slots:** 1-2 skin, 3-6 leather (boots, belt), 7-8 tunic, 9-11 trousers, 12-19 robe shades light to dark, 20-21 the gold belt, 22-23 light details and the eye glint, 24 the face's shadow, 25 the eyes, 26 dark.
- **Finding textures:** both were found by scanning the core bundle for Texture2D headers (w, h, w*h*4, format 4) right after a length-prefixed name. The data sits 60 bytes after the width field. Extracted copies live in the scratchpad (game_icons/*.bin).
- **RobeArt.Repaint (pure):** works in slots: a split (robe shade (s-12)/2 onto 12-15 left of the figure's centroid, 16-19 right; mirrored for Luna), a rim (robe next to slots 1, 2 or 24), a hem (robe with clear below), an emblem at the robe centroid (only where 85% of it lands on robe: the back), and a crown or halo above the top row, centred on the top 3 rows. It adds 6 clear rows on top. Clear pixels are written (255,0,0,0) so they vanish whatever the shader does with alpha.
- **RobeWearer (on the boss):** its palette is the look's row on every row, sized like the material's _Palette. Enforce re-applies it each frame; the Alchemist doesn't, so its true form can swap palettes. In LateUpdate it swaps sr.sprite for a cached repainted frame (Sprite.Create FullRect, pivot = sprite.pivot over the padded height). Sheet pixels come from IntroUI.ReadAll (a linear blit, exact values), cached per texture.
- **Dressed:** WhiteAlchemist.Setup (Alchemist), Philosopher.Setup (Philosopher), Rebis.Bind (Sol = a, Luna = b, via ForElement: slots 7, 8, 23 from the element colour).
- **Preview:** `tools/robe_preview.ps1 -Sheet NewWizard.bin -Palette WizardPalette.bin -Out <dir>` cuts frames from bands of the sheet and renders the original (row 40) and the four looks.
- Unchecked in game: whether a body has more than one palette renderer, frames the cutter never saw (deaths, special poses), and how the true form interacts.

## v2.4.45: ally aim, decoded enemy sprites, dragon wings, the beam
- **ArcanaCaster.CastAll(caster, def, DIR, origin, ...)** takes a direction. XMimic.Copy and XAllies.Drive had passed the enemy's position. Cast() also aims through TargetOf(caster), which fell back to NearestPlayer. TargetOf now returns the nearest enemy for an XAllies.Friendly caster.
- **Drive:** blinks the ally 2.5 units from the nearest enemy when it is more than 7 away (every 2.5s at most). XMimic logs "X mimic: <skill> copied as <def>" in test mode.
- **Enemy palettes:** blobs and the coffin keep palette-indexed sprites (R = slot). Their palettes are *ColorIndex textures: BlobColorIndex 22x18 (11 slots; slots 1-3 white at alpha 30-62, the glossy highlights; 4-9 dark goo; row 0 = mini blob), CoffinKnightColorIndex 108x18 (row 0 = dark slate with a green skull).
- **Decode:** keeps the palette's alpha. When the material has none it loads the palette by path (ChaosBundle.Get<Texture2D>("Assets/Sprites/Enemies/<Name>ColorIndex.png"); bundle paths are lowercase in the container, and lookup ignores case). square pads an icon.
- **Wings:** WingPose (wrist, 3 finger tips, body end; per pose) with a polygon membrane, scallop bites (circles past each tip pair's midpoint, away from the wrist), bones by Bresenham, and a claw. The pivot is the shoulder joint (y 8.5/22); the loop offset is (0, 1.3).
- **Beam:** BuildBeamStrip (16x11x4) tiles laid along the sweep (the last one scaled to fit), a Node ring with the bolt glyph at the source, flares and arcs at the end, and the Spark palette.
- Unchecked in game: all of it.

## v2.4.46: palettes by path first, ally chase radii
- In 2.4.43 the slimes were white with row 6, but BlobColorIndex row 6 is red. So the BlobMini prefab's material _Palette is some other texture (its row 0 is clear: invisible in 2.4.45).
- **Decode:** uses the palette given by path first (AlchemicalIcons.FindTexture: ChaosBundle.Get<Texture2D>, else a loaded Texture2D of that name), then the material's. It skips the palette sheets' opaque red background (255,0,0). If fewer than 40% of solid pixels show, it redoes the pass with the ramp, forced opaque. It logs "ICON decode <name>: WxH, palette <name> PWxPH row r/count, shown/solid" (test mode). New ramp: "Slate" (the coffin's fallback).
- **AlchemyArt.SlimeSprite:** a drawn 10x7 slime, Hive Brood's last resort.
- **Contestant chase:** ContestantChaseState.Update gets GetClosestTarget(targetGroup, pos, escapeRadius, onlyTargetPlayers). No target leads to "GoBack" (home, then idle), and it is gated on alertRadius and maxAlertDistance. XAllies.Run sets all three to 30 on every ally.
- Frost Familiars spawn with no speech line.

## v2.4.47: sprites by name, not a prefab's biggest sprite
- XLooks.Of took the prefab's largest SpriteRenderer sprite. For BlobMini and ThrownCoffinBlock that is the round shadow (the log showed "64x64, 3228/3228 shown" for both: a disc).
- **XLooks.SheetSprite(sheetPath, name)** uses ChaosBundle.GetWithSubAssets<Sprite>(sheet), else a loaded Sprite of that name. **SheetPlain** decodes it through the palette path.
- **Names and rects** (from the core bundle):
  - Blob.png (RGB24 128x128): BlobMiniIdle 0,98 13x12; BlobMiniWindup 28,98 16x12; BlobMiniAttack 45,98 13x12; BlobIdle 0,111 19x17.
  - CoffinKnight.png (256x256): CoffinBlock 224,219 32x37.
  - Coffin.png: CoffinIdle / CoffinAttack 32x55 (the standing coffin enemy).
  - Paths: "Assets/Sprites/Enemies/<Name>.png" (XLooks.BlobSheet, BlobPalette, CoffinSheet, CoffinPalette).
- **Hive Brood:** two frames (idle, wind-up) by hop phase at scale 1; AlchemyArt.SlimeSprite if both fail. Coffin Volley's icon: CoffinBlock, palette row 0, square.

## v2.4.48: robes for every wizard boss, and on the player
- **RobeLook additions:**
  - Compress: robe shades onto 12-15, freeing 16-19.
  - HemBands: hem slots in turn, 3 px each.
  - Prism: diagonal bands, 12 + ((x + h - y)/4 % 4)*2 + light/dark.
  - EmblemCycle.
  - Ragged: bottom-edge columns torn up to 3 px by (x*7+3)%5.
- **Looks:**
  - Primordial(...) builds Flame, Frost, Earth, Wind, Thunder, Chaos, Radiant and Prism; ForPrefix(prefix) picks one.
  - Citrinitas (Enforce false: it retints on absorb).
  - PureAlchemist.
  - Homunculus.
  - ShadeFor(prefix, elementRgb), cached.
  - Alchemist is now Compress, with HemBands and EmblemCycle on slots 16-21 = fire, water, earth, air, lightning, chaos.
- **Bosses:** ArchonLook.Setup, Citrinitas.Setup, the Shade runner (after Look), Homunculus.Prepare and Lesser, AlchemistTrueForm.NextForm (ForPrefix of the form) and PureForm (PureAlchemist). The Rebis are dressed right after their spawn frames in RivalEvent.RunRebis (no longer in Bind).
- **Player:** RobeArt.DressPlayer(p, look) clones the look with Enforce on, since the game resets the player's palette. Undress(p, look) only removes that look.
  - WhiteMantle.Update dresses the Alchemist look (Whiten is no longer called).
  - PrimordialRobeWearer dresses Philosopher, or ForPrefix(robe); its Clear() undresses what it dressed.
  - RobeWearer keeps each material's original palette and restores it in OnDestroy (it puts sprites back too). It only repaints frames whose texture name contains "Wizard".
- Grandmaster's Robe: still an aura only (no boss to match).

## v2.4.49: ally AI, cast animations, the Echo is Alchemy
- **Standing around:** ContestantChaseState.Update tries Tornado (in useTornadoRange, or a Player projectile near), Fireball and Sword Throw by their ready flags before it moves, and returns. XAllySpellsPatch refused them for allies, but the flags stayed true (the spells never ran, so no cooldown started), so the chase never reached MoveToTarget. ContestantCooldownPatch now forces tornadoReady / swordThrowReady / fireballReady false for XAllies.Friendly.
- **Game animation names (IL):**
  - AnimationExtension.PlayDirectional(anim, layer, time) replaces a trailing "Left" with "Right"; the sprite is flipped by facing.
  - The Contestant plays "Cast"+facing (Tornado, Fireball, Sword Throw), "Slash1"/"Slash2"+facing (its melee), "Run", "Idle"/"IdleDown", "Dash".
  - The player plays SkillState.OnEnterAnimStr+facing, from Player.animStrDict[name][facing]. Names: Forehand, Backhand, PBAoE, Kick, Charge, Slide, GroundSlam, Jump (and "JumpSpin" plain). The default is NextHandAnimStr (forehand and backhand in turn).
  - The per-class overrides are in CastAnims.byClass. Conditionals are written "normal|signature", taking the non-facing branch.
- **CastAnims.Play(e, def, signature, castingAnimName)**, from ArcanaState.OnEnter:
  - The player's key comes from the catalog ClassName, walking the class and its Player-nested bases (the most derived override wins).
  - It tries key+face, key, "Cast"+face, "Cast", castingAnimName, then "Attack". Basics try "Slash1"/"Slash2"+face first.
  - It logs once per animator controller which poses exist ("ARCANA cast poses on ..."), so the next log shows whether the Contestant's controller has the player's.
  - The old PlayCastAnimation asked for "CastLeft", which never exists, so a wizard facing left played nothing.
- **Allies:** XAllies.Drive arms each def as ArcanaState("AllyArcana"+id, ..., auto false; windup ×0.7) and ChangeStates into it when the ally is in Chase, Idle or GoBack. If a state is missing, it falls back to the direct CastAll.
  - ArcanaState faces a friendly caster at TargetOf (the nearest enemy) on enter, and aims its cast there.
- **Alchemy:** "AlchemicalXEchoLastRun" joined AlchemyElement.Members, and its icon ramp is now Rubedo. ICONS.md now marks the alchemy arcana Alchemy and lists the wave-3 arcana.
- Unchecked in game: all of it. The poses log line tells which animations the Contestant really has.

## v2.4.50: robe descriptions, black slime icon, alchemy ideas
- **Robe text (game IL):** Outfit.GetDescription(showNumbers) joins each OutfitModStat.GetDescription(showNumbers) + "\n". LegendAPI's CustomModDescription hook returns OutfitInfo.customDesc(showNumbers, stat) for its CustomModType.
  - WardrobeUI.LoadInfo and OutfitStoreItem.Start pass false; the pause OutfitMenu.SetFocus passes true. So our robes showed only flavour in the wardrobe.
  - Vanilla line: GetUIText("wardrobeUI-increaseStat"/"decreaseStat") ("- Increases " / "- Decreases ") + the stat name ("Damage", "Cooldowns"...), plus, with numbers, " <color=#009999>( </color><color=#00dddd>+10%</color><color=#009999> )</color>".
- **RobeText (MantleRobe.cs):** Up / Down / UpBy lines and Lines(showNumbers, ...), in the vanilla format. It's used by the White Mantle, PrimordialRobes.Describe(r, showNumbers) (element Damage, Cooldowns and Burn / Freeze / Poison / Slow / Shock / "<El> Status" Chance), the Grandmaster's Robe ("Damage to Wizards") and the Philosopher's Robe ("Pure Damage" at Infusion.DamageBonus; "Pure Status Chance" 60% to 100%). The flavour text is no longer shown (PrimordialRobe.Flavour is unused).
- **Hive Brood icon:** a new "Goo" ramp from BlobColorIndex (010101, 141414, 28272D, then a lighter rim 67636F and gloss C4C0CC so it reads on a dark card), with white eyes.
- **ROADMAP "Alchemy arcana: next steps":** don't gate the Alchemy arcana behind Azoth; gate their Rubedo forms instead. Also a Pure-version pixel boost, new arcana and systems (essences), and the groundwork for an Azoth Magnum Opus phase: a two-sided AlchemyCaster replacing `Player p` in X / X2 / X3.

## v2.4.51: the Alchemy page unlock, the Alchemist rival, Tomix's look
- **Page gating:**
  - **When open:** `AlchemyElement.Open` = alchemist.wins > 0, or mantle.unlocked, or TestKeys.AllRobes (Alt+R).
  - **Filing:** the book files arcana by each SkillState's `element` (SpellBookUI.LoadEleSkillDict IL). `AlchemyElement.FileUnder(def)` gives Alchemy when open, else Chaos. It's set in the AlchemicalState constructor and again by AlchemyRefilePatch (a Priority.First prefix on LoadEleSkillDict / LoadInfoSkills → Refile). The LegendAPI stats stay registered as Alchemy.
  - **The drawn page:** AlchemyPage.On also requires Open.
  - **With Arcanos:** Alchemy is added to or removed from ElementosNuevos.Todos (AlchemyBook.SetInArcanos via Sync). Arcanos' LibroElementos reads Todos on every layout (Ampliar, AmpliarPestanas...), so it changes live. PageReady with Arcanos = ArcanosListFound.
  - **Announcing it:** the first win sets AlchemyElement.JustOpened. The White Mantle card mentions the page, and the Alchemist's epilogue adds a line.
- **Alchemy ports (AlchemyPorts.cs):**
  - **Defs:** an `ArcanaDef.AlchemyPort` field, dispatched first in ArcanaCaster.Cast. CastAll doesn't multiply shots for ports, and CastAnims.KeyOf takes AlchemyPorts.CastAnim.
  - **Give fix:** EnemyArcana.Give now skips the prefab check for ports. That check had also been dropping Arcanos' ports.
  - **Hit:** Attack.CirclePrefab, then NeutralKnightAttack enemy info. The damage (AlchemicalArcana.Scaled) is set before ReOwn, which applies the tier. Then a base element plus Infusion.SetStatus.
  - **Targets:** Foe() is the nearest player, or the nearest enemy for an XAllies.Friendly caster. Near() checks foes in a circle. The element cycle runs per caster through the five base elements.
  - **Ports:**
    - **Projection:** a 5-puff cone, one hit. If the foe's HP dropped two fixed frames later, Gilded applies (moveSpeedStat ×0.6 via Modify, and a gold sr.color).
    - **Decompose:** a Sunder circle follows the foe for 0.95s, locks for 0.45s, then breaks. The signature adds two side spots.
    - **Transmute:** a Hexad circle traces for 0.8s, then 4 ticks with the element's status. The signature draws three.
    - **Flask:** 3 flasks (4 enhanced, 5 signature), each on an Alembic circle, flying 0.6s.
    - **Citrine:** a Vessel circle for 2.2s / 3s. It swallows foe projectiles (Projectile.attackBox category "Player", then RecycleProjectile or SetActive false), then throws back 2 + eaten gold orbs (max 8 / 12) that home in.
    - **GreatWork:** 6 nodes per ring burst in turn, then the heart. The signature works two rings and ends with a blast across the whole array.
  - **Pacing:** Citrine and GreatWork call Rivals.DelayCasts.
  - **Palette:** new `AlchemyArt.Gold`.
- **The Alchemist rival:**
  - **Spawning:** RivalMode.Alchemist is rolled after the Rebis when AlchemyElement.Open, on Medium or Hard (an Easy roll is bumped to Medium). `RivalMarker.Adept` is set, and RunAlchemist spawns it on a base prefix.
  - **Kit (MakeHostile):** no random robe; mk.Arcana = AlchemyPorts.Kit(tier count); no DualKit; the signature is the Great Work. SignatureAllowed returns false for an Adept, so none of the Contestant's own spells and no Blizzard.
  - **Setup:** AlchemistRival.Setup dresses RobeArt.Adept (split white/crimson, gold trim, stone emblem with a dark triangle).
  - **Intro and lines:** the intro uses AlchemyPorts.IconOf / NameOf. AlchemistBanter says the half-health and defeat lines.
  - **Prize:** RivalRewards.SpawnChest plus AlchemistRival.Prize (an unlocked Alchemy arcana not held, via DropSkill).
  - **Progress:** "alchemist.rival.wins". Test key Alt+M.
- **Tomix (TomixArt.cs):**
  - **The sheet:** Tomi's sheet is "SpellBook" (512x512 RGBA, plain colour, 64x64 cells, 18 frames). It's extracted to the scratchpad as game_icons/SpellBook.bin.
  - **Paint (pure):** classifies colours as outline (L<49), ribbon, trim, emblem (silver), cover (teal) and page.
    - **Cover:** two element ramps, one shade down. A wavy diagonal seam (|side|<0.9) is the mix of both, two shades up.
    - **Emblem:** pale white-gold.
    - **Pages:** edges (L≥140) in a rainbow by (y/2)%6, the rest warm parchment with sparse scorch marks.
    - **Ribbon:** striped in the pair. **Outline:** plum.
    - **Ramps:** the game's icon ramps, with Air minted.
  - **TomixLook:** swaps frames in LateUpdate (cached per frame × pair; the original is found again from made sprites). It cycles 6 pairs every 2.6s. Two 5x5 orbs orbit in an ellipse and spiral in over the last 0.55s; at the change, Fuse plays motes, arcs, a Node circle with the Mercury glyph and HitFlair. It logs the renderers if the sheet isn't found after 5 tries.
  - **Removed:** TomixMark's whole-sprite tint.
  - **Previews:** tools/tomix_preview.ps1 -Sheet SpellBook.bin. tools/robe_preview.ps1 now shows Adept, Alchemist, Philosopher and Citrinitas.
- Unchecked in game: all of it.

## v2.4.52: Alchemy hidden until the Alchemist falls, the transmutation wave, the Grandmaster's look
- **Hidden:**
  - `AlchemicalArcana.Hidden(d)` = d.Alchemy && !AlchemyElement.Open, and Unlocked() returns false while it holds.
  - LegendAPI's SkillUnlockCondition (a LootManager.GetSkillID hook) rerolls drop and shop picks whose unlockCondition is false, and the book lists only isUnlocked states. RefreshUnlock forces isUnlocked false for hidden ones, even in test mode.
  - The statue page (LeagueMenu) skips them.
  - WhiteAlchemist.Rewards takes AlchemicalUnlocks.Locked() before the win and fills AlchemyElement.Revealed. The epilogue (Archon.cs Play) shows "Alchemy revealed" 6.3s after its Ending card.
- **Wave 4 (ExpansionWave4.cs):** 7 defs, joined into ExpansionArcana.Defs; X3's default case calls X4.Cast. AlchemyElement.IsMember includes ExpansionWave4.Ids. Each arcana and its unlock:
  - **Projection:** a 5-puff cone; EnemyGilded 2.5s (signature 3.5s + a coin of radius 2.6 → statues for 1.5s). Unlock: alchemist.rival.wins ≥ 1.
  - **Chrysopoeia:** LeadMark (grey lerp over 0.5s, ×0.5 speed) for 1.1s, then a gold chain of novas; gold drops on kills. Unlock: rival wins ≥ 3.
  - **Stone Fist:** TransmuteArt fist frames erupt (the hit is on frame 2), 3 spikes, then it crumbles. The signature is two fists clapping. Unlock: alchemist.wins ≥ 2.
  - **Tria Prima:** 3 orbs at R 1.35 hit per enemy every 0.4s (Ice, Fire, Water), then form a triangle and detonate. Unlock: the Mercury Vial, Salt of Saturn and Sal Ammoniac relics.
  - **Conjunction:** a braid sprite rotated along the aim and scaled to fit; ticks every 0.16s, each enemy once per tick, alternating elements. Unlock: Versions ≥ 20.
  - **Sublimation:** a dash with the sprite at alpha 0.25 (try/finally restores it), invulnerable; the signature rains the element along the trail. Unlock: elite.Blinking ≥ 10.
  - **Red Lion:** leaps to distinct nearest enemies in arcs, mauls, and leaves a Burning field. Unlock: robe.Flame.
- **Effects:**
  - **EnemyGilded:** a gold tint, moveSpeedStat ×0.55 (statue ×0.2 plus Stagger every 0.25s), +20% of your damage in ExpansionDamagePatch. It drops gold on death; a statue drops a little and hits on shatter.
  - **CastMemory:** a FSM.ChangeState postfix on the player's fsm records Infusion.CurrentElement of non-alchemical skills. Recent(n) tops up from the build, then Fire, Water...
- **TransmuteArt.cs (pure):**
  - **Fist:** 24x38, built from rounded-box and circle shapes, neighbour lighting, grooves, the Rubedo rune. Seven rise frames.
  - **Lion:** 30x20, three layers (body by FlameRamp, mane with radial flame spikes by ManeRamp, face by FaceRamp). Four run frames and a leap frame.
  - **Braid:** strands of 15 rows over 6 frames, with an alpha seam.
  - **Orbs:** 7x7.
  - **Preview:** tools/transmute_preview.ps1.
- **Icons:** Chrysopoeia, Stone Fist, Tria Prima, Conjunction and Red Lion are painted; Sublimation is ASCII.
- **Grandmaster:**
  - **Look:** RobeArt.Grandmaster: black (lifted, plum), a crimson tunic, HemBands of gold and dark gold, a gold rim, a trophy emblem, and a laurel crown with a white star gem. PrimordialRobeWearer's Grandmaster branch dresses you in it and puts a gold glint on the laurel every second.
  - **Celebrate:** GrandmasterRobe.Celebrate (confetti motes, gold arcs, a ripple, a small shake) runs from Bounties.Report(Rival).
- **Counts:** expansion arcana 50 (the README, the LeagueMenu glossary). ICONS.md has the 7 new icons.
- Unchecked in game: all of it.

## v2.4.53: Aurum Fist, Aurification, the Two Dragons, Homunculi
- **Aurum Fist** (was Stone Fist; ID AlchemicalXAurumFist): TransmuteArt.GoldFist, 36x50, built from FistPart (knuckle ellipses, a rounded-box grip, the thumb, wrist, cuff, forearm via ArmHalf, nuggets).
  - **Shading:** metallic L from edge distance and top-left light, Bayer-dithered onto the 7-tone AurumRamp, with an arm shine; grooves, joints, the engraved circle and triangle round a ruby, a rune cuff with a ruby.
  - **Frames:** FistRise (8, molten base) and FistGlint (6, a diagonal shine); X4.Shine schedules the glint with AlchemyArt.After.
  - **Hits:** Neutral damage, EnemyGilded 1.8s (2.5s on the clap), gold spikes.
- **Aurification (ExpansionWave4b.cs, Aurified):** ExpansionDamagePatch calls Aurified.OnHit after the gild multiplier.
  - A Brittle EnemyGilded (On, not shattered, past brittleFrom = Put + 0.25s, statue or fsm state "Frozen") → ×2 and Shatter(). A death within 0.12s → Burst with triple gold.
  - Otherwise silver ×1.1, and the Arcana set's hits add stacks: 3 = silver tint (X4.Silver palette), 6 → EnemyGilded 3s. The stacks fade after 4s.
- **Dragons:** two serpents (a head plus 9 segments placed along a trail every 0.3 units). They steer at 7.5 u/s onto opposite points of an orbit round the shared target (re-picked every 2.5s) and breathe every ~0.75s within 2.8 units.
  - **Marks:** solved / coagulated per enemy for 3s; both → Transmute (S(36) and a 1.2s statue).
  - **Signature:** the ouroboros (0.8s coil, then S(50) r2.1 and statues).
  - **Sprites:** TransmuteArt.DragonHead (20x14: horns, brow, open jaw, fangs, frill) and DragonSegment (9x9 with a spine), Albedo / Crimson ramps.
  - **Unlock:** Progress elements.unbound.
- **Homunculi:** spawns the player minion prefabs (FireMinion...ChaosMinion via reflection Prefab) set up like UseBaseMinion: parentTrans, parentSummonList / playerSummonsList via Traverse, SetSkillInfo(p.skillCategory, "Use<El>Minion", 1, sig), useSummonDuration, summonDuration, startingHealth 60/80.
  - **Cycle:** each slot cycles elements every 4s with a Flash.
  - **Unlock:** bestiary.Homunculus ≥ 3.
- **Red Lion:** ElementType.Fire, not in Ids (not Alchemy).
- **Counts:** 52 expansion arcana.
- Unchecked in game: all of it.
## v2.4.54: gilding at Tomix, the game's dragon art, the fist's thumb
- **Gilding (AurumInfusion in ExpansionWave4b.cs):**
  - **Flow:** TomiInfusion.RunPress → an Alchemy sacrifice (AlchemicalArcanaDef.Alchemy) skips the element check; it refuses an Alchemy keep or one already gilded. Infuse → AurumInfusion.Gild(keep) before the element / Pure branches, paying and consuming as usual. The guide bar has its own step 3 and under-cursor lines.
  - **Effect:** Aurified.OnHit counts hits whose skillID is gilded (half of them puff gold motes).
  - **Clearing:** Infusion.Clear (a new run) → AurumInfusion.Clear. It's run-only, with no home version.
- **Dragons:**
  - **Heads:** TransmuteArt.GameDragonHeads: ChaosBundle.GetWithSubAssets<Sprite>("Assets/Sprites/Projectiles/DragonArc.png"); side heads are rect width ≥ 1.3 × height and ≥ 24 px, sorted by name, up to 4, recoloured RecolorEngine.Twin "Pure" / "Rubedo"; scale 0.85. The frames cycle every 0.08s.
  - **Body:** GameDragonBody from "Assets/Sprites/Effects/Water/AquaDragonBody.png", recoloured the same way.
  - **Fallback:** the drawn sprites. The log line "DRAGONS: N game heads".
- **Fist:** the thumb base ellipse is enlarged, plus a folded thumb Seg((5.6, 33.5) → (10.4, 40.6), r 2.7) with a nail and creases.
- Unchecked in game: all of it.
## v2.4.55: Aurum Fist grab-and-slam, beefier dragons, gilded ideas
- **Aurum Fist (X4.Fist / Clap):**
  - **Rise:** caught enemies (X.Around at the aim point, r 3.2, up to 5) each get a fist (Grab {Sr, E, From, Moves = not Boss / MiniBoss}); with nobody, 3 fists rise round the zone.
  - **Drag:** fists and movable enemies lerp to the centre (stopping d from it), with Stagger every frame.
  - **Normal:** a 0.22s ease-in drag, a slam S(36 + 6 × caught) r 1.6, gild 2s, 6 gold spikes.
  - **Signature:** a 0.6s drag, then a giant fist (frames' last, flipY, scale 2.2) falls from +10.5 to +6.6 (flipped about its wrist pivot it hangs ~6.9 down), S(70) r 2.3, statues for 1.6s, 10 spikes, then it fades.
- **Dragons:** Segments 15, Spacing 0.19, scale 1.75 (1.6 drawn) × (1 − 0.55u²).
- **ROADMAP:** "Gilded arcana: future ideas" and "Far future: necromancy".
- Unchecked in game.

## v2.4.56: the gilded wave (10 Alchemy arcana, 3 relics), fist and dragon fixes
- **ExpansionWave5.cs:** Ids / Defs (joined in ExpansionArcana.Defs; members via AlchemyElement.IsMember), states, X5.Cast (from X4's default case).
  - Basics: XBasicState (isBasic, isMeleeSkill, short SetAnimTimes, cd 0). Dashes: XDashState (isDash, isMovementSkill), cd 1.1 / 1.3. The game reads the slot from those flags (LegendAPI has no basic/dash field).
  - Midas: step = (step+1)%3 if under 0.8s since the last cast; Hit + Aurified.Stack(+1) = 2 stacks. Cleaver: BladeSprite out 4.6 (or to a wall) then home to the player; separate hit sets per pass.
  - Quicksilver: lerp 5.5 (7.5 sig) over 0.19s, invulnerable, silver tint; Flow = hit + 2 stacks, or a 1s statue if already gold; the sig trail re-checks for 2s. Mint: Stamp (Node GSun r 1.6) at the end (both ends + instant gild on sig).
  - Leaf Storm: 12 LeafSprite leaves orbiting, 0.3s per-enemy hit gap. Crucible: PoolSprites scaled to r 2.2, ticks 0.5s, a gold enemy leaving becomes a 1.4s statue. Cage: BarFramesSprites ring (ellipse R × 0.62R), non-bosses clamped inside, X5.Caged(e) makes gold brittle (EnemyGilded.Brittle). Hoard: gold within 12 take S(30 + 8 × min(6, n)), coins on a kill; silver → gilded; none → a small nova. Electrum: 6/9 leaps scored by distance − 6 (gold) / − 3 (silver). Rain: 10/20 ingots + a 3× ingot on sig.
- **Aurified:** Arcana includes ExpansionWave5.Ids; Stack(e, id, n); Silver property; SilverAt/GoldAt 2/5 with Gold Leaf; Touchstone ×1.1 on silver/gold.
- **Progress counters (ExpansionProgress.Count):** aurum.golds (Aurified turning gold), aurum.shatters / aurum.shatterkills (EnemyGilded.Shatter), aurum.gilds (AurumInfusion.Gild, first time per arcana per run).
- **Relics:** AlchemyRelicDef gained Unlock (Func<bool>, replaces the Pact check) and Alchemy (hidden until AlchemyElement.Open); How(d) shows progress on the rewards page; the Pact list skips them. Electrum Coil → X5.Coil (one hop, `coiling` guard).
- **Icons:** AlchemyIconArt gained Shade / Seg / Disc helpers and a Silver ramp.
- **Fist:** Rise drops grabs within 1.2 of the centre and always adds 4 edge fists; Drag lifts enemies (sin arc); normal drag 0.32s.
- **Dragons:** TransmuteArt.DragonSegment (14×12 jointed body section, fin, belly plates), rotated along the trail; Segments 10, Spacing 0.5.
- Unchecked in game.

## v2.4.57: polish pass (vanilla effect sheets, grabbing hands, gold Coagula)
- **Vanilla detail (GildedFx.cs):** the game's effects are white sprite sheets tinted per element (LargeSlash: 5-frame crescent smear; HitSparks: 3 rows of 6 star bursts; FloorCrater*/FloorCrackEffects: dark cracks). GildedFx.Sheet(path) reads them at runtime (ChaosBundle.GetWithSubAssets, sorted by the _N suffix; logs `GILDED fx ...`), Play() flipbooks them; Slash(at, angle, scale, mirror, tint) (+ a white core layer), Sparks(at, size 0-2, tint), Burst (a ring of sparks), HitStop(secs) (timeScale 0.05 for real seconds, only restored if still ours), Ghost (fading copy; palette sprites get a material copy), Pop, Spawn. Its host is a DontDestroyOnLoad "HB_GildedFx". (Never name a static `Start` on a MonoBehaviour.)
  - Offline: a byte scan of StreamingAssets/core finds texture names (int32 length + name, then w, h, size, format within 64 bytes, unaligned) and dumps RGBA32 (rows bottom-up). Paths found by grepping `assets/sprites/...png` in the bundle.
- **Gentle hits:** AlchemicalArcana.Hit: for Aurified.Arcana ∪ ExpansionWave4.Ids, radius ×1.2 and knockbackMultiplier ×0.3.
- **Aurum Fist:** TransmuteArt.HandPart/GoldHand/HandStrip: 36×50 hands, 5 rise frames (open, cropped) + 4 grip frames (fingers curl: proximal by spread angle, distal turned 150° toward the middle). Two layers: HandBackSprites (all, sorted body−1) and HandFrontSprites (curled fingers only, body+2). Scale 0.8, pivot 1.45 under the enemy. Normal: circle 0.14s, rise 0.022/frame (crater, sparks, enemies popped up), grip 0.028/frame (grab hit, sparks, 0.04 hit-stop), tremble 0.14, yank 0.15 (cubic), slam hit-stop 0.09, Impact(), 8 spikes, hands crumble. Fewer than 3 caught: empty hands at the edge. Signature: the giant fist appears at +12, sinks to +9.6 during a 0.5s haul, glints, winds up to +10.4 (0.12s), smashes to +6.6 in 0.08s, hit-stop 0.14, S(75), 12 spikes, a bounce.
- **Dragons:** Coagula on the "Radiant" ramp (game heads) / GoldRamp (drawn); breath gathers r 1.9 (was 1.1), with sparks and a game effect.
- **Midas:** LargeSlash swings (scale 0.42, mirrored on the second) with a 0.22 step; the palm = HandBackSprites()[2] rotated along the aim, thrust 0.6; signature = the full open hand on the floor, r 2.4.
- **Cleaver:** Blade 24×24 (cutting edge, fuller, ruby), scale 1.15, slows from 14 to 5 toward range 5, ghosts every 0.025s, hit r 1.1.
- **Mint Step:** CoinDrop (Coin 20×20) falls, squashes, glints. **Quicksilver:** player ghosts.
- tools/transmute_preview.ps1 also writes gilded2.png (hand layers, blade, coin, gold dragon).
- Unchecked in game.

## v2.4.58: Gemini (twin agents), Gold Leaf Storm rework, standalone Electrum
- **Vanilla comparison:** the game's agents (ChaosSummon: ~28x32 hooded figures, many pose frames, a 1px soft glow, a floor shadow), Grasping Earth's hands (dark same-hue edges, no black), wind effects (multi-frame swirl rings). AirSpinnerBurst (`Assets/Sprites/Effects/Wind/AirSpinnerBurst.png`) is 8 frames of 128px: a spinning ring.
- **Gemini (X5.Gemini):** TransmuteArt.TwinStrip (24x33: pointed hood, halo ring, mask sun/moon, mantle points, tattered hem, glow alpha 110; frames idle ×2 + cast), TwinShot 9x9, a drawn shadow. Twins lerp to the player's sides, bob, face the target, alternate shots every 0.42s (homing orb, ghosts, S(9); silver = Water 0.3). Signature: every 4th volley Fused (3 electrum leaps, S(22), 2 stacks). In ExpansionWave5.Ids (Aurified, Alchemy). Unlock aurum.golds ≥ 100. cd 16.
- **Leaf Storm:** LeafTumble 16x14 ×4 frames, 12/16 leaves in two layers spinning, ghosts on half, the gilded spinner ring every 0.32s (flattened ×0.62, scaled to 2.3R), a small slash per cut, a scatter at the end.
- **Electrum:** stacks 2 (plain → silver) / 3 (silver → gold), gold = 32 + statue; fresh enemies first, then repeats at 60% damage (the arc returns from the player).
- Unchecked in game.

## v2.4.59: necromancy core (EXPANSION_PLAN.md phase 1)
- **Necro.cs:**
  - **Doom:** NecroDoom on enemies (stacks; Doomed at 3, or 2 with Grave Dust; a SkullMark over its head at the top of its sprite bounds; fades 5s after the last necro hit). Necro.OnHit runs from ExpansionDamagePatch for ExpansionWave6.Ids, plus "SummonSkeletonMinion" while Skeleton Legion lasts (LegionUntil).
  - **Fate:** Rise if the last hit was Raise Dead or Grave Hands (`risers`), else Burst.
  - **Death hook:** NecroDeathPatch (Enemy.EnemyDeadState.OnEnter postfix, `parent` via Traverse), once per death. It records a Corpse {Key = gameObject name cut at "(", Type, Pos, Time, Big}, up to 40 kept for 25s, then resolves Doom.
  - **Corpse Burst:** Necro.Burst = AlchemicalArcana.Hit with Fx.Explosion (the game's explosion, Chaos colours) + the SkullPuff flipbook + sparks + a small hit-stop. Its hit is the arcana's own, so it Dooms neighbours and chains.
  - **Revenants (the game's Mind Control recipe):** Enemy.Spawn(key or type, dropLoot false, disableCountDeath true) + BossEventEnemy, then 2 frames later e.SetAffiliation(false) (what MindControlCloudDotEffect.SetBuffStatus does: skillCategory "EnemyOnly", targetGroup enemies, currentGroup allies, ffa hurtbox names), onlyTargetPlayers = false, ResetCooldowns, ×1.2 speed.
    - **Look:** ghost tint, ghosts, wisps. It hops near enemies when far away.
    - **End:** at the timer or on death, a burst, then removed from allies and destroyed. Cap 5 alive.
  - **Skeletons:** Necro.Skeleton = SummonSkeletonMinionState's recipe ("Assets/Prefabs/Allies/SkeletonMinion.prefab", BasicMinion, SetSkillInfo "SummonSkeletonMinion").
- **NecroArt.cs (pure, tools/necro_preview.ps1):**
  - **Ramps:** Bone, Violet, Ecto, Steel, Bronze, Dirt, Wood.
  - **Sprites:** SkullMark 13 ×2, SkullPuff 22 ×6 (forms, screams, dissolves), Scythe 32 (pivot at the haft end), BoneDart 12×6, skeletal hands 36×50 ×9 (two layers like the Aurum Fist's), Bell 28×34, Wisp 9×12 ×3.
- **ExpansionWave6.cs:**
  - **Wiring:** 10 defs and states, X6.Cast from X5's default. Members go into AlchemyElement.IsMember (the Alchemy page). AlchemicalArcana.Hidden also needs Necro.Open for them; Gentle hits include them.
  - **Unlocks:** Scythe, Darts, Raise Dead and Bloom with the page; Wraith ≥ 20 doomkills; Leap ≥ 2 Necromancer wins; Hands ≥ 30 bursts; Legion ≥ 15 revenants; Toll ≥ 60 doomkills; Nigredo ≥ 10 doomkills and ≥ 25 golds.
  - **Blackened:** a temporary darkening.
- **NecroPorts.cs:**
  - **Kit:** the Necromancer's ports through AlchemyPort "N:..." (AlchemyPorts.Cast and CastAnim route them): Darts (visible, 9.5 u/s), Hands (circle warning 0.75s, a hand, slow), Raise (Enemy.Spawn("SkeletonMage") ×2, up to 4, Unraise at the end), Toll (the signature: rings of r 2.6 + 1.4k with warnings).
  - **The rival:** RivalMarker.Necro; NecromancerRival (names, lines, Setup = RobeArt.Necromancer + NecroAura, Prize).
  - **The portal:** RivalMode.Necromancer (rolled after the Alchemist, config RivalWizards.NecromancerChance 0.08, AlchemyElement.Open, Medium+). RunNecromancer counts necromancer.wins (the first opens necromancy).
  - **Test key:** Alt+N.
- **Relics:** AlchemicalGraveDust, AlchemicalBlackCandle, AlchemicalBoneCharm (AlchemyRelicDef.Necro, hidden until Necro.Open). Relic patches need the "Alchemical" prefix.
- **Icons:** 10 more, plus Bone, Violet, Ecto and Bronze icon ramps.
- **Offline tools:** texdump.py also writes the raw .bin, which tools/robe_preview.ps1 reads (the Necromancer is now in its rows).
- Unchecked in game.

## v2.4.60: necromancy polish (own page, robe, rotting, Revenants by default)
- **Doom resolves as Rise by default** (Necro.OnHit: `bursters` = Corpse Bloom, Death's Toll, Nigredo set Burst; the last hit decides). It bursts instead at the Revenant cap (6).
- **NecroElement** (Necro.cs): a LegendAPI element "Necromancy", registered after Alchemy's in AlchemicalArcana.TryRegister. Necro arcana keep d.Alchemy (gating), but FileUnder and their registered element put them on the Necromancy page once Necro.Open. AlchemyElement.Sync adds it to Arcanos' list too.
- **AlchemyPage generalised:**
  - **Extras():** Alchemy, then Necromancy, each once open.
  - **Layout:** rows spaced within the vanilla span (saved per eleTrans); tabs k+1 steps past the last vanilla tab. Selection cycles 6 + extras, and minis come per extra.
  - **Icons:** AlchemyBook (Arcanos path) answers both: Is / Nombre / Tonos / Icon(use, necro). Glyph(..., necro) draws a skull. Icon overrides are NecroElement_*.png.
- **NecroRobe:** a LegendAPI outfit "AlchemicalNecromancer", unlocked at Necro.Open, worn through PrimordialRobeWearer (RobeArt.Necromancer, violet aura). Revenants ×1.4 duration; any kill rises 15% of the time.
- **NecroInfusion (rotting):**
  - **At Tomix:** in the Infusion.cs flows, a necro sacrifice rots before the Alchemy gild check.
  - **Effects:** NecroRotIconPatch (GetSkillIcon, Twin "Rot"), NecroRotAttackPatch (SetAttackInfo "Player", PreviewRecolor "Rot"); its hits Doom via Necro.OnHit. Cleared with Infusion.Clear.
  - **Ramps:** "Necro" and "Rot" in ElementRamps.
- **Lazy sprites:** TransmuteArt.Make and NecroArt.Make take Func<Color32[]> (the strips were built on every call: Grave Leap's lag).
- **Art:** Scythe 40 (spine haft, horned skull, a bone blade with a steel edge); Bell 44×48 (dark iron, gold bands, a skull face, a toothed rim, shoulder skulls, a skull clapper; it hangs at +4.6); GravePortal 30×38 ×6; Helm 30×24.
- **Grave Hands:** Hold.Scale (1.05 giant), Sprout (small hands cycling round a spot), Grip squeezes each tick (flex frame, stronger shake, a camera nudge).
- **Legion's signature (Horde):** 3 portals, 12 RaiseKey weak Revenants (HP override 30, ×1.5 speed, outside the cap, up to 14).
- **Raise Dead's signature:** RaiseGiant ("SuperKnight", GiantCyclops.Pending set so it isn't swapped; TryMakeElemental skips a Revenant). Revenant.Giant hides the mini-boss bar and wears the Helm and a wisp flame (LateUpdate at its sprite bounds).
- **Souls:** while Corpse Bloom or Raise Dead is equipped, each Corpse gets a SoulWisp (20s). Necro.Take(c) uses a corpse up.
- Unchecked in game.

## v2.4.61: Revenants hurt, a bigger scythe, a calmer Grave Leap
- **Revenant:** after SetAffiliation, the escapeRadius / alertRadius / maxAlertDistance fields are set to 30 and forceChaseState to true (the hunting radii were the player's). Claw(): every 1s (0.85s for the giant), the nearest enemy within 1.8 (2.8 for the giant) takes AlchemicalArcana.Hit as "AlchemicalXRaiseDead" (player-owned, so it Dooms): 9 / elite 14 / weak 5 / giant 24, with a green slash. Unverified whether the enemies' own attacks deal damage once switched.
- **Scythe:** sweep scale 1.3 / reap 1.5 / sig 1.6; hit r 1.5 / 1.9 / 2.9.
- **Grave Leap:** no RockFormEffect, no crater at the start; MakeHand cracks the floor only at scale ≥ 1 (Grave Hands).
- **The user's test profile:** alchemist.wins=1 and necromancer.wins=1 were written into its progress file (backup .bak beside it), so both pages and the robe are open from startup. Test mode doesn't save, so they stay.

## v2.4.62: Revenants side with you, ghost skins, a new Nigredo
- **Why they killed each other:** StatManager.LoadData builds the enemy categories from the enemy file. Every list that hits AllyHurtBox or EnemyHurtBox also gets FFAHurtBox; "EnemyOnly" (Mind Control's category) swaps AllyHurtBox for EnemyHurtBox but keeps FFA. SetAffiliation(false) gives the ally FFA hurtbox names, so allies hit each other. Infos set before the switch keep the "Enemy" list (AllyHurtBox: you); the Super Knight's lunge box is set up in its state's constructor.
- **RevenantCollisionPatch** (Attack.CheckCollision prefix, Priority.First, only while Necro.Risen has any):
  - **A Revenant attacking:** never another Revenant or a non-Enemy (you, your summons). On a real enemy, EnemyHurtBox / EnemyFloorContact are added to a stale target list.
  - **A Revenant being hit:** never by your side (a Player, a non-Enemy entity, or a "Player*" category).
  - **Logs (once each):** `NECRO revenant blow: ...` and `NECRO revenant claw: ...`.
- **Summons:** Revenant.Start removes availableEnemySkillsDict keys containing "Summon" (the Super Knight's Knights came back hostile).
- **GhostSkin (NecroGhost.cs):** works on any palette-indexed sheet.
  - **Slots:** palette width / 2 (2 px per slot, like the wizard sheet). The sheet is scanned for unused slots, up to 5, which get eye / rim / wisp / bone / bone-dark colours.
  - **Palette:** every colour is mapped by luminance onto an 8-step spectral teal ramp. It's cached per original palette and enforced in LateUpdate (the original is put back OnDestroy).
  - **Frames:** repainted in slot space, changing only the red channel:
    - burning eyes: interior dark pixels in the top fifth (the row with the most when more than 8);
    - a glowing rim: outer-edge dark pixels above the fade;
    - a fade: the bottom 34% dissolves with Bayer dither plus a column wave, into wisp-slot pixels;
    - on the giant, 8 pad rows of bone horns.

    Cached per sprite + giant.
  - **Tint:** Revenant.Tint gives skinned parts a near-white tint (SkinnedGhost) and others the old green.
  - **The giant:** no floating helm any more. It gets an outline colour, and its flame alpha is 0.45.
- **Nigredo** (ExpansionWave6) runs in four beats:
  1. A vignette (NecroArt.Vignette, a 256px smooth overlay with hole radius 0.1, at sortingOrder 32000) and two circles. The black sun (Suns, 64px ×6) grows over 0.9s while Tendrils (18×44 ×6) rise round the edge and Drain pulls wisps in.
  2. The collapse (0.14s, vignette 0.95), then HitStop 0.12.
  3. Detonation: a hit (16 / 22), 3 DarkRings (64×32 ×5), a big skull puff, 7 ChaosGeisers, a nova, bursts, Stagger, Blackened, Doom and gold rot.
  4. Blight: a BlightPools (48×24 ×3) floor pool at sortingOrder -32000 for 3.2s / 5s, Dooming 1 stack every 0.6s.
- Unchecked in game.

## v2.4.63: Revenant damage made visible, the full ghost look, NECROMANCY.md
- **The 2.4.62 log** showed Revenant blows and claws landing, but only on TrainingDummies, which reset their health. EnemyOnly infos have showDamageNumber off.
  - RevenantCollisionPatch now sets showDamageNumber / showDamageEffect on a Revenant's hits on enemies.
  - `Necro.Verify` logs the target's health before and 0.35s after the first 3 blows and the first 3 claws (`NECRO revenant blow|claw ...: its health A -> B`).
- **GhostSkin:** every sheet reported 0 free slots (Ghoul 9, Knight 49, Rogue 44, Lancer 57, Archer 44), so eyes, rim, wisps and horns were skipped.
  - Parts without a free slot now borrow the existing used slot whose mapped luminance is closest: eyes the brightest; rim 0.66; wisp 0.42; bone 0.86; dark bone 0.4.
  - SheetInfo.FreeCount: only truly free slots get custom palette colours.
- **Nigredo's description** cut to three short sentences, and its signature line to a few words.
- **NECROMANCY.md:** the theme bible and building guide. It covers the pillars (Doom / Rise / Burst / Rot), colours and motifs, a code map, a new-arcana checklist, art rules, the traps (FFA, stale infos, summons, numbers, dummies), Ossuary hooks (hostile GhostSkin, N: ports), and alchemy vs necromancy. Read it before any necromancy work.

## v2.4.64: the hang catcher
- **The user's report:** a whole-game hang on opening the Hub's loadout book (SpellBookUI main page). LogOutput.log ended at the Hub arrival with no error, no Unity crash file and no Windows hang event.
- **Checked by reading, no loop found:**
  - AlchemyPage, AlchemyBook, AlchemyElement.Refile / Sync;
  - Arcanos' LibroElementos (all its backward branches are bounded);
  - the icon Bresenhams.
- **HangWatch (HangWatch.cs, TestMode only, started in PatchWhenGameReady):**
  - **Heartbeat:** Plugin.Update calls HangWatch.Beat().
  - **Watched methods:** every declared method of SB* / SpellBook* / IconManager / NewSpellHandler, Arcanos' LibroElementos / ElementosNuevos, and AlchemyBook / AlchemyPage / AlchemyElement / NecroElement / AlchemyIconArt / TomiInfusion. Updates, getters, setters and lambdas are skipped. Each gets a prefix / postfix noting start and finish in a 64-entry ring.
  - **The report:** a background thread writes BepInEx/osi.wol.hybridbosses.hang.txt after 5s without a beat. It lists the methods still running and the last 64 starts and finishes.
- **AlchemyArt's float Line** returns when steps < 0 or > 4096 (RoundToInt(NaN) = int.MinValue would spin for billions of steps).

## v2.4.65: the stuck spellbook
- **The cause** (found with WriteUnityLog = true in the user's BepInEx.cfg; the original is BepInEx.cfg.bak): `KeyNotFoundException` in `SBPlayerPageUI.Load`, from `SpellBookUI.SetFocus` ← `Activate` ← `PlayerRoomUI.OpenSpellBook` ← `SpellBookNpc.Exiting`.
  - `SpellBookUI.SetEquipSlots` fills `sbRef.playerSkillSlots` (SkillEquipType → slot) and `plTypeSkillDict` from assignedSkills[0..3]: isBasic → Basic, isDash → Dash, isSignature → Signature, else Standard.
  - Load reads all four types, so a type with no slot (two basic-flagged arcana, a non-signature arcana in the signature slot) threw on every open. The book stayed up and the game kept running.
  - It wasn't a full hang: the 2.4.64 HangWatch wrote nothing, correctly.
- **BookSlotGuard** (SBPlayerPageUI.Load prefix) fills a missing type with its own index, or the first unused slot. It logs once: `BOOK slots filled in (...); your first slots: [i id flags]`, which will show which arcana broke the sort.
- **BookSlotTypeGuard** (SetEquipSlots postfix) does the same for playerSkillSlots and plTypeSkillDict.
- **Root cause not confirmed:** which loadout produced the gap. Suspect a basic-flagged mod arcana (XBasicState) in the standard slot. Read the BOOK line in the next log.

## v2.4.66: the stuck spellbook, second pass
- **The 2.4.65 log:** a NullReferenceException in SBPlayerPageUI.Load, with no BOOK line. BookSlotTypeGuard had silently pointed the missing type at a slot that was EMPTY, and Load then read `assignedSkills[slot].skillID`. So the real problem is empty entries among assignedSkills[0..3] (the KeyNotFound was the same thing: SetEquipSlots skips null slots).
- **BookSlotGuard (Load prefix):** when any type has no slot, its slot is empty, or the player's inputDevice is null, Load is done here instead. Icons go in for the filled slots only, prompts only if there's an input device, and the original is skipped. It logs once: `BOOK your loadout has a gap ...` with the player, input, every slot (EMPTY / id / flags) and the type map.
- **BookSlotTypeGuard:** a missing type now only takes a FILLED slot no other type uses, and logs `BOOK no <type> arcana ...` once.
- **Suspected source (unconfirmed):** Tomix in a run sacrifices an equipped arcana with `Player.RemoveSkill` (Infusion.cs), which leaves an empty equipped slot. The game never expects one, and the Hub book can't show it. If the BOOK line shows EMPTY slots, fix it at the source: refill the slot from stock, or keep the sacrificed arcana's slot filled.

## v2.4.67: the element page scrolls
- **The 2.4.66 log** showed the cause of the stuck book: `BOOK no Signature arcana ...`. The user's slots were [0 XGraveHands] [1 XQuicksilver dash] [2 WindSlashBasic basic] [3 EMPTY] [4 EMPTY] [5 XReaperScythe basic signature].
  - SetEquipSlots walks all six slots (the later Basic overwrote the earlier). The book let a basic mod arcana into the signature slot, and Grave Hands into slot 0.
  - The guards cover it. Root cause (the book's slot filtering for LegendAPI / mod arcana) not fixed.
- **BookScroll** (SBElementPageUI.SetElementEntries postfix; Arcanos' AntesDeElegir and vanilla both call it after a selection):
  - **Rows:** the direct children of eleTrans that hold an eleTextDict text. Each one's first-seen localPosition is its "home", and they're ordered by home y.
  - **Scrolling:** with more than 9 rows, a per-page `top` keeps the selected row within 9. Row i takes the home of slot i - top, and rows outside are SetActive(false).
  - **Arrows:** "^" / "v" are copies of an ElementCounter text, half a step past the first and last slot shown.

## v2.4.68: no basics or dashes in the signature slot
- **The rule:** SpellBookUI.LoadInfoSkills(Signature) lists every unlocked arcana with hasSignatureVariant && signatureUnlocked, without checking isBasic / isDash. LoadEleSkillDict fills eleOverdriveDict (each element's signature list) the same way. The game's basics and dashes have no signature variant; AlchemicalState sets hasSignatureVariant = true for all of the mod's, including XBasicState / XDashState.
- **SignatureSlotFilter (AlchemyBook.cs):** basics and dashes are dropped from:
  - eleOverdriveDict (a LoadEleSkillDict postfix at Priority.Last, and a LoadSpellPage prefix, since LegendAPI refills it);
  - infoSkillList and the infoEleSkillTupleList Seconds (a LoadInfoSkills postfix, Signature only).

  Any basic or dash with isSignature set has it cleared (old loadouts). hasSignatureVariant itself is unchanged, so the info page still shows their signature line.
- The book guards (BookSlotGuard / BookSlotTypeGuard) stay as the safety net.

## v2.4.69: the direction is stage swaps; the Haunted stage (v1)
- **The user's decision:** any regular stage can be swapped for a themed version of itself. The three official swaps are Chaos, Haunted (necromancy) and Athanor (alchemy), each with derived enemies, giants, a rival and a shifted Council (element-specific custom sprites per member per swap). Radiant / Prism leave the stage roll (Arcanos compatibility only; possibly a mod-owned Radiance later). Infused / Pure stay. EXPANSION_PLAN.md section 0 has the whole model and the order of work; NECROMANCY.md section 5 the Haunted hooks.
- **StageVariant.Necro** (appended to the enum):
  - **Variant info:** `NecroStage.Info` with Prefix "Chaos" (rivals and catalog stay safe), StageTitle "Haunted", the "Necro" ramp tiles (RampKey, so decorations are twinned too), green LightTint and a dark green board square.
  - **Roll:** `Variants.Split` weighs `StageVariants.NecroShare` (0.35) first, with or without Arcanos.
  - **Wiring:** `CastPool(Necro)` → NecroPorts.Kit; `ElementRamps.ForVariant` → "Necro"; ElementColorName / ElementColor "Haunted".
  - **Council:** `ChaosRun.TierVariant` skips Necro (no shifted Council yet).
  - **Rival:** RivalEvent forces RivalMode.Necromancer on the stage (not for archon, forced mode, echo or grudge portals).
  - **Test keys:** Shift+F11 cycles Chaos → Necro → Radiant...; Alt+G = `ChaosStages.ForceHere(Necro)`.
- **GhostSkin styles (NecroGhost.cs):** `SkinStyle` (Ramp, or Metal / Skin / cloth by HSV class: sat < 0.2 metal; hue < 0.12 or > 0.95, sat < 0.62, v > 0.42 skin; the rest cloth). Each style also sets the part colours, Fade / Rim / Ragged and Alpha.
  - **Caches:** palettes per palette + style; frames per sprite + style id + giant.
  - **OwnTint:** stage enemies set their own alpha.
  - **Ragged:** 0–3 bottom rows torn per column.
  - **The styles:** Ghost (Revenants, unchanged), Wraith, Shade, GraveKnight, BoneMage, Gravecaller, Plague.
- **NecroStage.cs:**
  - **Arming:** `Arm` (ChaosArmed, VariantMark, a style by class, one N: port at cooldown ×1.6), called from ChaosEnemies.Arm / ArmRegular. The late-spawn patch runs for every enemy kind on the stage.
  - **Giants:** `ArmGiant` (Wraith + Giant horns, Toll and Hands, GiantIntro "Haunted"), from ChaosGiants.Apply.
  - **Hostile ghosts:** `OnDeath` (from NecroDeathPatch before Necro.OnDeath): 22%, at most 4 at once, not when Doomed. A 1.1s circle telegraph, then `NecroStageGhost`: 40% health, no loot, BossEventEnemy, Wraith style, gone after 12s.
- **Unchecked in game:** how each style looks on the real sheets; Coffin / Cyclops (engine-look) sheets under the skin.

## v2.4.70: Quicksilver rebuilt; the Ossuary goes custom-art; the art dump
- **Quicksilver Lance:**
  - **Why it didn't cross chasms:** the dash moved the transform while the player's `preventFallCollider` (the circle that keeps you out of pits; vanilla dashes switch it off in BaseDashState.OnEnter) stayed on. `Fall.Update` also checks pits unless `Entity.airborneStat` is set.
  - **Now:** `p.airborneStat.Modify(BoolVarStatMod "HB_QuicksilverAir", true)` and `TogglePreventFallCollider(false)` during the streak, then both undone in a finally. TogglePreventFallCollider(true) only re-arms when not over a pit, so landing over one falls, as vanilla does.
  - **Path:** OverPits linecasts with layerAllWallAndObst minus any layer named *Pit* / *Fall*.
  - **Look:** the body goes alpha 0. A TransmuteArt `MercuryLances` (32x16 ×4, chrome ramp, horizon band, bulb and spear tip, a rippling tail shedding beads) is rotated to the direction, with ghost after-images every 0.02s and a silver slash on each enemy pierced. `MercurySplashes` (28x16 ×5) plays at both ends. Range 6.8 / 9.
- **The Ossuary:** the user wants real custom sprites, not recolours, so the 2.4.69 Haunted stage became the Ossuary, a placeholder for custom art.
  - `NecroStage.Rolls` = false (Split ignores it); Alt+G still forces it. The title is "Ossuary", and GiantIntro / ElementColor key "Ossuary".
  - The art plan is in EXPANSION_PLAN.md section 4: the dump, then the crypt tileset per tile class, props, enemies drawn by us frame-mapped onto host animations (Grave Knight pilot on the Knight), the Bone Colossus, the Banshee / Bone Hound, and the Bone Wyrm Magus. Then Rolls turns on.
- **ArtDump (Alt+D, ArtDump.cs):** writes to BepInEx/hb_dump/<scene>/:
  - every loaded TileSet (static TileSet.tileSets): the atlas PNG, plus a txt listing every int / int[] tile field with each id's atlas cell. The cell comes from GetUVFromTilePosition(Vector2(id % width, id / width)), as top-left pixels.
  - every enemy part's sheet: the index PNG, the palette PNG, a colour decode with its _PaletteIndex row, and its frames from Resources.FindObjectsOfTypeAll<Sprite> filtered by texture (rect, pivot, ppu).

## v2.4.71: the Ossuary's crypt tileset; one Ossuary per run
- **The dumps (Alt+D, all five stages):** every stage tileset is a 512x512 atlas of 16px cells, 32 columns, with the same class layout. Earth example: wall rows overlay (y0), top (16), mid (32), lower (48); floors 64–112; platforms 208–256; platform walls 272–304; pits 304. Props fill the right half.
- **OssuaryArt.cs (`#region pure`, previewed by tools/ossuary_preview.ps1 -Atlas / -Classes on a dump: the repainted atlas plus a mock room):**
  - **Painting:** `Paint(Role, id, orig ARGB paper-coords)` per role, with the original alpha kept. The fade roles (PlatTopWall, PlatMidWall, Pit) multiply by the original's luminance over its max, keeping the game's fade to black. PlatTop gets a crumbled rim beside transparent pixels.
  - **The roles:** Floor / FloorVar (inlay, 1 in 4 floor ids) / FloorTop, Left, Right, Corner (shadow), Cap / CapSide, WallTop (niche and skull), WallMid (ossuary rows: femur, two bones, skull and bone, two skulls, a sunk bone), WallLow (ashlar, moulding, candle or wax), PlatTop, PlatTopWall (stone course over strata), PlatMidWall / Pit (strata).
  - **Ramps:** Stone (walls), Flag (floors, warmer), Dirt, Bone, Violet, Ecto, wax.
  - **Class to role:** `Classes` (first match wins; Skip for black, transparent, overlay).
- **Runtime:** in ChaosStages.RecolorTexture with v.Name "Necro", `OssuaryArt.CellsFor(src)` finds the TileSet whose material uses the texture and maps ids to cells (x = id % width × tileWidth, from the top). It paints a copy of the original, runs the ramp loop on the whole atlas, then copies the painted cells back, logging `OSSUARY tiles: N cells`.
- **One per run:** `ChaosRun.IsOssuary(tier, stage)` (seed hash < OssuaryChance; tier h2 % 3, stage (h2 / 3) % RegularStages) is checked first in VariantOf. Split's Necro share is 0, and NecroShare is "No longer used". The title patch gives "The Ossuary" for Necro. `NecroStage.Rolls` stays false until its enemies, giant and boss are drawn (Alt+G to test).

## v2.4.72: the Grave Knight (the first enemy drawn by us)
- **Knight sheet** ("Knight", 512x512, 48x48 frames with some 64 / 80 tall, ~30 frames; palette 98x18 = 49 slots, 9 rows). Slots by part (from a lit-group render of the dump):
  - 1 outline / visor black; 2–5 horns; 6–8 visor rim; 9 unused (now rust); 10 hilt; 11–12 blade;
  - 13–16 dark armour (16 freed for eye glow); 17–19 plate; 20–25 pauldrons; 26–28 dark lines; 29–32 belt;
  - 33–34 trim; 35–37 tabard; 38–43 greaves; 44–47 hands; 48 background (palette alpha 0).
- **GraveKnightArt (`#region pure`):** `Colours()` gives 49 slot colours. `Edit(slots, w, h, seed)` works in paper coords, with -1 for clear (the background slot counts as clear):
  - **Skull:** outline pixels inside the visor rim's box, not on the edge, become bone, with green sockets, a nose and teeth.
  - **Rust:** 3x3 block patches on the plate and greaves.
  - **Bone:** cracks in the pauldrons.
  - **Tabard:** holes, and its lowest rows torn per column (0–3).
  - **Blade:** edge notches.
- **DrawnSkin:** a palette per original palette texture (all rows set to the design's colours, palette alpha kept). Frames are redrawn the first time shown (R = slot value, clear = slot 48), cached per sprite, and swapped in LateUpdate.
- **Wiring:** NecroStage.Arm gives a DrawnSkin to any enemy using the "Knight" sheet (elemental Knights included); the others keep the GhostSkin placeholder.
- **Preview:** tools/graveknight_preview.ps1 -Dump <hb_dump/Fire> draws every frame, original over new.

## v2.4.73: the Bone Mage
- **Mage sheet** ("Mage"; frames named SkeletonMage*, MageCast / Summon / PBAoE / Raise / Drop / Forehand / Backhand, SkelMageDead0-7; palette 88 = 44 slots). Slots (centroids in the idle frame):
  - hood 23, 24, 30, 31, 36, 39, 40, rim 37; face void 35, eyes 29;
  - shoulder spikes 22, 32, 38, 41, 42, 25; collar 9;
  - front panel 10, 13, 17, 14, 12; chest shadow 33; belt 19, 34, buckle 28;
  - skirt 8, hem 16, sleeves 26, 27; boots 0–6;
  - magic swirls 7 (palette alpha 33, kept); unused 11, 15, 18, 20, 21 (freed: glow, rune, crown tip); background 43.
- **BoneMageArt:**
  - **Skull:** in the face void round the eyes, inset one pixel: brow, cheeks and teeth, with dark sockets beside the eyes and a nose.
  - **Crown:** a band at hood top + 3 with three spikes (2 / 4 / 2), only when the figure stands 26+ px tall (not on the death slump).
  - **Robe:** moth holes, runes every 4 rows down the panel's middle, and the hem torn 0–2 rows per column.
- **DrawnSkin** gained a `Background` field and `WearBoneMage`. NecroStage.Arm gives it to enemies using the "Mage" sheet.
- **tools/drawn_preview.ps1** (replaces graveknight_preview.ps1): `-Art <X>Art.cs -Sheet <dump sheet prefix> -Dump <folder>`.

## v2.4.74: the Wraith Archer
- **Archer sheet** ("Archer", one sheet for the body frames and the separate pull-arm / bow / release sprites; palette 88 = 44 slots). Slots:
  - hood 23, 24, 30, 31, 36, 39, 40, rim 37; void 35, eyes 29;
  - mantle 22, 25, 14, 10; tunic 26; faint highlights 7 (palette alpha 33); belt 27, 33, 38, 28, 34, buckle 32;
  - trousers 8, 12; legs 0–6; bow wood 17, grip 19, tips / string 9, 13;
  - unused 11, 15, 16, 18, 20, 21, 41, 42 (now wisp 41, rim 42); background 43.
- **WraithArcherArt:**
  - **Everything:** colours plus `Alphas()` (the palette's alpha per slot: hood 235, shroud 220, legs 170, wisp 135).
  - **Body frames only** (w ≥ 40, ≥ 24 tall; the small arm / bow sprites take the colours only): a rim on the hood / shroud outer edges in the top half; the shroud torn 0–2 rows per column; below 58% of the height, a dissolve into wisps (Bayer + column wave).
- **DrawnSkin:** an `Alphas` field (the palette alpha per slot) and `WearWraithArcher`. NecroStage.Arm handles the "Archer" sheet. drawn_preview.ps1 blends the palette alpha and calls Alphas() when a design has it.

## v2.4.75: the Shade, the Gravecaller, the Plague Ghoul
- **OssuaryCastArt.cs holds three pure designs** (preview with `drawn_preview.ps1 -Art OssuaryCastArt.cs -Part 0|1|2`; the regex picks "#region pure", so never write that phrase in a comment):
  - **Shade on "Rogue"** (44 slots):
    - slots: cloak 10, 14, 23, 24, 30, 31, 36, 37, 39, 40; void 35, eyes 29; chest 26; straps 38, 32, 41, gem 22; daggers 27, blade 33, handle 42; legs 0–6, 8, 12, 16; slashes 7; free 9 (smoke), 11 (rim), 13, 15, 17–21, 25; background 43.
    - edits: slit eyes, a rim-light where the left or upper neighbour is empty, smoke puffs off the side edges, the lower third dissolving to smoke. Alphas: cloak 235, legs 160.
  - **Gravecaller on "Summoner"** (256 sheet, 43 slots):
    - slots: mitre 5–12, gem 13–15; void 1, eyes 0; collar 16, 17, 2, 21; robe 22, 24, 3, 4; sleeves 18, 19; clasp 25–27; skirt 28, 29; belt 30, 31; hand 32, 33; pages 34–36, 41; cover 38–40; free 20 (glyph), 23, 37; background 42.
    - edits: glyphs on the pages; the skirt hem torn, with dirt above it.
  - **Plague Ghoul on "Ghoul"** (9 slots):
    - slots: flesh 0, 1, 2, light 6; white rim overlays 3–5 (palette alpha 56 / 90 / 109); eyes 7; background 8.
    - edits: a ribcage centred under the head (6 rows, 3 ribs, a breastbone), pustules, ooze drips below.
- **Wiring:** DrawnSkin.Wear* for Shade / Gravecaller / PlagueGhoul; NecroStage.Arm picks them by sheet. Lancer, Coffin and GhoulLarge keep GhostSkin.
- **The user's plan:** once the Ossuary's boss is done, the Ossuary sometimes fully replaces the Earth stage (EXPANSION_PLAN section 4, step 8).

## v2.4.76: the Bone Colossus
- **The sheet:** no "superknight" sprite exists in the bundle (only supergolem). The Super Knight uses the "Knight" sheet scaled up (the 2.4.63 log's ghost sheet line covered it).
- **BoneColossusArt (pure, same 49 Knight slots):**
  - **Colours:** horns bone, cleaver bone, pauldrons bone, belt vertebrae, shroud violet, legs and hands bone, runes on 9, soul-fire on 16.
  - **Edits:**
    - the skull face, as on the Grave Knight;
    - horn tips grown two pixels;
    - a ribcage replacing plate pixels within ±4 of the belt's centre x, between the visor rim's bottom + 2 and the belt top (breastbone, alternating ribs, a 2x2 soul-fire);
    - skull pauldrons: flood-filled pauldron components of 14+ px get sockets (glow or dark) and a jaw;
    - green cracks on bone limbs; holes and a 0–5 row tear in the shroud;
    - runes on inner blade pixels.
- **Wiring:** NecroStage.ArmGiant now gives DrawnSkin designs by sheet (Knight → BoneColossus, Mage / Archer / Rogue / Summoner → their designs), else the GhostSkin Wraith giant. DrawnSkin gained `Outline` (a Color? set on the mini-boss outline each frame); the Colossus's is green.

## v2.4.77: the Bone Wyrm Magus
- **Sprite:** NecroArt.Wyrm (pure, 96x96, 11 frames, facing right, bottom row first), previewed in necro_preview.ps1. Frames: 0–3 hover (wing 14 / 2 / -16 / 2), 4–5 cast (staff up, jaw open, fire), 6 hurt, 7–10 death (fall 0.25–1, wings fold, a bone heap).
  - **Drawn in parts:** WingL (bone arm, four fingers, a membrane sagging between them, torn); a robe with soft folds, bone trim and wisps; ribs, a vertebrae belt, neck and skull pauldrons; the dragon skull (cranium, wedge snout, hinged jaw, teeth, brow and eye, swept horns, crest); the staff with a claw head and orb.
  - **Finish:** a dark outline, then green glows.
  - WyrmSprites() pivot (0.47, 0.02).
- **TransmuteArt:** BoneDragonHeadSprite / BoneDragonSegmentSprite (the dragon pieces on a bone ramp).
- **BoneWyrm.cs:**
  - **BoneWyrmFight.Run** (a CouncilSpecial.BoneWyrm, picked when `TierHasOssuary(tier)`; Alt+W forces it): host = Rivals.Spawn(at, "Earth", Hard) with mk.Necro (the N: kit) and NoChest, HP override 2600 + 500 × tier. Then BoneWyrmBody, Rivals.Intro, BoneWyrmKit and lines. On the win: Unraise, NecroPorts.Unraise, "wyrm.wins", NecromancerRival.Prize and a card.
  - **BoneWyrmBody:** hides the host's SpriteRenderers every LateUpdate and draws its own, with a lift (0.5; 1.1 in phase 2) plus a bob, and a ground shadow. The frame comes from the host's FSM state (Dead → death frames, Hurt or flash → 6, Arcana* / Cast / Attack or CastFor → 4–5, else hover). It faces the player and flashes red on a health drop.
  - **BoneWyrmKit** (cadence ×0.66 in phase 2, which starts at 50% with a nova and a card):
    - Breath every 6s: 5 warned spots toward the player, ChaosGeiser tinted green, AlchemyPorts.Hit 22 Fire.
    - Dragons every 9s (1, or 2 in phase 2): a bone head plus 7 segments weaving along the line, a hit of 18 on touch, shattering on walls.
    - Legion every 13s: 2 or 3 portals spawning a Knight (Grave Knight DrawnSkin) or a SkeletonMage (Bone Mage), BossEventEnemy, four alive at most.
- **Unchecked in game:** the host's state names for the cast frames, the sprite's scale (0.85) against the room, and the dragons' sorting.

## v2.4.78: the Wyrm's redesign; the Council's sheets in the dump
- **The user's feedback on 2.4.77's Wyrm:** not what they had in mind. "Think about how Freiya looks but instead it's an anthro bone dragon lich": Freiya's upright, elegant Council silhouette with a dragon skull, bone, a lich's robe and folded bone wings.
- **The plan:** derive from the IceBoss sheet part by part (the DrawnSkin method), and host the fight on an IceBoss spawned from its prefab (as Ouroboros.Spawn does) with her attacks tinted necro, plus the Wyrm's own spells.
- **ArtDump.Bosses:** Alt+D now also loads each CouncilSpecials.Members prefab (ChaosBundle.Get) and dumps every SpriteRenderer's sheet (shared material's palette and index) into hb_dump/Bosses. The enemy and boss dumps share DumpPart(dir, kind, sr, doneTex, live).

## v2.4.79: the Bone Wyrm Magus on Freiya's frames
- **WyrmLichArt.cs (pure, `#region pure`):** `Repaint(Color32[] src, w, h, seed)` classifies each IceBoss pixel by HSV:
  - Line, Ice (the crown, or Drip low in the frame), Coat (teal), Skirt (dark), Gem (bright gold), Gold, Sleeve (grey), Hand, Skin.
  - It redraws them as: a bone crest (faceted, dark horn edges), a violet robe, a dark gown, tarnished gold, an ecto gem, ribbed bone sleeves, bone hands, a bone skull with green sockets and fangs, and ecto drips.
  - On body frames (height ≥ 30) it tears the gown's hem into wisps and draws folded bone wings behind the shoulders (from the coat's bounding box), only on transparent pixels.
- **TrueSkin (in WyrmLichArt.cs):** the full-colour counterpart of DrawnSkin.
  - In LateUpdate it checks every child SpriteRenderer whose sprite's texture is named `SheetName` ("IceBoss").
  - Each frame is built once and cached per sprite instance: RobeArt.Sheet, then the frame in paper rows, then Repaint, then Sprite.Create with the same pivot and ppu.
- **BoneWyrmFight.Run:**
  - The host is `ChaosBundle.Get(CouncilSpecials.PrefabPath("IceBoss"))`, instantiated as Ouroboros.Spawn does, with BossEventEnemy, TrueSkin and `VariantMark.Set(boss, StageVariant.Necro)` (her attacks take the Necro tint through Variants.AttackVariant).
  - After two frames: an HP override (2600 + 500 × tier), the health bar renamed with `SetName(Title)`, then ExitIntro, plus a nudge out of any Intro state after 5s.
  - Her own death never runs (a Council member's death touches the room). At ≤ 4% health she's made invulnerable and disabled, the bar is destroyed, she leaves GameController.enemies, collapses in bone motes and is destroyed; then the prize and done(true).
- **BoneWyrmKit:** unchanged spells, breath every 9s (×0.66 in phase 2), mouth at +1.5 up. BoneWyrmBody and the rival host are removed.
- Not yet verified in game: whether every IceBoss renderer uses the "IceBoss" texture (other sheets stay as they are), and how her attack tint reads.

## v2.4.80: the Wyrm distinct from Freiya; necromancy only; no laugh
- **The user's notes on 2.4.79:** keep the clothing, but turn the ice crown into actual horns of a different shape. It must cast no ice attacks, only necromancy, and must not laugh like her.
- **WyrmLichArt.Repaint, horns:**
  - Ice pixels, plus outline pixels inside the crown box above the face, are cleared.
  - The face is the Skin pixels in rows iy1-2..iy1+8 within the crown's x range (so hands don't count). Without a face (back views), the cleared crown below hy-2 is filled as the back of the skull.
  - Then it draws a bone brow dome, a short central spine, and two quadratic-Bézier horns per side (base to knee hw + 0.75·span to tip, span 9–13). They're ridged every 1/7, lit on the outer side, with darker tips, and outlined.
  - The wings are slimmer (spars 0.75 / 0.55 / 0.5, darker bone, top joint 6 up).
- **TrueSkin.Swap:** a sprite-name prefix maps to another frame of the same texture (`IceBossLaugh` → `IceBossIdle`), found through Resources.FindObjectsOfTypeAll and cached.
- **BoneWyrmKit is its brain:**
  - `Current` is set in Awake; the kit is added (disabled) right after TrueSkin and enabled after the intro card.
  - It casts every 2.2s (1.5s in phase 2) in an 8-step rotation: Darts, Hands, Breath, Dragon(s), Darts, Legion, Hands, Toll. It uses NecroPorts.Cast with the NecroPorts.Kit(4) defs on the boss.
  - Every third turn it takes a GraveStep instead, if the player is under 3.5 or over 10 away: a fade-out in motes, then a blink to about 6 from the player (X.Walled + GetAvailableNearbyLocation).
  - Poses come from her animator if it has the state (Point<Face>, TwoHandCast<Face>, RainbowCast<Face>, Summon, MultiCast, CrossArmCast, Cast), then "Idle". Casting pauses during Hurt / Dead / Frozen / Intro.
- **Patches:**
  - `BoneWyrmNoIcePatch` (Boss.TransitionToNextState prefix) refuses her next attack and puts her in Idle.
  - `BoneWyrmNoIceStatePatch` (FSM.ChangeState prefix) turns any "IceBoss…" state for its FSM into "Idle".
  - `BoneWyrmNoLaughPatch` / `...DistPatch` skip SoundManager.PlayAudio / PlayAudioWithDistance for "IceBossLaugh" and "IceForm" while it's here.
- **Freiya's FSM, for reference** (IL of IceBoss.InitFSM):
  - States: Intro, Outro, Idle, Dead, Ready, Hurt, IceBossWaterBarrage, IceBossIceSword, IceBossIceLance, IceBossWaterBomb, IceBossBlizzard, IceBossAquaBeam, IceBossIceDash.
  - The laugh is the IntroState's "IceBossLaugh" sound plus the "Laugh" animation, which IdleState also plays.

## v2.4.81: the Athanor (alchemy's stage): plumbing, tileset, curse
- **The user's direction:** the alchemical stage with the Ossuary's treatment and custom enemy designs.
  - Its enemies turn you silver (a slight slow), then freeze you as gold, and the next hit deals more.
  - It swaps out Fire, Thunder, Wind or Water stages, with matching props and a tileset change.
  - Its Council boss starts from the golem enemy's look, in an area-denial fight.
- **StageVariant.Athanor** (appended to the enum) and **AthanorStage.cs:**
  - Info (title "Athanor", ramp "Athanor": brass to gold in ElementRamps) and Rolls = false.
  - IsAthanor(tier, stage): the seed ^ 0x3a7b0e15, AthanorChance (0.35); the tier is one whose `GameController.levelNameList[tier]` is in Hosts (Fire / Ice / Air / Lightning).
  - Arm / ArmGiant (placeholders on the ramp plus AlchemyPorts) and Pool = AlchemyPorts.All().
- **Wiring** (same spots as Necro):
  - ChaosStages: VariantOf after IsOssuary, TierVariant skips it, RecolorTexture paints AthanorArt cells when v.Name == "Athanor", Arm / ArmRegular / ChaosGiants.Apply route to AthanorStage, the regular-enemy hook includes AthanorStage.OnStage, and the title is "The Athanor".
  - Variants.Info / CastPool, RecolorEngine.ForVariant, Plugin AthanorChance plus the "Athanor" name / colour, RivalEvent (Alchemist mode on the stage), TestKeys Alt+J.
- **AthanorArt.cs:** a copy of OssuaryArt's structure: its own `#region pure` with Role, Classes, RoleOf (a FloorVar circle 1 in 6) and Paint; runtime Cell / CellsFor / Repaint.
  - Pieces: Checker (8px squares, so the checker continues across cells; brass grid on the cell's top / left edges; bevels, veins, sheen), Circle, Shadow, Cap, Pipe / Pipes, Panel, Wainscot, Footing.
  - `tools/ossuary_preview.ps1` took a `-Art` parameter (default OssuaryArt.cs).
- **AthanorCurse** (component on the player):
  - Struck(): silver (5s, a ×0.82 moveSpeedStat mod, a silver tint), or Gild() when already silvered and not immune.
  - Gild(): sets the shared lastAttack.freezeDuration to 1.4, calls `fsm.ChangeState("Frozen", true)` with `Gilding` true, then restores it. Brittle for 1.4 + 4s; immune for 7s.
- **Its patches:**
  - `AthanorCursePatch` (Health.TakeDamage on players): a Brittle hit takes ×1.5 and shatters (restored in the postfix). A landed hit whose AttackInfo.entity has VariantMark Athanor calls Struck.
  - `AthanorGoldOverlayPatch` (FrozenOverlay.Freeze postfix) tints the overlay gold while Gilding, white otherwise (it's pooled).
  - `AthanorQuietIcePatch` mutes IceSolidify / Frozen while Gilding.
- **Not verified in game:** whether the player's Frozen state behaves with our lastAttack trick, and the tint while the palette shader is on.

## v2.4.82: the Athanor's cast drawn
- **AthanorCastArt.cs** holds six pure designs on the Ossuary cast's slot maps (v2.4.72–75). Preview with `drawn_preview.ps1 -Art AthanorCastArt.cs -Part n`; the dumps are in Fire for Knight / Mage / Summoner / Ghoul / FlameRogue_Rogue, and in Air for Archer.
  - **0 AlembicKnightArt** (Knight, 49 slots): the visor's inner outline pixels become amber (9) with a glint (16) on the top-left row and bubbles. Rivets on brass (pauldrons / hands ≥ 22), enamel seams, and a gold ring on the tabard (r 1.6–2.6 round its box centre, 4.5 down).
  - **1 AdeptArt** (Mage, 44): Frame 20 beside each eye pixel (the goggles), a gold circle and seam on the front panel (Gold 21), a gold hem (the lowest robe / hood pixel per column), and vials below the belt (Cork 18, Glass 11, Potion 15).
  - **2 QuicksilverArcherArt** (Archer, 44): a sheen (16) every 6th diagonal on lit cloth (30 / 31 / 14), a rim (37) on upper-left edges, and droplets (41 / 42) under the mantle on body frames.
  - **3 GildedThiefArt** (Rogue, 44): the face void becomes a gold mask (MaskLight 9 / Mid 11 / Dark 13), eye slits drawn sideways, a gold hem (15), coins (17) on the straps; slashes / puffs (7) dark bronze.
  - **4 HomunculusBreederArt** (Summoner, 43): apron stains, note lines on the pages, and a flask beside the mitre (centre mx1 + 3.2, R 5.2; glass 20, fluid 23, homunculus 37, edge 1, cork 4, glints 15), only on empty pixels of frames 22+ tall.
  - **5 LeadenGhoulArt** (Ghoul, 9): lead 0–2, gold 6, amber eyes 7, and gold patches in 3×3 blocks.
- **DrawnSkin:** Wear* for each, plus `AthanorDesign(go)`, which picks by the sheet name. AthanorStage.Arm uses it (else the ramp). ArmGiant uses it with a gold Outline. Ghouls get no port.

## v2.4.83: the Athanor Colossus and the Philosopher's Golem
- **AthanorColossusArt** (Part 6 of AthanorCastArt.cs, Knight 49 slots): Fire 9 / Core 16 freed.
  - The visor's inner outline becomes a grate (odd rows 14, else Fire / Core).
  - Horn tips grown 2px (the top one soot-black), and a fire window in the plate between the visor and the belt (radius ≤ 3.4, a brass frame 23 / 25, rivets).
  - Fire cracks in the greaves, rivets, scorch, and the blade dark (11) with a hot top edge (12 / Core).
  - DrawnSkin.WearAthanorColossus (orange outline). AthanorStage.ArmGiant gives it to Knight-sheet giants, the other cast designs elsewhere.
- **AthanorGolem.cs:**
  - **GolemFight.Run** (CouncilSpecial.Golem; Pick checks TierHasAthanor after the Ossuary check; TestKeys Alt+Q, since Alt+K was taken):
    - The host is `Enemy.Spawn("SuperMovingStatue")` (fallback MovingStatue) with BossEventEnemy, ChaosArmed and VariantMark Athanor, ×1.35 scale, an HP override of 2800 + 550 × tier, and dropLoot false.
    - Then GolemLook (RecolorOrTint "Philosopher", a throbbing gold _OutlineColor, motes), BossBar.ShowFor, an intro card, lines, and GolemKit.
    - On the win: "golem.wins" and AlchemistRival.Prize.
  - **GolemKit** (pace ×0.7 in phase 2; every hit is AlchemyPorts.Hit, so the mark transmutes):
    - MoltenGold every 5s: 3 / 5 warned spots, a hit of 20, and Pool(1.5, 9s), which ticks 7 every 0.6s (GolemArt.Pools, 48×24, 3 frames).
    - Grid every 9.5s: 2.6u cells within 7.5 of the player, parity 0 then 1, warn plus a Squared circle, a hit of 18 after 1.2s.
    - Lanes every 12s: 4 / 8 radial lines, spikes every 1.1u (AlchemyArt.Spike, Silver), a hit of 16, then 6 every 0.5s for 3s.
    - Flood in phase 2 every 14s: two rings of pools (R and R + 2.2) round the spawn point; R goes from 8.5 down by 1 to 6. Pools last 11s.
    - Clear() destroys every zone.
- **ArtDump.EnemyPrefabs:** Alt+D also dumps MovingStatue, SuperMovingStatue, Lancer, Coffin, GhoulLarge, Cyclops, Blob and BlobSpitter from Enemy.enemyPrefabPaths into hb_dump/Prefabs.
- **The "Philosopher" ramp** in ElementRamps: marble, gold at the top.

## v2.4.84: the golem drawn; stone phases and gold rain; whole-element swaps
- **The user's asks:**
  - resprite the golem boss (the dump was in);
  - its slam rains molten gold to dodge;
  - stone phases that allow comboing after its attack sequence;
  - the Ossuary and the Athanor each fully replace an element: both stages, the boss in the Council arena, everything drawn, the loading icons and a portrait of the boss.
- **SuperGolem sheet** (hb_dump/Prefabs, full colour, Chaos/Sprite Diffuse Outline, 256², 13 frames up to 84 tall): slate tones r 41 / 55 / 70 / 84 / 107 (b ≥ r), red runes (255, 2, 44) and (158, 49, 67), and purple-grey face / joint tones.
- **PhilosopherGolemArt (pure):** Repaint / RepaintCooled.
  - Slate tones map to Marble (or Cooled grey).
  - Thin dark seams, plus the lip of a wider seam under a lit block, become gold (cooled: a dark crack).
  - Marble veins; spike tips (top 30%, exposed) gold.
  - Runes white-gold / amber (cooled: embers); purple tones brass.
  - drawn_true_preview.ps1 now sizes its cells to the largest frame.
- **AthanorGolem.cs:**
  - GolemLook adds a TrueSkin (SheetName SuperGolem or Golem, Swap null) and switches it to RepaintCooled (Name "PhilosopherGolemCooled") when `Cooled`. It also drives the throbbing outline on any material with _OutlineColor.
  - **GolemKit.Sequences:** MoltenGold, Grid, Lanes (Flood every other round in phase 2, R 8.5 down to 6), then StonePhase (4.5s, or 3.2s in phase 2).
  - **SetStone:** host.enabled false, anim.speed 0, EndMovement. GolemStoneDamagePatch gives ×1.35 on its Health while Stone. The last second flickers cooled / gold; on waking, a nova and a hit of 14 at radius 2.
  - **Slams:** the "SuperGolemSlam" state entered (2s cooldown) calls GoldRain: 8 / 12 Drops, warned 1.1s + 0.08 × i, a teardrop (GolemArt.DropSprite) falling 9u, a hit of 16, and a 3.5s pool.
  - escape / alert radii are 60 (the golem's FSM has GoBack). The golem has no Hurt state.
- **Whole elements:**
  - `IsOssuary` = chance and `NecroStage.IsHost(levelNameList[tier])` (Earth / Forest); `IsAthanor` = chance and the chosen host tier. Both cover every stage of the tier, and both Rolls are true.
  - CouncilSpecialRunner.DrawArena applies `ChaosStages.Apply(true, Necro / Athanor)` once timeSinceLevelLoad ≥ 1.7.
- **BossPortraits.cs:**
  - Wyrm() is IceBoss prefab's largest IceBoss sprite through WyrmLichArt, the top 62%. Golem() is the SuperMovingStatue prefab (enemyPrefabPaths) through PhilosopherGolemArt, the top 60%. Each is cut square round the figure.
  - SquareIcon gives the Necro page icon (or the skull mark) and AlchemyBook.PageIcon().
  - ChaosBoardPatch puts the face on the tier's Council "Portrait" images and the icon on its squares.
- **Not verified in game:** the board portraits, the arena drawing on boss floors, and the stone phase (whether a disabled host keeps its hurtbox).

## v2.4.85: Necromancy and Alchemy as tiers of their own
- **The user's reason:** the Athanor on Fire / Wind / Thunder would need three atlas redraws. Instead they're added to the pool: Earth, Fire, Water, Thunder, Wind, Necromancy, Alchemy.
- **Where the order comes from** (IL): GameController.levelNameList is only written in its .cctor. `set_NextLevelName(value)` shuffles it in place (ListExtension.Shuffle), moves `value` to the front, then calls loadingScreen.gameProgressBoard.InitializeTierOrders. NextLevelLoader.GetCurrentTierScene reads levelNameList[tierCount].
- **RunTiers** (in AthanorStage.cs), as a set_NextLevelName postfix:
  - It keeps a chosen first scene, then makes a weighted pick without replacement from the 5 scenes plus "#Necromancy" / "#Alchemy". Necromancy excludes Earth and Alchemy excludes Ice; weights are 1 or the config value, and 0 when Rolls is false.
  - It rewrites the list as the three tiers' scenes (Necromancy → "Earth", Alchemy → "Ice") followed by the rest, stores `KindOf(tier)`, and re-runs InitializeTierOrders. Log: `TIERS this run: ...`.
- **Routing:** ChaosRun.IsOssuary = `KindOf(tier) == Necromancy`; AthanorStage.IsAthanor = `KindOf(tier) == Alchemy`; AthanorStage.Hosts = { "Ice" }. OssuaryChance / AthanorChance are "No longer used".

## v2.4.86: Chaos as a stage of its own
- **RunTiers.Kind.Chaos:** "#Chaos" plays on the "Lightning" scene, and excludes / is excluded by Lightning. Its weight is ChaosWeight. ChaosRun.VariantOf returns Chaos for every regular stage of that tier, after the Ossuary / Athanor checks.
- **Random variant stages no longer roll Chaos:** `Variants.Split(r, stage: true)` gives Chaos a share of 0 and returns None when nothing else is unlocked. RandomVariant (rivals, rush, Council) is unchanged.
- **ChaosArt.cs** (the AthanorArt structure; preview: `ossuary_preview.ps1 -Art ChaosArt.cs`). Pieces: Obsidian, Rift (inside = a crack bounded in the cell), ChaosStar, Shadow, Cap, Crystals, Fissured (eye 1 in 4), Seep, Abyss (stars kept bright through the fade). RecolorTexture paints its cells when v.Name == "Chaos", which includes the Corrupted Council's room.
- **ChaosCastArt.cs:**
  - Region 0 is the shared helpers: `ChaosCast.Hash`, and `Glitch` (rows from a given y shift ±1 when Hash % 5 == 0).
  - drawn_preview.ps1 now always prepends regions without "const int Slots" and strips "ChaosCast."; designs are -Part 1..6.
  - Void ramp: 0x120A1C … 0xA88AE0; glow 0x9A5CF0 / 0xC8A0FF; rose 0xFF6AD0; stars 0xE8DCFF.
  - **1 VoidKnight** (Knight): Star 9, Light 16, the visor's middle row lit, stars in the tabard, rifts (33) in the plate, a frayed hem with specks.
  - **2 ChaosMagus** (Mage): StarS 11, Sigil 18, Eye3 21 (a third eye above the pair), a star cross on the panel, stars in the skirt / hood shadow.
  - **3 RiftArcher** (Archer): stars (41) in the dark cloth.
  - **4 RiftStalker** (Rogue): a rim (11) on upper-left cloak edges, plus seed-free stars (9).
  - **5 ChaosCultist** (Summoner): glyphs (20) on the pages, stars (23) in the skirt.
  - **6 VoidGhoul:** light cracks (6).
  - Every one glitches its lower third.
- **Wiring:** DrawnSkin.Wear* plus `ChaosDesign(go)` by sheet. ArmRegular gives Chaos-type enemies the design (else the purple row). Non-Chaos-type enemies on the Chaos tier (ghouls) get the look only, and the regular-enemy hook includes PlannedVariant Chaos. Giants keep the purple row (a Chaos giant comes next).

## v2.4.87: the Void Colossus and the Herald of Sura
- **ChaosBossArt.cs:** pure designs; preview with drawn_preview -Part 0 / 1. Each has its own Hash (no shared helpers).
  - **VoidColossusArt** (Knight): Rose 9 / Core 16 freed. One eye in the visor (Manhattan rings Core / Rose / 33 / 14), horns grown 3, a rift down the chest centre (Core with Rose edges, a wobble per 2 rows), stars (34) in the tabard, a deep tear, crystal blade edges.
  - **HeraldArt** (Summoner, 43 slots): Star 20, Nebula 23, Rose 37 freed. Nebula blotches and stars on robe / skirt, extra eyes around the two, the book's slots made a spiral portal (rings 36 / 35 / 34 / 41), crown tips grown plus floating shards, a dissolving hem.
- **Wiring:**
  - DrawnSkin.WearVoidColossus (violet outline) and WearHerald (rose outline).
  - ChaosGiants.Apply on Chaos: Knight sheet → Void Colossus, other sheets → ChaosDesign with a violet outline; otherwise the purple row as before.
- **ChaosHerald.cs:**
  - **HeraldFight.Run** (CouncilSpecial.Herald when `RunTiers.KindOf(tier) == Chaos`, picked after BoneWyrm / Golem; Alt+E):
    - `Enemy.Spawn("Summoner")` with BossEventEnemy, ChaosArmed, VariantMark Chaos and DrawnSkin Herald.
    - ×2.1 scale, HP 2400 + 500 × tier, dropLoot false, BossBar, then HeraldKit. Its arena is drawn Chaos (DrawArena).
  - **HeraldKit:**
    - host.enabled = false: the kit drives it.
    - Orbs are our own sprites (HeraldSprites.Orb 7px / BigOrb 11px), moved in Update, capped at 260, removed past 20u from home. A touch within radius + 0.22 of the player's chest calls AlchemyPorts.Hit (a real hit, so dashes count).
    - Cycles:
      - phase 1: Spiral(3s, 3 arms) → Blink → Portals(3) → Rings(4) → Lances(2);
      - phase 2: Spiral(3.5, 4) together with Portals(4), Blink, Rings(5) together with Lances(3);
      - then Kneel (Spent: ×1.3 through HeraldSpentDamagePatch, tinted dim) and a ring of 16 big orbs as it rises.
    - Blink: a fade, a spot 2–6 from home but 4+ from the player, then a fade back in.
    - Poses: Summon / Cast / Hurt / Idle, if the animator has them.
- **BossPortraits.Herald():** the Summoner prefab frame decoded through HeraldArt (slot → colour), the top 70%. The board shows it for a Chaos tier.

## v2.4.88: the shifted Council drawn
- **The Council sheets** (hb_dump/Bosses, full colour): FireBoss, IceBoss, EarthBoss, AirBoss, LightningBoss2. The gold trim (168, 123, 50) is shared by all five; AirBoss has a pure magenta (255, 0, 255) flower.
- **ShiftedCouncilArt (pure):** `Draw(src, w, h, seed, member, theme)`, with `Repaint` using the public static Member / Theme for the preview.
  - **Classify:** Fx (alpha < 200 or white) / Trim (h 0.08–0.12, s > 0.55, v 0.5–0.72) / Skin / Dark (v < 0.2), then the garment per member:
    - FireBoss: reds;
    - IceBoss: h 0.48–0.64 (robe and crown);
    - EarthBoss: greens;
    - AirBoss: greys (s < 0.1), with the magenta as trim;
    - LightningBoss: yellows plus mid greys.
  - **Recolour:** the garment's luminance stretched over the theme's 5-tone ramp (Prism uses hue bands); trim to the theme accent; Fx to ramp 3 / 4.
  - **Motifs** on frames 30+ tall (see the file header).
  - Themes: Fire, Water, Earth, Air, Lightning, Chaos, Radiant, Pure, Prism. ThemeOf(ElementType) / ThemeOf(StageVariant) (Infused → its first element); SheetOf(member); MemberOf(boss) by type chain.
- **Wear(boss, theme):** a TrueSkin (SheetName = the member's sheet, Swap null, Name "Shift_<member>_<theme>") with a closure Repaint.
- **CouncilCorruption.CorruptBoss** wears it (unless a TrueSkin is already there) instead of RecolorBody / PrismCycle / the tint; the outline colours still apply.
- **drawn_true_preview.ps1:** -Member / -Theme set those fields; the output file is named <sheet>_<theme>_drawn.png.

## v2.4.89: medallion portraits; shifted Masters on the loading board
- **The user's note on the 2.4.88 board** (screenshots): the custom bosses' icons broke out of the circle or showed a wrong crop (the Wyrm showed a crystal piece). They want each portrait on a colour-matching background, masked to the circle, and the shifted Council designs on the loading board as well.
- **BossPortraits rewritten:**
  - `Medallion(like, key, bustFn, bg, rim)` builds a sprite the size of the board image's own sprite (`like`: same pivot / ppu). Inside it: a disc with a vertical gradient (bg to 60% bg), a rim (rim, then 55% rim), and the bust scaled by whole pixels (min of 1.55R / width and 1.7R / height), its top near the disc's top, clipped to the circle. Everything outside the circle is clear.
  - The bust is a named idle frame redrawn, its top fraction of the figure cut out: IceBossIdle via WyrmLichArt (0.52), SuperGolemIdle via PhilosopherGolemArt (0.58), SummonerIdleDown via the HeraldArt slot decode (0.66). `Frame()` loads the prefab first, then finds the sprite by name on that texture.
  - Disc colours: Wyrm 0x16302A / 0x7AE0A6, Golem 0x5A3E16 / 0xFFDC7E, Herald 0x241838 / 0xFF6AD0. Shifted Masters use ShiftedCouncilArt.DiscColours (ramp[1] / ramp[3]).
  - Results are cached per key and size.
- **ChaosBoardPatch:**
  - The custom bosses' Portrait images get their medallions.
  - A variant or infused tier's Master (found from circle.name containing a member id) gets `BossPortraits.Shifted(img.sprite, member, theme)`; the old ramp twin is the fallback.

## v2.4.90: Radiance and Prism as stages of their own
- **The user's asks:** Radiance and Prism as custom stages, with the WoL Arcanos dependency turned into an interaction.
  - **Written down for later (EXPANSION_PLAN section 5):** shift the Masters into Alchemy and Necromancy; shift the Golem, the Wyrm and the Herald into the other elements; give shifted stages their own atlas designs in every aspect.
- **RunTiers:** Kind.Radiance ("#Radiance" → the "Air" scene) and Kind.Prism ("#Prism" → the "Fire" scene), each excluding its host, with weights RadianceWeight / PrismWeight. VariantOf returns Radiant / Prism for those tiers.
- **Split(stage: true)** gives Radiant and Prism a share of 0 too: a random variant stage is Infused / Pure only.
- **RadiantArt / PrismArt** follow the ChaosArt structure; preview with `ossuary_preview.ps1 -Art RadiantArt.cs` (Air atlas) or `PrismArt.cs` (Fire atlas). RadiantArt's drop tiles stay fully bright: no fade, alpha 255. RecolorTexture paints them when v.Name is "Radiant" / "Prism".
- **ThemedCastArt.cs:**
  - The engine `ThemedCast` is a helper region. Parts(sheet) gives an R role per slot (Dark / Cloth / Metal / Accent / Glow / Light); Tones(sheet) gives each slot's 0–4 brightness from the dump palettes.
  - Colours(sheet, theme) = Ramp(theme, role)[tone, +1 for cloth and metal]. Prism's accent slots each get a spectrum colour.
  - Edit(sheet, theme): Radiance adds glints on the gold, a lit rim on the upper half's cloth, a halo over the head, and wings on the Knight. Prism adds a rim cycling through the accent slots, light bands on the glass, and a shard over the head.
  - The 12 wrappers (Radiant* / Prism*Art) are -Part 1..12. drawn_preview strips "ThemedCast." too. The engine's methods are SlotsOf / BackgroundOf (names that don't clash with the wrappers' consts).
- **Wiring:** DrawnSkin.ThemedDesign(go, theme) builds the skin from the sheet. ArmRegular (and the look-only path for non-Chaos-type enemies) handles Radiant / Prism; TintBody / PrismCycle are skipped when drawn. Giants are still tinted for now.

## v2.4.91: the Dawn Seraph and the Prism Eye; their giants; stage-element casting
- **The user's asks:**
  - Radiance and Prism each get their own Council boss on a good template enemy.
  - Unique giants, which can be the stage's custom designs scaled up.
  - Enemies cast with the stage element's damage, plus a tint like infused arcana.
- **Lancer slots** (57; from the idle frame, the palette's row 1):
  - 0 glints, 1 visor black, 2–7 dark, 8–12 torso, 13–15 dark lines, 16–19 helm, 20–21 hips, 22–25 legs, 26–29 arms, 30–32 crest, 33–35 chest, 36–37 emblem, 38 trim, 39–41 loincloth;
  - 42–44 / 49 / 51–52 spearhead, 45–46 shaft;
  - free 47, 48, 50, 53, 54, 55; background 56.
- **SeraphArt** (LightBossArt.cs, -Part 0 on Prefabs/Lancer_Lancer): glints on the gold. The head is found from slots 1 / 16–19 / 30–32 within the top 35% only (the helm tones show lower too). Six feathers fan up from the shoulder row (Feather 53 / FeatherDark 54, alpha 235 / 220); a halo of radius max(3.5, head height × 0.6 + 1.5) with sun-points. Outline gold.
- **PrismEyeArt** (PrismEyeArt.cs, full colour, drawn_true_preview on Prefabs/Cyclops_Cyclops; it's in its own file because a region without Slots would be pulled into drawn_preview as a helper):
  - the eye: black pixels in the top 40% flanked by light, a rainbow iris of radius 2;
  - the gold trim becomes the spectrum, the blue joints dark glass, the purple-grey loincloth dark glass with a stripe;
  - the armour becomes crystal tones with diagonal spectrum bands and a white rim.
- **LightBosses.cs:**
  - **LightFx:** Line (a 1×3 sprite stretched and rotated, fading), WarnLine, HitLine / HitRing (the player's chest checked against the shape, then AlchemyPorts.Hit at the player).
  - **SeraphFight:** `Enemy.Spawn("Lancer")` ×1.9, DrawnSkin Seraph, VariantMark Radiant, HP 2600 + 520 × tier.
    - SeraphKit's cycles: SunSpears(6 / 9), Judgement(1 / 2), DawnRings(2 / 3), and FeatherRain in phase 2; then Kneel (host disabled, anim speed 0). All hits are Lightning.
  - **PrismEyeFight:** `Enemy.Spawn("Cyclops")` with GiantCyclops.Pending around it, ×2.2, a TrueSkin on "Cyclops" with PrismEyeArt, VariantMark Prism, HP 2800 + 540 × tier.
    - PrismEyeKit's cycles: Prisms(3 / 4), each fanning 3 / 5 rays with elements by colour; Sweep(140 / 200°) with cycling elements; Shards(7 / 10); then Crack.
  - **LightBossStaggerPatch:** ×1.3 damage while kneeling or cracked.
  - CouncilSpecial Seraph / PrismEye are picked for Radiance / Prism tiers; DrawArena draws their stage. TestKeys Alt+T / Alt+U. BossPortraits.Seraph (SlotPaint for palette designs) and PrismEye; the board shows them.
- **Giants:** ChaosGiants.Apply for Radiant / Prism gives ThemedDesign with a gold / white outline. TintBody is skipped for drawn giants.
- **Casting:** Variants.Convert(Radiant) = Infusion.ConvertEnemyInfo(Lightning), and the Radiant ramp tint follows in Apply. Prism already cycles. CastPool(Radiant / Prism) always includes all five elements' arcana.

## v2.4.92: boss dialogue; shifted school tiers
- **SchoolShift.cs:**
  - **SchoolShift.For(tier):** the test ForceTheme comes first. Otherwise a school tier (OwnTheme: Necro / Alchemy / Chaos / Radiant / Prism) rolls the seed ^ 0x5c41f7 ^ tier against SchoolShiftChance and picks from Themes minus its own. `Current` uses tierCount.
  - **Helpers:** Adjective ("Burning", "Drowned", "Petrified", "Windswept", "Stormlit", "Corrupted", "Radiant", "Prismatic", "Pure", "Haunted", "Gilded"); Of (the words the bosses say); ShiftPixels (ShiftedCouncilArt.ShiftColour on every pixel, cached per colour).
  - **Wear(TrueSkin)** wraps Repaint with ShiftedCouncilArt.Draw(…, "Generic", theme). **Wear(DrawnSkin)** wraps Colours with ShiftColours.
  - **BossLines:** Intro(kind, shift) is 3 lines, the third about the shift (or a plain closer); Parting(kind, shift) is 2 lines; Title(kind).
  - **BossDialog.Play(room, name, portrait, lines):**
    - It builds a DialogEntry "HB_Boss_n" (Activator, fields via Traverse). Its messages copy the speakers of the room's bossIntroDialogID first message.
    - It adds the entry to DialogManager.dialogDict and polls `HandleDialog(id, true, true, 0.3f)` until true (that call pauses / unpauses the players), then removes the entry.
    - BossDialogPortraitPatch (Activate postfix) sets leftPortraitImage to the boss bust (preserveAspect) and nameText to its name.
    - `Active` makes the fights skip their RivalSpeech greet / defeat.
- **CouncilSpecialRunner.Run:** the intro dialog before the fight's Run and the parting dialog after a win, for the five bosses. ShiftedTitle inserts the adjective ("The Burning Bone Wyrm Magus").
- **The fights:** each wears its tier's shift on its skin: the Wyrm's TrueSkin, GolemLook (NextTheme, kept through the cooled toggle), the Herald / Seraph DrawnSkins, the Prism Eye's TrueSkin.
- **ShiftedCouncilArt:** "Necro" and "Alchemy" ramps, accents and motifs (wisps and specks; gold seams and rim); a "Generic" member (garment = s > 0.28, v > 0.18); ShiftColour / ShiftColours for palette designs.
- **Stages:** RecolorTexture's cache key includes the school shift; the whole painted texture goes through ShiftPixels for school stages; the title patch prefixes the adjective. DrawnSkin.Start wraps the colours of stage enemies (not BossEventEnemy, not already shifted) when the shift is on.
- **Board:** BossPortraits.Boss(kind, theme, like, medallion): a medallion in the shift's disc colours, or Plain (the dialog bust).
- **Tests:** Alt+Shift+boss key sets a random ForceTheme; the plain key clears it.
- **Preview of shifted bosses:** scratchpad shiftboss.ps1 (the Wyrm / Golem / Eye regions plus ShiftedCouncilArt).

## v2.4.93: the unlock ladder for the new tiers
- **TierUnlocks.cs:** steps Athanor (AlchemyElement.Open), Ossuary (Necro.Open), Chaos (golem.wins or wyrm.wins > 0), Radiance (herald.wins > 0), Prism (seraph.wins > 0), Shifts (SchoolBossesBeaten ≥ 3 among wyrm / golem / herald / seraph / prismeye). `All` is the UnlockAllTiers config or TestKeys.AllRobes.
- **Gates:** RunTiers.Weight gives a school 0 until its step is open. SchoolShift.For returns null until Shifts is open (ForceTheme, the test override, is checked before the gate).
- **Announcing:** AnnounceIfNew, called from BountyBoard on Hub arrival (after InfusedStages / Rubedo), marks Progress "tier.seen.<Step>" and shows one card through BountyBoard.Announce: the new steps, what they do, and the next step's hint. It's silent when everything is unlocked via All.
- **ModifiersMenu:** an "Unlock all tiers" toggle and a "Tiers open N / 6 · next: …" row (OpenCount / NextHint).

## v2.4.94: every giant drawn for its stage
- **ThemedCast element themes:** ElementRamps (Cloth / Light / Metal / Accent / Glow / Dark × 5 tones) for Fire, Water, Earth, Air, Lightning; Supports(theme).
  - Per-pixel motifs: Fire embers on metal and lit cloth edges, Water a frost rim, Earth stone plates and moss, Air wind bands, Lightning zigzags.
  - Crowns: Fire flame tufts, Lightning a spark, Air a whorl, Water droplets, Earth stone points.
  - Preview: scratchpad elemprev.ps1 (Knight / Mage / Archer / Summoner × 5).
- **GiantSkins.Dress(e, theme)** (skipped if it already has a DrawnSkin / TrueSkin). The body is the largest sprite.
  - **A mapped palette sheet:** DrawnSkin.ThemedDesign (Radiant → "Radiance").
  - **Another palette sheet:** a DrawnSkin with PaletteOnly (no frames redrawn) and PaletteMap = ShiftedCouncilArt.MapAll (a brightness ramp at 85%, darks kept, Prism by hue); Slots 1 with Colours {-1}.
  - **Full colour:** a TrueSkin with ShiftedCouncilArt.Draw(…, "All", theme) (the "All" member makes every pixel with v > 0.14 the garment).
  - Outline from DiscColours' rim.
  - Helpers: IsGiant (MiniBoss, Giant Cyclops, "Super*" / "*Large"), ThemeOfPrefix, ThemeOfVariant.
- **DrawnSkin:** PaletteOnly / PaletteMap fields (Palette() applies the map to slots the design leaves at -1; LateUpdate skips Frame).
- **Hooks:**
  - ElementalGiants.Apply ends with Dress(ThemeOfPrefix(prefix)).
  - ElementalNeutrals.Apply dresses giants instead of RecolorOrTint.
  - ChaosGiants.Apply: Chaos for unmapped sheets, and for other variants before TintBody.
  - NecroStage.ArmGiant falls back to "Necro" before GhostSkin; AthanorStage.ArmGiant falls back to "Alchemy" before the ramp tint.

## v2.4.95: the rest of the roster, hazards, props, Master schools, test overlay
- **ThemedCast slot maps** for Lancer, CoffinKnight and Blob sheets, and Necro / Alchemy / Chaos themes, so those enemies get ThemedDesign on special stages. Any other unmapped enemy there goes through `GiantSkins.Dress` (PaletteOnly MapAll, else TrueSkin "All").
- **CouncilCorruption.SchoolMaster(tier):** `StageVariants.MasterSchoolChance` (0.15), Necro or Athanor once TierUnlocks has opened that step; `NecroLines` / `AlchemyLines` per Master; `VariantMark` Athanor makes its hits run the AthanorCurse.
- **StageHazards.cs:** started from `ChaosStages.Apply` (not visualOnly), destroyed in Revert. Every 7-11s while an enemy is within 14u; the nearest enemy owns the attack. Graves / Vent / Rift / Sunbeam / Mirror. Config `StageVariants.StageHazards`.
- **StageProps.cs:** a pure drawer (`#region pure`, previewed with scratchpad propprev.ps1). `For(v, sr)` in the decor loop swaps decorations 10-96 x 10-128 px with no Animator / Entity / collider, keeping pivot and ppu; cached per stage + size + seed.
- **TestOverlay.cs:** Alt+I (TestKeys). OnGUI, rebuilt every 0.5s.
- **Perf:** TrueSkin caches its renderers (refresh each second); GolemLook caches its materials.
- **Gotcha:** writing Python text with `\r\n` through text mode doubled the CRs. Convert, then write bytes.
- TESTING.md is the playtest checklist.
