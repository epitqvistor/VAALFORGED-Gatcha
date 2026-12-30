# Vaalforged Map Device

A map device of our own that stands in every hideout by default, in place of the ordinary one, and opens **The Riven Lands**: our mapping menu.

- A hideout whose owner has chosen no map device skin gets our device, on the cell where the ordinary one stood; where a wall would
  take a portal, at most 8 cells beside it. A chosen skin is left alone until `/mapdevice on` takes it off. It is there as soon as Kitava has fallen in Act 10.
- **Four lands, twelve maps each.** A click on a land leads into it, a click on a map shows what it gives, "Open portals" opens six portals.
- **The Eight Faces** set how deep the maps go: tiers, quantity, rarity, pack size, and which cards can be dealt. The Eighth has only the five Nightmare Maps, each for one Nightmare Map.
- **Cards.** Three lie on the maps of each land and work in those maps, 2 or 4 times. 30 are for the deck (6 to 12 at a time), 13 are Mythic: one use, and about
  one deal in fifty brings one.
- **Deals.** Every ten maps completed (the map's boss killed) earn one deal: new cards for one land. They are never bought and have no limit.
- **The Eight Roads**, our own atlas tree, stands in the place of the game's: 32 circles, one theme to a circle. Each of the 16 mechanics has several keystones, of which
  one can be taken, and can be brought to 100%. The heart of a circle holds its mastery, a choice of one; bargains give more at a price; two crowns at most can be worn. Three points
  for each map completed in a land (on the best Face), one for each Voidstone, 145 at most. The ten jewel sockets are empty until there are jewels for them. The circle "The Hollow" works with
  `vaalforged-pet-shop-test` 0.42.0 or newer.
- **G** opens the lands and **Ctrl+G** the tree, anywhere; both can be set in LECE's key settings. The Atlas button of the game's bar opens the lands.
- **The Road of Seven Faces** in the middle opens our linear map, when the mod `vaalforged-linear-map` is installed.
- **A Threshold in each land** holds a corner of the game's Atlas, with its Voidstone. Every third Tier 16 map finished in a land gives a call, and a call opens one
  guardian; bosses take the game's own fragments and invitations, uber fights four fragments from the Nightmare Maps.
- **Who watches.** The Maven, The Searing Exarch or The Eater of Worlds can watch a map, once the player has met them in the game's own Atlas story.
- All other maps and fragments need the ordinary device: `/mapdevice off` brings it back, `/mapdevice on` ours.
- `/mapdevice on|off`: our device, or the ordinary one. The same as the setting `replaceMapDevice`.

The progress belongs to the account in a league: `data/mods/vaalforged-map-device/progress/`. A file that cannot be read is set aside, not written over.

Not there yet: the fights with the four guardians and with the Bearer, preparing a map with dangers and scarabs, a price for a map, and jewels for the tree.

## How it is made

The mod's art is **not in this repository**, so it builds but cannot be installed from here.

| Part | Where |
|---|---|
| Who gets the device, when, and what a click does | `Server/MapDeviceMod.cs` |
| Lands, Faces and cards, read by both halves | `Realm.cs` |
| What each card does in a map | `Server/CardStats.cs` |
| The tree: its rules, and its passives | `Roads.cs`, `RoadsData.cs` |
| What the tree does to monsters and to what they drop | `Server/Hunt.cs` |
| Its page and its pictures | `Client/DeviceScreen.Tree.cs`, `Client/RoadArt.cs` |
| The Cube in its middle, our own render | `Client/CubeFilm.cs` |
| The keys and the bar's button | `Client/DeviceScreen.Keys.cs` |
| Deals, deck, calls and completed maps | `Server/Progress.cs` |
| The Thresholds and the Nightmare Maps, read by both halves | `Thresholds.cs` |
| Counting and paying keys; opening portals by the ordinary button's way | `Server/Purse.cs`, `Server/Opener.cs` |
| The menu | `Client/DeviceScreen*.cs` |
| Frames, buttons, card paintings, icons and fonts of the menu | `Client/MenuArt.cs` loads them from the player's own game while it runs; none is in this mod |

The device with the Cube, the portals, the pictures of the lands and the sounds are our own work. The type of the object, its label, its icon and the window's font are the
game's own, named and not copied.

## Without the mod

The server does not know the skin any more and puts the ordinary device back, on the same cell. The league flag "map device unlocked", which the mod sets
after Kitava, stays set.

## Known limits

- The table `MapDevices` cannot be extended by a mod, so the portals stand 16 cells from the device, not 18.
- Guild hideouts keep the ordinary device.
- LocalExile 0.9.1-beta does not hand an area's Toughness (`map_monster_difficulty_tankiness_+%`) to its monsters, so this mod does it by `GameEvents.MonsterSpawnStats`. Once the server does it
  itself, ours in `Server/Hunt.cs` must go, or it counts twice.
- "Deal more Damage" uses the server's factor of the Azmeri dust, which the attacks of some scripted bosses may not pass.
