# T-2286 steps 6 and 7, T-1226 step 7, sitting 21: tester-2 (a fresh one), 2027-01-02

Dev build of 4c467c5f2 with a56f01a2f merged (v0.24.555), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`. One start, 05:14 to 05:50.
Pieces in `tools/` (`do.sh <piece>`; the first also sends sitting 20's `head.py`), everything printed in `output.txt`. No error or exception of the plugin in the log.

## T-2286: PASS, all 7 steps seen now

| Step | Result | Seen |
|---|---|---|
| 6 | PASS | 32 copies. Of 218 `Animator` and 5 `Animation` in the whole game, switched-off ones too, none under the HUD. The same listing does name the copies' sprites and tweens, so it reaches them (`a2`, `a3`) |
| 7 | PASS, twice | the real button held still on the bar while it played: `_barScrub` True before and after each of three readings, all 16 tweens' values the same, two pictures of the dial 8 and 9 of 255 apart (grain). Let go: they blink on (`a5`). `a4`'s third reading ran past the release: the script's fault |

## T-1226 step 7: what walks PASS; sounds not settled, so the task stays open

The run: 18 s at 830 m, enemies on, looked four ways. WATCH with own enemies on (`b1`, `b3`, `b5`).

- **Life: PASS.** Within 70 m of the far runner none of the watcher's animals or cannibals at five readings; the copies are rabbits, a lizard, a crow, a red bird, all in the run's own list. `far-life.jpg`: none to be seen that the run has not. Six cannibals stood 36 to 49 m from his own body meanwhile.
- **Own sounds back: PASS.** After ESC was pressed the level is 0 for 1 s, then as before WATCH (median 0.05 and 0.05).
- **Nothing new heard: not settled.** 15 s of the replay started two sounds, both `deer_silka` at (485, 36.6, 398.8), 290 m from the runner (the other play of it: one kind, the same deer call). The run's own count has no such sound. Level: replay median 0.056, peak 0.20; before WATCH 0.051, peak 0.35. Whether that call carries 290 m: an ear, or the event's greatest distance read.

## Sitting 21

| Task | Result | Seen |
|---|---|---|
| T-1255 | fish and shark PASS; **swimming through a shark's copy not played** | `pond.jpg`: the fish at 12.5 and 23.1 s at its place; `sea.jpg`: the grey shape at 23.2 s the same |
| T-1214 | the glider PASS, **no fault** | 26 December's "still round him 0.4 s after the ride" is the game: the ride ends as he lands (8.7 s), he holds the glider on until Drop (11.7 s; `holdingGlider` True all that time). Replay: round him at 9.3 and 11.6 s, off him at 12.3 (`glider2.jpg`); lies where it was dropped (`glider.jpg`). The sled moved 0.4 m only by the call. Left open: whether the houseboat, and sled and raft both put back by one Quick load, were ever seen I did not find |
| T-1598 | a real shark's kill at a spot counts as a death: PASS; **in a run from a new game not played** | health 30 to 0.1 within 3 s, the shark at his place; one line `Death (Real, GameDeath): the game's own death`. With that choice the clock at a spot runs on to the title (17.5 s), as the checker's note on the task says of every death there |
| T-1258 | birds within 40 m PASS by place; **geese not seen by eye** | a crow at 37.4 m in the run, 37.9 in the replay; a blue bird 39.3 and 36.1, read at slightly different moments. Birds perched at 46 m are in the run's picture and not in the replay's (`aimed.jpg`): the 40 m limit the task states. Geese: six copies in one of two films, but round 39 puts him half under water there, so none is in a picture; later there were none at the lake |
| T-2331 | **not settled** | `UserSettings.MotionBlur` set to High for one replay (None again after): no smear or hole in six pictures (`blur.jpg`), but neither was it shown that the blur was at work, nor that a hidden own bird was in view |

Sitting 22: not begun, the half hour and the context were used.

## For who plays next

- Round 39 step 2's `GEESE` is the controller's place, in the lake. The shore is at (642, 61, 402.7).
- Birds to look at: `find lb_ 400` without `lb_groundTarget`; they seldom come within 28 m at the rounds' place.
- `SoundProbe Paths.keySlots[n]`, `.valueSlots[n].Count`, `.Last` give each sound and its place (the `Report` reply is cut short). `b5.py` has the meter too.

## The PC afterwards

The script ended with code 1: the known 1920x1080 line, and four undos of the time of day that found the title (the shark's kill led there).
Saves `back` from `C:\ForestCopies\keep-tester2-0102b`: 0 of 48 files had changed. Window 2560x1664, read after the game closed. Both Dev files left in copy 2 (e8b716b6572d, 23853bab2d03).
Steam running, not restarted. `game-copy.py off` run. No game option changed but the one above, in memory only.
