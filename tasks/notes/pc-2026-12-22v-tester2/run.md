# PC tester-2, 2026-12-22 06:44 UTC on: PR 127's rest, the next release's build b8d58ee8

Game copy 2, Slot 4, bridge and a probe DLL only. Follows `pc-2026-12-22u-tester2`. No plugin code changed. Stopped at the 250k context cap.

## PR 127 at 37cdfba9
- **T-1131: PASS** at 1366x768 (`notice-1366.jpg`: menu closed, open on Practice, on Settings, closed again). With the menu open "WAITING FOR THE FIRST MOVE" moves up, clear of SETTINGS. NOT CHECKED: the F2 key itself, several notices at once.
- **e2e without runmode: PASS 6/6** (the suite's own report).

## The release's build, claude/project-thread-fkgxi3 at b8d58ee8 (main 71b43c07 in it)
- **e2e without runmode:** PASS 6/6 (launch, restart, timed, restores, tabs, inventory_fps; the suite's own report).
- **WATCH "t17 cave" from the title, god mode off: PASS** (`title-cave-release.jpg`). The live creepy came up to the runner; health 100 all through; god mode on only while the replay ran; at the start, armed, 0.00 after it, health 100 for 8 s more (the creepy did not strike in those 8 s).
- **Ways out of a replay: PASS** for its end (last frame, then turned off), Esc, Go to another spot, RESTART, RESTART of a spot with a start state (`five-ways-out.jpg`). Body, bottom-left lines, god mode, Inventory and Jump back each time, no figure shown. In the panel cave the jump gave no lift (low energy there; not looked into).
- **GAP: loading a plain savestate (bridge `restore <name>`) in a replay does not end it** (`savestate-load-in-replay.jpg`). The replay plays on and the runner is moved to the savestate's place. Esc then puts everything back and leaves him there, but the armed spot's clock starts by itself, since he is out of its start box. RESTART clears it. No savestate hotkey was found by a quick search, so whether a runner can do this in a replay is NOT settled; v0.24.488 was not compared.
- **TIMES with long split names at 1024x768: PASS** (`long-names-1024.png`): all four cut with "...", clear of BEST.
- NOT CHECKED: a real Esc / ENTER key or click, a full load in a replay, leaving from FIRST PERSON.
- For T-1048: a probe-made spot (box start and end, teleports) logged `Run ... finished in 00:02.047 (best)` at the finish, and TIMES listed both attempts a few seconds later. The .run file's own time, WATCH and the compare ghost on the new best were not looked at.

## Unfinished queue, in this order
1. **PR 119's rest, at 140ec7af** (or a newer head from the coordinator; main 71b43c07 is in it, no merge needed). Nothing of it is run yet. Deploy it (game closed, `RecordActors` true in the copy's config first):
   - animals: the log says "Replay actors: reading animals:True"; a run near a deer and a rabbit has x lines of kind animal:...; WATCH shows them in place and moving. A stripped animal copy has 0 components left (else the kind isn't shown and the log says so). Worms, fish, sharks and birds aren't recorded, by choice. The nine kinds: deerGo, boarGo, rabbitGo, raccoonGo, squirrelGo, lizardGo, tortoiseGo, turtleGo, crocodileGo.
     Ready for it in the probe, built by nobody yet: `RD<n>Tr An true` (the logger takes animals too), `RD<n>Tr Lefts` (components left per copy, during WATCH), `RD<n>An Spawn deerGo,rabbitGo 12`, `RD<n>An KillAll`, `RD<n>An Left animal:deerGo`.
   - the copy's 25-30 ms lateness in a fast charge. A guess from the code, not proved: one frame's phase. The plugin reads in its own tick, the logger in LateUpdate, after the game has moved the enemies. The logger now writes every frame and a `#f <run time> <frame time> <player x y z>` line. Test: compare the .run's `xp` lines with the log, and the player's own `s` lines with the `#f` lines: the same shift for both means the replay is right.
   - a kill in a run (`RD<n>Kd Kill <i> hit`), the boss fight if it needs little setup, the skinny test after a full load and with cannibals the game spawned itself (22s, 1e).
2. The rabbit's Animator path, controller and scale (one read: `RD<n>An Spawn rabbitGo 8`, then `Roster 20`, writes `t19\out\animals.txt`); T-1055 (sound candidates in 22n: play each live, note path, length, how it sounds); T-1048's rest; T-1017 (22q, item 8: read only, `displayResolutionDialog` in the copy's `globalgamemanagers`, and whether the exe's `-screen-width` / `-screen-height` / `-screen-fullscreen` / `-popupwindow` skip the window). Never change game files.

## Tools and state
- `C:\ForestCopies\t19\tools` (from t18; `mcp.py`'s `W` line names the checkout, change it to yours), probe `t19\rprobe\R.cs` = `probe-R.cs.txt`, last number built 111; the source has changed since and is NOT compiled yet. Deploy with the PowerShell tool (`./scripts/deploy.ps1`): from Bash the script policy refuses it.
- New: `title.py <n>` (WATCH at the title, polled to 8 s after its end), `five.py <n> end esc go restart` (state before, in, after; `quick` needs a savestate `t19q`), `qload.py <n>` (a savestate load in a replay), `w768.py` (the notice at 1366x768), `long.py` (long split names).
- Spots: `t19\keep\my-segments.t19.txt` (the t17 spots plus `s-19a000000001` t19 long, 3 checkpoints) over `segments\my-segments.txt`, the three `s-1*.fosave` into `savestates\segments`, game closed. `s-3a58ac22f1ef` "test" is the spot that waits for the first move.
- PR 119's sources for reading: `t19\src119`.
- Left: game closed, copy unbound, lock game-2 free, the release build b8d58ee8 (Dev) in the copy, my spots, start states and savestates out of it, `RecordActors` and `ReplayClearsEnemies` false, size back to 1920x1080. Runs of `s-19a000000001` are still in the copy's `runs`. Saves backup: `C:\ForestCopies\saves-backup-t16-start`.
