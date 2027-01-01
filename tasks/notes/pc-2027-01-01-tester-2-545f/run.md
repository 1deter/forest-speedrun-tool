# Version 545: the snow camp reading (I-1723), the rest of T-2328. tester-2, 2027-01-01

Dev build of 8b306d443 (v0.24.545), test copy 2, slot 5 (list looked at each time: ANONYMOUS), `alone` held, site token empty, address a local site.
Three starts: both files (1 to 3), the run file alone on round 1's local site (10 to 13), both files again (20 to 22). All printed: `output.txt`, `22.out`; pieces: `tools/`.

| Step | Result | Seen |
|---|---|---|
| I-1723 a, a capture | THE FAULT IS REAL | Three of five meds and a coin taken at the snow camp. After `capture` and 5 s all stand again (`Meds 00110` -> `11111`, `Coins (1) 00111011` -> `10111011`) |
| I-1723 b, a Quick load | THE FAULT IS REAL | Taken again; 5 s with nothing loaded: still gone. After `restore` and 5 s all stand again |
| T-2328 step 4 | PASS | Official run, run file alone: a gate finished at 21 s, turned and turned back, then a wall, a floor, stairs. WATCH: not there at 19 s, then there, turning at 31.0, turned at 33.3, back at 38.5; wall, floor, stairs each at its time (`gate-watched.jpg`) |
| T-2328 step 5 | PASS, task confirmed | That run as the comparison in a spot run: nothing at 15.7 s, then the gate, the wall and the floor as outlines of logs at their times (`compared.jpg`). Log: `4 building(s), 4 as models ..., 0 as boxes`. The stairs by that line only, not looked at |
| T-0644 | NOT PLAYED, open | My context was used up |
| Sitting 5a | NOT PLAYED | The same |

## For who builds the mend of I-1723

- No replay was involved. Each time the three zones came back as other objects with the same seed and the same marks.
- **The taking was not in the zone's marks:** `Data._instancesState` read the same before and after it, with the thing gone 5 s. So writing those marks into the state file would not be enough by itself: which things are gone has to be read from the zone's things (`instances[i]` null or off).
- One Take near `Meds 0` and `1` took a third one too; in `camp.jpg` the lines are taken, after the capture / taken, after the Quick load.
- c) of T-2854.md (ESC after a WATCH that loaded a start) was not played.

## Not as the page has it

- No list offers an official run as a spot's comparison (another route). I gave it by a bridge call: `call ... set_ReferenceAttempt @BepInEx_Manager::<practicerun>._watchRun`, set while the start waits for the first move.
- The gate was turned by the calls of round 36, not by its key. Its first "open" call changed nothing in the run, and nothing in the replay either.
- In the comparison I could not see the gate's outline turn: at 25 and 34 s it looks alike. The step asks for logs and no boxes, not for a turn; whether it should turn is not for me to say.
- Piece 21 failed by my own fault: that spot's end lies where I put him, so the run was over. 22 is the same with another spot.
- `newrun` needs a new category to have reached the game: the first try of piece 10 was 40 s too short, the second went.

## Left

- T-0644: a run without the bridge, the Release file alone, real keys, then `marks.txt` on the local site. `tools/release-hand.py` is a start for it and was NEVER RUN: deploy, local site, category, start, put back. Read it before the first use. By the code only: `marks.txt` wants a green or approved run, and in a Creative game its own cheats are let through.
- T-2328: nothing of steps 1 to 5, but the ghost's stairs by eye.

## The PC afterwards

Games closed by the script, no crash. Steam runs, not restarted. Window 2560x1664, read after `back`. Saves put back from `C:\ForestCopies\keep-tester2-0101-545e`, kept.
The run is kept in `C:\ForestCopies\keep-tester2-0101-545f-run`. Copy 2 holds both Dev files of 8b306d443. The hands ended with code 1 for the known line about the saved window size (1920x1080).
