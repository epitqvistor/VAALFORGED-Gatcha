# VAALFORGED: Gatcha

**A pet shop for [LocalExile](https://github.com/LocalExile/LocalExile), by Vaalytics: draw pets with Chaos and Divine Orbs,
turn their cards over on a candle-lit table and equip them. In-game currency only, never real money.**

> [!CAUTION]
> **This is a test build and it cannot be installed from here.** The shop, the card openings, the previews and the My Pets window
> work, but draws are free, nothing is saved and the bonuses do nothing yet.

## The art is not here

The test's pictures, animations and sounds are made from Path of Exile's own art and recordings, which belong to Grinding Gear
Games. They are not in this repository and must not be added to it: the `build` check rejects them. Without them the mod
builds and loads, but its window cannot open. So `mods.json` is empty and Waypoint's Browse panel lists nothing from here. This
changes when the mod has art that may be shared.

## What is in it

| Folder | Content |
|---|---|
| [mods/vaalforged-pet-shop-test](mods/vaalforged-pet-shop-test) | The mod: the window (LECE client half) and the pets that walk beside you (LocalExile server half). |
| [tools/sim](tools/sim) | Clicks through the real window without the game and saves what it draws. Needs the art. |
| [tools/server-test](tools/server-test) | Runs the server half on LocalExile's own pet code. Needs a copy of `client.db`. |
| [tools/decoder-test](tools/decoder-test) | Checks the picture decoder and the player. Needs the art. |
| [tools/pack_frames.py](tools/pack_frames.py) | Packs rendered frames into the files the window plays. |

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

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Licensed under [MIT](LICENSE). This is a fan project, not affiliated with or endorsed by
Grinding Gear Games.
