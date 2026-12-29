# VAALFORGED: Gatcha

**A modpack for [LocalExile](https://github.com/LocalExile/LocalExile), by Vaalytics: pets to draw, equip and build around, a league
mechanic that pays in loot, a place and a unique belt of its own, and a new login screen. In-game currency only, never real money.**

> [!CAUTION]
> **This is a test build and it cannot be installed from here.** Most of its art is not in this repository (see
> [The art is not here](#the-art-is-not-here)). Draws are free, drawn pets are not saved, and some bonuses are text only.

## What is in the modpack

### [Gatcha](mods/vaalforged-pet-shop-test) (`vaalforged-pet-shop-test`, 0.25.0)

- **Pet Shop**: nine banners, single and ten draws, cards turned over on a candle-lit table, and animated previews of the eight legendary
  pets, each with its own entrance and sound.
- **My Pets**: three battle pets and three drop pets at once, levels 1 to 6, and Active Effects for all of them. Seven of them walk
  beside the character. Twelve named plans, which can change by themselves when a map, a Ritual, a Breach or another mechanic starts.
- **Battle pets**: Withering Drake (chaos damage), Bladeforged Lion (attacks) and Bulwark Tortoise (defence).
- **Pact Page**: a path of ten passives for each battle pet, ending in its main buff.
- **Pact Seals**: Lesser, Greater and Mythic Seals and the Codicil, real items that are placed on the Pact Page.
- **The Hollow Reliquary**: a league mechanic. Its marked monsters give Hollow Shards; after the map boss a cube rises and trades them
  for currency, uniques, scarabs, divination cards and Seals. Claim the haul, or wager it. Watch for the golden tile, the Hollow Omen
  and the Red Skull.
- **The Reliquary in the hideout**: a decoration of its own. A click on it opens a talk and a shop with seven unopened Pact Seals for Chaos and
  Divine Orbs, each sold once, with a Refresh for 2 Divine Orbs.
- **Thornbound Bride**: a drop pet for the Reliquary, which can double or triple its rewards.

| Pet | Its bonuses |
|---|---|
| Withering Drake, Thornbound Bride | Work |
| Bladeforged Lion, Bulwark Tortoise, all other drop pets | Text only so far |

All changes, version by version: [CHANGELOG](mods/vaalforged-pet-shop-test/CHANGELOG.md).

### [Reliquary Hall](mods/vaalforged-reliquary-hall) (`vaalforged-reliquary-hall`, 0.4.1)

A place of its own for The Hollow Reliquary: a ruined round hall with the living Reliquary between two hands of stone, reached from a round
button beside the World map. The Reliquary opens and tears a gate into the ring behind it, with its own sounds and a voice, for six entries
into an arena. A proof so far: the arena is empty and a command opens the gate. All changes: [CHANGELOG](mods/vaalforged-reliquary-hall/CHANGELOG.md).

### [Reliquary Items](mods/vaalforged-reliquary-items) (`vaalforged-reliquary-items`, 0.4.2)

The league's unique items. The first is the **Girdle of the Eight Faces**, a Heavy Belt that drops unidentified and gets one, two or three of
thirty-six Faces, for casters, bows, slams, strikes, minions, totems and more, in any mix. They work for 8 seconds of every 16, the Hollow ones
always. It drops from nothing yet: it is meant for the league's boss. All changes: [CHANGELOG](mods/vaalforged-reliquary-items/CHANGELOG.md).

### [Vaalforged Login](mods/vaalforged-login) (`vaalforged-login`, 0.4.3)

A moving login screen for The Hollow Reliquary, in 2560 x 1440: a domed ossuary with the turning cube, chains and candles, an animated name
plate and quiet music. The same hall stands behind the characters on the character selection screen, and moves there too. Settings turn off the scene or the music. All changes: [CHANGELOG](mods/vaalforged-login/CHANGELOG.md).

## The art is not here

One mod has its art here: the pictures of [Reliquary Items](mods/vaalforged-reliquary-items) are wholly our own work, and so are its texts and rows.

Many of the pictures, models, animations and sounds are made from Path of Exile's own art and recordings, which belong to Grinding Gear
Games. None of that is in this repository and none may be added to it: the `build` check rejects it. Without it those mods build, but they cannot be
installed: their windows, rows, rooms and models are missing. So `mods.json` is empty and Waypoint's Browse panel lists nothing
from here. This changes when the mods have art that may be shared.

## Tools

| Folder | Content |
|---|---|
| [tools/sim](tools/sim) | Clicks through the real windows without the game and saves what they draw. Needs the art. |
| [tools/server-test](tools/server-test) | Runs the server half on LocalExile's own code. Needs a copy of `client.db`. |
| [tools/items-test](tools/items-test) | Runs the items mod's server half on LocalExile's own code. Needs a copy of `client.db` and LECE's merged cache. |
| [tools/decoder-test](tools/decoder-test) | Checks the picture decoder and the player. Needs the art. |
| [tools/login-test](tools/login-test) | Checks the login screen's own logic. Needs its film. |
| [tools/reliquary-hall](tools/reliquary-hall) | Blender and Python scripts that make the hall's models, rooms and sounds. Need the game's files. |
| [tools/reliquary-items](tools/reliquary-items) | Makes the belt's rows and texts from one list, checks them against the game's, renders its pictures. |
| `tools/*.py` | Make the mod's own sounds, Seals and Reliquary model, and pack rendered frames into the files the windows play. |

## Requirements

| Needed | Version |
|---|---|
| [LocalExile](https://github.com/LocalExile/LocalExile) | 0.9.1-beta |
| [LECE](https://github.com/LocalExile/LocalExile-ClientExtender) | 1.8.0 or later (below 2.0.0), DirectX 12 or Vulkan |

## Build

```
dotnet build mods/vaalforged-pet-shop-test/Server -c Release -p:LocalExileRoot=<LocalExile v0.9.1-beta checkout>
dotnet build mods/vaalforged-pet-shop-test/Client -c Release -p:NativeModsRoot=<LECE 1.8.0 checkout>
```

The same for the other mods.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Licensed under [MIT](LICENSE). This is a fan project, not affiliated with or endorsed by
Grinding Gear Games.
