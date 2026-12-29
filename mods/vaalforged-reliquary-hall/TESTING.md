# Testing — Vaalforged Reliquary Hall

## 0.7.0, 2026-12-29, without the film

Installed 2026-12-29 (LocalExile-src), all client files compared; in game NOT TESTED. Outside the game: both halves build (server on LocalExile 0.9.1-beta and 0.10.0-beta); LECE 1.9.0 `nativemods validate`: 0 errors;
`../clienttest` in LECE's simulated client: nothing lies over the game on entering, keys and clicks are free, the hall is asked for once and its sounds play. The server's call of the boss has no test of its own.

Planned checks in the game:
- [ ] through the gate: the arena at once, no dark and no film, the boss there, his first words, then the fight
- [ ] the dais and the gate go down as before, and come back after his death

## 0.6.0, 2026-12-27

Installed on 2026-12-27 in the local LocalExile, not seen in game yet. Outside the game: both halves build (server on LocalExile 0.9.1-beta and 0.10.0-beta), the film's test and the client test in LECE 1.9.0's
simulated client pass, the rehearsed install reports 0 errors, the server's generator makes the arena with its middle flat and free. The sinking and rising
were looked at as pictures from Blender; the server half that starts them has no test of its own.

Planned checks in the game:
- [ ] the boss appears: gate, dais and ring go down, nothing of them is left on the floor or in the way
- [ ] he dies (also by a minion or a totem): they come up again and the gate leads back
- [ ] leaving in the middle of the fight and coming back: the dais is still gone
- [ ] the dais lies on the floor without flicker

## 0.5.0, 2026-12-26

Outside the game:
- Both halves build. LECE 1.8.1 `nativemods validate` (without the film's file, which is over its size limit): 0 errors. LECE's installer, rehearsal only: 0 errors, upgrade from 0.4.1.
- `../tests` (the player): 1048 of 1048 pictures in real time at 60 a second, 21 ms to decode one on one thread; too slow a computer gets every second picture.
- `../clienttest` (the client half in the simulated client of LECE 1.9.0): dark at once on entering, keys and clicks held, Alt+F4 passes, the film ends after 17.5 s and is
  reported once, cannot be skipped the first time, can the second, the game comes back when the server is silent, on leaving and on a reload of the mod.
- Installed into the LocalExile install, 20:25: the installer reports 0 errors, the installed film and sound are identical to the source, no other mod's entry changed.
- Not tested: the server half (who is told to play the film, the call of the boss).

Planned checks in the game:
- [ ] `/hall`, `/hall open`, through the gate: dark straight after the loading screen, then the film, without a glimpse of the arena
- [ ] the film is smooth; picture and sound together; the log line `film seen to the end` names the pictures shown
- [ ] keys and clicks do nothing during the film; the character has not moved
- [ ] the game fades in, the boss stands before the player, facing them
- [ ] back to the hall and through the gate again: no film, the boss still there
- [ ] `/hall film`: a hint in the corner, Space skips
- [ ] two players: the boss waits for both

## 0.4.1, 2026-12-26

Outside the game: builds, `nativemods validate`, both areas and the trial merge as for 0.4.0. Every object type of ours has a `Render` part now.
The list below still has to be checked in the game.

## 0.4.0, 2026-12-26

In the game (the user): the whirl of the gate and the glow of the teeth were not drawn, and its depth was a flat brown.


Outside the game:
- Both halves build. LECE 1.8.1 `nativemods validate`: 0 errors, 0 warnings (the workspace validator still checks against LECE 1.5.0, as below).
- Seven seeds of the hall and of the arena: Reliquary and gates within reach, the walkable part as large as before.
- A trial merge gives the same `areaRowsDigest` as 0.3.0. Every file of ours that another one names is there. Package 49.4 MB of 50.
- The clips join without a jump, and the loops too. The preview shows no frame, a black depth in the gate and the heart with its cracks.
- Sounds: their loud moments lie where the clips have theirs. Nobody has listened to the voice and checked that its words are understood.

Not checked in the game yet:
- [ ] sounds: opening, gate, closing, both hums; the voice after the gate has opened, and its words are understood
- [ ] opening and closing start without a jump, also in the middle of the movement at rest; closing is calm
- [ ] no frame round the glow; the outline follows only stone and hands
- [ ] the gate: black depth, burning smoke, no flat brown
- [ ] sounds and movements happen at the same time

## 0.3.0, 2026-12-26

Outside the game:
- Both halves build. LECE 1.8.1 `nativemods validate`: 0 errors, 0 warnings (the workspace validator still checks against LECE 1.5.0, as below).
- The server's level generator makes the hall and the arena for seven seeds. The Reliquary and both gates are within reach of a cell where a player
  can stand; the walkable part of the hall is as large as in 0.2.0.
- A trial merge gives the areas rows 1935 and 1936 and the `areaRowsDigest` which the server's rule gives too.
- Every file of ours that another one names is there. The clips join without a jump.

In the game (the user): the Reliquary, a click on it, `/hall open`, the gate, the way to the arena and back work. Faults: no sounds, a square frame round
the glow, jumps when a movement begins, closing too fast, the gate looks unfinished. Not reported:
- [ ] six entries, then the gate closes and the Reliquary too; it can be opened again
- [ ] leaving and coming back while it is open: it is still open
- [ ] a second player sees the same
- [ ] `/mod_reload`: a click still works

## 0.2.0, 2026-12-26

Outside the game:
- Both halves build. LECE 1.8.1 `nativemods validate`: 0 errors (the workspace validator still checks against LECE 1.5.0, as below).
- The server's level generator makes the hall for seven seeds: arrival point, waypoint, 128 props, heights 0 to 13, no way out through the wall.
- The pieces of floor, dais and wall close without gaps in the preview.

In the game (the user): the button and the way to the hall work; Reliquary, hands and ring look right on their picture. Not reported:
- [ ] floor and wall stay when the player walks along the wall
- [ ] the feet of the player and the waypoint are on the floor; on the dais the feet are on its steps
- [ ] the Reliquary and the hands: size, light, no flicker
- [ ] the round button at the right edge of the World map shows, and a click goes to the hall
- [ ] the waypoint leads out

## 0.1.0, 2026-12-26

In the game (the user, through `/hall`): entering, walking, walls and the minimap work. Faults: floor and wall vanish near the wall, player and waypoint
stand in the floor, the hands are coarse and flicker, the Reliquary is too large and too dark, no button on the World map.


Outside the game:
- Both halves build. LECE 1.8.1 `nativemods validate`: 0 errors. The workspace validator still checks against LECE 1.5.0, which knows no mod areas: its
  errors about `WorldAreas` and the SDK version come from that.
- A trial merge with the other installed mods gives the area row 1935, HASH16 14710, and the same `areaRowsDigest` as the server's own code.
- The server's level generator makes the hall for seven seeds: arrival point, waypoint, 22 props, heights 0 to 13, no way out through the wall.

Planned checks in the game:
- [ ] the round button shows on the World map and a click goes to the hall
- [ ] arrival on the floor; models upright, not mirrored, not black
- [ ] walls, columns, hands and ring stop the player where they are drawn
- [ ] the feet are on the steps of the dais
- [ ] the waypoint leads out
- [ ] no monsters
