# T-1551's bar and HUD, sitting 29: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`. Dev build of bd26e963e (calls itself v0.24.558). Two starts, 38 minutes: both files, then the run file alone.
Pieces in `tools/` (`do.sh <piece>` with the heads, `do0.sh` without, for the title), what they printed in `output.txt`. 29 was played before 27 and 28, as the game was open for it.

| Step | Verdict | Seen |
|---|---|---|
| T-1551 6 | PASS | the house lies behind the replay bar's keys, its line and the splits panel. `bar-hud-over-icon.jpg` |
| T-1551 9 | PASS for 1280x720 | the house as large in the picture as at 1920x1080. A flag: not played |
| T-1970 4, title | PASS | GAMEPLAY, CONTROLS: one row lit a step; pointer on a row, a step, only the stepped one; moved, only the pointer's; A, B, same row; a clicked slider left is white |
| T-1970 4, paused | PASS in part | GAMEPLAY whole. CONTROLS and DISPLAY: the steps, A (CONTROLS), the clicked slider. NOT PLAYED: the pointer resting on a row there |
| T-0996 | PASS, paused | MUSIC by `SetOption`: 9, 55, 100, 52, 6; thumb yellow, number follows. `pad-slider.jpg` |
| T-0700 1 to 5, 9 | PASS | run file, title. Held down: rows at 0, 0.40 and 0.53 s. 9 hidden by the field `UiVisible`, not by its key |
| T-0700 6 | PASS for the box | B closes it, no run; A plays, one attempt started. A page without the box: NOT PLAYABLE over the bridge, which makes every run not valid |
| T-0700 7, 8 | PASS | paused: VOICE COUNT's list, CROUCH flips once a press. In play, all closed: nothing opens |
| T-0700 10 | PASS in part | Down, Up, ENTER, BACKSPACE, ESC on list and page, option lists too. Typing in a box: NOT PLAYED |
| T-2199 9 | PASS | over PRACTICE: nothing behind moves, B closes the line, B again the menu |
| T-2199 8 | PASS in part | + Item's list, Text before, CLEAR TIMES' box (ESC, ENTER), the switch box (ESC). NOT PLAYED: ENTER in the switch box, RESET's question |
| T-2199 7, its end | PASS | ENTER held for the line leaves the Options row; a step, ENTER: its list opens |
| Sittings 27, 28 | NOT PLAYED | time |

## Found

- **RUNS, two rows lit** (filed): pointer resting on ZZ ALPHA, ANY% picked by the pad: both alike. `two-rows-lit.jpg`. To see it again: run file, F2, RUNS, mouse on the second row, arrow keys to another.
- `/` over the game's Options puts the stepped row's light out: that key turns the game's scheme from Controller to Mouse. The next ENTER then does nothing until a step lights a row.
- Over the game's Options (our menu shut) B does not close the line, ESC does; the code reads the pad there only with our menu open.

## For the scripts

- `SetOption` is read only while `TheForest.Utils.Input.IsGamePad` is true: paused, `set static:TheForest.Utils.Input IsGamePad true` holds; at the title the game sets it back every frame.
- The head's `x.calm` needs a loaded save: at the title send the piece alone.

## The PC

Both games closed by the script, Steam running. Options read back as they were (MUSIC 0.0945, X 0.0721, VOICE COUNT 128, CROUCH HOLD). Saves put back, 0 of 48 files had changed; kept in `C:\Users\user\Documents\Claude\saves-keep-2027-01-02-s33`.
Both plugin files deployed in copy 2 again. Window size 2560x1664. Spots `e2e-s33-icon*` are left in copy 2.
