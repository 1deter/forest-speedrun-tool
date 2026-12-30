# The gate of v0.24.528, T-2148.md session 1. "tester-1", 2026-12-30, 02:42 to 03:31 UTC

Dev build of f576bb532 (it calls itself v0.24.527), main install, `alone` held, no other game running. Exe starts with Steam closed, test settings read back before the first start,
slot list ANONYMOUS seen by real clicks before the first load. Slot 1 of saves folder 0, a copy of its slot 5 made for this (slot 5 is held by other checkouts); taken out again.
What the stopped session left: a build log and helper scripts in `C:\ForestCopies\t2645`. Settings, plugin (v0.24.527's release), saves and locks were clean; Steam was not running.

| Step | Result |
|---|---|
| 1. The flock | **PASS**: 11 near, 11 in the file, 11 in the replay, each within 0.1 m |
| 1. Empty rack | the game's own error came (`WeaponRackSlot.OnBeginCollapse`), does not hold the release |
| 2. Dead crow and sparrow | **PASS**, 5 of 5 lines |
| 3. What the flock costs | mean **PASS** (0.025 to 0.029 ms, 11 to 16 followed); **worst FAIL** (0.59 to 0.70 ms, limit 0.5). v0.24.527 has the same worst: not new |
| 4a. Restart, Steam outside the app | **PASS**, Steam started the game |
| 4b. Restart, real pid 0 | **PASS** on the third try: the window, no game; two tries went through Steam (no pass, no fail) |
| 4c. Restart, Steam closed | **PASS**, Steam opened and started the game |
| 5. The first finish | **PASS**, 23.3 ms, the card was prepared, nothing seen before |
| 6. Start, loads, spot, WATCH | **PASS**, no new error or exception |
| Beside: round 7 step 2 | 5 of 6 pass; **2d FAIL by 1 ms** (39 ms, limit 38 = step 1's 23 + 15), played once |

## 1. The flock

`97 --main --only 2 3`: 4 pass, 1 FAIL (3b, the rack). The round's own picture shows no goose (`flock.jpg`, half under water), so the places were read and looked at in
`tools/99_flock_cost.py`: metres from each goose of the run to the nearest copy at the same time: 0.09, 0.04, 0, 0, 0, 0, 0, 0, 0.05, 0, 0. By eye in four pairs (`geese-run-replay.jpg`): the same geese at the same places.
The same script on v0.24.527's sources: 8 copies of 11 geese, two of the 11 more than 10 m from any copy.

The whole line:

    Replay start: 4 frame(s) of 50 ms or more, the longest first, ms: 212 ms (frame 15158, the start loads, scripts 163, physics 2, drawing 46, waiting 0): the arms' copy 33, buildings 25, trees and pickups 24, enemies and animals 17, before the camera 9, icons over buildings 9, camera and arms placed 7, dial and sky shown 4, own fires and food held 3, keys and clock held 3, far views 3, the plane wreck 2, the player hidden 2, small parts 21, not timed 51; 192 ms (frame 15156, the start loads, scripts 187, physics 0, drawing 5, waiting 0, 1 memory clean-up(s)): LoadNow 185 (memory clean-up), small parts 1, not timed 6; 67 ms (frame 15160, playing, scripts 21, physics 44, drawing 3, waiting 0): trees and pickups shown 12, small parts 1, not timed 54.

**Seen beside it, cause not looked for:** with the camera at the water's line the paused replay draws the lake without its water in some moments (two of four pairs, and `flock.jpg`); in the run the water is there. Not compared with an older build.

3b: `NullReferenceException: Object reference not set to an instance of an object | at TheForest.Buildings.World.WeaponRackSlot.OnBeginCollapse ()`, once; the rack broke and was gone.

## 2. Dead birds: `97 --main --alone --only 1`

- crow: its PickUp `crow_RAGDOLL(Clone)/char_pelvis_joint_bind/BodyTrigger`, its Animator none. sparrow: its PickUp `lb_sparrow_RAGDOLL(Clone)/charBird_bind_pelvis_joint1/BodyTrigger`, its Animator none. So these are the bodies the mend is for.
- The file: `c|` once for each bird, no `o|` of a bird, two `o|` of `Stick_Dynamic`. The replay's log: copies made, no bird among the props.
- `birds-run-replay.jpg`: grass hides the bodies and the stick in the run and in the replay; by eye nothing can be said of them.

## 3. The cost (`tools/99_flock_cost.py`, `GameProfilerExtra = overlay::SampleActors`, five windows of 7 s each, each from zero)

| Build | Followed | Mean ms | Worst ms of each window |
|---|---|---|---|
| f576bb532 | 13 13 14 13 11 | 0.027 to 0.028 | 0.62 0.59 0.70 0.65 0.62 |
| f576bb532, another start | 12 12 13 15 16 | 0.026 to 0.029 | 0.60 0.63 0.64 0.60 0.60 |
| v0.24.527's sources (b600f7a4a) | 8 8 8 8 8 | 0.024 to 0.026 | 0.73 0.67 0.68 0.60 0.79 |

An earlier single window of 10 s (10 to 12 followed): 0.025 mean, 0.81 worst, with the hook's first calls in it.
The rule "over 0.5 ms worst holds the release whatever the number" is met by the letter. The new places did not raise it. Which part of a pass takes it was not looked for. The coordinator decides.

## 4. The restart (`steamlook.txt`: steamlook before and after, and what followed second by second)

The game's own `UpdateModule.Relaunch` was called over the bridge: the same script as RESTART TO INSTALL, with no update to install.

- **c.** Steam up 1 s after the script asked, the game 5 s after the old one was gone. Steam in the game: yes, the account's saves folder, no `the restart started` line.
- **a.** Steam's real pid not 0. Steam dropped `Running` 2.5 s after the game had closed and started the game 1 s later. Steam in the game: yes, the account's saves folder, no line: **the way through Steam**. The other way (the script's own start with Steam) was not seen.
- **b.** steam.exe started from the app's shell, real pid 0.
  - Tries 1 and 2: Steam took the ask and the game was up 3 to 4 s after the old one; Steam in the game: yes, the account's saves folder. The new check was not reached.
  - Try 3: a `ping.exe` started as a child of the game, so that Steam still counted the old game. **That was arranged by me**; Steam then said `WaitingPrevProcess` and `AppError_16`, as in v0.24.527's smoke.
    The window opened 96 s after the game was gone (`b-window.jpg`), and no game started.
  - A key closed the window and the script deleted itself. Steam closed, opened through explorer, the game started through Steam: Steam yes, the account's saves folder.
- The saves were judged by the folder the game reads and by Steam's answer; no slot list was opened there and none of denis's saves was loaded.

## 5. The first finish

- Title, first start: nothing of the finish screen, bottom edge looked at in full size; none in six pictures of the run. The log, once: `Results panel: made ready ahead of a finish in 15.4 ms.` No `not made ready`.
- `7 --main --alone --only 1 2`, a fresh start. Step 1, seven of seven. The whole line:

    Finish frame: 23.3 ms (frame 73205: scripts 1.0, physics 17.2, drawing 5.4, waiting 0.0; ours 18.0: update 16.3, drawing 1.7 with the finish card 0.8); before it: 276 frame(s) in 1000.6 ms, 3.6 ms each (ours 0.4), the longest 9.5 ms (frame 73133: scripts 6.9, physics 0.0, drawing 2.2, waiting 0.0; ours 5.4: update 5.1, drawing 0.3); after it: 590 frame(s), the longest 7.8 ms (frame 73393: scripts 1.7, physics 1.5, drawing 4.5, waiting 0.0; ours 0.4: update 0.1, drawing 0.3 with the finish card 0.2); the card was prepared.

- The finish screen (`card.jpg`, from step 6's spot): time, PERSONAL BEST, table, keys, as before.
- Step 2: the run froze three times for 200 ms, 3 rows and none missing on the site (2f passes). 2d is over by 1 ms, for the timer thread.

## 6. Start and loads

First load right; Quick, Full, Quick load back at (428, 78.48, -4) exactly, `'not found' 0, problems 0`, 181 and 212 ms in place. Timed spot, real W and R: 1.182 and 1.183 s; WATCH by its key, real ESC back to the panel.
No exception, no error of ours. Warnings: Steam closed, the dead site address, HarmonyX `isBatchMode` and `FirstPersonCharacter not found yet` once at the start, all in the notes of v0.24.527's gate too.

## The PC afterwards

v0.24.527's released files and updater, denis's config byte-equal to the start (117 files), saves equal, `runner.txt` lists the live site's line only; game closed, Steam runs through explorer.exe, locks free. No hold was taken. Nothing was sent to speedrun.com or the live site.

- **The game's saved window size reads 1920x1080 through WMI (the real registry), not 2560x1664.** I did not read it over WMI before my first start, so I can't say whether my three starts from the real Steam (4c, 4a, after the window) left it or it was so before. Left as it is.
- **My mistake:** at the set-up I copied `runner.txt` with a plain file copy, against the rule. The copy was deleted within a minute, its content never shown or read; the file itself was not changed.
- No evidence recorded in the task file; nothing confirmed or closed there. `tools/` holds the scripts; `99_flock_cost.py` goes into `tests/rounds/` to be played.
