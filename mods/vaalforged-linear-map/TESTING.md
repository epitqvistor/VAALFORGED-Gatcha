# Testing — Vaalforged Linear Map

## 0.5.1 (2026-12-30): installed, all files compared; in game NOT TESTED

Outside the game: runs 1 to 12, both server builds, the client build and LECE 1.8.1 `nativemods validate` as for 0.5.0, all PASS (1181 props, 1982 files).
Fine detail of the rock in the preview, with pictures halved as the game's texture quality "Medium" shows them, is about 2.6 times that of 0.5.0.
WARNING: brightness of the moon was set from the user's screenshot by reckoning; see it in the game. NOT TESTED: frame rate.

## 0.5.0 (2026-12-30): installed and seen by the user

In game: 274 fps on the user's screenshot among monsters, paving and lamps drawn. FAILED: textures blurred, worst on the rock (drawn out on the crest,
too few dots a metre, soft drawing; the user plays at texture quality "Medium"). Not reported: boss, movement skills, edges of the screen.

Outside the game, with LocalExile's own generator and pack planner (0.9.1-beta, on copies of the data), runs 1 to 12, so every boss once:
- PASS: the room is made, all 851 props placed; 1608 cells from the arrival to the boss's place (about 23 s at the measured 70 cells/s).
- PASS: all ground inside the walls can be reached on foot, nothing outside. Open ground lies behind the rock (movement skills: see in game).
- PASS: 555 to 727 monsters, none outside the road, none within 60 cells of the arrival; exactly one boss, in the middle of the court.
- PASS: every floor of slabs lies at least 3.8 cm above the game's blank ground, the cause of the black blotches of 0.4.0.
- PASS: every prop has its model, materials and textures; the room file is the same on both sides; 1966 files (Waypoint takes 2000), under 50 MB.
- PASS: server builds on 0.9.1-beta and 0.10.0-beta, client builds, LECE 1.8.1 `nativemods validate` 0 errors. The workspace validator gives its 5 known
  errors (it still checks against LECE 1.5.0).
- NOT TESTED: the light and fog (the previews are Blender's), frame rate with 2.6 million triangles in the whole map.

To see in game: no black blotches; frame rate among the monsters; is it too dark; nothing vanishes at the edge of the screen; movement skills do not get
you behind the walls; the boss stands in the ring, wakes and drops.

## 0.4.0 (2026-12-30): installed and run by the user

In game: PASS walking the road, minimap (shows its outline), frame rate (about 340 to 355 on the user's screenshots), no errors in the log. FAILED: black
blotches on the ground (floor under the game's blank ground). Not reported: boss fight and drops, movement skills behind the walls. The user wants it
half as long again, winding, with pockets, a larger court and far more detail.

Outside the game, with LocalExile's own generator and pack planner (0.9.1-beta, on copies of the data), runs 1 to 12, so every boss once:
- PASS: the room is made, all 217 pieces placed, ground flat; 1083 cells from the arrival to the boss's place (about 15.5 s at the measured 70 cells/s).
- PASS: nothing outside the walls can be reached on foot; all ground inside can. Rock is 12 m thick; open ground lies behind it (movement skills: see in game).
- PASS: 340 to 414 monsters, none outside the road, none within 60 cells of the arrival; exactly one boss, in the middle of the court.
- PASS: server builds on 0.9.1-beta and 0.10.0-beta, client builds, LECE 1.8.1 `nativemods validate` 0 errors. The workspace validator gives its 5 known
  errors (it still checks against LECE 1.5.0).

To see in game:
1. `/linear` arrives beside the waypoint; ground, walls and faces are drawn, no holes between the pieces, none vanishing at the edge of the screen.
2. The walls seen are the walls that stop you; projectiles stop there too; movement skills do not get you behind them.
3. The minimap: does it show the road, or an empty square?
4. Frame rate among the monsters; the boss stands in the court, wakes and drops.
5. `/linear` from inside gives another boss. The waypoint leads out. `/hall` still works.

## 0.3.0 (2026-12-29): installed, run by the user (log: 488 monsters placed, far end after 14.3 s; frame rate not reported)

Outside the game: 150 of 150 layouts made by the installed server's generator, the twelve used ones 1050 to 1104 cells long with no passage under 46 cells;
LocalExile's own pack planner (0.9.1-beta, on copies of the data) gives 421 and 379 monsters in two of them, 253 at density 0.6.

To see in game: monsters along the whole way, none on top of the arrival; frame rate; how long a map takes with killing; `/linear` from inside the map.

## 0.2.0 (2026-12-29): in game all three were run through; the user chose the short one

Outside the game, with the installed server's generator: 96 of 96 layouts made; the three used ones reach the far end in all valleys after the rocks are
placed, ways 1056 to 1108, 1709 to 1746 and 2197 to 2283 cells, narrowest passage 40 cells.

To see in game: `/linear 1`, `2`, `3` each arrive on the ground in their own valley; which length is right.

## 0.1.1 (2026-12-29): in game the map was made and run through to the end; the user: far too long (102 s with Shield Charge)

0.1.0 FAILED in game: the character stood inside the rock, "This map is generated on client-side and is not supported yet by the Server". The client had made
the right map (its tile hashes 611368723 and 1965164765 for layouts 1 and 2 are the ones LocalExile's generator gives, in 0.10.0-beta and in the installed
source), but the area was missing from `server_level_areas`.

Checked outside the game: the SQL file on a copy of the table; the server's level steps (tiles, walkability, doodads, heights, arrival, waypoint) from the
installed source for all six layouts: arrival (446, 438) on walkable ground, waypoint at (460, 477), the far end still reached after the doodads. Not run
outside the game: the Gateway itself.

## 0.1.0 (2026-12-29): installed, all client files compared; in game NOT TESTED

Outside the game:
- Both halves build (server on LocalExile 0.9.1-beta and 0.10.0-beta, client on LECE 1.8.1). LECE 1.8.1 `nativemods validate`: 0 errors. The workspace
  validator reports 5 errors, all because it still checks against LECE 1.5.0, which knows no mod areas (the same as for vaalforged-reliquary-hall).
- A trial merge with the hall gives the area row 1935, HASH16 60252; the hall keeps its own 14710 and 40719 (its rows move by one).
- LocalExile's generator (0.10.0-beta) makes all six layouts from the built mod: 95 to 97 seconds at +100% speed from the arrival to the far end.

To see in game:
1. `/linear` arrives beside a waypoint, on the ground, in a rocky gorge with desert light.
2. The walls seen are the walls that stop you (the client makes the same map as the server).
3. The whole way to the wide place at the end, both islands from both sides; time it.
4. The waypoint leads out. `/hall` still works.
