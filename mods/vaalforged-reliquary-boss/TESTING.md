# Testing

## 0.16.0, the Puppet and the Web

Checked without the game on 2026-12-30: see the end of this part. In the game: NOT TESTED.

1. `/bearer puppet`, standing still: does each chain go through you from wall to wall, is it whole, does it glow before he comes, and does he fly along it and not beside it?
2. The same, stepping aside each time: can it be escaped, and is it still hard?
3. The fire where he passed: does it look like fire at full speed, does it lie along the way, is it gone after five seconds, and does it stop burning you then?
4. The end: he lies on the floor for about two seconds beside a ring of fire. Can you see him in it?
5. `/bearer web`: do the chains leave his claws, do the beams stand where the chains were, do they stop at the columns?
6. The sounds: does the chain snap when it goes taut, does the roar begin with the tearing, is nothing too loud next to the game's own sounds?
7. A whole fight below half his life: does anything stay on the floor afterwards, does the picture stay smooth?
8. Die or leave during either attack, then come back: nothing sounds on or lies there.

Without the game: 200 places each for a standing and a stepping character on both server versions, broken off at five moments, whole fights, the models' times against the server's, all files named and present.

## 0.15.0, the beams with a simulated flow

Installed 2026-12-29, all client files compared; in game NOT TESTED. Without the game: both halves build; `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta (hits, width and turning as before; the glow on the floor is as wide as the beam was fast and is put away and brought back once a touch); `clienttest` passed; no file that is named is missing. Previews of the same models from the game's camera, the frames before and after each change of model looked at one by one.

To look at in game:

1. `/bearer light`: is there a flow in the beam at all? A beam with only its white core means that the game does not run the looping picture (`Samplers/Basic_FlipbookLoop` with `Scroll_UVs`; the game's own materials use both, but we know of none that joins them).
2. Does the flow run outward, without squares, seams or flicker, also at the wall?
3. The threads before the shot: do they run into the openings?
4. The glow on the floor: does it lie still behind the beam, also when the light turns back, and is the floor still to be seen?
5. In the fight, stand in a beam and leave it: any jump when it splits or closes, any line left on the floor?
6. The frame rate with all four beams, beside 0.14.0.

## 0.14.0, the Dance and the Leash

Installed 2026-12-29, all client files compared; in game NOT TESTED. Without the game: both halves build; `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta (each sickle and the ring hit once, no gap for somebody who runs towards them, the collar catches at 1.8 to 13.6 m, one step aside avoids it, both only in the second phase, picture and hit area have the same numbers); the 19 movements read back from the game files are the workshop's; the chain starts in his hand to within 2 cm, measured on the game files. The validator reports only the known size limits and the old SDK it checks with. 213 MB, 11 more than 0.13.1.

To look at in game:

1. `/bearer dance`: does the fire look like fire and deep red, on your screen and at full speed? Does each sickle leave at the moment of the cut and in its direction?
2. Can you step aside in time, and get away before the whole turn? Is it too easy or too hard?
3. `/bearer leash`, once standing still, once stepping aside: does the chain leave his hand, shut round you, and does he land beside you, not in you?
4. Is there a jump when the flying chain changes to the one that has caught you?
5. The sounds of both, and the lines of the doll in the chat.
6. A whole fight below half his life: do both come, and is there no empty pause after them?

## 0.13.1, a trial of live fire

Installed 2026-12-29. In game not tested yet: whether the game draws our live fire at all is what this trial is for.

`/bearer flame` in a quiet place, two or three times, with a picture or a clip:

1. Which of the three fires are there? Only the left: live particles do not start from our file. Left and right: they do, and something in our own fire is wrong.
2. Does the middle one stand upright on the floor, and how tall is it beside you?
3. Is it red and soft, or too bright, too yellow, a block or a square?
4. Do its embers wander, and is it different each time?
5. Does the game stutter the first time?

## 0.13.0, the change at half his life without a film

Installed 2026-12-29 with 0.13.1. Without the game: both halves build; `tools/boss-test` 143 of 143 on LocalExile 0.9.1-beta and 0.10.0-beta (in 24 fights he changes once, nobody is hurt meanwhile, and he fights on). 202 MB, 62 less than 0.12.0.

To look at in game:

1. `/bearer change`: does the fire hide the moment the bodies change, or is there a flicker, or two bodies at once?
2. Does it look strong enough for the turning point of the fight? Does her scream follow without an empty pause?
3. The same in a real fight at half his life, in the arena.

## 0.12.0, the thrown doll and the ramming skull

Installed 2026-12-29, all 592 client files compared; the user after the test in game, 2026-12-29: "it works"; the single points below were not reported on one by one. Without the game: both halves build; `tools/boss-test` 147 of 147 on LocalExile 0.9.1-beta and 0.10.0-beta; all 2,583 file links inside the mod lead somewhere; the other 13 movements read back from the game files are the same as in 0.11.0; the chain is whole in all 104 pictures of the throw (largest space between two parts 1.8 cm, 1.3 at rest). The validator reports only the known size limits and the old SDK it checks with.

To look at in game:

1. `/bearer doll`: does she land where the blow lands? Is the chain whole all the way? Does he come down beside her when she bursts?
2. The same with him at the edge of the screen or outside it: does she stay in the picture? (His box was made longer for this.)
3. Can he still be picked with the mouse as before, and not from far away, now that his box is longer?
4. `/bearer face`: are the skull's pictures all there, do the embers sit in its eyes and the flames on its horns? Does it open its jaw before the charge?
5. All other attacks once: is the chain as before, with no doubled links?

## 0.11.0, our own second body

Installed 2026-12-28, all 589 client files compared; the user's verdict after the install, 2026-12-28: "everything ok"; the single points below were not reported on one by one. Without the game: both halves build; `tools/boss-test` 147 of 147 on LocalExile 0.9.1-beta and 0.10.0-beta; all 1,148 file links inside the mod lead somewhere; bones read back from the game files lie within 0.001 cm of the originals (10 of 16 movements compared). The validator reports only the known size limits and the old SDK it checks with.

To look at in game (`/bearer joined` puts him in his second body at once):

1. All pictures there, nothing black, white or see-through? Do the red cracks, her eye and the flames show, not too strong?
2. Is the doll's face seen from the game's camera? Does she sit firm, without passing through him, and do gown, hair and chain fall well?
3. `/bearer cuts`, `rush`, `claws`, `face`, `rain`, `climax`: does each blow land where the effect is?
4. `/bearer scream`, several times, until it has gone both ways: does the beam start in her mouth and stay there? Do his feet and claws hold the floor?
5. `/bearer weak`: his fall, and does the body stay?
6. The change at half his life: does the new body stand where the film leaves him? The film still shows the old one: known.
7. The frame rate beside him.

## 0.10.0, our own first body (trial)

Installed 2026-12-28, all 637 client files compared; `tools/boss-test` 147 of 147 on LocalExile 0.9.1-beta and 0.10.0-beta. The user's verdict after the install, 2026-12-28: "it is fine"; the single points below were not reported on one by one. To look at in game, first `/bearer` and `/bearer only` in the hideout:

1. Is he there with all his pictures: nothing black, white, missing or see-through? Hair and gown cut out cleanly?
2. Does the fire in his chest, his skull and her broken face glow, neither too weak nor too bright? Is her eye a dull ember?
3. Size and place: do his feet and the end of the chain lie on the floor, does the life bar show, can he be hit where he is seen?
4. Let him run: do his feet slide? Does the doll go before him, turn with him, not pass through him?
5. `/bearer cuts`, `rush`, `claws`, `face`, `doll`, `rain`, `climax`, `film`: does each blow land where the effect is? In the leap his claws can miss the old spot by up to 40 cm. The thrown doll of `doll` is still the old one.
6. Hit him and kill him (`/bearer weak`): flinch, death, the body stays.
7. At half his life the film and the old second body come: known, not a fault.
8. The frame rate beside him.

## 0.9.2, the hairline

Seen by the user in 0.9.1: a thin dotted line across the arena after the scream. Every effect's movement was measured: no part is squeezed flat while it is still long. To look at in game: is the line gone, and do the cracks, the claws' lines and the Reliquary's beams look as before?

## 0.9.1, the faster scream

Asked for by the user after 0.9.0. Installed 2026-12-28, all client files compared; `tools/boss-test` passed on both versions; not looked at in game. To look at in game: the points of 0.9.0 below; can it be escaped now, and is it hard enough? Does he step round without sliding? The beam reaches who stands still about 4 seconds after the breath.

## 0.9.0, her scream

Installed 2026-12-28, all 603 client files compared. Without the game: `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta, both halves build; the validator reports only the known size limits and the old SDK it checks with. Not looked at in game, not listened to. To look at in game:

1. `/bearer scream` in the arena, several times: does he land on the middle, do his claws hold, does he turn with the beam without sliding or jerking?
2. Does the beam start in her mouth and stay there, and look like a beam all the way to the wall? Do the cracks lie on the floor and cool down?
3. Listen: the breath, the silence before the burst, her voice, the fire as the beam passes. Too loud, too long, unpleasant?
4. Stand still: it reaches you about 5 seconds after the breath and kills. Run ahead of it, near him: can it be done, on both sides?
5. The whole fight: the scream is the first thing after the film; later it comes now and then, never twice within five attacks.
6. Die in it, leave the arena during it: does the sound stop?


## 0.8.0, the second body

Looked at in game by the user on 2026-12-28: the look is accepted.

Installed on 2026-12-28 in the local LocalExile, not seen in game yet. Needs Reliquary Hall 0.6.2 and Reliquary Items 0.4.2 (without the hall's change the gate would come back in the middle of the fight).

| Check | Result |
|---|---|
| Both halves build; the hall's and the items' too | PASS |
| `tools/boss-test` on LocalExile 0.9.1-beta and 0.10.0-beta: both rows found, clips in the same order, one change of body, under the film, fights on to his death | PASS |
| The first body's files, the effects and the film are byte for byte those of 0.7.0 | PASS |
| Every mesh, picture and particle his files name is in the mod; 64847 points, under the 65535 the format is known to hold | PASS |
| Previews drawn with our own light and flames, in Blender | PASS (they only stand for the game's picture) |
| Package size, 220 MB against Waypoint's 64 MB | FAILED, known, matters for a release only |
| In game: the change itself, his look, the flames, the light, the frame rate | NOT TESTED |

To check in game:

1. `/bearer`, `/bearer only`, `/bearer joined`: the doll sits on him, nothing black, white or missing; cracks, roots, chain and eyes glow red; small flames on his limbs that follow them.
2. `/bearer cuts`, `rush`, `claws`, `face`, `doll`: does she sit firmly, do her hair and her gown follow, does no claw cut her face? In the old doll throw she still sits on him: that attack goes away with her own attacks.
3. The whole fight in the arena: at 50% the film, afterwards the new body in the same place with half his life, one life bar, the gate stays away until he is dead.
4. The frame rate beside him.

## 0.7.0, 2026-12-28

Installed on 2026-12-28 in the local LocalExile, not seen in game yet. Without the game: both halves build; `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta (the film once, at 50%; he waits for it; nobody is hurt meanwhile; everybody leaving ends it); `../clienttest` in LECE 1.9.0's simulated client: the whole film, 4040 of 4040 pictures, none late, skipping, leaving, reloading, a damaged and a missing file. The decoder's pictures equal ffmpeg's bit for bit.

To check in game, in the arena:

1. `/bearer film`: does it go dark at once, is the picture whole and smooth, does the sound fit the picture?
2. Is the game's own music or the hall's hum heard under the film?
3. After the film: does he stand up, is there a moment to breathe, does he fight on?
4. In a real fight at 50%: is anything of the fight still on the floor or striking when the picture comes back?
5. The second time: does Space skip it?

## 0.6.4, sharp beams with lightning

Not installed yet. Without the game: `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta (the hit is as wide as the drawn beam); previews from the game's camera looked at enlarged.

To check in game: a touched character splits the beam in two at once, nothing of the old beam is seen behind them, and it is one again when they are out (the beam is sunk under the floor by a teleport with a fixed height, and what is shown in its place is turned by the server in every frame: neither was tried in game before; look for a jump or stutter as it opens, turns and closes); the short circuit is heard with it, neither late nor too loud; the beams speed up and slow down smoothly (8 to 40 degrees a second) and can be outrun; the strands flow outward and flicker without looking torn; the lightning lies on the floor and does not hang above it or sink into it; the smoke does not hide the beam; the frame rate with four beams.

## 0.6.3, the new beams

Installed on 2026-12-27 in the local LocalExile, not seen in game yet. Without the game: `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta (four beams, as wide 21 m out as 5 m out; the angle on the server is the clip's); previews from the game's camera looked at enlarged, near the Reliquary and at the wall.

To check in game: the light flows outward, not inward; no edge of a sheet shows at the wall, at the columns or on the floor; the glow at the wall sits on it; the beams hit where they are seen; the frame rate with four beams.

## 0.5.0, 2026-12-27

**0.6.0: installed on 2026-12-27; before that checked without the game only (both halves build, `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta).** To look at in the game: the blast after the Reliquary, the leaps of the rush, the ramming skull, the doll's blows, the large life bar with his name, and that the arena stays away until he is dead (needs hall 0.6.1).

**0.6.2: installed on 2026-12-27, not seen in the game yet; checked without the game only** (`tools/boss-test` on LocalExile 0.9.1-beta and 0.10.0-beta: in 50 whole fights he never stands still between attacks). To look at in the game: does the first rush play its leaps, also when he comes running; does the circling look natural (feet, turning); does he get stuck at a column; is there enough time to breathe.

**0.6.1: seen on 2026-12-27.** Cracks and embers show, no beams in that clip. Rejected: the first rush without its movement, and pauses of three to four seconds between attacks. Before that: To look at in the game: cracks on the floor under every attack (they were never seen before), no beams at the screen's edges during and after the Reliquary, the embers on his body, the leap of the rush, the fire behind him.

**0.6.0 was seen in the game on 2026-12-27:** the life bar works, the arena stays away during the fight. Rejected: his movements (the rush reads as a gliding dark heap, he stands still with his claws in the floor) and black beams at the screen's edges at the end of the Reliquary.

**0.5.0 was installed on 2026-12-27 and seen:** the blast, the doll's blows (blurred), the gliding rush and the aimless skull were rejected; the Reliquary is liked. The user saw 0.4.0 in the game: the Reliquary, the claws and the fire of the rush are liked; he stuttered and jumped, the rush looked like a teleport, the skull and its flame were flat, the falling rocks had weak fire and no impact. This version answers that.

Without the game: both halves build, `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta (now also: no blow breaks into his movements, the fight's clips are the model's), LECE 1.9.0's validation in the rehearsed install: 0 errors. His movements were looked at as a film, the skull and the rock as pictures from Blender, not from the game.

To check in game:

1. Does he run, turn and rush without stutter or jump? Do his feet and the way he covers fit?
2. The skull and its fire; the rock's trail, burst, broken floor and crater.
3. The frame rate while rocks fall. The fire is a new kind of particle here.

## 0.4.0, 2026-12-27

**Installed on 2026-12-27 in the local LocalExile, not seen in game yet.** Without the game: both halves build, `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta. It plays 50 whole fights at 60 and at 8 frames a second: every step of his life, the Reliquary at 75% and 25%, the kneeling once, nothing left on the floor, at least 75 seconds whatever the damage; the pictures' sizes and times are the fight's.

To check in game, in this order:

1. The arena, by the gate: he speaks and fights by himself. Does he walk, slide and strike without freezing or jumping?
2. `/bearer` in the hideout, then each attack alone: is it on the floor, does the blow come with the picture, is it felt?
3. `/bearer face`: his skull looks at the screen, comes out of the floor, follows, hides nobody.
4. `/bearer climax`: held for 1.5 seconds and then able to run; six places that stay whole can be told from the rest.
5. The frame rate in the climax and in the claws.
6. Dying, leaving the arena midway, coming back: he stands at his place with full life and nothing burns.
7. `/mod_reload vaalforged-reliquary-boss`, `/mod_disable` and `/mod_enable`.

## 0.3.1, 2026-12-27

Not installed yet. Without the game: both halves build, `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta, the converted model equals the original, no face is turned inside out. To look at in game: the Reliquary from close by, closed and open (`/bearer light`): sharp signs, no seams between the blocks, no dark or inside-out fangs, the doll's jaw and mask as before.

## 0.3.0, 2026-12-27

Installed on 2026-12-27 in the local LocalExile, not seen in game yet. Without the game: both halves build, `tools/boss-test` passed on LocalExile 0.9.1-beta and 0.10.0-beta (now also the distance to the light), the light's game files equal the Blender original.

To check in game: the sound starts with the light and its beat fits the streaks; it swells as the light passes and ends with it, also when leaving the area midway; smoke and sparks along both edges; the frame rate.

## 0.2.1, 2026-12-27

The user saw 0.2.0 in the hideout: the Reliquary (5 m) was too large. It is 2.9 m now; not installed yet. To check again: its size, and the light on the dark floor of the arena.

## 0.2.0, 2026-12-27

**Installed on 2026-12-27 in the local LocalExile, not seen in game yet.**

Without the game:

- Server half: built against LocalExile 0.9.1-beta and 0.10.0-beta; `tools/boss-test` passed on both. The server's angle of the light is the clip's.
- LECE 1.9.0 `nativemods validate`: valid, 0 errors, 0 warnings. The workspace validator reports the older SDK (1.5.0) and its 50 MB cap for public mods (54 MB here; Waypoint takes 64).
- The game files turned back into models and compared with the Blender originals in several poses of every movement.

To check in game, first in the hideout, then in the arena:

1. `/bearer floor`: does the crack lie on the floor and on the steps of the dais, without gaps, without hanging? Does it cover the character's feet?
2. Its burst: is the hit felt (flash, stones, dust, sound, shake)?
3. `/bearer light`: does the light come out of the open side, stay in it while it turns, and light the floor, you and the boss?
4. Does the Reliquary blink when it changes from rising to opening and to sinking?
5. Is the light too strong or too weak in the dark arena? Can the character still be seen in it?
6. Frame rate during both, alone and at the same time; twice in a row; leaving the area midway.
7. The boss itself in the arena: `/bearer`, then points 1 to 5 of 0.1.0 below.

## 0.1.0, 2026-12-26

**Installed on 2026-12-26 in the local LocalExile, not seen in game yet.** `tools/boss-test` passed on the live merged tables too.

Without the game:

- Server half: built against LocalExile 0.9.1-beta and 0.10.0-beta, 0 errors. `tools/boss-test` passed on both: the merged row is found, the boss is registered under it, the stock monster is unchanged, every swing is the chain strike with its contact at 1367 ms.
- LECE 1.9.0 `nativemods validate`: valid, 0 errors, 0 warnings. A trial merge with every mod installed here worked.
- LECE's `export-glb` turned the game files back into a model, compared with the Blender original in 12 poses.

To check in game:

1. `/bearer`: it appears with its textures, stands still and breathes, and the big life bar shows.
2. Walk away: it follows, its feet do not slide.
3. Let it strike: the damage comes as the chain lands, and only within its reach.
4. Hit it: it flinches. `/bearer weak`: it falls to its knees and stays down.
5. Look for black, missing or see-through parts, and for parts that vanish at the screen's edge.
