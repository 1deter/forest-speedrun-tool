# PC tester "tester-1", part 38, 2026-12-22

Goes on from `pc-2026-12-22-tester-1u/run.md` (ae6eb5bb1; this branch holds it). Main install, Slot 1, 1920x1080 window. Stopped at the 250k context cap (the hook's warning) after item 1 of the coordinator's list.

Build: **a88d7165**, Dev, in worktree `tester1-111`, no local change.

## Item 1: PR 139 on the combined build: PASS, with the gaps named below

| Check | Result |
|---|---|
| Fight run, 33.69 s (`fight-r1.run.gz`): 2 bombs, 2 blasts, 850 sounds, 17 bodies, 17 actors | Live and replay frames at 24 times look the same: bombs, enemies, the dead cannibal at the runner's feet (`shots/r1cmp.jpg`, `r1b.jpg`; compared by eye). Both blasts were behind the hill, so their look was not judged here (part 36 did) |
| Whole run at 1x | Clock rate 1.000; 837 of 850 sounds started by 33.15 s |
| Pause | Clock stands, 0 running sounds, picture unchanged 1.2 s later, no sound started |
| Jumps on the bar while paused | 5 jumps, 0 sounds started. Jumps were made by the clock's own Seek over the bridge, not by dragging the bar |
| 0.1x | Rate 0.101; 16 sounds started in 0.47 s of the run |
| Play on after a jump to 12 s | Rate 1.014, sounds go on |
| ESC | 0 running sounds, nothing of `ForestOverlay_*` left at the scene's root |
| WATCH with an empty bag | PASS on a spot without a saved start (bombs, dynamite, spears, axe all 0): the bomb's copies were made, bag still empty after. One harmless count: `1 not on the copy (first: 29/BillBoardPickUp)` |
| WATCH of an old run | PASS: 11.77 s run of 2026-12-20 opens and plays, lighter lit in the hand, no error (`shots/w7.jpg`; also PR 142 step 14 for the lighter) |
| Cost, frame time at a quiet spot | Recording on: 3.45 ms with 0 bombs, 3.56 with 1, 3.71 with 5. Recording off: 3.60, 3.63, 3.56. One pass each (the second pass of "on" stopped on a throw that did not come), so differences of 0.1 to 0.2 ms are within the noise |
| Cost, own time in a fight (profiler, 4,150 frames) | A frame: actors 0.016 ms, sounds 0.004, bombs 0.001, bodies 0.001. Each sound start 0.014 ms. Worst single call 0.53 ms (actors) |
| The fire on the runner | Not wrong. `Stats.Burn`, also twice 4 s apart: both `player_onfire` sounds end (11.46 and 13.48 s), FMOD answers STOPPED, and the replay's running sounds go 2, 2, 1, 0 at 5, 10.7, 12.9 and 14.8 s. The glow in THIRD PERSON is there at 5.7 and 10.8 s and gone at 13.3 (`shots/fw.jpg`) |
| The book | Its opening sound is recorded and the replay started 88 of the run's 88 sounds. The bag's two sounds too |

Not covered or open:
- **Fire sounds without an end line in part 36's run** (`player_onfire` from 4.2 s to the end of 31 s): not repeated. In my runs the player's fire always got its end. That run had burning cannibals around the runner, so he may really have burned to the end; that is a guess.
- `getVolume` and the parameters were not read: no instance was left to read once the fire was out.
- **A page turned in the book:** the wheel turned no page, so no page sound was tested. The B key opens no book on this PC (not looked into; it may be bound to another key); I used the game's own `Create.OpenBook`.
- Bodies of kind `encounterFeedingGoFake` are recorded (6 or more in the fight run) and never shown: `the game has no such body here`. Nothing was seen missing in the picture.
- Flames on the ground, on bushes and on enemies are not in the replay. docs/replay-coverage.md says so already.
- Heap in the profiled fight: 9,749 KB/s, the overlay's part 6,204. The profiler and my bridge listings ran then, so it says nothing about recording. Other 30 s windows of this session had the overlay at 81 to 1,792 KB/s.
- Nobody listened: the effects volume on this PC is 0 and I left it.

## Items 2 to 6: not started
Nothing here says anything about them. Item 5 (the viewer's own lights) is the one a88d7165 changed.

## Handover, in this order (the coordinator's list)
1. Item 5 on a88d7165: `own.py` is the lit-lighter case (spot zzn, dark cave), but it looks at one view only: add THIRD PERSON and FREE, a bomb in the hand, WATCH pressed again from the list, and the lighter after ESC.
2. Item 2: one run with a strike that lights, one that fails, a burning torch; a torch lit before the start is heard from 0.
3. Item 3: PR 142 steps 7, 10 to 15 (14 is half done above), step 8's clicks and swim, a cave in THIRD PERSON, the checkpoint key, the menu's RESTART, Views > REPLAY and its preview.
4. Item 4: run lines and checkpoint dots at the feet in all three views.
5. Item 6 last: the three quick load errors on v0.24.490. They do not hold the release.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\934365187602\scratchpad\t` (all earlier ones too; new ones also in `tools/` here). Starting copy beside it in `bak`: change the session number in `back.py` and `e2e.sh`.
- After taking over: `testcfg.py`, `cfg.py set Site.SpeedrunKey= Site.Token=`, `redeploy.sh tester1-111`, `setup.sh`, `s0.py` (1920x1080 window).
- Cannibals die by `EnemyHealth.HitReal 500` while a run goes. `Hit` does nothing, and while the spot waits for the first move they do not die.
- WATCH finds a run only when the spot's route is the run's: give `asspot` the spot file the run was made on.
- After `restart` of a cave spot from the surface wait about 7 s before WATCH, or the spot before is played.
- Tab is the bag.

## End
Game closed. Config and plugins equal to the copies from my start; the two DLLs have the hashes they had at my start (v0.24.490); the save slots equal to the backup. `game` free, `alone` never taken. Window size in the registry was 1920x1080 at the end; I wrote back 2560x1664, the size part 37 found. The other testers' games share that value and may write it again. Sends were off, site address dead, speedrun.com key and site token empty in the test config: no upload or submission. `runner.txt` not touched.
