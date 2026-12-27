# v0.24.522 tagged and played, then session 2 of T-2134.md, items 4 and 5. "tester-1", 2026-12-27 from 18:54 UTC

## v0.24.522: tag and smoke T-2135: PASS

Tagged at 6859faed8 (its build green). Release run 52155830196 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2135 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.521, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.522)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.340 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke522-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the Dev start, v0.24.521's update start, and v0.24.522's update and spot starts |

- The first look for the update, a minute after the release went out, said "up to date (v0.24.521)"; the next start offered it (the same as for v0.24.518).
- After that first close Steam refused the next start (`AppError_16`) until Steam was restarted. Known.
- What `e2e.py --release` wrote on the released tasks was taken out again.

# T-2134.md session 2

The tag's Dev build, main install, slot 5 of saves folder 0, uploads and sends off, key and site token empty, site address dead, `alone` held, no other game running.

## Item 4, T-2614.md step 3: PASS

`tools/98_watch_frames.py` (copy into `tests/rounds/`, `play-round.py 98 --alone`). One `Replay start:` line for each WATCH, its longest frame the one `Spikes` names, 0 ms apart. Whole lines: `replay-start-lines.txt`.

| WATCH | Longest frame | Its largest parts, ms |
|---|---|---|
| spot without a start state, 1st | 217 ms, the camera goes on; **physics 191 of it** | far views 35, the arms' copy 31, dial and sky 28, buildings 23, not timed 59 |
| the same, 2nd | 114 ms, physics 0 | far views 31, the arms' copy 23, buildings 20, not timed 27 |
| run with the bag opened, 1st | 295 ms, the start loads | enemies and animals 50, far views 38, inventory 36, rafts 36, not timed 37; next frame 135, `LoadNow` 129 with a memory clean-up |
| the same, 2nd | 279 ms | enemies and animals 44, rafts 38, far views 34, inventory 31, not timed 36; next frame 138, `LoadNow` 132 with a memory clean-up |

- The released files gave 208 ms at a first WATCH of a spot without a start state, 183 of it under physics.
- The line puts most of a first WATCH without a start state under "physics", though its own parts are scripts; in the second WATCH the same parts stand under "scripts" (105). So the split between scripts and physics is not to be trusted for that frame; the parts are. Why was not looked into.
- By eye the replay runs, and after it the own game stands as before, all four times. The bag was open in the run (picture seen).
- The script's one `NOT READ` (`ba`) is my wrong picture name, not a finding.

## Item 5, the mended rounds

| Round | State |
|---|---|
| `20 --alone --only 1m` | **PASS** 3 of 3 |
| `21 --alone --only 4k` | **PASS** 4 of 4 (4ke is by hand, not played) |
| `28 --alone --only 1m` | **PASS** 5 of 5: the pointer stayed on all five items, each with its card. By eye 1me and 1mf: the same card, words and arrow place in run and replay, the mat and its hints too. 1mh is by hand, not played |
| `37 --only 2` | 2a, 2c [0, 0], 2e **PASS**, 2d right by eye. **2b FAIL as known** (T-1588): 511 / 410 ms, limit 300; not played again |
| `38 --only 2l` | 2la [0, 0, 0, 0], 2lc **PASS**; 2lb by eye: no white box, both times. The brown dust of the break is in the run and not in the replay, both times (`cabin-dust.jpg`, left the run, right the replay): known, I-1243 and I-1500 (the same thing filed twice) |

- 2b's largest parts: moving parts 91 / 84, HUD and pause menu 88 / 71, rafts 37 / 35, far views 34 / 34. With buildings off there was also a frame of 374 ms of which nothing was timed.
- The yellow diamond round the fire in 2d's replay is the overlay's own "Built: Fire" marker; its words can be read in the full picture. That answers the open question in `pc-2026-12-27-tester-1-gate521/run.md`.
- No exception in the logs of rounds 20, 28, 37, 38 and 98.

## Not played

Item 6: the rest of `rounds-tester-2-2026-12-27.md` *What is left*, sessions 2 and 3 of `T-2131.md`. Also still owed: ESC during a Quick load, a site run recorded by v0.24.521 or later.

## The PC afterwards

v0.24.522's released files and updater, denis's own config byte-equal to the start; saves equal to the start, my `Slot1` removed; `runner.txt` lists the live site's line only; BorderlessWindowed true; game closed, Steam runs. My copies of the config are deleted. Nothing was sent.
**Window size 2560x1664**, read after the last game was closed. It had gone to 1920x1080 in between. Setting it in a game started from the exe did not reach the saved value; in a game started through Steam it did (both by the bridge, `Screen.SetResolution`).
