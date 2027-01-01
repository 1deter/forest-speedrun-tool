# T-2860 in game: tester-2, 2027-01-01

Dev build of bab338923 (calls itself v0.24.547), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site, all captures new. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>`. Times are the game's own seconds.

The list is taken round the place the fire was ordered at, up to 2 m north of where the fire stands: it holds both places the pots of I-1732 lay at, and piece 7's own pot, 1.8 m south, only in the 4 m list. The list of pots lying at the fire can see one: a pot thrown down with the game's `FakeDrop` was in it (piece 7c), and the log says at each load with an own pot that one was taken away.

| Step | Result | Seen |
|---|---|---|
| 1. RESTART | PASS, 3 of 3 | No pot within 3 m at once, 0.5, 1.5, 3.5 and 8.5 s later; `1 pot(s) thrown down by the load at their fire, taken away`; none in the picture (`step12.jpg`, bottom right) |
| 2. WATCH, ESC | PASS | None about 2 s and 11 s into the replay, nor in the pictures (top); after ESC the own pot is on the fire with both things, none beside it (bottom left) |
| 3. Stew after a replay | PASS | WATCH 9 s after the last thing, ESC after about 11 s of the game's time. 14.9 s in the capture + 15.1 s after ESC: done at 30.0. Log: `pots: 1 as long on the fire as at the capture` |
| 3b. Old pot, young stew | PASS | The pot 47 s on, the last thing 10 s ago. After ESC: Cooking, done at 30.5 s (16.7 + 13.8). RESTART (no pot in the world before; and while the same stew cooks): Cooking, age 10.1, done 21.0 s later. Full load: Cooking, 10.1, done 20.1 s later. RESTART once it was done: the known gap, stays Cooked |
| 3c. Cooked stays cooked | PASS | 62.9 s at the capture. RESTART, Full load, RESTART from a world without the pot: Cooked at once and more than 5 s on. `_doneTime` 62.86 in each of the first 12 reads of the Full load, status Cooked throughout |
| 4. Stew in a start | PASS | 9.3 s in: done 21.0 s after RESTART. A second RESTART once done: Cooked, `0 as long on the fire as at the capture, 1 further on already and left`, its age begins at 0 |
| 5. Full load of it | PASS by 3b's | 20.1 s, a state of the same age |
| 6. Contents | NONE SEEN | No pickup of any kind within 4 m after RESTART, in the replay or after ESC |
| 7. A pot that belongs there | PASS | Thrown down 1.8 m from the fire, another put on the fire, captured. After three RESTARTs it lies at the same place (in the list 0.2 s after, all 7 s read), one on the fire with its thing. Not within the mend's 1.5 m: that near one was not played |
| 8, 9 | not played | |

My first try of piece 2 put no pot on (he was held in the wait for the first move) and my first try of piece 3 looked for the done stew by a component that is off by then: both played again, the later output counts. Between them the clean state held two fires, one since.
