# PC tester-2, 2026-12-22 from 19:52 UTC

Game copy 2, Slot 4, 1920x1080 windowed, Dev build of 45c5a6e9. Follows `pc-2026-12-22zs-tester2` (36cb53d4b on claude/project-thread-x6tt5j). Stopped at the account's usage limit after one run.

| What (`tasks/notes/T-1210.md`) | Commit | Result |
|---|---|---|
| Step 12b, map in the open, watcher's hands empty | 45c5a6e9 | **PASS** for paper, place in the hand and pin, one run |
| Step 12b, in a cave; 30 m of walking; ESC gives the own map back | 45c5a6e9 | not done |
| Step 12a, two different drawings | 45c5a6e9 | still **not covered** |
| 12c, 12d, 11, 13, 14, T-1222, fight and wall, rest of step 8 | 45c5a6e9 | not started |

## Map (`drawing-and-map.jpg`, run left, replay right)
- At 11.7, 15.7 and 18.0 s the replay shows the same paper, compass, pin and hand as the run. WATCH began after a restore of a state captured with the left hand stashed.
- The log line is the same as in the failed try: `Held things: 0 of 0 animated, 1 changes of the map, 0 of the film.` So that line does not tell the two apart.
- The try before failed with the watcher's own map in the hand. That this is the cause fits, but was not switched back and forth.
- The run walked about 2.5 s, not 30 m. `StashLeftHand` did not put the map away, so "away" at 18 s still shows it, in run and replay alike.
- By day the paper is blown out: squares and pieces cannot be compared.

## Drawings
`SetLast` was refused in the run (`unknown handle`): the restart before it dropped the bridge's handles. Both pictures show one drawing, the same in run and replay.

## Next
1. `m12.py`: look the drawing's handle up after the restart, inside the run's own batch or right before it, then 12a again.
2. 12b with the watcher's map in the hand, once more, to settle the fault; then a real cave and ESC.
3. 12c, 12d; fight and wall with T-1222; 11, 13, 14; the rest of step 8.

State: game closed, lock game-2 free, plugins, patchers, config, spots and runs of copy 2 put back and compared, checkout unbound. Slot 4 not saved to. `runner.txt` not touched. No game was running at the end, so the window size values are back at 2560x1664.
Tools `C:\ForestCopies\t42\tools`, they name the checkout intelligent-merkle-90fde4 (build `tools/BridgeMcp` and `tools/ILScan` in your own first). Originals `t42\keep\start42`, my run, state and log `t42\made42`, last probe number 708. Dev build `t42\dll\45c5a6e9`. Start: `dll.py 45c5a6e9`, `spots0.py`, `cfgset.py dead`, `boot.py 4`, `ldr.py <n>`, `st0.py` (items; wait for the loading screen to go first).
- `m12.py <tag> run`: two drawings and the map, then WATCH with empty hands.
