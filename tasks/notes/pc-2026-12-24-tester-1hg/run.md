# PC tester "tester-1", 2026-12-24 from 15:55 UTC: v0.24.507's gates 7, run P (5, 6), 8

Main install, Dev build of 238d8071e, exe start, saves folder 0, borrowed save in Slot 1, local site on 5085.

## Gate 7, T-2254 steps 1 to 4: PASS
A new run `zz-h` (1920x1080): a finished shelter's house at 4 m and a stick marker's flag at 3 m, both with their R. Recorded once, watched at three sizes, changed during the replay.
Distance of the card from its camera (the scale is 0.002778 everywhere):

| Screen | Replay: house, flag | The game's own card, standing there |
|---|---|---|
| 1920x1080 | 3.7125, 3.7125 | 3.7125 (house and flag in the run, house again after it) |
| 2560x1440 | 4.9500, 4.9500 | 4.9500 (house) |
| 1280x720 | 2.4750, 2.4750 | 2.4750 (house and flag) |

Place on the screen 0.4886, 0.4397 against 0.4885, 0.4392 in the run: under 1 pixel. Picture `gate7.jpg`: left the run, middle the game's own at that size, right the replay
(rows: house 1080 / 1440 / 720, flag 1080 / 1440 / 720; in the flag rows the result panel covers the middle).
The size followed each change of the resolution with the replay paused. Step 6: the line is not in the log. Step 5 not looked at.

## Run P and gate 5, T-2297 steps 1, 3, 5, 7: PASS
Runs `zz-f` (no start state, 57.4 s) and `zz-s` (start state, 49.9 s): the first death by a fall, no enemy about (health 30, a drop of 95 m; with 100 the runner lives with 11),
woken in Cave 2 after 23 s, moved inside the cave to (-186.83, 53.45, 1011.40), then walked out by forward and *Take*, some steps, the end.

- The file of `zz-f`: `death` 4.477, `cave-enter` Cave 2 23.874, `cave-exit` Cave 2 34.479. Once each, no `cave-exit` before. The log has no cave entry from the capture.
- **Step 3** (and 2's shape): WATCH shows the surface with its trees, the cave from the wake-up, the surface after the exit; a jump back to before the death shows the surface again. No line `taken from its path`.
- **Step 1**, v0.24.505's official run of 48.403 s (a copy under a spot of its own: id, route and runner changed in the copy): the same, with `this run's first death captured the runner, taken from its path` once.
- **Step 5**, spot `zz-g` with the split `cave-enter-cave02`: the split was still open after the capture (split 1 came only when advanced by hand at 47.9 s).
- **Step 7**, watched from the beach 300 m off, with and without a start state: place (2 cm), look, hands, bag view and cave state as before. `ReplayFarViews` off, from a rock 8.3 m above the ground by Cave 2:
  still on the rock (1 cm).
- Not done: a run that ends still in Cave 2 (step 3's second half).
