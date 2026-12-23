# PC tester "tester-1", part 51, 2026-12-23: v0.24.492

Main install, Slot 1, game through Steam, 1920x1080 window. The release files first, then the Dev build of the tag.

| Item | Result |
|---|---|
| Tag v0.24.492 on 9a7dbd6a, release | Pre-release, both DLLs + SHA256SUMS, notes from CHANGELOG.md |
| v0.24.491 updating itself | PASS: UPDATES opened with v0.24.492, UPDATE, RESTART TO INSTALL; both files swapped, equal to SHA256SUMS, "up to date". `ub_all.jpg` |
| Release files: first-input spot, finish, F9 WATCH, wheel, ESC, a run of the day before, RESTART | PASS, no error line in the log. `ti_all.jpg`. The timer keeps the last run's time in the wait after a finish: as decided (2026-09-27) |
| Release files: replayed inventory | one item is wrong, see below |
| `e2e.py --smoke`, tag's Dev build | 2 of 2 |
| rest of the suite | 4 of 5; `restores` stops at "no bush within 6 m" (T-0555) |
| Live website after PR 156 (0ea86f13), built-in browser, signed out | PASS: RUNS, a board (TOP TIMES, RECENT), PRACTICE and search, a spot in 2D / 3D / FOLLOW / full screen, INSTALL, /about to /install, not-found page, /signin; no console line |
| COMPARE, hidden pane, YouTube FGt2EEpw6VA and EnX8hKug198 (frame counters) | PASS: picture = frame number after 2 pauses (420 / 417, 719 / 716) and after a step of 1 and of 10. No sign-in, no bot check |
| ONLINE in the game against the live site | PASS: 9 spots, one opened with its top time |

NOT DONE
- Signing in from the game, the account page's BEST RUNS, sign out. Not on the live site: it opens denis's own LibreWolf and would replace, then remove, the sign-in there. Do it on a local copy of the new site (`tools/lsite.py` of part 50, from this branch).
- A public run's page: the live site has no public official run (`/api/official` is empty).
- The auto-restart on the release files (part 50 has it on febe9378), the replay's sounds (not listened to).

## Found
- Replayed inventory: the bundle of red sticks above the mat (dynamite or flares) is flat yellow in the replay, never in the run: live 6 of 6 pictures red, replay 6 of 6 yellow (`yb_all.jpg`, top live, bottom replay), also on the release files. The run recorded 0 items under the cursor, so it is not the hover. Guess, not proved: the part's material is looked up by its name and another one with that name is taken; the run file names a material `Flare`.
- An unknown address answers HTTP 200, the page says NOT FOUND.

## End
v0.24.492 release files installed (checked by hash), v0.24.491 kept as `.bak`; config folder and log equal the copy from my start, save slots unchanged. The real registry differs only in the window size (now 2560x1664, denis's own; 1920x1080 at my start) and Unity's session times. No start since the config was put back. Nothing sent to the live site: sends were off, no speedrun.com key in the test config. Game, local site and browser closed, locks free.
Tools and copies: `C:\Users\user\AppData\Local\Temp\claude\s\108876933072\scratchpad`; `rel.py` here = real keys and window pictures with no bridge, `yb.py` = the inventory pictures, `stlaunch.sh` = start through Steam.
