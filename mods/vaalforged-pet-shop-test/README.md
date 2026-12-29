# Pet Shop Test

A throwaway in-game test of the Pet Shop window. It shows whether the window looks and plays in Path of Exile as it does in
the mockup. Draws are free and drawn pets are not saved. The cards and their opening are our own work, and the menus are put together from
the player's own game files while the game runs. Some pictures and sounds of the Hollow Reliquary are still made from stock Path of Exile
art, so the mod's art is **not in this repository** (see `CHANGELOG.md`).

Author: Vaalytics · Version: see `mod.json` · Works with LocalExile 0.9.1-beta and LECE 1.8.0

## What it does

- Adds a **Pet Shop** row to the game's HUD menu (the row shows after entering the game from character select).
- The row opens the full-screen shop: nine banners to switch between, **Single Draw** and **10 Draws**.
- A draw shows a card sealed with wax between candles; the seal breaks and its wings open. Each rarity opens in its own way. Ten draws end with all ten cards on
  a table; the one under the mouse grows. **Draw Again** draws the same number again, **Back** returns to the shop.
- Draws take the next card of a shuffled set of all 16 pets, so rare, epic and legendary openings all show up quickly. These are
  not the chances written in the shop, and the banner does not change them.
- A click during an opening jumps to the moment the seal breaks; **Skip** goes to the result. Escape goes back a step.
- **My Pets** (its own HUD menu row, or the button in the shop) has three battle pet and three drop pet slots. Click a slot to see its pet, **Change**
  to choose from the list, **Equip** and **Unequip** to change it, **Active Effects** for all equipped pets together. Every pet shows its card. Every pet starts at level 1; draws raise it (2, 4, 7, 11 and 16
  copies). Withering Drake, Bladeforged Lion and Bulwark Tortoise (the battle pets), Tithe-Eater, Tresswraith, Ossuary Widow and Thornbound Bride walk beside the character while equipped. The choice lasts until the game closes. Only the
  Withering Drake and the Thornbound Bride give bonuses so far; those of the Bladeforged Lion and the Bulwark Tortoise are text only. In this test a click on a battle pet's level ring in My Pets goes to the next level.
- On the Pact Page, drag the board with the left mouse button from an empty place; a double click there brings it back to the middle. The
  handles at the edge of the side windows fold them away.
- **Pact Page** (the emblem beside Battle Pets in My Pets) has a path of ten passives for each battle pet, ending in its main buff. Click a passive to
  allocate the path up to it, click a taken one to take it and those after it back. Points are not saved. The drake starts with all ten; there are
  30 points, enough for the paths of all three battle pets. The panel on the left lists the path the mouse was on last.
- **Withering** (the drake's main buff, with all ten passives) shows an icon behind the game's own buffs at the top left. LocalExile has no event for an
  inflicted Withered, so the server half looks for new stacks of the character twenty times a second and adds the rest. Stacks of
  minions and other players do not count. The more Chaos Damage reaches skills from gems, not those granted by items, nor minions.
- **Despair** (level 6) takes the first free slot of the skill bar. If the bar is full, free a slot first. The server half casts it itself, without
  supports; the slot the player chooses is remembered until the server stops.
- **The Hollow Reliquary** (first test, chat command `/hollow`): maps have 60 monsters of its own in random places, with green diamonds on the minimap. Only they give Hollow
  Shards, which a counter at the left shows. After the map boss the Reliquary rises near it (its own model; `ownReliquary` off: a stock object). A click opens its window: 8 shards for a draw, then claim
  the haul or wager it. Unclaimed rewards are lost with the map; the shards are saved with the character. For testing: `/hollow start`,
  `/hollow cube`, `/hollow give 200`, `/hollow skull`, `/hollow omen`, `/hollow times 3`. Chances and factors are in `settings.json`.
- **The Reliquary in the hideout**: choose The Hollow Reliquary in the decorations of the hideout's edit mode and place it. A click on it opens a talk, and
  **Pact Seals** there a shop with seven unopened Seals for Chaos and Divine Orbs. Each is sold once; **Refresh** fills the shelf again for 2 Divine Orbs. What is inside is decided when it is paid for. Prices and chances are in
  `settings.json`. For testing without the decoration: `/hollow shop`.
- **Upgrades** in the same talk is a tree that changes the Hollow Reliquary in maps. Every 100 Hollow Shards gathered in maps are a point (40 at most). Click a node to plan the
  way to it, click again to take it back, then **Apply**. Drag the empty wall to move, scroll to zoom. **Rebirth**, with 20 allocated points, 10,000 Hollow Shards gathered in all and four Voidstones in the Atlas, empties the tree for a Hollow Point, for nodes
  beneath the Reliquary. The tree a map is opened with stays that map's. Nodes that do nothing yet say so. For testing: `/hollow points 30`, `/hollow tree Steady Hand` (takes the way to it, with the points it lacks), `/hollow reborn 2`.
  A map has the Reliquary with a chance of `mapChance` (25%), which the arm The Door can raise to 100%; `alwaysReliquary` puts it in every map.
- The server believes the levels and passives the client sends, because this test has no owned pets. The real mod must keep them itself.
- Left out of the test: currency amounts, View Details.

## Requirements

- LECE 1.8.0 or newer with the DirectX 12 or Vulkan renderer (the overlay does not draw on DirectX 11).

## How it plays the animation

LECE plays no video, so the mod has its own small H.264 decoder (`Client/H264.cs`, Baseline profile). The three openings are films with an empty niche
(`open0-2.bin`), decoded on background threads and uploaded as one 2560 x 1440 overlay texture 60 times a second. `open0-2.light` says where the card lies in each
picture and how much light falls on it; with it the pet's painting is laid into the niche while the film plays, so 16 pets need only three films. After each opening the LECE log gets a line with skipped
frames, decode and upload time and the slowest game frame. The shop is put together from the player's own game files at
the size of the screen. The package is still over the 50 MB limit of LocalExile-Mods, because of the old films of the Reliquary.

## Compatibility

- Leagues: all. Saved data: the plans, the Seals, and the character's Hollow Shards. No raw memory access, no replaced game files.

## Pact Seals

Right-click a passive on the Pact Page, or click the Codicil Slot behind a main buff, and choose a Seal from the inventory. This works in a town and in the hideout; elsewhere the page only shows them. The commands below do the same, and `/seals give` hands out test items.

`/seals give | give mythic | give magic | give rare | list | put <pet 1-3> <passive 1-9 | codicil | slot 1-5> | take <the same> | destroy confirm`, in a town or a hideout.
Seals are found in the Hollow Reliquary or bought in its shop, and no currency changes them. A **Drake Seal** is magic and has one of 12 modifiers, a **Lion Seal** is rare and has two of 12 stronger ones, but never two kinds of Charges. A Seal with Charges is "Limited to: 1" on the page.
At most two Seals with the same modifier fit on the page. `/seals give magic` and `/seals give rare` hand out Seals with every modifier. Lesser Drake Seals of earlier versions still work.
Lion, Greater and Mythic Seals go on passives 3, 6 and 9, Drake and Lesser Seals on the others. Three of the same Mythic Seal must work together; its theft is LocalExile's own Headhunter effect and does not add to a worn belt. `put` takes the first fitting identified Seal of the inventory.
Run `/seals destroy confirm` on every character that has Seals before removing this mod: LocalExile cannot log in a character with an item it does not know.
