# Sitting 12 (WORLD, Game off) and T-1651's markers: tester-2 (a fresh one), 2027-01-01

Dev build of ed9b2136b (same sources as 4400304b9, calls itself v0.24.552), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, 1920x1080 unless said.
One start, 19:47 to 20:14, 37 pieces with real mouse and keys where a hand is asked for. All printed: `output.txt`; pieces in `tools/` (`do.sh` puts s13's `pre.py` and `m.py` and `wl.py` before each).

| Task | Result | Seen |
|---|---|---|
| T-0451 | PASS, closed | Noclip by KEYPAD -: W 14.4 m, E up 12.0 m, Q down 6.0 m, off: on the ground. Go to clicked, `428 79 -4` typed, GO clicked: at (428, 78.5, -4), the menu shut, the same view (270). That place is on the surface. Fullbright ticked and its slider dragged to 2 and 97 in a cave: picture 4 / 21 / 97 of 255 (red channel), off again 4 (`cave-fullbright.jpg`). During a replay, Practice, a plain spot, its RESTART clicked: the replay ends ("your own game is back"), he stands at the spot 7 m from where he was before the replay, and walks |
| T-1066 | all but one line, **open** | At the lab, Filter's EDIT, TAB, a lab box under the crosshair ("HellCorridor / Collision"), MOUSE 1: that one gone, 1 HIDDEN, the rock stays and is the next aimed at (`filter.jpg`, top). TAB: Draw distance typed `20` and ENTER, HIDE on a row: 2 HIDDEN; the x brings one back, CLEAR ALL the rest; ESC leaves the filter and the freecam. A creepy's box: one click, and still hidden 5 s and 13.8 m later (bottom): better than "moving shapes coming back is known" |
| T-1072 | all but one line, **open** | In the cave by the door, flashlight in hand, shadow quality VeryHigh (the lamp's shadows Hard, None at UltraLow), 12 black boxes hidden: brightness the same (27.2 / 26.9 / 27.2, 48.3 / 48.3 / 47.9), the picture differs by no more than two pictures of the same state do. Set for the game's life only, put back to UltraLow |
| both, the run that forbids the freecam | **seen, but not in a real run** | No run of a category starts beside the practice file, and the run file alone has no freecam. So run mode was switched on by its own call: KEYPAD * does nothing, "Run mode: freecam is locked during a run." (`game-off.jpg`, right); run mode off, the key flies again. The category was none, which locks everything. Whether that is enough is the coordinator's to say |
| T-1252 | PASS, closed | God mode, no blood, no stagger ticked. Game off: a cannibal's hit 100 to 60 and 20, blood on the screen; a fall from 26 m: 100 to 56, blood, his walk held for about 1 s. Game on: the same fall costs nothing, no blood, "hard landing cancelled". Settings has no GAME page while it is off, and the three ticks are as they were after it. A comparison run's markers, labels and line: there, gone with Views off, there again (`views-markers.jpg`) |
| T-1651 | PASS, closed | A run with a bomb and an axe crafted and the pause menu opened and shut at one place, and three of these again 2.8 m off. In its replay one label of 4 lines and one of 3: 13 px at 1080p, 17 px at 2560x1440, nothing cut; side by side they don't touch, one behind the other they stand one above the other (`markers.jpg`) |

## Lines of the page that were wrong, corrected

- Noclip goes up by E and down by Q, not SPACE. `428 79 -4` is no cave.
- A fall of 6 m (9 m too) hurts nobody: the game's own fall damage begins at a landing speed of 28, which 26 m gives.
- `inv` things given over the bridge leave no marker in a replay; crafts and the pause menu do.

Not seen: a cannibal's hit with Game on again (28 s, none came); the game's own god flag was back on.
The first craft failed (a crafted axe was in the bag already; `room=True` helps).

## The PC afterwards

Closed by the script. Saves against `C:\ForestCopies\keep-mi-start`: 0 of 48 files changed. Window 2560x1664. Steam running, not restarted. Copy 2 holds both Dev files. `game-copy.py off` run.
The round's only PROBLEM line is the known 1920x1080 one. My three test runs deleted.

Left: the one line of T-1066 and T-1072; T-2284.md step 4, T-2285.md steps 5 and 6, not begun (the context was full).
