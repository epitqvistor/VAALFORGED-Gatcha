# Vaalforged Reliquary Items

Unique items of The Hollow Reliquary league, for LocalExile 0.9.1-beta and LECE 1.8.0 or later.

## Girdle of the Eight Faces

Heavy Belt, requires Level 64

- +80 to maximum Life
- +30% to all Elemental Resistances
- Every 16 seconds, all its Faces look upon you
- They look for 8 seconds, then they rest
- one, two or three Faces, each on a line of its own behind its rarity, such as `(Bright): 30% increased Action Speed`, the rarest last. Their names are on the buff icons.

*It does not choose. It only stops turning.*

The belt drops unidentified. Identifying shows its Faces, which it keeps for good: a Divine Orb does not change them. All of them look upon the wearer together, for 8 seconds of every 16.

| Faces | Belts |
|---|---|
| one | 85% |
| two | 13% |
| three | 2% |

Each Face is drawn from thirty:

| Rarity | Faces | Weight of each |
|---|---|---|
| Faint | 12 | 100 |
| Bright | 9 | 45 |
| Radiant | 6 | 16 |
| Hollow | 3 | 5 |

One belt in 100 has a Hollow Face, one in about 1,900 has three Faces with a Hollow one among them.

| Face | Rarity | While it looks upon you |
|---|---|---|
| Face of Malice | Faint | 40% increased Damage |
| Face of Fervour | Faint | 15% increased Attack and Cast Speed |
| Face of the Road | Faint | 20% increased Movement Speed |
| Face of Iron | Faint | 10% additional Physical Damage Reduction |
| Face of Fortune | Faint | 30% increased Rarity of Items found |
| Face of Needles | Faint | 60% increased Critical Strike Chance |
| Face of Cruelty | Faint | +30% to Critical Strike Multiplier |
| Face of Reach | Faint | 20% increased Area of Effect |
| Face of Resolve | Faint | You cannot be Stunned |
| Face of Hours | Faint | 25% increased Cooldown Recovery Rate |
| The Wanderer * | Faint | Your next Hit deals 1% more Damage for each step you took, up to 100% |
| Avarice * | Faint | 10% increased Rarity of Items found for each Kill, up to 300%. Lost when you are Hit |
| Face of Slaughter | Bright | 15% chance to deal Triple Damage |
| Face of Haste | Bright | 30% increased Action Speed |
| Face of Blood | Bright | Regenerate 10% of Life per second |
| Face of Thirst | Bright | 2% of Damage Leeched as Life |
| The Scythe | Bright | Your Hits Kill Enemies that are left below 10% Life |
| Face of Unmaking | Bright | Damage Penetrates 20% Elemental Resistances |
| The Grudge * | Bright | Your Hits deal 120% more Damage to the Enemy that Hit you last, and 20% less to others |
| The Hourglass * | Bright | 3% more Damage for each Kill, up to 60%. Each Kill also holds all your Faces for 1 second longer, up to 20 seconds |
| The Pendulum * | Bright | Each second swings between 80% more Damage and 50% less Damage taken |
| Face of Ruin | Radiant | 60% more Damage |
| Face of Stone | Radiant | 40% less Damage taken |
| Face of Embers | Radiant | Enemies you Kill Explode, dealing 20% of their Life as Physical Damage |
| The Die * | Radiant | Each Hit rolls a die: a one deals no Damage, a six deals six times the Damage |
| The Debt * | Radiant | Hits of Monsters deal no Damage to you. When it turns away you lose half of that as Life, but never your last. Each Kill forgives a tenth |
| The Twin * | Radiant | Every second Hit deals 150% more Damage |
| The Echo * | Hollow | Remembers the Damage you deal with Hits. When it turns away, your next Hit repeats 30% of it, up to ten times that Hit |
| The Last Breath * | Hollow | A Monster's Hit that would Kill you restores all your Life instead. Once each minute |
| Face of Annihilation | Hollow | Your Hits are always Critical Strikes and deal Double Damage |

\* A rule of our own, which the game does not have.

- Each Face that looks is a buff icon with its name and text. In towns they rest. A belt put on wakes at once, but not before the rest of the last one is over.
- The Debt and the Last Breath know Hits of monsters only, not damage over time. The Echo counts what your Hits took from Life and Energy Shield, and repeats it before the next target's resistances.
- Minions gain nothing from Ruin, the Hourglass and the Pendulum, and a weapon with a Crucible passive tree of its own damage modifier replaces them.
- Belts of versions 0.1.0 and 0.2.0 were for tests: they load, and do nothing.
- As with every mod that adds items, LocalExile does not load a character that carries one after the mod is removed. Throw the belt away first.

The belt drops from nothing yet: it is meant for the league's boss, which does not exist.

## Commands

- `/girdle` drops an unidentified belt at your feet; `/girdle 3` one with three Faces; `/girdle echo die` one with these.
- `/girdle turn` wakes the Faces of the belt you wear; `/girdle turn echo die` wakes these instead, any one to three of the thirty.
- `/girdle faces` lists their names.

The setting `testCommand` turns all of them off.

## Building

[tools/reliquary-items](../../tools/reliquary-items)`/make_items.py` makes the client's rows, the texts and `Server/ItemRows.cs` from one list. The Blender scripts beside it render the pictures. The mod needs its client half, with the rows, texts and pictures in `client-assets/`, which is not in this repository: without it the game does not know the belt.
