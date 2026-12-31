# v0.24.539 tagged and played after release, then the replay step of T-0450. "tester-1", 2026-12-31, 12:06 to 12:29 UTC

| Step | State |
|---|---|
| Tag v0.24.539 | **PASS**, at fd4320e04 (main's head; its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2182: PASS

No `T-2182.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Update from v0.24.538 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.539)' |
| Did Steam start the game | **PASS**: old one gone 12:25:28, Steam's `Running` 0 at 12:25:30, new game with `Running` 1 at 12:25:31; no `SteamAPI_Init() failed` in that log |
| Release files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS, 0.984 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe start, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |
| `e2e.py --main --smoke --release v0.24.539` on the tag's Dev build, exe start | **PASS** 2/2, first try. ANONYMOUS seen in the start just before it (`slots.jpg`); the suite then starts the game anew and loads by itself |

What `e2e.py --release` wrote on the released tasks was taken out again.

## T-0450 step 7: PASS (Dev build of fd4320e04, uploads off, slot 5 of folder 0, ANONYMOUS seen before the load)

Start state with a cannibal's club, a stick and a rock. `replay.jpg`: top the run live, its replay from the runner's eyes, a replay from the front; bottom before WATCH with an own club, that replay, after leaving.

| Check | State |
|---|---|
| Full load, RESTART three times | **PASS**: `re-made 3 copy(ies)`, then `removed 0 item(s)`; one of each, 0.01 m off at most |
| A run, WATCH | **PASS**: the three in the replay at their places (0.01 m), seen from the runner's eyes as in the run |
| Full load, RESTART, WATCH of the same run | **PASS**, twice: the three in the replay, 0.00 m off; from the front and from above club, stick and rock seen |
| After leaving | **PASS**: all there, each where it lay just before WATCH (0.00 m) |
| An own cannibal's club beside them (T-2840) | **PASS**, once: not in the replay, the state's three are; it lies there again after leaving, as a new object at the same place |

- One check printed `NOT AS WANTED` (after leaving the second replay: stick 5.41 m, rock 0.67 m off). It measured against the captured places, and I had put the player on the stick for a picture before WATCH, which knocks both away. Played again with the places read just before WATCH and just after leaving: the same. No fault of the tool.
- That cannibal's body was gone after leaving, as gate538 saw with a start state.
- My first try at the own club failed at the spawn (no cannibal within 20 s, while the restart held the player); the second worked.
- The first free-camera pictures have the runner in front of the things; the later ones are from the other side.
- Step 6 (the timer) was not asked for and not played.

## The PC afterwards

- v0.24.539's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spots, runs, logs and my slot 1 of folder 0 are gone.
- Window size 2560x1664, read through WMI. **My slip:** I ran `window-size.py back` before the last starts, so the game saved 1920x1080 and nothing was kept any more. I wrote the three values noted at my start back through the script's own `back`.
- Game closed by its own exit, Steam runs and was not restarted, all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site. No crash, no Windows Firewall question seen. Whole output: `output.txt`; pictures and logs: `C:/ForestCopies/t139`, my copy of the config there is deleted.
