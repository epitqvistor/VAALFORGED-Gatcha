# Changelog — Vaalforged Reliquary Hall

## [0.9.0] - 2026-12-30

### Changed
- The hall is new, every model and picture of it our own, made from nothing: a round hall of leaning black masonry with six hollow stone faces whose hollows burn, the seventh face fallen to the floor, and the eighth niche empty, with the gate before it. Three worn steps lead to the Reliquary; masks, candles and rubble lie where pilgrims left them, and towards the camera the floor breaks off.
- Two hands of thorn roots hold the Reliquary, in place of the old ones. They breathe, and pull its halves apart when the gate opens.
- The gate stands in a ring of rusted iron and dull gilding with 34 teeth, on two stone posts, chained to the hands. The arena has the same ring; the rest of the arena is as before.
- The hall is smaller (about 17 metres), so the Reliquary, the gate and the arrival point are close together. The Reliquary and its sign are smaller to match.
- Fire creeps in the hollows, candle flames flicker, embers rise.
- The arena's old pictures are half their size, and the clips keep only the keys they need: the mod stays under 50 MB.

## [0.8.0] - 2026-12-30

### Added
- The offering. The mouse on the Reliquary shows a small sign with the four fragments of the Cube, bright where you have them. A click opens a window with four places. Laid as they once lay, the fragments slide together, the Cube burns, and the button opens the gate. One of each fragment is used, at the button only; closing the window loses nothing.
- Five sounds for the window, our own.
- Needs the fragments of Vaalforged Reliquary Items 0.5.0. `/hall open` still opens the gate for tests, for nothing.

### Changed
- While the gate stands open, a click on the Reliquary tells how many entries are left, as before. Closed, it no longer says that it waits for an offering: the window does.

## [0.7.0] - 2026-12-29

### Removed
- The film on entering the arena, with its player, its three settings and `/hall film`. The boss stands there as soon as the first player is in. The mod is 296 MB smaller.

## [0.6.2] - 2026-12-28

### Fixed
- The hall knows the Hollow Bearer in his second body too, so the dais and the gate stay away until he is dead.

## [0.6.1] - 2026-12-27

### Fixed
- The dais, the ring and the gate came back about ten seconds into the fight. The hall watched the boss by his number, which changes when his own mod
  calls him anew; now any living Hollow Bearer in the arena keeps them away.

## [0.6.0] - 2026-12-27

### Changed
- When the boss appears, the arena's gate closes and the dais with the bronze ring sinks into the floor, with dust, sound and a shake: the fight has the
  whole floor. After his death they rise again and the gate back opens. Until then the only way out of the arena is `/hall` or dying.
- The arena's dais is pressed flat. The game cannot change the height of its floor, so the player no longer wades through its steps.

### Fixed
- `art-src/build_mod.py` deleted the film's pack when it built the models. It keeps it now.

## [0.5.0] - 2026-12-26

### Added
- A film on entering the arena: the boss kneels at the dead Reliquary with his back to the gate, hears the player on the steps, turns and roars.
  17.5 seconds, 2560x1440, 60 pictures a second, with its own music. Keys and clicks do not reach the game while it plays.
- The boss of `vaalforged-reliquary-boss` appears in the arena, where the film leaves him, once nobody there is watching any more. Without that mod the arena stays empty.
- Settings: the film on or off, its volume, and whether Space or Escape skips it. Skipping turns itself on after the film was seen to the end once.
- `/hall film` plays the film again, for tests.

## [0.4.1] - 2026-12-26

### Fixed
- The light of the gate and of the ring's teeth shows: its objects had no `Render` part, without which the game draws nothing.
- The depth of the gate is black. No lamp lights it any more; before, the gate's own lamp turned it a flat brown.
- The splinters round the Reliquary are pieces broken out of it, with its carving on one side and burning cracks in the others, instead of bare grey boxes.

## [0.4.0] - 2026-12-26

### Added
- Sounds of our own: the Reliquary opening, the gate tearing open, both closing, and a low hum of the Reliquary and of the open gate. Everybody in the
  hall hears them; they are softer from further away and follow the game's volume.
- A voice from behind the gate, a moment after it has opened.

### Changed
- The gate has a new look: smoke drawn into a black depth, a torn, burning rim and fine threads. It opens round, out of the point where the heart went in.
- Closing takes 3.6 seconds instead of 1.2: the heart comes back, the halves glide together, the layers turn back one after the other. Opening is calmer too.
- The heart is a molten stone with burning cracks instead of a plain box, and its glow is smaller. The splinters crumble away while the Reliquary is open.

### Fixed
- The square frame round the opening Reliquary: the game outlines everything of the object under the mouse, its glow too. What only shines is now an
  object of its own, which the mouse does not find.
- The jump when the Reliquary or the gate changes from one movement to the next: the new one fades in, and the movements at rest stay near their start.

## [0.3.0] - 2026-12-26

### Added
- The Reliquary is alive: it hangs between the hands and turns in its layers; the fingers move. It can be clicked.
- The gate: the Reliquary parts, its heart flies into the toothed ring, and the ring tears open. Six entries, then it closes.
- An empty arena behind the gate, an area of its own (`VaalforgedReliquaryArena`), with a gate that leads back to the hall it was entered from.
- `/hall open` and `/hall close`, for tests until the entry item exists.

### Changed
- The Reliquary and the hands are an object of the server and no longer part of the room. What stops the player, and the lamps, stay as they were.

## [0.2.0] - 2026-12-26

### Fixed
- The player and the waypoint no longer sink into the floor: the game had lifted the whole floor by the height of the dais.
- The floor and the wall no longer vanish near the wall: floor, wall and dais are cut into pieces, each drawn by its own place.
- The button of the hall: it stands on the rail beside the World map. The game's hidden Necropolis button shows in the Necropolis league only.
- The hands: one skin instead of two on the same places, twice as fine, textures of 2048 dots with pores and creases.

### Changed
- The Reliquary is about half as large (2.6 m), with the ring and the hands to match; the hands lean back towards the camera's view.
- A lamp in front of the Reliquary, brighter hall, less metal in the materials, which had nothing to mirror and turned black.

### Removed
- The changed `SpecialMapPins` table and the changed texts of the Necropolis button.

## [0.1.0] - 2026-12-26

### Added
- The hall as an area of its own: floor, dais with three steps and runes, the Reliquary, the hands, the toothed ring, columns, a ruined wall.
- Walls, columns, the hands and the ring stop the player; the dais lifts them.
- A round button on the World map, `/hall`, and a waypoint in the hall.
