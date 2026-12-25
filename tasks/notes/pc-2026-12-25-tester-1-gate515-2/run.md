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
`play-round.py 53 --only 1 2`: step 1 all pass (my own time limit then cut the round off, so step 2 was played alone after a clean-up): all pass, `closes` T-0960, T-0963, T-0964, their pictures looked at and right.
Not compared side by side with v0.24.514's files at 1920x1080.

## Owed: `T-2514.md`, both files, Dev build

| Step | State |
|---|---|
| 2, axe in the hand, swim, RESTART to two logs | **PASS**: two logs, on the shoulder. Both dropped: the axe comes back to the hand. The same from land: two logs, but after dropping the hand stays **empty** (`step2-step5.jpg`, right column). Told only, once each |
| 5, Full load to `axr` from two logs | **PASS**: no logs, axe in the hand, none on the ground |
| 6, first-move spots out of the water, quick (`fm2`) and Full (`ld2`) | **PASS**: two logs up, then the world stands (Full load: logs at 0.6 s, stopped at 1.2 s, from land and from swimming), Space starts it, he walks 6 m carrying both |
| 7, the slot saved with two logs by the game | **not played**; script ready, `tools/h7.py save`, then `load` (put the slot back after) |
| 8, Logs in the inventory on, 3 stored | **PASS** for RESTART and a Full load in the game: 3 stored, none on the shoulder. **Not played**: the Full load from the title (`tools/h8.py title`) |
| 10, a spot timed by the log count | `start = item 78 >= 2`, from land and from the water: stays armed, nothing starts by itself: **PASS**. `check = item 78 change`: 0 splits reached, both ways: **PASS**. `start = item 78 change`: **open**: never armed at all, no `Run` line, land and water alike; not looked into, not compared with v0.24.514 |

A trap, no fault of this build: with the game's `NoEnemies` cheat on, the first-move wait after a **Full load** never stops the world (time scale 1 for 11 s; `EnemyKeeper.MembersPlaced` stays false).
The same on a spot without logs, and `PracticeRunModule.RestartHold.cs` is the same as in v0.24.514. With enemies on it stops. Test it with enemies on.

## The empty hand after ESC while a replay loads

This build, axe in the hand, WATCH a run with a Full load start, ESC in the load. Seconds by the game's clock from the first reading after Enter (`axe-back.txt`):

| ESC at | hand empty from (new world's player) | axe back | empty for |
|---|---|---|---|
| 2.5 s | 3.8 | 7.0 | 3.2 s |
| 1.5 s | 4.0 | 7.2 shown, 7.6 in the slot | 3.3 to 3.7 s |

The load's log line says "in game after" 4.8 and 5.1 s, so he sees an empty hand for about 2 to 2.5 s (worked out, not pictured). The log says `your own game is back, 0.55 s after the replay`, the hands are put back after it.
**v0.24.514 not measured**: the main install has the Release files, without the bridge: it needs real keys and pictures, or a Dev build of the tag.

## Still to play

The short e2e suite (`play-round.py 52`), step 7, step 8's title load, `start = item 78 change`, the empty hand on v0.24.514. Session 3 besides.

Exceptions in the owed part: 2, both the known `Pool with the name 'Trees'` of a Full load (docs/game-notes.md).

## The PC after it

Game closed, copy 2 on this commit's Dev build, its config put back, test spots taken out (they are in `C:\ForestCopies\gate514-spots`; `tools/spots.sh` puts them in), slot 5 byte for byte as before, all locks free, window size 2560x1664, Steam running. The main install was not touched.
The round that was cut off had left its own copy of slot 5 in the account's saves folder (`Slot5.e2e-backup`, made 12:07:14). It was the same as the slot byte for byte and is removed; the account's saves themselves were not changed.
`launch-with-args.py` has no `--help`: it starts the game. That happened once, on the copy.
