# Testing — Vaalforged Login

## 0.1.0, 2026-12-25 (LocalExile 0.9.1-beta, LECE 1.8.x)

Outside the game: both halves build; LECE 1.8.0 `nativemods validate` gives 0 errors; `tests/` passes (windows left out of the film,
picture proportions, 12 s of playback without a lost picture, the end of the film meets its start). Installed; the server loaded its half.

In the game, not checked yet:
- [ ] the film covers the old background and logo; the login window is whole and works
- [ ] options, error messages and the connecting window are not covered
- [ ] the music fades in, loops and stops after login; it comes back after logging out
- [ ] `Client/nativemods-shim.log`: the list of windows after `[vaalforged-login] screen`, no `stopped`
