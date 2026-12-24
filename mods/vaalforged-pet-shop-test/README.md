# Pet Shop Test

A throwaway in-game test of the Pet Shop window. It shows whether the window looks and plays in Path of Exile as it does in
the mockup. It takes no currency, gives no pets and saves nothing. Its pictures and
sounds are made from stock Path of Exile art, so they are **not in this repository** and must not be published.

Author: Vaalytics · Version: see `mod.json` · Works with LocalExile 0.9.1-beta and LECE 1.8.0

## What it does

- Adds a **Pet Shop** row to the game's HUD menu (the row shows after entering the game from character select).
- The row opens the full-screen shop: six banners to switch between, **Single Draw** and **10 Draws**.
- A draw deals face-down cards onto a stone table with moving candles and turns them over. Ten draws end with all ten cards on
  the table; the one under the mouse grows. **Continue** draws the same number again, **Back** returns to the shop.
- Draws take the next card of a shuffled set of seven pets, so rare, epic and legendary openings all show up quickly. These are
  not the chances written in the shop, and the banner does not change them.
- A click during an opening jumps to the moment the card hits the table; **Skip** goes to the result. Escape goes back a step.
- **Preview** on the five featured banners plays that legendary pet's animation with its sound, then loops. The other pets have none.
- **My Pets** (its own HUD menu row, or the button in the shop) has three battle pet and three drop pet slots. Click a slot to see its pet, **Change**
  to choose from the list, **Equip** and **Unequip** to change it, **Active Effects** for all equipped pets together. Legendary pets
  play their animation and sound, the others show their card. Every pet starts at level 1; draws raise it (2, 4, 7, 11 and 16
  copies). Withering Drake (the only battle pet so far), Baby Vaal Oversoul, Madness Propagator and Breach Core walk beside the character while equipped. The bonuses do nothing yet and the choice lasts until the game closes.
- Left out of the test: currency amounts, View Details and the other pets' previews.

## Requirements

- LECE 1.8.0 or newer with the DirectX 12 or Vulkan renderer (the overlay does not draw on DirectX 11).

## How it plays the animation

LECE plays no video. The frames are JPEGs in frame packs (`Art/Mods/vaalforged-pet-shop-test/*.bin`), decoded on background
threads and uploaded as one 2560 x 1440 overlay texture 30 times a second. After each opening the LECE log gets a line with skipped
frames, decode and upload time and the slowest game frame. The shop is a set of still pictures made for 1440 and 1369 pixel
high screens; other sizes are scaled. The package is far over LocalExile-Mods' 50 MB limit, so it is for local tests only.

## Compatibility

- Leagues: all. Saved data: none. No raw memory access, no replaced game files.
