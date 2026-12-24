# Changelog — Pet Shop Test

## [0.7.0] - 2026-12-24

### Added
- Withering Drake in the shop: its own banner, Scales of Decay, with its preview at 60 frames a second, and its card in the draws.

### Changed
- Previews in the shop load in the background, so opening one does not stop the game for a moment, and only one is kept in memory.

## [0.6.0] - 2026-12-24

### Added
- Withering Drake, the first battle pet: a Legendary for Chaos Damage. A swarm of black scales flies in, closes into the drake,
  loses it again, passes the camera, closes out of a cyclone, and bursts open from its wings; then it breathes chaos over the stones. Own sound, and the
  first preview at 60 frames a second.
- The three battle pet slots in My Pets are open, with their own list. The drake walks beside the character while it is equipped.

### Changed
- Up to six pets walk beside the character. Active Effects makes its rows smaller when six pets would not fit.

## [0.5.1] - 2026-12-24

### Fixed
- The window and both menu rows were missing in 0.5.0: LECE looked for the server module "Cosmetics" among the client mods and
  did not load the client half. The mod no longer names it as a dependency; LocalExile's Cosmetics module still walks the pets.

## [0.5.0] - 2026-12-24

### Added
- Baby Vaal Oversoul, Madness Propagator and Breach Core walk beside the character while they are equipped, up to three at once,
  with the game's own models of these pets. They come back after an area change. The other pets say that they do not walk yet.

### Changed
- My Pets starts with these three equipped.

## [0.4.0] - 2026-12-24

### Added
- My Pets window, opened from its own row in the HUD menu or from the shop: three drop pet slots, a list of all twelve pets,
  Equip, Unequip and Change, the chosen pet with its entrance in the middle, its level bonuses, and Active Effects for all
  equipped pets. Three battle pet slots are shown locked. The bonuses do nothing yet and the choice is not saved.
- Pets drawn in the shop raise that pet's level in My Pets until the game closes.

### Fixed
- The preview animations are released from memory when the window closes.

## [0.3.1] - 2026-12-24

### Changed
- Abyss Core, Madness Propagator and Baby Vaal Oversoul each have a sound of their own instead of sharing one kind of
  impact: souls, voices and flame; the pull of a black hole, wet limbs and breaking mirrors; servos, iron and stone.

## [0.3.0] - 2026-12-24

### Added
- Animated previews with sound for the other three legendary pets, each with an entrance of its own: Madness Propagator is
  drawn out of a black hole, Baby Vaal Oversoul is put together in the air from its parts and strikes the floor, Abyss Core
  burns into being inside a ball of souls.
- The Preview button is on every banner that has a pet of its own.

### Changed
- The level bonuses in the preview read "Breaches appear" and "Delirium appears".

## [0.2.2] - 2026-12-24

### Changed
- Breach Core preview: the hands break out of cracked, raised rock lit from below; the bursts are smoke, torn discharges and
  short sparks instead of straight white lines; the bands around the hand are torn energy; the floating stones are real rock.

## [0.2.1] - 2026-12-24

### Changed
- The Breach Core preview is rendered at 2560 x 1440 instead of 1920 x 1080, with fine skin detail on the hands.

## [0.2.0] - 2026-12-24

### Added
- The shop screen with five banners, Single Draw and 10 Draws. The menu row now opens it instead of the bare table.
- Ten draws in a row, ending with all the cards on the table. Continue and Back plaques, a Skip button.
- Breach Core preview with an animated Breach behind it and a softer sound.
- Upload time in the log line written after each opening.

### Changed
- Card openings and the table are rendered at 2560 x 1440 instead of 1280 x 720.
- Escape goes back one step instead of always closing the window.

## [0.1.0] - 2026-12-24

### Added
- Pet Shop row in the HUD menu, the candle-lit table window and card openings with sound. Test only: no currency, pets or saves.
