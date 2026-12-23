# PC tester-3, fifteenth start, 2026-12-22 from 23:47 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev builds, 60 fps cap, two other games running. Continues `pc-2026-12-22-tester3m` (e51c13429). Stopped at the session's context cap in part A of T-1346.

## PR 153, the shape filter (T-1066) at 45c5a6e9
Real clicks and keys, a picture after each step, compared with `docs/mocks/T-1066.html` rev 4 (`filter.jpg`: the WORLD page, a hovered HIDDEN row, aim, after HIDE, a hidden UI with shading, HIDDEN scrolled).

| Step | Result |
|---|---|
| Filter > EDIT with Colliders off | PASS: window closes, freecam, FILTER, Colliders on, panel left |
| Panel with 9 hidden and 8+ drawn | PASS at 1920x1080 and 1024x768: nothing overprints, ends above the key row, both lists scroll by the wheel, CLEAR ALL empties HIDDEN. Dragging the bars: not tried |
| Hovered rows, HIDE, x | PASS: white in the world, one shape at a time |
| TAB, HIDE, UNDO, NEXT by mouse | PASS on a body pile. NEXT went round two nested shapes, no more; both were the player's own |
| Shading | PASS: fill stops at the ground. Frame: cave 5.5 to 7.3 ms, meadow 5.0 to 5.9 ms |
| Typing a distance | PASS: applied by Enter; Esc ends the typing only; Esc again leaves the filter and its freecam |
| UI hidden, TAB | PASS: no panel |
| Hide black boxes | PASS: 12 hidden, 12 back. Recorded as freecam use in an attempt: NOT tested |
| Noclip | Panel and TAB work; aiming **FAILS**, below |

**Fault: shapes that move.** A hidden shape is kept by its position (`...pushCollider@1285.3 -68.5 604.8`), so it is back once it moves. A creepy's `pushCollider`: 7 HIDE clicks, still drawn, 7 dead rows. The player's own `wallTrigger`: still drawn and lit after HIDE. In noclip the crosshair takes the player's own `MainCamNew / Grabber`; hidden, it is back after half a metre. With shading on in noclip the player's own shapes tint the whole view.

Other than the mock: Shading's row is dimmed while off; the keys read CLICK, RIGHT CLICK, MIDDLE CLICK. cb1d09a5 (the filter's keys off in a replay) is not in 45c5a6e9 and was not tested.

## T-1346 at 22153e96, spot x1 meadow, real keys (`a1346.py`)
| Step | Result |
|---|---|
| A1, W held through F7 | 7 of 7 counted tries start the clock and move him. 3 more tries stayed at the wait: in two the script reported focus lost to another window or the key not sent; the first script did not check focus, so for the third (first round, try 5) the reason is not known |
| A1, S and W + Shift held | PASS, twice each |
| A1 with the menu's button and W held | NOT done: another game's window lay over the button, the click was refused |
| A2, nothing, then tap W | PASS: waits 2.5 s, starts at the tap |
| A3, Space, Ctrl, left click | PASS, each on its own |
| A4, click on RESTART in the menu | PASS: waits; a W tap then starts it |
| A5, RESTART bound to E | NOT done: `setting practice.goToSpot E` is not a setting |
| A6, abort with W held | NOT done (F7 in a run, then W held: starts, as it should) |
| B1 | Log only: `Hold: a fall had begun at a spot on the ground - ended, he stands.` Viewmodel and landing sound not looked at |
| B2 to B4, C, the last section (T-1349) | NOT done |

`mutant_male_BASE is inactive` coroutine errors came at two restarts with cannibals near.

## Not done, in the coordinator's order
1. The rest of T-1346 (above).
2. T-1302: WATCH a cave run by clicking, from the surface and in the first-input wait.
3. Own inventory back after a replay.
4. PR 145 step 12 (`s12.py rec`, then `watch`).
5. The lit lighter after a Full load and five `ww.py`; the book reading (T-1193 step 2); the fire sounds (T-1196, cloth first).

## State and how to go on
Game closed, lock game-3 free, config and `my-segments.txt` put back, my `0\SinglePlayer\Slot5` taken away, tokens and the speedrun.com key empty, `runner.txt` not touched, shared window size 1920x1080 as found. 22153e96 is on the copy and in `x3\dll`.
1. As in `pc-2026-12-22-tester3l/run.md`; worktree name to replace in `x3\tools\*.py`: `great-napier-e284aa`; probe number 541 to 542, `x3\out\n.txt` too. Copy `Slot5` to `0\SinglePlayer` first.
2. `act.py` (new, in `x3\tools`): real mouse and keys from lines on stdin; it refuses a click unless the point is over copy 3's own window, and says when the focus was lost. Ask the other testers to keep their windows off the top left, or clicks are refused.
3. The first menu after a start of 45c5a6e9 was the "Overlay features" picker; click CONTINUE.
