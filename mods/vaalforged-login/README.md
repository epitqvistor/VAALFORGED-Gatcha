# Vaalforged Login

A new login screen for The Hollow Reliquary: a moving scene, an animated name plate and quiet music.

Author: Vaalytics · Version: see `mod.json` · Works with LocalExile 0.9.1-beta, needs LECE 1.8.0 or newer and DirectX 12 or Vulkan

## What it does

- Draws a 32-second film, 2560 x 1440, over the game's login background and logo. It repeats without a visible seam.
- Leaves out the places where the game shows its own windows (options, messages), and takes no clicks or keys. The scene shows faintly through
  the login window.
- Plays its own music. The game's login music follows the game's own music volume.
- Puts the same hall behind the characters on the character selection screen. It moves there too: the Reliquary, the hands of stone, the chains,
  the stones, the flames and the embers are models in the game's scene.
- Changes nothing once a character enters the game.

If the game's login window cannot be found, or a file of the film is damaged, the screen stays the game's own; the client log says why.

## Settings

| Setting | Default | What it does |
|---|---|---|
| `scene` | `true` | Off: the game's own login screen. |
| `music` | `0.8` | Volume of the music. 0: silent. |

## Files

`client-assets/` holds the film (`login.bin`, JPEG pictures) and the music (`login.ogg`). The film shows the game's own textures, so
neither is in this repository, nor are the models and textures of the character selection. Without them this mod cannot be installed.

## Compatibility

- Leagues: all. Saved data: none. Replaced game files: those of the character selection scene listed in `mod.json` (hall, guards, birds, torches, lamps, camera,
  light settings). Another mod that replaces one of them conflicts with this one.
