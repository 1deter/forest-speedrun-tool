# PC tester "tester-1", part 37, 2026-12-22

Goes on from `pc-2026-12-22-tester-1t/run.md` (ee145fac7, this branch holds it). Main install, Slot 1. Stopped at the 250k context cap.

Builds, both Dev, in worktree `tester1-111`:
- **A** = e4d8e704 with one local change, `PracticeRunModule.ReplayBar.cs:290` `i < 4` to `i < L.ViewW.Length` (never committed, gone).
- **B** = 2521082b, no local change. The worktree and `nc.py` / `m.py` stand on it now.

## PR 142 on the combined build

| Step | Build | Result |
|---|---|---|
| 1 views | A, bar on B | PASS: opens in FIRST PERSON, V goes to THIRD PERSON, FREE and back. NOT checked: Views > REPLAY and its preview |
| 2 third person | A | PASS: angles the same (17 / 144.5) in 8 reads while the runner turned; figure in the middle; the mouse turns, the wheel goes from 2 to 60 m, SCROLL ZOOM in the key row (`shots/w_all.jpg`). NOT checked: a cave, mouse up / down |
| 3 restart keys | A | PASS: R (restart) and F7 (new game) twice each while WATCH loads and once in the replay do nothing; after ESC, R restarts. NOT checked: the checkpoint key (not bound here), the menu's RESTART on these builds |
| 4 SPACE at the end | A | PASS in all three views; 0.5 s later the clock is at 0.5 s and the camera is at the start. A short glide in the first 0.5 s would not have been seen |
| 5 the bar | B | PASS at 1366x768 and 1920x1080, three views, no cap missing or cut (`shots/bars.jpg`) |
| 6 health, god mode off | B | PASS. Control: the game's own `Stats.Hit 5` takes 5. In noclip and in WATCH it takes 0, health stays 40 in noclip. After ESC health 40.02, food and water as before, stamina 59.9 before and 60 after, energy the same 60; then a hit takes 5 again. Both log lines there. Cannibals never hit in the noclip test, nor in 10 s without noclip, so the hits are the proof, not they |
| 7 Follow on the local site | - | NOT started. The site is built in `tester1-111` (Release); `lsite.py` starts one, `scripts/site-smoke.py` shows register + upload |
| 8 lighter | A | Flame PASS, 44.65 s run (`lighter.run.gz`): live on 4.56, off 26.57, on 27.11, off 35.06, on 38.07; WATCH 4.46, 26.59, 26.94, 35.04, then about 38 (red light in between, see 9). Grabs about 0.08 s apart. `Held lights: 40 parts and 54 changes in the run, all on the copy.`, no warning. NOT checked: clicks, swimming |
| 9 own lighter lit before WATCH | A | **FAIL**: the watcher's own light stays on, walls lit at 3.2 s and 36 s where the run is dark (`shots/own.jpg`, that sheet is the lit case). A bomb in the hand of the saved start blinks red through the whole replay (`shots/lighter.jpg`). Being fixed separately. NOT checked: the flame's place in THIRD PERSON |
| 10 to 14 | - | NOT started |
| 15 size | A | 1,410 bytes of `hp` / `hs` lines in the 44.65 s run. Hitch NOT checked |

- Also: "WAITING FOR THE FIRST MOVE" stays over a replay on a spot without a saved start (A). Being fixed separately.
- Three held problem reports on B, all game errors around quick loads, not checked on an older build: `Coroutine 'toTrack' couldn't be started because the game object 'mutant_male_BASE' is inactive` (and one more coroutine line, zzt119w), `NullReferenceException at CustomActiveValueGreebleSuitcase.UpdateGreebleData` (zzcab). No plugin error line in that session.

## PR 139, and the combined checks
Nothing done in this part.

## runner.txt
From a terminal outside the Claude app `C:\Users\user\AppData\Roaming\ForestOverlay` does not exist. The file with the dead address is only in the app's own copy, `AppData\Local\Packages\Claude_...\LocalCache\Roaming\ForestOverlay`. I found no backup of a live one, and earlier notes say it was absent. The install's config has the runner id and site token (both set) with the live address. Left alone: delete it when no tester's game runs.

## Handover, in this order (coordinator's messages up to 14:33 UTC)
1. On 2521082b: WATCH with the bar was looked at paused, in three views (step 5); still to do, one run with a lighter strike that lights, one that fails, and a burning torch: each sounds once in WATCH, and a torch lit before the start is heard from 0. Then PR 142 steps 7, 10 to 15 and the gaps above.
2. PR 139 on 2521082b: WATCH with an empty bag, of an old run, frame cost of recording bombs and sounds, the book's sounds. Fire sounds: catch fire, wait until it is out, read that sound's getPlaybackState, getVolume and parameters, then see whether the replayed fire goes on at full volume to the end (end of `tasks/notes/T-1196.md` on claude/project-thread-vl2mf7). It holds the release only if the replayed fire is plainly wrong. The bomb's tick starting again after a jump is intended.
3. Two combined checks: (a) bombs, sounds and bodies in a replay: pause, slow speed, jump on the bar, play on; (b) run lines and checkpoint dots at the feet in all three views.
4. PR 139 at **d4353f3a** (not 03e19408): key prompts (two ILScan look-ups first), book, inventory, thrown weapons, dropped items, the multi-thrower; steps in T-1192 to T-1195; a glance at the arms and the ghost.
5. The timed checks and leftovers: part 35's handover, items 3 and 4.
- No e2e smoke: tester-3 runs the full suite on the combined build.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\677150174176\scratchpad\t` (all earlier ones too; new ones also in `tools/` here). Starting copy beside it in `bak`: change the session number in `back.py` and `e2e.sh`.
- After taking over: `testcfg.py`, then `cfg.py set Site.SpeedrunKey= Site.Token=`, `redeploy.sh <worktree>`, `setup.sh` (spots zzl = lighter in a cave, zzcab, zzt119w). For a smaller window first set `displaymode._borderless.Value false`, else SetResolution does nothing.
- `FETCH_HEAD` is per worktree: check the commit after `git worktree add`. My first build was main by mistake; nothing here comes from it.
- `select` after a `Reload` without `restart` hides the ghost and the run line in WATCH (my setup, not a fault); `won()` restarts first now.
- The lighter is Q; with a bomb in the hand Q lights the bomb. The effects volume on this PC is 0 and I did not change it.

## End
Game closed. Config and plugins equal to the copies from my start; the two DLLs have the hashes in v0.24.490's SHA256SUMS.txt; the saves folder equal to the backup. 2560x1664 as found, `game` free, `alone` never taken. Sends were off, site address dead, speedrun.com key and site token empty in the test config: no upload or submission.
