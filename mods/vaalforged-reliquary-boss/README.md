# Vaalforged Reliquary Boss

The boss of The Hollow Reliquary league, **The Hollow Bearer**, with the doll it carries. Seven attacks in his first phase; at half his life the doll joins him, and her scream, the Dance, the Leash, the Puppet and the Web come too. Each attack has a movement of its own; his lines come as chat text until they are recorded.

- `/bearer`: the boss comes, about 18 cells away, at the area's level.
- `/bearer weak`: the same with 5% life, to see the death.
- `/bearer 83`: at level 83. Both can be used together.
- `/bearer cuts|rush|doll|face|claws|rain|climax`: one attack now. `/bearer` with a wrong word lists the rest.

- `/bearer change`: he kneels and changes to his second body, as at half his life. `/bearer joined`: his second body at once.
- `/bearer scream`: her beam, the first attack of the second phase. It kills like in the fight.
- `/bearer puppet` and `/bearer web`: the third and the fourth; the doll joins him first. They hit like in the fight.
- `/bearer dance` and `/bearer leash`: the second phase's first two attacks; the doll joins him first. They hit like in the fight.
- `/bearer floor`: a crack in the floor that glows, then bursts. Harmless.
- `/bearer flame`: a trial of live fire, between the fire used now (left) and one of the game's own (right). Harmless.
- `/bearer light`: the Reliquary with one turning beam of its light. Harmless.

`settings.json`: `lifeMillions`, his life in millions (60). There are no drops yet. The second phase has five attacks of its own; the others are still those of the first.

## How it works

- `client-assets/`: mesh, skeleton with the movements, materials, `.ao` and `.act`, and one appended `MonsterVarieties` row (`hollow_bearer`), and the same again for his second body (`hollow_bearer_joined`).
- `Server/`: registers the same row with the server (`MonsterCatalog.RegisterOverlay`) and the strike's length and moment of contact (`SkillCatalog.RegisterMonsterClips`). `Fight.cs` is the fight (what he does and when, no server types), `Values.cs` every number of it, `Shapes.cs` what is hit, `Arena.cs` its place on the server.
- `Client/`: a small LECE plug-in that plays the light's sound (`client-assets/Audio`, made by our own script) and lets it swell as the light comes near you. `BearerLight.cs`, `BearerScream.cs` and `BearerSound.cs` hold what both halves share.
- [tools/boss-test](../../tools/boss-test): checks the server half without the game.

The effects' sounds are the game's own, the light's are ours. No raw memory.

`client-assets/` is not in this repository, so the mod builds but cannot be installed from here. Both of his bodies, the thrown doll and the
ramming skull are our own work, but some pictures of the effects are still Path of Exile's. The Blender and Unreal scripts that `art-src/` in
the code and the changelog names are left out too: they need scenes that are not here.
