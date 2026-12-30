# Testing

## The rest of the circle "The Hollow" (0.42.0, 2026-12-30)

| Check | Result |
|---|---|
| Server test, parts hollow, pets, cube, tree, draws, effects, bride (`tools/server-test`): all passed | PASS |
| Server test, part shop, with the merged tables of `shopcube` | PASS |
| Workspace validator: both halves build; errors for the size over 64 MB and because it checks against LECE 1.5.0, as before | WARNING |
| Installed 2026-12-30, files compared | PASS |
| In game, with `vaalforged-map-device` 0.6.0 | NOT TESTED |

## No walking pets (0.40.0, 2026-12-30)

In the game still to be looked at: no pet stands beside the character in the hideout or a map, also after a portal and after Equip; the Withering icon and the bonuses of the Withering Drake and the Thornbound Bride still work.

## My Pets from the player's own game (0.36.0, 2026-12-28)

Checked outside the game: `sim ... pets early` and `pets late` choose slots, open the lists, equip and take off, open the effects and go to the shop; `plans` names plans and sets their triggers. Seen at 1920 x 1080, 2560 x 1440 and 3440 x 1440 and compared with the old pictures (`OLDART=1`). In the game still to be looked at:

- My Pets opens without a stutter and looks as before, with sharp letters;
- lists, buttons, level rings and the underlined buff names lie where they should;
- the plans' list, the window for a plan's name and the Auto Switch Settings;
- the small display of the current plan on the game screen.

## The shop from the player's own game (0.35.0, 2026-12-28)

Checked outside the game: `sim ... shop` goes through every banner, the hover looks, the way to My Pets and back, and a change of the screen's size, at 1920 x 1080, 2560 x 1440 and 3440 x 1440. In the game still to be looked at:

- the client's log says "the pictures from the game are ready" soon after the start, and the game does not stutter there;
- the shop opens without a stutter, looks as before, and its letters are sharp;
- the scene, the mist and the card move calmly, and switching banners quickly leaves nothing behind;
- a draw, a preview and My Pets lead back to the shop.

## The Pact Page from the player's own game (0.34.0, 2026-12-28)

Checked outside the game: `sim ... art` makes all 255 pictures from extracted game files; `pact`, `seals`, `stall`, `tree`, `pets` and `plans` run without a missing file. `OLDART=1` shows the page with the old pictures for comparison, `GAMEFILES` names the folder of the extracted files. In the game still to be looked at:

- the client's log says "the pictures from the game are ready" soon after the start, and the game does not stutter there;
- the page, its tips, the Seals' menu and the plan names look as before;
- its five sounds play: opening, a small passive, a notable one, a main buff, and giving points back.

## The forged plate (0.33.0, 2026-12-26)

Checked outside the game with `sim/cube.sh` (all parts, 1920x1080 and 2560x1440). In the game still to be looked at:

- a single Draw: the gold runs without a stutter, stops where the reward is, and the sound fits it;
- Auto Draw, also over a Red Skull;
- rewards of odd shapes (two-handed weapons, flasks, belts) in the small sockets;
- x2 and x3 with the Thornbound Bride, and her keeper before the plate;
- the golden tile, the Hollow Omen, the Red Skull, a wager, and claiming.

## The Reliquary's upgrades (0.29.0, 2026-12-26)

Not tested in game yet. Outside the game, against LocalExile 0.9.1 and LECE 1.8.1:
- `servertest tree, draws, hollow, cube, pets, shop, bride, effects`: the rules of the tree, saving, every built node, the odds with the strongest trees.
- `sim/tree.sh` at 1920 x 1080, 2560 x 1440 and 3440 x 1440: the window with a server that follows the real rules; `sim/cube.sh`, `stall` and `seals`.

What to look at in the game:
0. (0.30.0) The window lists what a rebirth needs, and the number of Voidstones is that of the Atlas. `/hollow gathered 10000` gives the shards.
0. (0.29.1) With all twelve chance nodes of The Door every new map has the Hollowed.
1. **Upgrades** in the talk of the Reliquary opens the tree, and it moves and zooms smoothly.
2. Hollow Shards picked up in a map raise the points.
3. An applied tree is there after a relog and after a restart of the server.
4. A node of each of The Hollowed, The Hand, The Offerings, The Omens and The Grave is felt in the next map.
   Dead Man's Hand: only cards on the tiles, and after each Draw all of them are new and one more Red Skull lies there.
5. The Long Fast: the first ten Draws in a map cost nothing.
6. A rebirth keeps the points above 20 and the Hollow Point.
7. Two players with different trees in one map.
8. Two maps open at once: back in the first one its Reliquary is as it was left, and The Long Fast gives no new free Draws.

## Rare Seals (0.28.0, 2026-12-26)

Not tested in game yet. Outside the game:
- `servertest cube`, 300,000 maps of six draws: any Seal or Codicil once in 6.1 maps, each Mythic Seal once in about 330, anything T0 once in 358, a Divine Orb once in 55. `hollow`, `pets`, `shop` passed too.
- The window's simulator: all eight parts; a Seal's tile glows up when it comes, the veil lights up when the light stops on it, no late frames.
- LECE's installer keeps every installed setting, so `deploy_mod.ps1 -Install` now gives settings that were never changed their new defaults. Tried on copies.

## The start of the game (0.27.2, 2026-12-26)

- 0.27.1 stopped the game with "Encountered an invalid description override". `python tools/check_descriptions.py <folder with the game's Metadata>` now finds that before an install.

## Limited to: 1 (0.27.1, 2026-12-26)

- `servertest`: with one Seal of Charges on the page a second is refused, whatever its kind, on a passive; another kind may take its place; Seals without Charges are not limited.
- `sim seals, stall`: "Limited to: 1" stands above the item level in the mod's own item text.
- Not seen in the game yet: the line in the inventory's item text, below the Charges.

## The Threefold Flame (0.27.0, 2026-12-26)

- `servertest`: two of it give nothing, also with a Stolen Crown as the third; three raise the maximum of each kind of Charges by 1; a fourth does not fit; it is saved and read back.
- `servertest cube` and `shop`: each of the two Mythic Seals comes once in about 290 maps, and is about half of the shop's Mythical Seals.
- Not seen in the game yet: the picture in the inventory, the item's text, the coloured light between three of it.

## One kind of Charges on a Lion Seal (0.26.1, 2026-12-26)

- `servertest effects`: each of the three new modifiers raises the maximum of its own Charges by 1 and of no others; the old one of saved Seals still works.
- `servertest`: of 1,200 Lion Seals none has two kinds of Charges or the old modifier, and about a fifth has one kind. `cube` and `shop` passed as well.
- Not seen in the game yet: the new lines on a Seal from `/seals give rare`, and the character with older Seals logs in.

## Found Seals (0.26.0, 2026-12-26)

Run without the game, against LocalExile 0.9.1 and LECE 1.8.1:

- `servertest effects`: a Seal with each of the 22 modifiers alone goes on the page, and LocalExile's own code does what the line says, not without the Seal
  and not after it was taken out. Chances were set to 100 for that; the 20% of Onslaught was measured over 20,000 kills. A whole kill gives Phasing and Life.
- `servertest`, `cube`, `shop`, `bride`, `hollow`: all passed. One and two modifiers, no orb changes them, the limit of two alike, 9 and 4, saving, old Seals.
- `sim seals, mythic, pact, stall, cube`: the window, the shop's reveal and the Reliquary show the new Seals.

Not seen in the game yet:

1. Log in with the character that has old Seals: it enters, and they are there.
2. `/seals give magic` and `/seals give rare` in the hideout: tooltips, pictures, and a Chaos Orb is refused.
3. Place some and fight: the buffs of Onslaught, Phasing, Elusive and Tailwind show, enemies explode, attacks fire one projectile more.
4. A third Seal with the same modifier is refused with a message.
5. Buy a Magic and a Rare Seal in the Reliquary's shop: the reveal shows them.

## In game

- 2026-12-24, 0.1.0, LECE 1.8.0, DirectX 12, 2560 x 1369: the menu row, window, plaques and sounds worked. One opening in the
  log: no frame skipped, 4.7 ms to decode, slowest game frame 42 ms. The player's verdict: no shop screen first, blurry.
- 2026-12-24, 0.2.0, same setup: shop, openings and preview worked. In the log no frame skipped at 2560 x 1440, 16 ms to decode,
  2 ms to upload, slowest game frame 21-37 ms. The player's verdict: the 1920 x 1080 preview looks blurry.
- 2026-12-24, 0.2.1, same setup: the hands are sharp. The player's verdict: the burst, the bands and the ground look artificial
  next to the hands, and the wrists look cut off flat at the ground.
- 2026-12-24, 0.2.2, 2560 x 1440: preview works. In the log no frame skipped, 20.6 ms to decode, 1.7 ms to upload, slowest game
  frame 38 ms. The player's verdict: looks fine, but 30 frames a second is not smooth enough. To do later: 60.

## Outside the game (0.2.0, 2026-12-24)

- `dotnet run --project ../tests -c Release`: 156 frames of 2560 x 1440 shown in 5.26 s, none skipped, 15.5 ms to decode one.
- `dotnet run --project ../sim -c Release`: the real client half clicked through against a stand-in for LECE.

## The Hollow Omen (0.24.0, 2026-12-25)

Not tested in game yet. Outside the game: `servertest` (parts `cube`, `hollow`) checks the chance, two or three different rewards for one draw, and that a new
offer takes its place; `sim` (part `omen`) checks the window with two and three rewards, with x1 to x3, with a full shelf, with Auto Draw, and when it is left midway.

1. `/hollow start`, `/hollow give 200`, `/hollow cube`, open the Reliquary, then `/hollow omen`: the sign is on a tile, its cracks glow and fade.
2. Draw until the light stops on it: the sign breaks, the veil tears, two or three cards come beside the tiles and all of them land on the shelf.
3. The draw cost 8 shards. Claim: all rewards are there.
4. With `/hollow times 3` before it: the cards carry x3, the sign does not.
5. Auto Draw goes on after it.

## The Thornbound Bride in the Reliquary's window (0.23.0, 2026-12-25)

Not tested in game yet. Outside the game: `servertest` (parts `cube`, `hollow`, `pets`) checks the chances at every level, that the multiplier is rolled
once and kept, and that claimed rewards are multiplied; the simulator (`sim/cube.sh 1920 1080 gaze`) walks through the window with x2, x3 and without.

1. `/hollow start`, `/hollow give 200`, `/hollow cube`, then `/hollow times 3`, and open the Reliquary: the keeper comes, the petals fall, the tiles take fire
   and carry x3. The golden tile and the Red Skull do not. A draw is possible at once.
2. Close and open it: still x3. Claim: the chat says that the rewards were tripled, and three times as much lies on the ground.
3. `/hollow times 2` shows x2, `/hollow times 1` nothing of all this.
4. The client's log line "Reliquary: clips" names skipped frames and the slowest game frame.

## The Thornbound Bride (0.22.0, 2026-12-25)

Tested without the game: the bonuses of every level through the server's own hooks (`servertest`, part `bride`), and a claim that is tripled (part `cube`).
In game, not tested yet:

1. Pet Shop, banner The Hollow Bride: the picture, Preview with sound to the end and through the loop, Replay, Close.
2. My Pets: equip it in a drop slot. The panel's text fits, also at level 6 and under Active Effects.
3. `/hollow start`, kill the marked monsters: the counter rises by more than before. `/hollow cube`, draw, claim: sometimes the chat says that the
   rewards are doubled or tripled, and that many lie on the ground.
4. Draw cards until its card comes: the opening, and the card in the summary of ten.

## The Hollow Reliquary in the world (0.21.0, 2026-12-25)

Checked outside the game:
- Server: the object is the mod's own type, its parts are those of the stock object, it is placed, clicked and opens the window. Client and server
  compute the same hash for the type; the rows merge into the stock tables.
- The model was read back from the game's files with both clips; the pictures are drawn from that, not from the game.

Seen in game (0.21.0, a clip of the user on Dunes): the Reliquary appears after the boss with its whole entrance and its name, the client goes on.
It stood partly in a slope, looked small and dark, and its name lay across it: changed in 0.21.1, which is not seen in game yet.

0.21.2, not seen in game yet: rewards fall only when the window is gone, after its end and also when Escape closes it early.

To check in game, first of all on a slope:
1. A map, the boss, or `/hollow cube`. Does the Reliquary appear, does the client stay alive?
2. The entrance: does the spark come from the boss's side? Does everything glow, are the surfaces lit from the right side (not inside out)?
3. Does it go on hovering when the entrance is over? Is its name over it, does the click open the window?
4. Is the sound in time, is its loudness right?
5. Walk far away and come back: the entrance may play again, since the client makes the object anew.
6. If it fails: set `ownReliquary` to off, restart the server; the stock object stands there again.

## The window of the Hollow Reliquary (0.20.0, 2026-12-25)

Without the game:

- `servertest cube hollow pets`: all passed. Drawing, wagering, claiming, the skull, relog between draw and claim, two players at one cube, an old
  turn, a saved reward that no longer exists.
- `sim/cube.sh`, at 1920 x 1080 and 2560 x 1440: the real client half against a stand-in for the server. The light ends on each of the eight places,
  ten clicks send one wish, the golden round, the skull, both ends of the wager, claim, no answer, refusals, unsound messages, the area left in
  the middle of a draw, closing during every clip. No picture and no sound is left behind.
- Six draws with a golden round at 2560 x 1440: no frame skipped in three runs, 25 ms to decode one on four threads.

Not verified in the game:

1. `/hollow start`, `/hollow cube`, `/hollow give 200` are the quick way. Click the cube: the window opens out of black.
2. One draw. Then Auto Draw, stopped with a click. Is it smooth? The log has a line `Reliquary: clips ...` after closing.
3. The golden tile. Then `/hollow skull` and draw until the light stops on it.
4. Claim Rewards, Wager: once won and once lost.
5. Claim with a full inventory: the loot lies on the ground, with names and the filter's sounds, also Seals.
6. Draw, log out and in again within the map: the haul is still there. The same through a portal to the hideout and back.
7. Leave the map without claiming: the next cube is empty.
8. Escape in the middle of a draw, then open it again: what was drawn is on the shelf.
9. Die with the window open: it closes, and the choice where to resurrect can be used.
10. Sync the mod in an open map after a draw: the haul is still there, and the monsters still give shards.
11. With the Drop mod: a unique set to "Never drop" stays away.

## The Hollow Reliquary, all over the map (0.19.0, 2026-12-25)

The player's test of 0.18.0: the monsters came in groups and stood still. The server's log shows the mechanic, the boss, the cube and clicks on it
working in Dunes.

Without the game: `servertest` 202 checks passed (`hollow` 37). New: places over all four quarters of the map and at least 25 cells apart, mixed
rarities, strolling on free ground within 47 cells of their place, and LocalExile's own AI pass sends each rarity after a player at 60 cells but
not at 90. The stock Stoneskin did not react at 60 cells, which was the fault.

Not verified in the game: how strolling looks, whether 70 cells feels right, and points 2, 3 and 5 below. A monster more than about 160 cells
from every player stands still, like all of the map's: the game's client does not move it there.

## The Hollow Reliquary, first test (0.18.0, 2026-12-25)

Without the game:

- `servertest`: 191 checks passed, 26 of them new: five groups on free ground and apart, shards by rarity, none from other monsters, never twice,
  the Reliquary after the boss in either order of LocalExile's events, 40 shards at most to the next map. The words `pets` and `hollow` after
  the two paths run its two parts, which may run side by side.
- `sim hollow`: the counter, flying shards, forty kills at once, hidden behind the stash, unsound messages, gone in the next area.

Not verified in the game:

1. Open a map. The counter shows 0 under the plan display. `/hollow` tells how many of the 60 monsters are left.
2. The minimap: green diamonds. Do they show from far away or only near the player? Are the three sizes easy to tell apart?
3. Kill a group: shards fly from the bodies to the counter, and the number matches. Kill ordinary monsters: nothing.
4. Kill the boss: about a second and a half later the cube stands near it, on free ground. Click it: a chat line with the number of draws.
5. Go through a portal and back, die, and log in again in the map: the number and the cube are still there.
6. If something fails: `/hollow start` puts the monsters into the area, `/hollow cube` the cube beside you.

## Mythic Seals (0.17.0, 2026-12-25)

Without the game:

- `servertest`: 165 checks passed. One and two Mythic Seals steal nothing from a slain Rare monster; with three LocalExile's own Headhunter code
  gives the monster's three modifiers for 60 seconds, and then they end. A Magic monster gives nothing. It stops with a passive not
  allocated and with a Seal taken out; it works from a Codicil's Greater slot; limits; saving.
- `sim mythic`: the menu, item text, the joining light, one bell when the third begins to work and none when the page is opened again.
- The rows of the older Seals are unchanged.

Not verified in the game:

1. Restart the server and the game after installing. `/seals give mythic` in the hideout; look at the icon and the text of the item.
2. Allocate the passives, place all three on notable passives: the light and the sound come with the third.
3. Kill a Rare monster in a map: its modifiers appear as a buff for 60 seconds. Take one Seal out and try again: nothing.

## The Seal menu (0.16.0, 2026-12-25)

Outside the game:
- `servertest`: 143 checks passed. Through the window's messages: the clicked Seal is placed, two change places, limits, Codicil slots, wrong
  kinds, unsound messages, no change outside a town, twenty wishes at once.
- `sim seals`: the menu, item texts, wax and Codicil at 1920 x 1080.

In the game (not done yet):
1. In the hideout `/seals give`, then My Pets, Pact Page, right-click a passive: the menu opens beside it with the fitting Seals.
2. Place, swap and remove a Seal; look into the inventory after each.
3. Identify the Codicil, place it behind a main buff the pet has reached, and put a Seal in one of its slots.
4. In a map the menu opens, but says that Seals change only in a town or hideout.

## Pact Seals (0.15.0, 2026-12-25)

- `servertest` (server half only, no game): 18 modifiers and no others from orbs, 3 to 4 modifiers on a rare one, Codicils refuse orbs but
  are identified, places, limits, one and two Twin Oaths, replaced passives, saving, a full inventory, destroying: passed.
- `nativemods merge` with every installed mod: ids and hashes of the merged tables equal the server's.
- In game: not tested yet. To check on a new character, with nothing put into the stash: icons and names; the tooltips' lines; orbs and the
  Scroll of Wisdom; dropping and picking up; a relog; the numbers on the character panel; `/seals destroy confirm` at the end.

## In-game checklist

1. The Pet Shop row opens the shop; the six banners switch; the buttons glow under the mouse.
2. Preview on each of the five featured banners (Scales of Decay, the Withering Drake's, is new in 0.7.0 and not tested in game yet) (new sounds in 0.3.1, not tested in game yet), with Replay and Close: smooth, sound in step, nothing harsh in the sound, no visible jump where it loops.
3. Single Draw and 10 Draws: openings are smooth and sharp, the sound lands with the card. Note the LECE log lines
   (`skipped`, `upload`, `slowest game frame`).
4. After ten draws all cards lie on the table and grow under the mouse; Continue draws again; Back returns to the shop.
5. My Pets (new in 0.4.0, not tested in game yet): both menu rows show; slots, list, Equip, Unequip, Active Effects, Back and Escape
   work; switching pets does not stutter, also the first time; sounds stop when another pet is chosen.
   Pact Page (new in 0.8.0, not tested in game yet): the emblem opens it; allocate, take back, Auto Allocate, Reset, the texts, the
   sounds, an empty place, Back and Escape. New in 0.13.0, not tested in game yet: dragging the board, the glide, the double click, the
   handles that fold the side windows away (simulator: `board`). Outside the game: the simulator's `pact` scenario walks through all of it.
   Withering (new in 0.9.0, not tested in game yet): the word lights up and opens its window in all three places; a click elsewhere and
   Escape close it. Outside the game: the simulator's `word` scenario.
   The drake's bonuses (new in 0.10.0, not tested in game yet): with the drake equipped the icon (did not show in 0.10.0, reworked in 0.10.1)
   stands right behind the game's buffs, in a frame like theirs; the client log's "Withering icon" lines say what LECE reported;
   its text opens under the mouse, and it hides behind panels and leaves with the drake; the character's stats change with the drake,
   its level and its passives; a skill that inflicts Withered shows 15 stacks at once, 20 at level 6; at level 6 Despair is on the
   bar, can be moved, costs 34 mana and curses on the ground and on a monster; it leaves at level 5. Outside the game: `servertest`
   checks all numbers, the stacks and the curse on LocalExile's own code, the simulator's `buff` scenario the icon.
   Battle pet (new in 0.6.0, not tested in game yet): the three battle slots show; the Withering Drake's preview runs at 60 frames a
   second without skipped frames in the log, with its own sound and no visible jump where it loops (about 9 seconds in); a battle slot
   lists only battle pets and a drop slot only drop pets.
6. A click jumps to the hit, Skip to the result, Escape goes back a step; clicks and keys do not reach the game.
7. Changing area closes the window. The game keeps its frame rate after closing.

## 0.14.0: plans, not yet tested in game

1. My Pets: choose a plan in the list, change its pets, choose another and go back. The set follows.
2. Rename a plan with the pencil: type, Enter or Confirm; Escape or Cancel keeps the old name.
3. The gear: give Map and each mechanic a plan, then start each once. The plan on the game screen changes and glows for a moment, and the
   server's log has a line `trigger <name> in <area>`.
4. Restart the game: plans, names and settings are still there.
