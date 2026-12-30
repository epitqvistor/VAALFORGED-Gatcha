# Changelog — Vaalforged Linear Map

## [0.5.1] - 2026-12-30

### Changed
- Sharper stone: narrow cracks, flaked faces and chipped edges, and denser pictures (rock and slabs 6.4 m a picture, was 10; ash 5 m, was 10).
- The picture on top of the cliffs is no longer drawn out along the edge.
- A low cold moon with longer shadows in place of the flat light. Paving laid at an angle, with more ash over it.

### Added
- Dry moss and tufts of dead grass.

## [0.5.0] - 2026-12-30

### Changed
- A winding road, half as long again (about 1600 cells, about 23 seconds): five bends, always one way, and a larger round court for the boss.
- New models and textures throughout: layered rock, broken slabs with ash blown over them, seven faces each broken in another way (five still burn
  inside), dead roots and trees, rubble, bones, candles and lanterns. Darker and colder light with fog.
- About 600 monsters at `packDensity` 1: as thick as before, on more ground.

### Added
- Six small side pockets with bones and candles.
- A carved ring in the middle of the court, with a hollow where the eighth face is missing.

### Fixed
- Black blotches on the ground: the floor dipped below the game's blank ground in places.

## [0.4.0] - 2026-12-30

### Added
- A place of our own, the Road of Seven Faces, in plain pieces for a first trial: walls, slabs, seven faces and a round court at the end, all our own
  models and textures.
- A boss in the court: one of twelve ordinary map bosses, another one in the next run.

### Changed
- The area copies `AncestralTrialTest` (was `PetFlats`) and leads to one room, the same in every run; the run's number decides monsters and boss.
- `packDensity` 1 means about 400 monsters on the new, narrower ground.

### Removed
- The gorge of 0.3.0 with its light file and arrival room, which were adapted from the game's.

## [0.3.0] - 2026-12-29

### Added
- Monsters: the packs of the Dunes map, by the rules of ordinary maps, about 400 in a map. The setting `packDensity` makes them fewer or more.
- Twelve layouts of the map; `/linear` never gives the one you stand in.

### Changed
- One map, the short one (about 15 seconds), chosen after a run through all three.

## [0.2.0] - 2026-12-29

### Changed
- Short maps in place of the long one: three valleys, about 15, 25 and 32 seconds from the arrival to the far end (the old one took 100). `/linear 1`,
  `/linear 2`, `/linear 3`; `/linear` alone picks one.
- A wider way without islands.

## [0.1.1] - 2026-12-29

### Fixed
- The server did not make the map, so the character arrived inside the rock with no ground known: the mod's area was missing from the list of areas the
  server generates (`sql/updates/world/`).
- `/linear` keeps the character where it is when the server has no map for it.

## [0.1.0] - 2026-12-29

### Added
- The first linear map to run through, without monsters: `/linear`.
