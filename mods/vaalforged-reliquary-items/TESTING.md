# Testing

## 0.5.0, 2026-12-30, the four fragments

Installed 2026-12-30, all files compared; in game NOT TESTED. Without the game: `tools/items-test` (the belt), 225 checks on LocalExile 0.9.1-beta and on 0.10.0-beta, all passed on the new tables; the fragments are tested with the hall (`RELIQUARY-HALL/servertest`): size, stack, the same components as the game's own splinter, `/fragments` onto existing stacks and with wrong numbers. What to look at in the game is in the hall's `TESTING.md`.

## 0.4.1, 2026-12-27

**Installed 2026-12-27 in the local LocalExile, not tested in game yet.** All checks passed on the live merged tables too. `tools/items-test`: 225 checks, all passed on LocalExile 0.9.1-beta and 0.10.0-beta. New: every build is drawn with every other; eight mixes of Faces measured together; two and three Hollow Faces at once, begun, awakened and changed for another belt; mixed belts raised boss by boss.

To check in game, besides the list of 0.4.0: `/girdle volley quiver` with a projectile spell, `/girdle balance kinship quake` for several icons that stay.

## 0.4.0, 2026-12-27

**Installed 2026-12-27 in the local LocalExile, not tested in game yet.** The same 206 checks passed on the live merged tables too. Without the game, on the code of LocalExile 0.9.1-beta and of 0.10.0-beta (`tools/items-test`, five parts that run side by side, 206 checks, all passed on both; LECE 1.8.1 and 1.9.0 `nativemods validate` valid, also against the Pet Shop, the Reliquary hall and the boss; `tools/check_descriptions.py` passed):

- Each of the 36 new Faces is measured on a character with real weapons and gems, with it, without it and after it, by the server's own functions: cast time, projectiles, radius, reach, warcry and attack time, a skill's Hit, attributes, pools, a Stone Golem's Life, speed and Damage, totem and trap counts and times. The Damage over Time Multiplier, Rage on Hit and Totem Damage are read as the stats that the server's combat reads.
- Meteor: a real Leap Slam through the server's cast, on landing the Ground Slam from the main hand hits too, never twice within 0.2 seconds. Contagion: a monster with all three Ailments killed by a real Leap Slam, the neighbour gets all three, one far away none.
- Awakening: a monster with The Hollow Bearer's id killed the same way raises the belt, a zombie does not; every belt of every build rises to the right Faces.
- Time: the boss killed after 3 seconds, another belt and the belt taken off cut nothing; towns, death, new area, unloading.
- 2,000 Divine Orbs of the server change the Life and the Resistances only. 400,000 belts drawn: 85.1%, 13.0%, 1.96%, a Hollow Face on 1.00%.
- Belts of 0.2.0 and 0.3.1 load; the old Faces are measured again.

To check in game:

1. `/girdle slam 3`, identify, wear it with a Slam and Leap Slam in the main hand: the Slam comes down on landing. Does it look right?
2. `/girdle turn phantoms`, `return`, `contagion`: what is seen of it.
3. `/bearer` and kill it with a Faint belt on: the line in the chat, the belt's text, and the icons stay for their time.
4. A Divine Orb. Then an old belt: its window opens without a crash.

## 0.3.2, 2026-12-26

The user has seen the window of 0.3.1 in game, without a crash. 0.3.2: `tools/items-test`, `tools/check_descriptions.py` and `nativemods validate` passed. **Installed 2026-12-26, the new lines not seen in game yet.**

## 0.3.1, 2026-12-26

0.3.0 crashed the game when the user pointed at a belt: "Encountered an invalid description override - stats described are inconsistent" in the client's log. No check without the game had found it. Now every description of ours is compared with the game's: the same stats in each. **Installed 2026-12-26, not tested in game yet.**

## 0.3.0, 2026-12-26

**Installed on 2026-12-26 in the local LocalExile, not tested in game yet.** `tools/items-test` passed on the live merged tables too. The user has seen 0.2.0's window in game: name, lines and breaks were right.

Without the game:

- `tools/items-test`: all checks passed, with every Face measured again as described for 0.2.0, and the new rules: 400,000 belts gave 84.8% with one Face, 13.1% with two and 2.0% with three; they look for 8 seconds, rest for 8 and come back the same; the Hourglass holds the Face beside it; changing belts skips no rest; a belt of 0.2.0 with its six lines loads and does nothing.
- LECE 1.8.1 `nativemods validate`: valid, also against the Pet Shop and the Reliquary hall.

To check in game:

1. `/girdle` a few times, `/girdle 2` and `/girdle 3`, identify: as many Faces.
2. Wear the one with three: three icons for 8 seconds, then 8 seconds none.
3. `/girdle turn <face>` in a map for each of the ten own Faces, above all `die`, `debt`, `echo`, `breath` and `twin`.
4. `/girdle turn hourglass ruin` and kill: both icons stay longer.

## 0.2.0, 2026-12-26

**Installed on 2026-12-26 in the local LocalExile, not tested in game yet.** `tools/items-test` passed on the live merged tables too.

Without the game:

- `tools/items-test` on LocalExile 0.9.1-beta's own code, with the rows merged by LECE together with those of the other mods: all checks passed. Every one of the thirty Faces is measured, and each must change its own measure and no other. The twenty ordinary ones are read with the functions of the server's combat, or where those cannot run alone (cooldowns, area, explosions) as the stat that they read. The ten own rules are run through the server's events, as its combat calls them, but not in a real fight.
- The draw: 200,000 belts gave 7.0% with only Faint Faces, 37.0% with a Radiant or Hollow one, 5.9% with a Hollow one, 0.09% with two.
- A belt is unidentified, saved and read back the same; a Divine Orb leaves its Faces.

To check in game:

1. `/girdle` a few times, identify: six Faces, different on each belt, with lines that fit the window. Then a Divine Orb.
2. `/girdle turn <face>` in a map for each of the ten own Faces, above all `die`, `debt`, `echo` and `breath`: strength, and whether the icon's text is right.
3. `/girdle turn ruin`, then `twin`: both icons stay.
4. `/girdle turn hourglass` and kill: the icon's time grows.

## 0.1.0, 2026-12-26

**Installed on 2026-12-26 in the local LocalExile, not tested in game yet.** `tools/items-test` passed on the live merged tables too.

Without the game:

- `tools/items-test` runs the server half on LocalExile 0.9.1-beta's own code, with the rows merged by LECE together with those of the installed mods: all checks passed. It measures each Face with the functions that the server's combat uses (action speed x1.50, hits and damage over time x1.60, damage taken x0.60 and x0.20 after the Red Skull, 15% of Life per second), and checks the icons sent, the 8 seconds, towns, death, taking the belt off, saving, the commands and unloading the mod.
- For Slaughter and Embers it checks the stats that the server's hit rolls and kill explosions read, not a rolled hit or a real explosion.
- LECE 1.8.1 `nativemods validate`: valid, also against the Pet Shop and the Reliquary hall. The workspace's validator still uses LECE 1.5.0 and refuses the `FlavourText` row and the SDK range; both are allowed from 1.8.0.

To check in game:

1. `/girdle`, pick the belt up: picture, name, five lines, implicit and flavour text.
2. Wear it in the hideout: an icon appears at once and changes every 8 seconds; its text names the effect.
3. `/girdle haste`, `stone`, `blood`, `ruin`, `slaughter`, `embers` in a map; then `omen` (three Faces and the Omen's icon) and `skull` (nothing, then a doubled Face).
4. Go to a town: the icons end. Take the belt off: they end.
