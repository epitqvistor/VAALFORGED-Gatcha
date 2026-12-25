# VAALFORGED: Gatcha

**A modpack for [LocalExile](https://github.com/LocalExile/LocalExile), by Vaalytics: pets to draw, equip and build around, a league
mechanic that pays in loot, and a login screen of its own. In-game currency only, never real money.**

> [!CAUTION]
> **This is a test build and it cannot be installed from here.** Its pictures are not in this repository (see
> [The art is not here](#the-art-is-not-here)). Draws are free, drawn pets are not saved, and some bonuses are text only.

## What is in the modpack

### [Gatcha](mods/vaalforged-pet-shop-test) (`vaalforged-pet-shop-test`, 0.24.0)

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
- **Thornbound Bride**: a drop pet for the Reliquary, which can double or triple its rewards.

| Pet | Its bonuses |
|---|---|
| Withering Drake, Thornbound Bride | Work |
| Bladeforged Lion, Bulwark Tortoise, all other drop pets | Text only so far |

All changes, version by version: [CHANGELOG](mods/vaalforged-pet-shop-test/CHANGELOG.md).

### [Vaalforged Login](mods/vaalforged-login) (`vaalforged-login`, 0.1.0)

A moving login screen for The Hollow Reliquary: a domed ossuary with the turning cube, chains and candles, an animated name plate and
quiet music. Settings turn off the scene or the music. All changes: [CHANGELOG](mods/vaalforged-login/CHANGELOG.md).

## The art is not here

The pictures, animations and sounds are made from Path of Exile's own art and recordings, which belong to Grinding Gear Games. They are
not in this repository and must not be added to it: the `build` check rejects them. Without them the mods build and load, but the
shop's window cannot open and the login screen stays the game's own. So `mods.json` is empty and Waypoint's Browse panel lists nothing
from here. This changes when the mods have art that may be shared.

## Tools

| Folder | Content |
|---|---|
| [tools/sim](tools/sim) | Clicks through the real windows without the game and saves what they draw. Needs the art. |
| [tools/server-test](tools/server-test) | Runs the server half on LocalExile's own code. Needs a copy of `client.db`. |
| [tools/decoder-test](tools/decoder-test) | Checks the picture decoder and the player. Needs the art. |
| [tools/login-test](tools/login-test) | Checks the login screen's own logic. Needs its film. |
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

The same for `mods/vaalforged-login`.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Licensed under [MIT](LICENSE). This is a fan project, not affiliated with or endorsed by
Grinding Gear Games.
