# Session AH. "tester-2", 2026-12-31, 16:22 to 16:27 UTC

Dev build of 24a7d555b (it calls itself v0.24.541), test copy 2, slot 5, reports, uploads and sends off, speedrun.com key and site token empty. Two commands, one try each, no crash. Both slot lists were looked at before the load: ANONYMOUS. Whole output: `output-*.txt`.

| Command | Result | What was seen |
|---|---|---|
| `5 --only 4` | PASS, 13 of 13 (readings; the step takes no pictures) | 100 and 40 health: a cannibal 3.4 to 4 m off in 5 of 5 waits each, 100 / 40 in the wait and at the first move, no hit took health, no death; hurt after the first move (60). Option off: hurt as before (60), nothing put back |
| `26 --alone --only 4u 5m` | **2 NOT READ**, nothing played, no picture | Both stopped while making the round's own run (`long_run`), before any replay: "the mat does not take (31, 91, 37, 41, 280) as a recipe" |

## The tasks

- **T-1271: everything it asks for is seen, but it could not be closed.** (a), (b), (c), (f) here; (d) lighter and axe after a Full load, 3 of 3, session AB; (e) Quick load, pc-tester-3 on 22 December. No hit put back was seen here: none lands in a wait since T-2513; it was seen on 22 December. `set --status confirmed` is refused: "has commits its accepted review did not see". Its two accepted reviews together name all eight commits (the branch's four in one, the release's four in the other), the last one alone does not. Needs a `Check T-1271`; not forced, no subagents in this job.
- **Open: T-1216.** Left as before: flying while paused, a Full load over a paused replay.
- **Open: T-1617.** Left as before: a mark's label under the mouse, a count over the caps.

## Script faults

1. `26` `long_run`, `tests/rounds/26_replay_bar.py:46`: the first craft at 2 s works (`CanCraft` True, `DoCraft` done). The first of the three crafts at 12 s does not: after `Close` all five `AddItem` answer True and all five `Add` answer 0, as at the first craft, yet `CanCraft` is False. Between the two lie the pause menu and the `tp` with a turn. The three crafts are new in efda6e5b1. The cause is not known. A guess, not tried: the first bomb or something else still lies on the mat; reading the mat's content before `CheckForValidRecipe` would tell.
2. The second step's try to make the run fails at its first craft already: there `AddItem` answers False for 31, 37 and 280, so the things of the failed craft were probably still with him. `craft` cleans nothing up when it stops, so one failure takes the next step along.
3. The known line "the saved window size was 1920x1080" (the app's own copy of the registry) at each command.

## The PC afterwards

Game closed by the scripts, Steam runs and was not restarted, window 2560x1664, saves 0 of 48 changed, the nested `TheForest\TheForest` not touched, all locks free, `game-copy.py off` run here. Copy 2 holds both files of 24a7d555b. The saves' backup: `C:\ForestCopies\keep-tester2-1231-ah`. No Windows Firewall question was seen.
