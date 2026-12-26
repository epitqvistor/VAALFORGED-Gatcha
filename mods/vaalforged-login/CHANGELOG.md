# Changelog — Vaalforged Login

Versions follow `<major>.<minor>.<patch>` and match `version` in `mod.json`.

## [0.4.3] - 2026-12-26

### Fixed
- After Log In the view no longer flies past the edge of our hall. The menu camera stands where the characters are seen from the start.

### Changed
- The film of the login screen dissolves into the hall behind the characters instead of ending at once.

## [0.4.2] - 2026-12-26

### Fixed
- Character selection: the game's old hall is gone. It was drawn as black shapes over the left side and the lower part of our hall.
- Character selection: the hall, the floor, the hands and the Reliquary are placed for the game's real camera, worked out from two screenshots.
  The floor reaches the lower edge and the characters' feet stand on it.

## [0.4.1] - 2026-12-26

### Fixed
- Character selection: the steps no longer cut through the characters' legs. Steps, hands and Reliquary stand behind the characters, at their real size.
- Character selection: no black corner and no black strip at the bottom of the floor.
- Character selection: the Reliquary is lit; its faces were nearly black. The chosen character is a little less bright.

## [0.4.0] - 2026-12-26

### Added
- Character selection: the hall is alive behind the characters. The Reliquary turns, the hands of stone breathe, chains swing, stones float, candles
  flicker and embers rise, as on the login screen. They are models in the game's own scene, so they move at the game's own frame rate.

### Fixed
- Login screen: the film no longer jumps when the computer is busy. It waits for the late picture instead of leaving pictures out.

## [0.3.1] - 2026-12-26

### Fixed
- Character selection: the characters stand on the floor of our hall. The game's black ground covered the lower part of the picture.
- Character selection: the hall is sharp when the game's textures are set to Medium. The game showed it at half its size.
- Character selection: the hall has its own colours. The game made its shadows grey and its fire pale.
- Character selection: the characters are lit, by a plain lamp before them and a warm one behind them. They stood in the dark, tinted red.

### Changed
- More pictures of the login film are kept ready, so that a busy moment does not show.

## [0.3.0] - 2026-12-26

### Changed
- The film is rendered anew in 2560 x 1440 instead of 1920 x 1080, with far less noise in the picture. The scene itself is the same.
- The arches of the hall are smooth; they had small steps. The same picture stands behind the characters.
- The film is decoded on more threads, for its larger pictures.

## [0.2.0] - 2026-12-26

### Added
- The character selection stands in our hall too: the statue hall, its guards, birds and torches are gone, the characters stay.
  The picture behind them is made for the game's own camera. It is a still picture for now.

### Fixed
- No black strip behind the first line about connecting once the character selection opens.

## [0.1.2] - 2026-12-26

### Changed
- The login window is frosted glass, as in the picture the screen was designed from: darker, with the scene soft behind it.

### Fixed
- The version in the corner is shown again, on the scene. The lines about connecting stand on the scene too, not on the old background.

## [0.1.1] - 2026-12-26

### Fixed
- The game's own logo and a rectangle of its old background showed through the middle of the scene.
- The dark bar behind the language flags is gone; only the flags are left out of the scene.
- The scene now shows through the login window too, instead of the game's old background.

## [0.1.0] - 2026-12-25

### Added
- A new login screen for The Hollow Reliquary: a domed ossuary with the turning Reliquary, swinging chains, candle flames, haze and embers,
  and an animated name plate under the logo. One turn of the Reliquary takes 32 seconds and closes without a jump.
- Quiet music, which fades in on the login screen and out when it is left.
- Settings: `scene` turns it all off, `music` sets the volume of the music.
