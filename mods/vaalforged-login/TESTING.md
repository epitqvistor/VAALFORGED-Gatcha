# Testing — Vaalforged Login

## 0.4.3, 2026-12-26

Seen in the game with 0.4.2 (the user's screenshot): the black shapes are gone; on the way from the login screen to the characters the camera flies
and shows the edge of our hall. Outside the game: in Camera.ast only the clips that belong to the statue changed, 14 bytes, they use the data of
"OnCharacters"; LECE reads the file. Not checked in the game yet:
- [ ] after Log In the hall is whole from the first moment, the camera stands still
- [ ] the film dissolves into it, the list of characters shows after it
- [ ] Log Out goes back to the login screen without an edge of the hall
- [ ] Create: the camera's way to a class and back, and the hall behind it

## 0.4.2, 2026-12-26

Seen in the game with 0.4.1 (the user's screenshot): the old hall drawn black on the left and at the bottom; Reliquary and characters well lit.
Outside the game: the old hall's 119 tiles were read from the game's files and drawn black with the camera worked out from the 0.4.0 and 0.4.1
screenshots; that picture shows the same black shapes as the screenshot, so the cause is known. The preview cannot prove how the game draws the new
invisible material; it is made like the game's own lamp glow in that hall (additive) and like our flames, which show correctly. Not checked in the game yet:
- [ ] no black shapes on the left, on the right or at the bottom
- [ ] the floor reaches the lower edge, the feet stand on it
- [ ] the hands and the Reliquary keep their shape and stand behind the characters

## 0.4.1, 2026-12-26

Seen in the game with 0.4.0 (the user's screenshot): the hall is sharp and the models show; the steps cut the characters' legs, a black corner and
strip at the bottom, the Reliquary nearly black. The characters' places were worked out from that screenshot (630 to 990 units from the camera).
Outside the game: drawn again with stand-ins at those places, nothing covers them. Not checked in the game yet:
- [ ] legs and feet of all characters are whole
- [ ] the floor reaches the lower edge and the left corner
- [ ] the brightness of the Reliquary and of the characters

## 0.4.0, 2026-12-26

Outside the game: the model, its bones and its clip were read back from the game's formats and drawn with the game's camera; the bones move the
points where Blender puts them; first and last picture of the 32-second loop are the same. Not checked in the game yet:
- [ ] the Reliquary, the hands, the chains, the stones, the flames and the embers show and move, with no jump every 32 seconds
- [ ] the Reliquary is lit like the rest of the hall
- [ ] the film of the login screen runs with no jumps; the log says how many pictures were shown and how long it waited
- [ ] steps and candles hide the lower part of the hands; the characters stand before all of it

## 0.3.1, 2026-12-26

Seen in the game with 0.3.0 (the user's screenshot): the hall is behind the characters, but the floor is black, the colours are pale and the
characters dark. The camera was worked out from that screenshot: 13.6 degrees up, a view 43.3 degrees high, about 1 pixel off.
Outside the game: the new view was drawn with that camera; the lamps read back from the file as written. Not checked in the game yet:
- [ ] the characters stand on the floor, no black strip, no seam where the floor meets the picture
- [ ] the characters are lit, not too bright, not red
- [ ] the log says how many pictures of the login film came too late

## 0.3.0, 2026-12-26

Outside the game: `tests/` passes with the 2560 x 1440 film (12 s of playback without a lost picture, 41 ms to decode one on five threads, the
end of the film meets its start, the login window as in the design). Not checked in the game yet:
- [ ] the film is sharp in 2560 x 1440 and runs smoothly
- [ ] the hall behind the characters has smooth arches

The log of 0.2.0 shows the character selection opened and a character entered the game without an error. The game gave no camera values there.

## 0.2.0, 2026-12-26

Outside the game: both halves build. The game's camera was worked out from its own files and the torches in a screenshot (view of about 40
degrees). Not checked in the game yet:
- [ ] the game starts and opens the character selection without an error
- [ ] our hall is behind the characters, nothing of the statue hall is left, the characters are lit
- [ ] brightness and colours of the hall against the login screen
- [ ] no black strip behind the lines about connecting
- [ ] creating a character: the camera moves there, the picture is made for the character selection only
- [ ] the log has `camera on SelectCharacter` with the real values

## 0.1.2, 2026-12-26

Outside the game: `tests/` compares the login window with the design's own film. Not checked in the game yet:
- [ ] the login window is as dark as in the design; the scene behind it is soft
- [ ] the version (bottom right) and the lines about connecting (bottom left) stand on the scene, without a box around them

## 0.1.1, 2026-12-26

Seen in the game with 0.1.0 (the user's screenshot, 16:9): the film plays and the login window is whole, but the game's logo and a rectangle of
the old background showed in the middle. The log named the control, a 1000 x 700 one inside the logo's Picture. `tests/` now checks the
controls that log listed. The fix itself is not checked in the game yet. Neither is the scene behind the login window:
- [ ] the scene shows behind the login window, in line with the scene around it; the text is easy to read; buttons are clear
- [ ] the options window over it is clean; the login window is as before with `scene` off

## 0.1.0, 2026-12-25 (LocalExile 0.9.1-beta, LECE 1.8.x)

Outside the game: both halves build; LECE 1.8.0 `nativemods validate` gives 0 errors; `tests/` passes (windows left out of the film,
picture proportions, 12 s of playback without a lost picture, the end of the film meets its start). Installed; the server loaded its half.

In the game, not checked yet:
- [ ] the film covers the old background and logo; the login window is whole and works
- [ ] options, error messages and the connecting window are not covered
- [ ] the music fades in, loops and stops after login; it comes back after logging out
- [ ] `Client/nativemods-shim.log`: the list of windows after `[vaalforged-login] screen`, no `stopped`
