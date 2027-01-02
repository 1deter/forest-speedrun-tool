# v0.24.559 tagged and played after release (T-2216). "tester-1", 2027-01-02, 13:57 to 14:33 UTC

| Step | State |
|---|---|
| Tag v0.24.559 | **PASS**, at 7df1d4c0d (on main, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| `e2e.py --main --smoke --release v0.24.559` on the tag's Dev build, exe start | **PASS** 2/2 on slot 5, ANONYMOUS seen before the load. A first try asked for slot 1, which ANONYMOUS has empty: refused at the look, nothing loaded (set-up, not the plugin) |
| Update from v0.24.558 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.559)' |
| Did Steam start the game | **PASS**: old one gone 14:29:52, Steam's `Running` 0 at 14:29:54, one new game at 14:29:55, `Running` 1 at 14:29:56; build id 20229486, no `SteamAPI_Init() failed` in that log |
| Released files: a timed spot **with a start state**: real R (RESTART), W, WATCH, ESC, R again | **PASS**: exe start, ANONYMOUS (`slots.jpg`); both restarts restored the start state in place (164 and 181 ms, problems 0 in the first), 1.001 s first try, F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`) |
| The logs | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe starts, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |

Seen, not judged: after R on the result panel the last run's panel (1.001) was still up at the start, 3 s after
the restart (last picture). decisions.md *The picture and the finish card* has it close only when a wait after
the restart begins, and otherwise stay until the next clock starts; the setting of the wait in this play is in
denis's config as it was.

The start state was captured on the Dev build in the same save and given to the spot by hand as
`savestates/segments/smoke559.fosave`, as the e2e restart journey does.

Not played here: v0.24.559's own changes (the reinforcement's outline, one lit row in RUNS); this is the smoke only.

For the next smoke: a fresh checkout loads slot 1. Write `.forest-root` by hand (line 1 the main install's
folder, line 2 `slot=5`); `game-copy.py use` refuses the main install, `game-copy.py off` removes the file.

What `e2e.py --release` wrote on the released tasks was taken out again; T-2216's record holds the evidence.

## The PC afterwards

- v0.24.559's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, start state, run and logs are gone.
- Window size: 1920x1080 after the last close, `window-size.py back` put 2560x1664 back, read again; BorderlessWindowed = true in denis's config.
- Game closed by its own exit, Steam runs. Locks free, `game-copy.py off` run.
- Nothing was sent to speedrun.com or the live site. Pictures and logs: `C:/ForestCopies/t164`.
