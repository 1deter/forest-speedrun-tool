# Sitting 13's rest, sitting 14 only looked into: tester-2 (a fresh one), 2027-01-01

Dev build of 0f1f68a3b (the code of 40adbd0da, no code differs; calls itself v0.24.552), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, local site, sends off.
One start of the game, 20:57 to about 21:25. All printed: `output.txt`; pieces in `tools/` (`do.sh <head> <piece>`; the heads are s13's and the T-2860 play's helpers, `sleephead.py` is one whole).

## T-2875: PASS, closed

| Step | Result | Seen |
|---|---|---|
| T-1189, a feather put on half way through a run | PASS | Bag open, axe + feather + sap on the mat, DoCraft; the recipe was `Upgrade : 1 Axe Plane`, counter none before, 1 feather after. Run pictures at 1.56 s (bare), 17.10 and 21.15 s (feather). WATCH with an own bare axe: 1.56 s bare, the bag with the mat at 7.9 and 11.9 s, the feather at 17.10 and 21.15 s as in the run. Own axe bare before, in the replay (by its counter) and after ESC (`feather.jpg`: run bare, feather, later; replay the same three; own before, own after). Between 11.9 and 17.1 s no picture was taken |
| T-2860, a pot thrown down near the fire | PASS | Pot 1.20 m from where the fire really stands (another at 2.59 m), a third on the fire with one thing in it. Captured, RESTART three times: both lie at the same place to the centimetre, one on the fire, none more, nothing taken away in the log (`pot.jpg`, the pot right of the fire). Tries at 2.4 and 1.63 m before it: the same, but outside the mend's 1.5 m |
| T-0894, BACK without effect | PASS | The button's five scripts switched off over the bridge; its own click then does nothing. ESC: log `clicked its BACK`, then the warning `the BACK click had no effect, the menu closes as the game does`; the pause menu is closed, the view is the world. Scripts on again: ESC goes back as always (`took effect (1 frames)`) |

The warning belongs to ESC, which clicks BACK for the player. The plugin does not watch a click by the mouse, so "one click on it" in the row was played as ESC.

## T-1179: the sleepers PASS, the task stays open

Captured 14 m from three cannibals asleep by themselves; RESTART, 15 s, a real W. Two spots, two sides.
In the wait places, turns and sleeping state are the same over 15 s, log `the world waits with you (time scale 0)`. They crouch as at the capture, none stands (`camp.jpg`: capture, wait, 15 s later, after W; from this side the third is not in the picture).
W: time scale 1, the clock runs, they sleep on; the same 4 s later. In the wait they are 0.14 m lower than at the capture and in the run; not visible in the picture.

**The row asked for night, which the game does not do:** by IL (`spawnMutants.updateSpawnConditions`) a surface family is set to sleep only in daylight, before day 7 and up to `maxSleepingSpawns`. Slot 5 is on day 15.
So `Clock.Day` was set to 2 and `MutantControler.startSetupFamilies` called: two of three families slept. The day was set back; nothing was saved.

**Left, never played by the notes** (confirmation-sweep.md; asked for by the task's own steps 5 and 8): zipline, elevator, keypad door, a cutscene in the wait, and the run file alone.

## T-2285: step 6 PASS, the task stays open

Spikes counted from 20 ms (`FrameTimer.SpikeMs 20`, back to 25 after). Three lit throws in a run and three without, 2.5 s from each throw, and 2.5 s without a throw in both: 0 frames of 20 ms or more in all eight.
That the bottle breaks inside the 2.5 s was looked at in one more throw: 8 small flames, one fire.

**Left: a run from before the change with a molotov.** None of the 394 files in the copies' `runs` folders names a molotov. A way: copy 3 holds both files of v0.24.538 (the change came with v0.24.551). Put them into copy 2,
start with `--no-deploy`, film one throw, copy the spot and its run out before `end` (the clean-up deletes them), then start this build and WATCH it. Two starts. Not tried.

## Sitting 14: not played

T-0774: only looked for. The Cave row was not on the EDIT page of a spot with a start state as it opens; by the code it stands with the Spawn coordinates (`PracticeModule.Edit.cs`, `DrawCave`), in a part that has to be opened first.
T-0512: the code of the QA tab has one text box, the tester's name; the "live reply box" of the task is `LiveLinkModule`'s and needs a live session.
T-1053, T-0752, T-0593: not begun. The context was full.

## The PC afterwards

Closed by the script. Saves against `C:\ForestCopies\keep-mk-start`: 0 of 48 files had changed. Window 2560x1664, as it was. The game's options not touched, field of view 95. Steam running, not restarted.
Copy 2 holds both Dev files of 0f1f68a3b. `game-copy.py off` run. Exit code 1 is the known 1920x1080 line.
