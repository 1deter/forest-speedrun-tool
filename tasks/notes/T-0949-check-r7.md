# T-0949 (PR 84) round 7 in-game check, 2026-12-19 (forest-tester, PC) - PASS

Head 7c0aac35, Dev v0.24.481 (hashes c60cee29.../4dacddfd...), temp spot `run = any-percent`, `newgame = Normal planecrashPos14`, BridgeRestart, uploads off. A frame every ~0.13 s (CaptureScreenshot by call + wait 0.12), 80 frames per start, mean brightness 0-255.

- Start 1 (from the title, first after launch): 80 frames, **no black frame**: 0.85 rising steadily to 3.27 (logo sweep + LOADING), then game 53 -> 48. Montage `C:/Users/user/AppData/Local/Temp/claude/s/481373503342/scratchpad/mont_a.jpg`, frames `C:/Users/user/AppData/Local/Temp/claude/s/481373503342/scratchpad/shots/r7a_000..079.png`.
- Start 2 (from in game): 80 frames, no black: 0.98 -> 3.21, then game. Montage `C:/Users/user/AppData/Local/Temp/claude/s/481373503342/scratchpad/mont_b.jpg`, frames `C:/Users/user/AppData/Local/Temp/claude/s/481373503342/scratchpad/shots/r7b_*.png`.
- Colours: yellow logo, white LOADING text, black background, as the game's loading screen. No overlay text (version / PRACTICE line) in any cover frame; it appears only in the game frames after.
- useGUILayout False after each start (no window open).
- Four extra points: progress/spinner: LOADING text pulses (fades in and out between frames), the logo sweeps; does not read as a hang. First read: caught the logo screen, not the title menu or a fade (no menu in any frame). Second start: frames 0-2 show the logo sweep from its start, no leftover game / previous frame. Hitch: frame pacing steady, ~0.12-0.13 s between captures with no outlier near the 0.5 s reads (a few 0.3-1.2 s waits are the bridge's, not the game's).
- e2e --smoke on the PR build: 2/2 pass (report tests/e2e/reports/20261219-192529.smoke.md, not committed).

Clean-up: Release pair back (07d6e105..., 83e34742... sha256), both cfg md5 equal, temp spot file removed (it did not exist before), uploads off, game closed.
