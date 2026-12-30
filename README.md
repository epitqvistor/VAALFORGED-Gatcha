# VAALFORGED: Gatcha

**A modpack for [LocalExile](https://github.com/LocalExile/LocalExile), by Vaalytics: pets to draw, equip and build around, a league
mechanic that pays in loot, with a place, a boss and a unique belt of its own, a mapping menu with its own atlas tree, and a new login screen. In-game currency only, never real money.**

> [!CAUTION]
> **This is a test build and it cannot be installed from here.** Most of its art is not in this repository (see
> [The art is not here](#the-art-is-not-here)). Draws are free, drawn pets are not saved, and some bonuses are text only.

## What is new (2026-12-30)

- **Map Device 0.6.0** is new in the pack: our own device in the hideout, the Riven Lands with their Faces, map cards and Thresholds, and **The Eight Roads**, our own atlas tree.
- **Linear Map 0.5.1** is new in the pack: the Road of Seven Faces, a winding road of about 23 seconds with some 600 monsters and an ordinary map boss at its end.
- **Reliquary Hall 0.9.0**: the hall is new, all of its models and pictures our own, with six burning stone faces, a fallen seventh and an empty eighth niche. Four fragments of the Cube, laid in a window of its own, open the gate.
- **Reliquary Boss 0.16.0**: two more attacks in the second phase, the Puppet and the Web.
- **Reliquary Items 0.5.0**: the four Reliquary Fragments that open the gate. They drop from nothing yet; `/fragments` gives a set.
- **Toughness**: where a passive makes monsters harder, they take less from every hit instead of having increased Life or Damage. The strongest bargains let them deal more Damage too, and pay more for it.
- **Gatcha 0.42.0**: the circle "The Hollow" of The Eight Roads changes the Hollow Reliquary. It can appear more often and hold more Hollowed and Hollow Shards; after maps without it the next one is
  likelier; slain Hollowed can call others, the last one can drop twice as much, and they can be tougher.
- **Gatcha 0.40.0**: pets no longer walk beside the character, because those models were the game's own. Their cards, levels and bonuses are as before.

## What is in the modpack

### [Gatcha](mods/vaalforged-pet-shop-test) (`vaalforged-pet-shop-test`, 0.42.0)

- **Pet Shop**: nine banners, single and ten draws. A card stands sealed with wax between candles until its seal breaks and its wings open;
  each rarity opens in its own way, with its own sounds. All sixteen pets have a painting of our own on their card.
- **My Pets**: three battle pets and three drop pets at once, levels 1 to 6, and Active Effects for all of them. Twelve named plans, which can change by themselves when a map, a Ritual, a Breach or another mechanic starts.
- **Battle pets**: Withering Drake (chaos damage), Bladeforged Lion (attacks) and Bulwark Tortoise (defence).
- **Pact Page**: a path of ten passives for each battle pet, ending in its main buff.
- **Pact Seals**: real items that are placed on the Pact Page. They are found or bought, never crafted: magic Drake Seals with one modifier,
  rare Lion Seals with two, Greater and Mythic Seals, and the Codicil.
- **The Hollow Reliquary**: a league mechanic in a quarter of all maps. Its marked monsters give Hollow Shards; after the map boss a cube rises
  and trades them for currency, uniques, scarabs, divination cards and Seals. Molten gold runs round its forged plate to the socket that wins.
  Claim the haul, or wager it. Watch for the Hollow Omen and the Red Skull.
- **Upgrades**: a tree of 116 nodes in seven arms that changes the Reliquary in maps, with keystones and Rebirth. Nodes that do nothing yet say so.
- **The Reliquary in the hideout**: a decoration of its own. A click on it opens a talk, the Upgrades, and a shop with seven unopened Pact Seals for Chaos and
  Divine Orbs, each sold once, with a Refresh for 2 Divine Orbs.
- **Thornbound Bride**: a drop pet for the Reliquary, which can double or triple its rewards.

| Pet | Its bonuses |
|---|---|
| Withering Drake, Thornbound Bride | Work |
| Bladeforged Lion, Bulwark Tortoise, all other drop pets | Text only so far |

All changes, version by version: [CHANGELOG](mods/vaalforged-pet-shop-test/CHANGELOG.md).

### [Map Device](mods/vaalforged-map-device) (`vaalforged-map-device`, 0.6.0)

A map device of our own that stands in every hideout and opens **The Riven Lands** instead of the Atlas: four lands of twelve maps, the Eight Faces that
set how deep the maps go, map cards that are dealt for played maps, and a Threshold in each land for its guardians, bosses and Voidstone. G opens it anywhere.

**The Eight Roads** is its atlas tree (Ctrl+G): 901 passives in 32 circles, one theme to a circle, with masteries, bargains that give more at a price, and
crowns, of which two can be worn. 145 points at most. Every mechanic can be brought to all maps without a scarab. With Gatcha 0.42.0 the circle "The Hollow" works on the Hollow Reliquary. Tested outside the game; in game still to
be tried. All changes: [CHANGELOG](mods/vaalforged-map-device/CHANGELOG.md).

### [Linear Map](mods/vaalforged-linear-map) (`vaalforged-linear-map`, 0.5.1)

A trial of a short map to run again and again: **the Road of Seven Faces**, a winding road between cliffs with six side pockets and a round court, where the
boss of one of twelve ordinary maps waits. `/linear` opens it, and so does the Map Device. All changes:
[CHANGELOG](mods/vaalforged-linear-map/CHANGELOG.md).

### [Reliquary Hall](mods/vaalforged-reliquary-hall) (`vaalforged-reliquary-hall`, 0.9.0)

A place of its own for The Hollow Reliquary: a round hall of seven hollow stone faces, one of them fallen, with the living Reliquary between two hands of thorn roots, reached from a round
button beside the World map. Four fragments of the Cube, laid as they once lay, open it, and it tears a gate into the ring behind it, with its own sounds and a voice, for six entries
into an arena. There its boss waits: the dais sinks, the gate closes, and both come back when he is dead. A proof so far: the
fragments drop from nothing yet. All changes: [CHANGELOG](mods/vaalforged-reliquary-hall/CHANGELOG.md).

### [Reliquary Boss](mods/vaalforged-reliquary-boss) (`vaalforged-reliquary-boss`, 0.16.0)

**The Hollow Bearer**, the league's boss, with the doll he carries: a fight of its own instead of the ordinary monster AI, with a movement for every
attack. In the first phase he cuts with his chain, pounces, throws the doll, sends up a ramming skull and claws of stone, and lets burning rock
rain; at its climax the Reliquary opens and turns four beams of light through the arena. At half his life the doll climbs onto his shoulders,
and the Scream, the Dance, the Leash, the Puppet and the Web begin. He stands in the Reliquary Hall's arena, or comes with `/bearer`. No drops yet. All changes:
[CHANGELOG](mods/vaalforged-reliquary-boss/CHANGELOG.md).

### [Reliquary Items](mods/vaalforged-reliquary-items) (`vaalforged-reliquary-items`, 0.5.0)

The league's unique items. The first is the **Girdle of the Eight Faces**, a Heavy Belt that drops unidentified and gets one, two or three of
thirty-six Faces, for casters, bows, slams, strikes, minions, totems and more, in any mix. They work for 8 seconds of every 16, the Hollow ones
always. It drops from nothing yet: it is meant for the league's boss. The four **Reliquary Fragments** open
the gate in the Reliquary Hall. All changes: [CHANGELOG](mods/vaalforged-reliquary-items/CHANGELOG.md).

### [Vaalforged Login](mods/vaalforged-login) (`vaalforged-login`, 0.4.3)

A moving login screen for The Hollow Reliquary, in 2560 x 1440: a domed ossuary with the turning cube, chains and candles, an animated name
plate and quiet music. The same hall stands behind the characters on the character selection screen, and moves there too. Settings turn off the scene or the music. All changes: [CHANGELOG](mods/vaalforged-login/CHANGELOG.md).

## The art is not here

One mod has its art here: the pictures of [Reliquary Items](mods/vaalforged-reliquary-items) are wholly our own work, and so are its texts and rows.
Only the icons of its four fragments are missing: they were rendered from an older model whose stone is not certainly ours, and will be made anew.

The other mods are on the way there. The pets' cards and their opening and both bodies of the boss are our own by now, and the shop's menus are put
together from the player's own game files while the game runs. But some pictures, models and sounds are still made from Path of Exile's own art and
recordings, which belong to Grinding Gear Games. None of that is in this repository and none may be added to it: the `build` check rejects it. The
art of these mods stays out as a whole until that is done. Without it they build, but they cannot be
installed: their windows, rows, rooms and models are missing. So `mods.json` is empty and Waypoint's Browse panel lists nothing
from here. This changes when the mods have art that may be shared.

## Tools

| Folder | Content |
|---|---|
| [tools/sim](tools/sim) | Clicks through the real windows without the game and saves what they draw. Needs the art. |
| [tools/server-test](tools/server-test) | Runs the server half on LocalExile's own code. Needs a copy of `client.db`. |
| [tools/items-test](tools/items-test) | Runs the items mod's server half on LocalExile's own code. Needs a copy of `client.db` and LECE's merged cache. |
| [tools/boss-test](tools/boss-test) | Runs the boss's server half and simulated fights on LocalExile's own code. Needs a copy of `client.db`, LECE's merged cache, the art and the measures of its models. |
| [tools/map-device-test](tools/map-device-test) | Runs the map device's server half on LocalExile's own code. Needs a copy of `client.db`, LECE's merged cache and the linear map with its art. |
| [tools/hall-test](tools/hall-test) | Runs the hall's offering of the four fragments on LocalExile's own code, with the items mod. Needs a copy of `client.db` and both mods' merged tables. |
| [tools/decoder-test](tools/decoder-test) | Checks the picture decoder and the player. Needs the art. |
| [tools/login-test](tools/login-test) | Checks the login screen's own logic. Needs its film. |
| [tools/reliquary-hall](tools/reliquary-hall) | Blender and Python scripts that make the hall's models, rooms and sounds. Need the game's files. |
| [tools/linear-map](tools/linear-map) | Make the linear map's textures, models and room out of numbers. |
| [tools/reliquary-items](tools/reliquary-items) | Makes the belt's and the fragments' rows and texts from one list, checks them against the game's, renders its pictures. |
| `tools/*.py` | Make the mod's own sounds, Seals, Upgrades and Reliquary model, and pack rendered frames into the files the windows play. |

## Requirements

| Needed | Version |
|---|---|
| [LocalExile](https://github.com/LocalExile/LocalExile) | 0.9.1-beta |
| [LECE](https://github.com/LocalExile/LocalExile-ClientExtender) | 1.8.0 or later (below 2.0.0), 1.9.0 for the Map Device; DirectX 12 or Vulkan |

## Build

```
dotnet build mods/vaalforged-pet-shop-test/Server -c Release -p:LocalExileRoot=<LocalExile v0.9.1-beta checkout>
dotnet build mods/vaalforged-pet-shop-test/Client -c Release -p:NativeModsRoot=<LECE 1.8.0 checkout>
```

The same for the other mods; the Map Device's client half needs a LECE 1.9.0 checkout.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Licensed under [MIT](LICENSE). This is a fan project, not affiliated with or endorsed by
Grinding Gear Games.
