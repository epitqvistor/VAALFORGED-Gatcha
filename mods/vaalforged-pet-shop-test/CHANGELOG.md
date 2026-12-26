# Changelog — Pet Shop Test

## [0.25.0] - 2026-12-26

### Added
- The Hollow Reliquary as a hideout decoration. It is in the decorations list of the hideout's edit mode under that name, every account has it, and it is
  placed, turned, kept and removed as any other. It is a row of its own in the game's tables, made from the stock Karui Well's.
- A click on it opens a talk: the game darkens, the Reliquary comes close, and it offers Pact Seals.
- A shop with seven unopened Seals: four Magic, two Rare and a Mythical one. Each is sold once and is then out of stock, which is saved with the
  character. **Refresh** fills the shelf again for 2 Divine Orbs. A Magic Seal costs 10 Chaos Orbs, a Rare Seal 30, a Mythical Seal 5 Divine Orbs (it asks for a second click).
  What is inside is rolled by the server half when it is paid for: a magic Lesser Drake Seal; a rare one, in 12% a Twin Oath and in 8% a Codicil instead;
  a Mythic Seal, of which there is one so far. Orbs are taken from the inventory first, then from the stash.
- Settings `magicPrice`, `rarePrice`, `mythicPrice`, `refreshPrice`, `twinOath` and `codicil`.
- `/hollow shop` opens the talk anywhere, for testing.

### Changed
- Both halves must be updated together, and the server started anew: the decoration is in the tables it reads when it starts.

## [0.24.1] - 2026-12-26

### Fixed
- The Reliquary did not open when it was clicked, and the client half was switched off after it. The picture of the flames on the shelf (0.23.0) was 4560 pixels
  wide, and LECE takes no more than 4096. It is laid out 3800 x 1500 now, and the simulator refuses such pictures as LECE does.

## [0.24.0] - 2026-12-25

### Added
- The Hollow Omen, a burning sign of thorned iron among the eight tiles of the Reliquary. When the light stops on it, the draw grants two or three rewards
  at once: the sign breaks, the veil tears open through the cube, and the rewards come out of it and land on the shelf one after another. With its own sound.
- Setting `omen`: the chance of every new tile to be it, 4% by default. Never two at a time.
- `/hollow omen` puts it among the offers, for testing.

### Changed
- Both halves must be updated together.

## [0.23.0] - 2026-12-25

### Added
- When the Thornbound Bride multiplies the rewards of a Reliquary, its window shows it: her horned keeper looks in from above out of dusky smoke
  and opens its burning eyes, rose petals fall, and one reward after another takes golden fire and carries x2 or x3. With its own sound.
- `/hollow times <1-3>` sets the multiplier of the current Reliquary, for testing.

### Changed
- The Bride multiplies once, when the Reliquary is first opened, so that it is seen before the first draw. Opening the window again does not roll again.
- Her levels: a chance to double the rewards at levels 1 and 2, to triple them from level 3. The second chance, from level 3, doubles; from level 5 it
  triples as well. At level 6 the first chance is 30%. Her texts say the same.
- A draw in the window: the light has a trail of strands, the tile it stops at bursts in flames, its light streams into the cube, which answers with a
  ring of fire, and the reward lands with a wisp of fire.
- Both halves must be updated together.

## [0.22.0] - 2026-12-25

### Added
- The Thornbound Bride, a legendary drop pet for The Hollow Reliquary, with its own banner, The Hollow Bride. Its preview: claws lift the Reliquary out of
  the dark, the cube slides open, a doll is let down on chains, and the creature binds her to itself with thorns and roses. With its own music and a voice.
- Its bonuses work while it is in a drop slot: 20% increased Quantity of Hollow Shards, 20% increased Quantity of Scarabs, 15% increased Quantity of
  Items (18% from level 2, 21% from level 4), and a 22% chance that rewards claimed from the Reliquary are doubled, half of the time tripled.
  From level 3 there is a second chance, which always triples from level 5; at level 6 the first chance is 30% and always triples.
- The chat says when claimed rewards were doubled or tripled.
- A ghost girl walks beside the character for it.

### Changed
- The banner list is closer together, to make room for the ninth banner.
- The list of drop pets in My Pets has four columns, to hold more than twelve.
- Both halves must be updated together.

## [0.21.2] - 2026-12-25

### Changed
- Claimed rewards fall when the Reliquary's window is gone and the map is back, no longer behind the end of its animation.

## [0.21.1] - 2026-12-25

### Changed
- The Reliquary hovers higher, with its whole entrance, and is 30% larger. On a slope it stood partly in the ground.
- The seal and the swirl of its entrance follow the terrain.
- It glows more, and its name is above it, no longer across it.

## [0.21.0] - 2026-12-25

### Added
- The Hollow Reliquary is an object of its own in the world: eight carved blocks with gold corners that hover, turn and glow from within, with its
  name over it. Before, a stock map device stood in for it.
- Its entrance after the boss: a spark flies from where the boss fell, a seal burns into the ground, a cage turns round a dark cube among
  splinters, all of it falls into a flash, a small Reliquary rises in a pillar of light, then breaks open to its full size and closes. With its own sound.
- Setting `ownReliquary`. Off: the stock map device stands there as before.

### Changed
- New table rows: the server must be restarted, not only reloaded. Both halves must be updated together.

## [0.20.0] - 2026-12-25

### Added
- The window of The Hollow Reliquary. A click on the cube opens it: eight offerings around the cube, a draw costs 8 Hollow Shards, a light runs
  round the tiles and stops on one. What it stops on goes to the shelf and a new offering takes its place. Auto Draw goes on by itself.
- Offerings: currency, uniques, divination cards, scarabs and Seals, with their chance under the mouse. Tier 0 is rare but possible.
- The golden tile tears the veil open: one draw from eight rare offerings, at no cost.
- The Red Skull: each new offering has a 1% chance to be one. If the light stops on it, everything unclaimed is gone and the Reliquary ends.
- Claim Rewards: the haul lies on the ground beside the Reliquary, seen and taken only by its player. Or wager it: 50% to double everything,
  50% to lose it, twice at most. Claiming, or losing a wager, ends the Reliquary.
- Unclaimed rewards are lost with the map. A relog, a portal within the same map or a reload of the mod keeps them.
- The window closes when its player dies.
- `/hollow skull` puts a Red Skull among the offerings, for testing.

### Changed
- The clips are larger than 200 MB together. Both halves must be updated together.
- The decoder of the clips is fast from its first frame on.

## [0.19.0] - 2026-12-25

### Changed
- The Hollow Reliquary: its 60 monsters stand all over the map, each in its own random place, not in five groups. Each one's rarity is its own
  roll: 67% Normal, 25% Magic, 8% Rare.
- They walk about near their place until they notice a player.

### Fixed
- The Normal and Magic ones stood still until a player was 20 cells away, the stock Stoneskins' own range. All of them now notice at 70 cells,
  follow to 135 and attack.

## [0.18.0] - 2026-12-25

### Added
- A first test of The Hollow Reliquary, a league mechanic. Every map gets five groups of its own monsters (8 Normal, 3 Magic, 1 Rare), marked on
  the minimap with small, medium and large green diamonds.
- Hollow Shards come only from these monsters: a Normal one gives 1 with a 25% chance, a Magic one 1 to 2 with a 60% chance, a Rare one always 4
  to 6. They are counted for the character and stay after death, a portal and a relog. At most 40 come along to the next map.
- A counter of the shards at the left side of the screen while the mechanic is in the area. The shards fly there from the slain monster.
- The Reliquary appears near the slain map boss. In this version it only says how many draws the shards are enough for.
- `/hollow`, `/hollow start`, `/hollow cube`, `/hollow give <n>` and `/hollow reset` for testing.
- The monsters and the Reliquary are the game's own for now: Stoneskin Warriors and Flayers, the Magmatic Golem and a puzzle cube.

## [0.17.0] - 2026-12-25

### Added
- Mythic Seals, a fourth kind of Pact Seal, with the unique "Triune Oath: The Stolen Crown": while three of it work on the Pact Page, a slain
  Rare monster gives its modifiers for 60 seconds, as with Headhunter. One or two give nothing. It goes where Greater Seals go and counts
  towards their limit of 4 on the passives.
- When the third begins to work, golden light joins the three, with a sound of its own.
- `/seals give mythic` hands out three of them.

### Changed
- One new client item, modifier and text. The game and the server must both be restarted after the update.

## [0.16.0] - 2026-12-25

### Added
- Pact Page: right-click a passive to open the menu of its Pact Seal. It shows what lies there and the fitting Seals of the inventory, with
  the item's text under the mouse. A click places a Seal or swaps it with the one that lies there; Remove puts it back into the inventory.
- Placed Seals lie on the board as wax, lit while they work and dark while they do not. The panel on the left lists them, too.
- The Codicil Slot behind each main buff, and round a placed Codicil the slots it adds.
- Every third passive has the frame of a notable one: Greater Seals go there, Lesser Seals on the others.

### Changed
- Seals no longer need the chat commands; `/seals give` still hands them out.

## [0.15.0] - 2026-12-25

### Added
- A first proof of the Pact Seals, by chat commands only; there is no window for them yet. Three real items: the Lesser Drake Seal (18
  modifiers, crafted with orbs), the Greater Tortoise Seal with the unique "Twin Oath: The Sunken Gate" (works while two of it are on the
  page), and the Codicil, which is found unidentified and adds 1 to 5 slots.
- `/seals give`, `list`, `put`, `take` and `destroy confirm`. Seals are kept with the character. They change only in a town or a hideout.
- The items use the game's unused item class DONOTUSE1. Destroy all Seals before removing this mod: LocalExile cannot log in a character
  that has an item it does not know.

## [0.14.0] - 2026-12-25

### Added
- Plans in My Pets: twelve named sets of three drop pets. The list under the slots changes the whole set with one click, the pencil renames
  the plan in use (up to 14 letters). Battle pets belong to no plan.
- Auto Switch Settings (the gear): a plan for each of thirteen triggers. Maps, Heists and the Azurite Mine count on entry; Rituals,
  Incursions, Expeditions, Essences and Strongboxes when their object is clicked and reached; an Ultimatum with its first round; Delirium,
  Breaches, Abysses and the Sacred Grove when the character comes near. A plan stays until the next trigger; Empty changes nothing.
- Main Screen Display: the plan in use on the game screen, under the buffs. It can be switched off.
- Plans, names and settings are saved per character in `data/mods/vaalforged-pet-shop-test/plans/`.

## [0.13.1] - 2026-12-25

### Added
- The finished pictures of the Bulwark Tortoise: entrance, banner, card, panels and its path on the Pact Page (0.12.0 and 0.13.0 had only a part of them).

## [0.13.0] - 2026-12-25

### Added
- Pact Page: hold the left mouse button on an empty place and drag to move the board. It glides on a little when let go, and a double click
  on an empty place brings it back to the middle.
- Pact Page: the windows at both sides can be folded away with the handle at their edge, the one of the game's own inventory.

## [0.12.0] - 2026-12-25

### Added
- A third battle pet, the Bulwark Tortoise, for Armour, Energy Shield and Elemental Resistances: its own entrance at 60 pictures a second
  (a storm of arrows, fire, frost, lightning and a burning rock break on its shell and its ward), sound, card, banner (Against the
  Storm), walking model, and its path on the Pact Page with the main buff Unbroken Shell. **Its bonuses are text only so far.**

### Changed
- The shop's banner tabs are a little lower and closer together, so that eight fit above My Pets.

## [0.11.2] - 2026-12-25

### Changed
- Pact Page: 30 Pact Points instead of 10, so the whole path of all three battle pets can be allocated at once.

## [0.11.1] - 2026-12-25

### Fixed
- The Bladeforged Lion's entrance: after the landing its paws hung in the air, and one sank into a slab. Every leg now bends at its joints
  so that all four paws stand on the stone, and the paving under them is flatter.
- The Forged for War banner shows the lion on the ground, before a wider background instead of a mirrored one.

## [0.11.0] - 2026-12-24

### Added
- A second battle pet, the Bladeforged Lion, for Attack Damage, Attack Critical Strikes and Attack Speed: its own entrance at 60 pictures a
  second, sound, card, banner (Forged for War), walking model, and its path on the Pact Page with the main buff Mane of Blades.
  **Its bonuses are text only so far.**
- The Pact Page lists the passives of the battle pet the mouse was on last, so that two equipped pets can both be read.

### Changed
- The shop's banner tabs stand a little closer together, so that seven fit above My Pets.

## [0.10.3] - 2026-12-24

### Fixed
- The icon of Withering and its text were placed from the screen's corner instead of their own window's, so they were cut off and never seen.

## [0.10.2] - 2026-12-24

### Fixed
- The icon of Withering stood on top of a flask's icon: the game's row holds the flask effects too, and they are counted now.

## [0.10.1] - 2026-12-24

### Fixed
- The icon of Withering did not show in the game. A panel that LECE reports open all the time no longer hides it, and it always stays on the
  screen. The log says where it stands and why.

### Changed
- The icon has the frame, the size and the distance of the game's own buff icons.

## [0.10.0] - 2026-12-24

### Added
- The Withering Drake's bonuses work while it is equipped: its passives, and with the whole path Withering. A hit or skill of the character
  that inflicts Withered adds 15 more stacks (20 at level 6, where the limit is 20). Level 2 and 5 raise the effect of Withered, level 3 and
  6 give more Chaos Damage to the character's gem skills, level 4 penetrates Chaos Resistance, and level 6 grants the Level 21 Despair skill.
- An icon of Withering behind the game's buffs at the top left, with its text under the mouse.
- For testing: a click on a battle pet's level ring goes to the next level, and the drake starts with its whole path allocated.

## [0.9.4] - 2026-12-24

### Changed
- At level 6 the Withering Drake also grants the Level 21 Despair skill. Text only, as all bonuses so far.

## [0.9.3] - 2026-12-24

### Changed
- Every pet's panel has a new layout: the level in a ring of six parts beside the name, one lit for each level, then Pet Overview, Pet
  Effect and Upgrade Rewards. My Pets and the shop's preview use the same one.

### Fixed
- The Withering Drake's card, banner and preview in the shop still had its old bonuses. They now say the same as My Pets, and Withering can
  be clicked in the preview too.

## [0.9.2] - 2026-12-24

### Changed
- The panels, slots and buttons of My Pets and of the shop's previews are a fifth smaller, so more of the pet shows.

## [0.9.1] - 2026-12-24

### Changed
- At level 6 Withering also raises the limit of Withered from 15 to 20 stacks, and its window says so. Text only, as all bonuses so far.

## [0.9.0] - 2026-12-24

### Added
- Withering: the Withering Drake's main buff. While you have it, you inflict 15 additional stacks when you inflict Withered. A click on the
  word in the pet's text, in Active Effects or on the Pact Page opens a window that says so; beside the main passive's text it shows by itself.

### Changed
- A battle pet's text has three parts: overview, pet effect and upgrade rewards. The drake's rewards strengthen its main buff: 25% more
  Chaos Damage at level 3, 5 more stacks and a further 10% more Chaos Damage at level 6.

## [0.8.1] - 2026-12-24

### Changed
- Pact Page: only the last passive, the main buff, is large. The nine before it are small, of one size and evenly spaced.

## [0.8.0] - 2026-12-24

### Added
- Pact Page for the battle pets, opened from the emblem beside Battle Pets in My Pets: three places in the middle and a path of ten
  passives from each, ending in the pet's main buff. Ten Pact Points to allocate along the path, with Auto Allocate and Reset; light runs
  along the lines, texts show under the mouse, and the game's own passive tree sounds play. The Withering Drake has its ten passives.
  The points last until the game closes and the bonuses do not work yet.

## [0.7.0] - 2026-12-24

### Added
- Withering Drake in the shop: its own banner, Scales of Decay, with its preview at 60 frames a second, and its card in the draws.

### Changed
- Previews in the shop load in the background, so opening one does not stop the game for a moment, and only one is kept in memory.

## [0.6.0] - 2026-12-24

### Added
- Withering Drake, the first battle pet: a Legendary for Chaos Damage. A swarm of black scales flies in, closes into the drake,
  loses it again, passes the camera, closes out of a cyclone, and bursts open from its wings; then it breathes chaos over the stones. Own sound, and the
  first preview at 60 frames a second.
- The three battle pet slots in My Pets are open, with their own list. The drake walks beside the character while it is equipped.

### Changed
- Up to six pets walk beside the character. Active Effects makes its rows smaller when six pets would not fit.

## [0.5.1] - 2026-12-24

### Fixed
- The window and both menu rows were missing in 0.5.0: LECE looked for the server module "Cosmetics" among the client mods and
  did not load the client half. The mod no longer names it as a dependency; LocalExile's Cosmetics module still walks the pets.

## [0.5.0] - 2026-12-24

### Added
- Baby Vaal Oversoul, Madness Propagator and Breach Core walk beside the character while they are equipped, up to three at once,
  with the game's own models of these pets. They come back after an area change. The other pets say that they do not walk yet.

### Changed
- My Pets starts with these three equipped.

## [0.4.0] - 2026-12-24

### Added
- My Pets window, opened from its own row in the HUD menu or from the shop: three drop pet slots, a list of all twelve pets,
  Equip, Unequip and Change, the chosen pet with its entrance in the middle, its level bonuses, and Active Effects for all
  equipped pets. Three battle pet slots are shown locked. The bonuses do nothing yet and the choice is not saved.
- Pets drawn in the shop raise that pet's level in My Pets until the game closes.

### Fixed
- The preview animations are released from memory when the window closes.

## [0.3.1] - 2026-12-24

### Changed
- Abyss Core, Madness Propagator and Baby Vaal Oversoul each have a sound of their own instead of sharing one kind of
  impact: souls, voices and flame; the pull of a black hole, wet limbs and breaking mirrors; servos, iron and stone.

## [0.3.0] - 2026-12-24

### Added
- Animated previews with sound for the other three legendary pets, each with an entrance of its own: Madness Propagator is
  drawn out of a black hole, Baby Vaal Oversoul is put together in the air from its parts and strikes the floor, Abyss Core
  burns into being inside a ball of souls.
- The Preview button is on every banner that has a pet of its own.

### Changed
- The level bonuses in the preview read "Breaches appear" and "Delirium appears".

## [0.2.2] - 2026-12-24

### Changed
- Breach Core preview: the hands break out of cracked, raised rock lit from below; the bursts are smoke, torn discharges and
  short sparks instead of straight white lines; the bands around the hand are torn energy; the floating stones are real rock.

## [0.2.1] - 2026-12-24

### Changed
- The Breach Core preview is rendered at 2560 x 1440 instead of 1920 x 1080, with fine skin detail on the hands.

## [0.2.0] - 2026-12-24

### Added
- The shop screen with five banners, Single Draw and 10 Draws. The menu row now opens it instead of the bare table.
- Ten draws in a row, ending with all the cards on the table. Continue and Back plaques, a Skip button.
- Breach Core preview with an animated Breach behind it and a softer sound.
- Upload time in the log line written after each opening.

### Changed
- Card openings and the table are rendered at 2560 x 1440 instead of 1280 x 720.
- Escape goes back one step instead of always closing the window.

## [0.1.0] - 2026-12-24

### Added
- Pet Shop row in the HUD menu, the candle-lit table window and card openings with sound. Test only: no currency, pets or saves.
