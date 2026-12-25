# The gate of v0.24.515, session 2 (T-2117 items 4 to 6) and what was owed. "tester-1", 25 December 2026, from 11:58 UTC

Commit 8c6346bed (calls itself v0.24.514), game copy 2, slot 5 (folder 0), uploads off. Session 1: `../pc-2026-12-25-tester-1-gate515/run.md`.

## Items 4 to 6

| Item | State |
|---|---|
| 4, KEYS, Dev, 1920x1080, one notch at a time to the end (26) and back (26) | **PASS**: every row under its own title at each step, no notch without effect. The last step but one has `Undo split` under TIMER; the last (one more than the list expects) begins with OVERLAY whole. Ground below the longer column at the end: 44 px, one title's height more than at any step |
| 4, KEYS, Release, 1920x1080, real wheel, 23 notches down and 23 up | **PASS** with one remark: every row under its title, `Split` and `Undo split` under TIMER at the last, each step the same picture on the way back. Remark: step 13 ends two rows early in **both** columns (about 73 px more bare ground than usual, a title and a row: FLY waits for the next step), more than the list's "a title's height". It is T-2563's rule at work, one notch long |
| 4, KEYS, Dev, 1024x768, to the end (59 notches) and back | **PASS**, as above |
| 4, a real click on a stuck title at 1024x768 (`PRACTICE AND RUNS`, `OVERLAY TABS`; left and right end), then K pressed | **PASS** 4 of 4: page and settings file the same, none waits for a key |
| 5, TIMES at 1024x768 | **PASS**: names shown, BEST LAST DELTA under their titles. Only three to four letters fit beside times with three decimals (`Rop...`, `Keyc...` for Keycard); `Rope`, `Water` whole |
| 5, GENERAL at 1024x768, 13 notches and back | **PASS**: no step ends on a title alone. Seen, not in the list: at steps 6, 10 and 12 the top row (Online, Freecam, Name) has no title over it; only KEYS lifts such a row |
| 5, RUN LINES preview at 1024x768 | **PASS**: the label stands right of the figure, clear of it |
| 6, KEYS, GENERAL, TIMES, RUN LINES at 1920x1080 | **PASS**: nothing cut or over each other, GENERAL needs no scrolling |

The Release build's log: 0 exceptions.
