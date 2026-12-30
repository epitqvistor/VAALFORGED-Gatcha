# Testing - Vaalforged Map Device (trial)

## 0.6.0 - 2026-12-30 (LECE 1.9.0, LocalExile 0.9.1-beta and the installed server's source): installed 2026-12-30, files compared

| Check | Result |
|---|---|
| Server test on both sources, 206 checks each: every passive can be reached, crowns, masteries and rivals follow their rules, 145 points; all 16 mechanics reach 100%; each of the 70 words of our own is obeyed; what the Abyss gives back, Guardians in a row, in pairs and called again, exchanged, blind and burned cards; Toughness and Damage reach only the monsters they are meant for | PASS |
| Twin Guardians: the population of all 27 arenas a call can open, with and without a second boss | PASS |
| Menu in the stand-in for LECE at 1920x1080 and 2560x1440, 364 checks each, pictures looked at | PASS |
| Client half in LECE's simulated client, 13 checks | PASS |
| `nativemods validate` of LECE 1.9.0: 0 errors, 0 warnings | PASS |
| Workspace validator: both halves build; errors only because it checks against LECE 1.5.0 | WARNING |
| The Hollow circle with `vaalforged-pet-shop-test` 0.42.0, its own server test | PASS |
| Balance in a simulation only: the strategies lie within about 30% of each other; most bargains with Toughness stay below the most profitable choices | WARNING |
| The real client: look and speed of the tree, how hard Toughness feels, two Guardians in one arena, real yields | NOT TESTED |

To see in game:
1. Ctrl+G: the whole tree is on the screen; points spent before are free again (three for a map now).
2. A notable of a circle, then its heart: the mastery opens, one choice can be taken.
3. A keystone, then the crown of its mechanic; a third crown is refused.
4. A map with a bargain that gives Toughness: monsters die slower.
5. "Straight to the Throne": nothing but the map and its boss.

## 0.5.2 - 2026-12-30 (LECE 1.9.0, LocalExile 0.9.1-beta): installed 2026-12-30, all files compared

| Check | Result |
|---|---|
| The Cube in the stand-in for LECE, near, half way and far, at 1920x1080 and 2560x1440, looked at; its film is held only from near and given back afterwards; 272 checks each | PASS |
| Client half in LECE's simulated client, server test, `nativemods validate` | PASS |
| The near view in the real client: smooth, sharp, frames per second | NOT TESTED |

To see in game: Ctrl+G, zoom in on the Cube, watch it turn and open; zoom out and in again quickly.

## 0.5.1 - 2026-12-30 (LECE 1.9.0)

The user saw the portals of 0.4.0 in game: each stood in an opaque black square and looked coarse. FAILED there, remade here.
Cause: the game's graph `Samplers/Basic_FlipbookLoop` passes only the colour of a picture on, never what is see-through. Use it with light that is added, not with `ForceAlpha`.

| Check | Result |
|---|---|
| Every material of the mod parses, its pictures are there, and none pairs that graph with `ForceAlpha` | PASS |
| Exported portal: all faces look the right way, inside the box the game asks for; opening, loop and closing join (gap 0.0) | PASS |
| Server test on both sources with the merged tables that hold the portal row (`device/merge4`), 164 checks each | PASS |
| Client and server half build; `nativemods validate` of LECE 1.9.0: 0 errors, 0 warnings | PASS |
| Workspace validator: errors only because it checks against LECE 1.5.0 | WARNING |
| Look in Blender, whole and near, not in the game's light | PASS |
| Installed 2026-12-30: 113 of 113 client files identical, no other mod changed | PASS |
| Portals in the real game: no squares, order of the layers, brightness, movement | NOT TESTED |

## 0.5.0 - 2026-12-30 (LECE 1.9.0, LocalExile 0.9.1-beta and the installed server's source)

| Check | Result |
|---|---|
| Server test on both sources, 164 checks: points, ways, rivals, Voidstones, refunds; all 16 mechanics reach 100%; our tree is used in our maps in the place of the game's; cards follow the tree; `/mapdevice on` takes a skin off | PASS |
| Menu in the stand-in for LECE at 1920x1080 and 2560x1440, 268 checks each: every page, planning, applying, refusing, search, sums, dragging, zoom, keys, the bar's button | PASS |
| Client half in LECE's simulated client: G and Ctrl+G are ours only while the server says so; no error in the log | PASS |
| LECE warns that G is the game's key too; that is meant, and the key is kept from the game | WARNING |
| `nativemods validate`, merge with the tables of the installed mods, no file of the game in the mod | PASS |
| The Hollow arm with `vaalforged-pet-shop-test` 0.41.0: the note on the map is read and used (its own server test) | PASS |
| The real client: speed of the tree, keys, the Atlas button, whether any other way still opens the game's Atlas | NOT TESTED |

To see in game:
1. `/mapdevice on` with a skin chosen: our device takes its place.
2. G opens the lands, Ctrl+G the tree, also in a town; both close it again. While writing in the chat they write letters.
3. The Atlas button on the bar opens the lands and not the game's Atlas.
4. A click plans a way, "Apply points" takes it, and it is still there after a restart.
5. A map opened with a mechanic at 100% has it.
6. The tree moves smoothly when it is dragged and zoomed.

## 0.4.0 - 2026-12-30 (LECE 1.9.0, LocalExile 0.9.1-beta and the installed server's source)

| Check | Result |
|---|---|
| Server test on both sources, 141 checks each; all 49 maps carry our portals; the device sleeps without portals and stays awake with them | PASS |
| Client half in LECE's simulated client, no error in the log | PASS |
| `nativemods validate`: 0 errors, 0 warnings; the tables merge with those of all installed mods, the portal row is there in every language | PASS |
| Clips: idle and portal loops close, every clip begins where the one before ends (gap 0.0) | PASS |
| Every file the models, materials and effects name is there; every material graph is one of the game's | PASS |
| Look of model, clips and portals in Blender, not in the game's light | PASS |
| Everything the game client does with it: size, light, fire, portals, sound in time, sleep, frames per second | NOT TESTED |

To see in game:
1. Arriving in the hideout with no portals: the talons hold the Cube, nothing burns.
2. Opening a map: talons let go, the Cube rises and comes apart, six cracks run out, six portals are torn open; the sound fits.
3. The portals can be clicked and lead into the map; the way back in the map has the same look.
4. Entering all six portals and coming home: the Cube sleeps again. With portals left: it is awake.
5. The player walks round the plinth and does not stick in it.

## 0.3.0 (2026-12-30): not installed; in game NOT TESTED

On LocalExile's own code (0.9.1-beta and the source of the user's server) and in the stand-in for LECE.

| Check | Status |
|---|---|
| All fights behind the Thresholds, ordinary and uber, open six portals to the right arena at the level shown, and take exactly their keys or one call | PASS |
| Without keys or calls nothing opens; what does not exist is refused | PASS |
| Three Tier 16 maps give a call, a Tier 15 map none; four Synthetes slain open the Cortex once | PASS |
| Five Nightmare Maps: tier 17, level 84, one map item paid, each counts once; no lands, cards or deals on the Eighth Face | PASS |
| Watchers 1 to 3 go with the map; refused when they do not know the player or below Tier 9 | PASS |
| A save of 0.2.1 is read without loss | PASS |
| The server plans the boss in Chimera, Theatre of Lies, Fortress and Ziggurat, six seeds each | PASS |
| Menu at 1280x720, 1920x1080, 2560x1440 and 3440x1440: every page, fight and button; no text outside or on another | PASS |
| A Nightmare Map with modifiers keeps them in the area | NOT TESTED (the test's maps had none) |
| The fights themselves, their drops, splinters and invitations from watched maps, the Voidstones | NOT TESTED |
| Two players at once; the real client | NOT TESTED |

## 0.2.1 (2026-12-30): installed, all files compared; in game NOT TESTED

The user saw 0.2.0 in game at 2560x1440: the menu opens; texts too large and off their middle, cards coarse. The stand-in for LECE did not enlarge letters as LECE does
(`FontScaleMain`); it does now, showed the same fault, and passes with the repair at 1280x720, 1920x1080, 2560x1440, 3440x1440 and 3840x2160.

## 0.2.0 (2026-12-30): installed, all files compared; seen in game by the user, texts and cards wrong

Outside the game, on LocalExile's own code (0.9.1-beta and the source of the user's server) and in a stand-in for LECE that draws the menu as pictures.

| Check | Status |
|---|---|
| 48 maps and the Road open six portals each, at the tier asked for, with the stats of the card that lies on them | PASS |
| Every number a card shows is the number the map gets, on every Face | PASS |
| A completed map counts once, only for the one who opened it; ten give a deal; a land stops at twelve | PASS |
| Mythic cards in 2.0% of 20000 deals; one that lies there is not lost to a deal; never more than three cards on a land | PASS |
| Faces, deck and deals: what is not allowed is refused; broken messages do nothing | PASS |
| Progress saved and read again; five kinds of broken files set aside | PASS |
| The device in the hideouts, as in 0.1.0 | PASS |
| Menu at 1920x1080, 3440x1440, 1280x720: every page and button, Escape, no answer from the server, no text outside | PASS |
| Client half in LECE's simulated client: opens, closes, reloads while open, no error | PASS |
| LECE 1.8.1 `nativemods validate`: 0 errors, 0 warnings | PASS |
| Workspace validator: NC002 only because it checks against LECE 1.5.0; the task it warns of is finished before it is read | WARNING |
| What the league cards bring in a map that is really played (Breach, Legion, Blight and so on) | NOT TESTED |
| Client half built, run in the stand-in (8 checks) and validated against LECE 1.9.0, the version in the user's game | PASS |
| The lands painted anew: every screen drawn at 1280x720, 1920x1080, 2560x1440 and 3440x1440, looked at at 1920x1080 | PASS |
| Cards with the paintings of divination cards: every screen drawn at four sizes, no file of the game in the mod | PASS |
| The menu's speed and its pictures in the real client; two players at once | NOT TESTED |

To see in game: the menu opens and is smooth; a map with a card opens and holds what the card says; after its boss the chat counts the map and the menu shows it;
the deck, a deal, another Face; everything is still there after a restart of the server.

## 0.1.0 (2026-12-30): installed, all files compared; in game NOT TESTED

Outside the game. The server test (`tools/map-device-test`) runs on LocalExile's own code, on copies of the data, with the tables merged by LECE 1.8.1: once on
0.9.1-beta and once on a copy of the source of the user's own server (d0a49a8058 with its local changes). The packets are looked at, not a game client.

| Check | Status |
|---|---|
| All 106 hideouts: our device stands where the ordinary one does; in two of them 5 cells beside it, so that every portal has floor | PASS |
| 3 of the 106 hideouts have no map of their floor in the test: the cell is the ordinary one, the floor under the portals unknown | WARNING |
| None before Kitava; after Kitava it stands at once, also in a hideout already entered | PASS |
| A click sends our window and not the ordinary one; "Use the ordinary map device" sends the ordinary one, once | PASS |
| Both maps open with six portals at level 83; the linear map is made for 12 of 12 random seeds | PASS |
| Refused: unknown map, broken message, too far away, dead, a guest in somebody else's hideout | PASS |
| Moved device stays where it was put; a chosen skin is left alone; setting off and mod removed: the ordinary device on the same cell | PASS |
| Window at 1920x1080, 3440x1440 and 1280x720: texts fit, every button, Escape, cross, no answer from the server, leaving the area | PASS |
| Client half in LECE's simulated client: opens, closes, reloads while open, no error in the log | PASS |
| LECE 1.8.1 `nativemods validate`: 0 errors, 0 warnings; tables merge with those of all installed mods | PASS |
| Workspace validator: 2 errors NC002 only because it checks against LECE 1.5.0 | WARNING |
| Hideout doodad editor, two players at once, controller, other languages | NOT TESTED |
| Everything the game client itself does with the model | NOT TESTED |

To see in game:
1. The device stands in the hideout, on the ground, lit, not too large, and the player walks around it.
2. The mouse over it shows its name; a click walks there and opens our window, never the ordinary one, not even for a moment.
3. Escape and the cross close it; the character does not walk when the window is clicked.
4. "Open portals": the device plays its opening clip, six portals stand around it, the map loads, the portal back leads home.
5. The same for the second map. "Use the ordinary map device" opens the game's window, and a map put there still works.
6. Moving the device in the hideout editor, leaving and coming back: it stays there. It can still be clicked.
7. `/mapdevice off`: the ordinary device returns; `/mapdevice on`: ours.
8. A character that has not finished Kirac's first quest: the quest can still be finished (the mod sets the flag "map device unlocked" earlier than the game).
9. A second hideout and a second character.
10. `/mod_reload vaalforged-map-device`: a click works once, not twice.
