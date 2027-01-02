# T-2287, T-2889, T-2888, a clean start: tester-2 (a fresh one), 2027-01-02

Test copy 2, slot 5 (the list looked at before each start: ANONYMOUS), `alone`, Dev build. Three starts:
1. f58344722 (d17130231 with the notes of 4283db663): T-2287, and T-2888's first try. 07:12 to 07:29.
2. f07bea910 (1e118497c merged in, the coming v0.24.556; the title still says v0.24.555): T-2889, T-2888, the clean start. 07:31 on.
3. The same build, 07:53: T-2889 step 4 from the chair, and the chair after a load (`d1`).

Pieces in `tools/` (`do.sh <piece>`, the first time with sitting 20's `head.py`; `c0` first in a new start), what they printed in `output.txt`.

## T-2287: PASS, steps 1 to 7

| Step | Result | Seen |
|---|---|---|
| 1 | PASS | the old run `e2e-s22-armsy` has no `cf` line, its body came at 15.181. In the new run every visible flame after the swap has parent null (`a1`) |
| 2 | PASS | creepy lit 7.91, killed 11.33, body 13.288 by the run's file, flames in it marked `@`, out 15.432. Replay: after the swap 0.0 m from the run's four, out between 15.29 and 15.35. Every 50 ms over the swap: 4 flames, once 8 for one reading at the swap, never fewer (`a2`). The log line is there. `flames.jpg` top row (0.9 s after the swap, not 2 s: they are nearly out by then), `creepy-swap.jpg` (the last picture is the run's) |
| 3 | PASS | paused at 12.288, 14.288, 15.288 and back: 4 each time, 0.0 m from the played ones; before the swap played against jumped at the same clock 0.01 m (`a3`) |
| 4 | PASS | killed 0.3 s after `Burn`, body 10.14: 4 flames on its bones, 4 in the replay, 0.02 to 0.06 m from the run's at rest (`a5`) |
| 5 | PASS | `male`, lit 8.12, killed 10.14, body 14.979: flames beside it at 0.0 m, 3 to 6 all the way from 8.2 (`a6`), out at 20.2 to 20.8, the run's file says 20.5 and 20.7. Flat place, no slope tried. `cannibal-swap.jpg` |
| 6 | PASS | a new start of the game: 4 flames, 0.0 m (`a8`) |
| 7 | PASS | after each ESC no flame of the replay left, no exception, no `could not be read on` |

- In the pictures two of the creepy's flames look smaller in the replay than in the run at the same clock (particles about equal). Seen in one pair, not measured.
- The cannibal at 13.6, before the swap, lies level in the replay and a little tilted in the run.
- A read that lists the flames and then asks each for its place can show 0 just at the swap (`a8`, 13.21): they change between the two reads. `a2` and `a6` count in one read.

## T-2889: steps 1 to 4 PASS, one leftover at the chair; 5 to 9 not played

| Step | Result | Seen |
|---|---|---|
| 1 | PASS | rowed 37 m, RESTART: at the spot, no parent, `currRaft` null, controller on, kinematic False, the axe (80) in the hand in the first reading, walks 6.26 m. `let go of the oar` in the log. `o1.jpg` |
| 2 | PASS | rowed 76 m, Quick load: at the spot, free, walks 6.36 m, raft 0.0 m off its place, rowed again 37 m, let go by hand. The log has no "1 put back": the load itself had put it back, as in sitting 24. `o2.jpg` |
| 3 | PASS for the load | Quick load while sitting, RESTART 0.25 s after Take: free, `sitting` False, walks 6.3 m, axe back. `o3.jpg`. Sitting down again afterwards: see below |
| 4 | PASS | Go from the oar: free at once, hand empty, the axe back at 0.9 s, walks 6.26 m. From the chair, sitting (`d1`; in `c4` he was not): free at once, the axe there, walks 6.26 m, log `up from the seat`. `go-chair.jpg` |

**The leftover (`c7`):** the chair's own `activateBench.Sitting` stays True after the load; the game clears it only on Take, Crouch, Jump or a forward press within 4.75 m.
So the first Take at that chair does nothing but clear it and switch the trigger off; three more on the spot did nothing either. Without a load each Take sat down or got up, twice each.
Gone 6 m off and come back, Take sits him down again; the same after RESTART and after Go while sitting, each once (`d1`). Clearing it with `UpFromBench` would mend it.

For the script: the chair at (636, -709) is not taken from the south (`checkForCloseWall` True), from N, W, E it is. That is why `c3`'s, `c4`'s and `c5`'s later sits failed. The real E did not reach the game.
`GameObjects can not be made active when they are being destroyed` came twice in this start, the first at step 1's RESTART.

## T-2888: steps 1, 2, 3 and 5 PASS; 4, 6 to 11 not played

- **1:** the `food` line has `|rack:` ids. Raw at 6.9 s; dried (632 s, Cooked); RESTART: Cooking at 6.3 s, one piece, same place to the millimetre, same turn, the same rack object, a new piece; 13.2 s a few seconds on. `rack.jpg` (raw, dried, after RESTART; the dried one is at night).
  The log: `1 piece(s) of food dried since made anew from the save`, `food on racks: 43 as old as at the capture` (42 are the save's own).
- **2:** dried after a RESTART, RESTART: raw again (`b8`). RESTART while raw: age back, the same object id (`b5`).
- **3, 5:** a piece made anew by RESTART was last seen raw at 485 s and Cooked at 509 s; eaten with Take held (fullness 0.40 to 1.00, gone from the rack), RESTART: back, raw, 6.3 s (`b7`, `b9`).
- **For the script:** raw food at ten times the speed vanished in several tries. In the first start cannibals were around him (left from the burning films) and the rack went too (`b3`); in the second one stood near in a later try.
  Who takes the food was not seen. `press` counts frames: `press Take 0.3` is refused; eating needs `hold Take 1.2`.

## Clean start, an ordinary spot: PASS

No error of the plugin at the start, only the copy's known SteamAPI line. RESTART and Quick load of a spot on the meadow: in place, walks 6.26 m, no error (`b8`).
Later in the play one exception of the game's own cannibal code (`mutantSearchFunctions.setToRescueRunPos`), not looked into.

## Not played

T-1255's run and T-1598 with the run file alone: to the next tester.

## The PC afterwards

The starts ended with code 1: the known 1920x1080 line. Saves `back` from `C:\ForestCopies\keep-tester2-0102-s25` and `-s25b`: 0 of 48 files had changed, both times. Window 2560x1664, read after the game closed.
Both Dev files of f07bea910 left in copy 2 (5359e5dfdf3a run file, 564c647b6070 practice file, md5). Steam running, not restarted. `game-copy.py off` run.
