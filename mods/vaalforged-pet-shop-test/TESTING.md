# Testing

## In game

- 2026-12-24, 0.1.0, LECE 1.8.0, DirectX 12, 2560 x 1369: the menu row, window, plaques and sounds worked. One opening in the
  log: no frame skipped, 4.7 ms to decode, slowest game frame 42 ms. The player's verdict: no shop screen first, blurry.
- 2026-12-24, 0.2.0, same setup: shop, openings and preview worked. In the log no frame skipped at 2560 x 1440, 16 ms to decode,
  2 ms to upload, slowest game frame 21-37 ms. The player's verdict: the 1920 x 1080 preview looks blurry.
- 2026-12-24, 0.2.1, same setup: the hands are sharp. The player's verdict: the burst, the bands and the ground look artificial
  next to the hands, and the wrists look cut off flat at the ground.
- 2026-12-24, 0.2.2, 2560 x 1440: preview works. In the log no frame skipped, 20.6 ms to decode, 1.7 ms to upload, slowest game
  frame 38 ms. The player's verdict: looks fine, but 30 frames a second is not smooth enough. To do later: 60.

## Outside the game (0.2.0, 2026-12-24)

- `dotnet run --project tools/decoder-test -c Release`: 156 frames of 2560 x 1440 shown in 5.26 s, none skipped, 15.5 ms to decode one.
- `dotnet run --project tools/sim -c Release`: the real client half clicked through against a stand-in for LECE.

## In-game checklist

1. The Pet Shop row opens the shop; the six banners switch; the buttons glow under the mouse.
2. Preview on each of the five featured banners (Scales of Decay, the Withering Drake's, is new in 0.7.0 and not tested in game yet) (new sounds in 0.3.1, not tested in game yet), with Replay and Close: smooth, sound in step, nothing harsh in the sound, no visible jump where it loops.
3. Single Draw and 10 Draws: openings are smooth and sharp, the sound lands with the card. Note the LECE log lines
   (`skipped`, `upload`, `slowest game frame`).
4. After ten draws all cards lie on the table and grow under the mouse; Continue draws again; Back returns to the shop.
5. My Pets (new in 0.4.0, not tested in game yet): both menu rows show; slots, list, Equip, Unequip, Active Effects, Back and Escape
   work; switching pets does not stutter, also the first time; sounds stop when another pet is chosen.
   Walking pets (new in 0.5.0, not tested in game yet): the three equipped pets stand beside the character and follow; Unequip
   removes one and Equip brings it back; they return after a portal, a waypoint and a death; their size and places look right;
   unloading the mod removes them. Outside the game: `tools/server-test` runs the server half on LocalExile's own pet code.
   Battle pet (new in 0.6.0, not tested in game yet): the three battle slots show; the Withering Drake's preview runs at 60 frames a
   second without skipped frames in the log, with its own sound and no visible jump where it loops (about 9 seconds in); a battle slot
   lists only battle pets and a drop slot only drop pets; the drake walks beside the character with the three drop pets.
6. A click jumps to the hit, Skip to the result, Escape goes back a step; clicks and keys do not reach the game.
7. Changing area closes the window. The game keeps its frame rate after closing.
