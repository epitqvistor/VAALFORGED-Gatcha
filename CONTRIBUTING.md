# Contributing

Anyone can propose changes. You don't need any permissions on this repository.

## Pull request step by step

1. **Fork** the repository (the *Fork* button on GitHub).
2. Clone your fork and create a branch for your change, e.g. `git switch -c my-change`.
3. Make the change inside one mod's folder, `mods/<id>/`. Follow the
   [LocalExile-Mods rules](https://github.com/LocalExile/LocalExile-Mods/blob/main/AGENTS.md): separate `Server/` and
   `Client/`, no committed binaries or scripts, no Harmony/IL patching, private reflection or raw memory access, data
   only in `data/mods/<id>/`, and a clean `/mod_reload <id>` and `/mod_disable <id>`.
4. Bump `version` in the mod's `mod.json`, update its `CHANGELOG.md`. `mods.json` stays empty while the mods' art
   cannot be shared (Waypoint's Browse panel reads it).
5. Never add pictures, animations, sounds, fonts or other files taken or made from Path of Exile. The `build` check lets through
   only the belt's own art, in its own folders.
6. Push the branch to your fork and open a **pull request to `main`**, with a Conventional Commit title such as
   `feat(<id>): ...` or `fix(<id>): ...`.

## What happens to your PR

- CI (the `build` workflow) checks `mods.json` against every `mod.json`, rejects other committed art, sounds, binaries and scripts,
  and builds the mods against LocalExile 0.9.1-beta and LECE 1.8.0 (1.9.0 for the map device). A PR can only be merged once this check passes.
- The repository owner reviews the changes and decides whether to merge.
- One change per PR and a short "what and why" description make reviewing much easier.

## License

By submitting a PR, you agree that your contribution is licensed under [MIT](LICENSE), like the rest of the project.
