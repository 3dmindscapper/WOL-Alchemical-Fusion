# Playtest checklist (2.4.95)

Set `Debug.Hotkeys = true` (test mode: nothing is saved). **Alt+I** shows the test overlay: the run's tiers and shifts, the ladder, this stage's variant, the tier's Council fight, and every nearby enemy's skin. Screenshot it with any report.

## Tiers and the loading board
- [ ] Start a few runs with **Unlock all tiers** on (F1 in the Hub). The log line `TIERS this run:` and the overlay agree with the loading board's order.
- [ ] A school tier's squares show its icon (skull / sigil / the variant's), and its Council circle shows the boss medallion, clipped round.
- [ ] A variant or infused Master's circle shows its shifted medallion. If it shows the old recolour, send the log line `CHAOS board plan:`.
- [ ] With the ladder on (toggle off), a fresh profile announces the Athanor / Ossuary in the Hub once their pages are open.

## Each special stage (Alt+G Ossuary, Alt+J Athanor; Shift+F11 cycles Chaos / Radiant / Prism)
- [ ] Tiles drawn (not just tinted); props replaced (pillars, sarcophagi, alembics, obelisks, spires); decals and breakables untouched.
- [ ] Enemies drawn: Knight, Mage, Archer, Rogue, Summoner, Ghoul in the stage's design; Lancer, Coffin Knight and blobs on the stage's theme (overlay: `drawn:` / `palette:` / `redrawn:`).
- [ ] The hazard appears every 7-11 s while fighting, always marked first, never in a Council room.
- [ ] Athanor: a hit silvers you, a second gilds you (a gold freeze), the next hit shatters it.

## Giants
- [ ] Elemental stages: the giant wears the element (flame crown, frost rim, stone points, wind whorl, storm spark) with a matching outline.
- [ ] Super Coffin / Super Lancer / Giant Cyclops / giant golem take the stage's colours (overlay: `palette:` / `redrawn:`).

## Council bosses (Alt+W Wyrm, Alt+Q Golem, Alt+E Herald, Alt+T Seraph, Alt+U Prism Eye; hold Shift for a random shift)
- [ ] The dialog box opens before the fight with the boss's bust and name, and closes into the fight; parting words after the win.
- [ ] The Golem cools to stone, the Seraph kneels, the Prism Eye cracks: each takes more damage, then **moves and attacks again** afterwards.
- [ ] The Herald's orbs hurt and can be dashed through.
- [ ] Shifted: the boss is drawn in the shift and its third intro line mentions it.
- [ ] After the win the room opens its chest and exit.

## Masters
- [ ] A variant / infused Master is drawn in its shift (not a flat tint), with its own lines.
- [ ] A Necromantic or Alchemical Master (MasterSchoolChance) appears now and then; the Alchemical one's hits transmute you.

## Performance (Steam Deck)
- [ ] A crowded special stage keeps a steady frame rate; note any hitch when many new enemies appear (first-time frame drawing).
