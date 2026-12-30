# Vaalforged Linear Map (trial)

A short linear map to run again and again: about 23 seconds from the arrival to the court at the end (Shield Charge, nothing killed on the way), about
600 monsters and the boss of an ordinary map. No rewards of its own yet; the monsters drop what they drop on any map. The place is the Road of Seven Faces:
a winding road between cliffs, with six side pockets and a round court.

- `/linear` opens a new map, also from inside one. The waypoint beside the arrival leads out.
- Setting `packDensity` (1): how many packs; 1 is about 600 monsters.

## How it is made

| Part | Where |
|---|---|
| The area `VaalforgedLinearMap`, a copy of the game's unused `AncestralTrialTest` | `areas` in `mod.json`, `sql/` (server), `client-assets/patches/` (client) |
| The room: blank ground, our props with their walls, the points for the arrival and the boss | `files/` (server), `client-assets/Metadata/Terrain/` (client), the same on both sides |
| Models and textures | `client-assets/Art/Mods/vaalforged-linear-map/` |
| Light | `client-assets/Metadata/EnvironmentSettings/ancestraltest.env` |
| Travel, monsters and boss (`GameEvents.InstancePacks`: packs of `MapWorldsDunes`, the boss of one of twelve maps) | `Server/LinearMapMod.cs` |

In [tools/linear-map](../../tools/linear-map), `make_textures.py` and `make_road.py` (run in Blender's Python) make textures, shape and models out of numbers, `build_road.py` puts them into the mod;
`stone.py` holds the noise and the face. Forms and textures are ours. Named, not copied, and so taken from the player's game: blank ground tiles, the
waypoint, two cubemaps of the light, monsters and bosses.

`files/` and `client-assets/` are not in this repository, so the mod builds but cannot be installed from here.
