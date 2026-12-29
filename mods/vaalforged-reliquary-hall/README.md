# Vaalforged Reliquary Hall

A place of its own for The Hollow Reliquary: the ruined round hall of the login screen, with the Reliquary held by two hands on a stepped dais.
The player walks in it. It is reached from a round button beside the World map, and left by its waypoint.

The Reliquary opens: it parts, its heart flies into the ring behind it, and there a gate stands for six entries into an arena.
There its boss stands before the player.

While he lives, the dais with its ring and the gate are gone; they come back when he is dead.

Version 0.7 is a proof: a command opens the gate, no picture on the minimap, the button has a stock picture.

## Use

- Open the World map and click the round button at its right edge.
- `/hall` goes there too (for testing).
- `/hall open` in the hall opens the gate, `/hall close` closes it (for testing, until the item exists). Click the gate to go through.
- The gate in the arena leads back.
- The waypoint beside the arrival point leads out.

## How it is made

| Part | Where |
|---|---|
| The area: a copy of the game's unused `BlackTest`, own id `VaalforgedReliquaryHall` | `areas` in `mod.json` (server), `client-assets/patches/` (client) |
| Its graph, room and tiles, the same on both sides | `files/` (server), `client-assets/Metadata/Terrain/` (client) |
| Models, textures, props with their walls, steps and lamps | `client-assets/Art/`, `client-assets/Metadata/Terrain/Mods/` |
| The button, on the rail that the client extender keeps beside the World map | `Client/ReliquaryHallClientMod.cs` |
| The arena: a copy of the game's unused `VFXTest`, own id `VaalforgedReliquaryArena`; its light takes the place of that test area's file | as above |
| The living Reliquary and the gate: models with clips, object types; what only shines is a second object (`...Light`) on the same place | `client-assets/Metadata/MiscellaneousObjects/Mods/` |
| Travel | `Server/ReliquaryHallMod.cs` |
| Opening, entries, the way back | `Server/HollowGate.cs` |
| Sounds, made by `make_sounds.py`, and the voice behind the gate; the server says when, the client plays | `client-assets/Audio/`, `HallMessages.cs`, `Server/HallChannel.cs`, `Client/HallVoices.cs` |
| The boss's call, the dais that sinks and rises | `Server/HollowGate.Boss.cs`, `arena_stage.py` |

All generated files come from the scripts in [tools/reliquary-hall](../../tools/reliquary-hall): `models.py` (Blender) makes the models, `living.py` those that move, `build_mod.py` makes the game files, `preview.py` draws the hall with
the game's camera. The places of single models are in `layout.json`; those of the pieces of floor, dais and wall come from `models.py`.

`files/` and `client-assets/` are not in this repository: the room is made from one of the game's own, and some textures are the game's. Without them
this mod cannot be installed.

## Limits

- The button works wherever the World map can be opened, not only at a waypoint. It may show beside other panels of the left side until the World map has been opened once.
- Needs LocalExile 0.9.1-beta and LocalExile-ClientExtender 1.8. Installing or removing it needs a restart of the server and of the game.
