# Sessions AD and Z. "tester-2", 2026-12-31, 14:46 to 15:04 UTC

Dev build of aae7001f5 (it calls itself v0.24.540), test copy 2, slot 5, reports, uploads and sends off, speedrun.com key and site token empty. Six commands, one try each, no crash, no step stopped by its script. The slot list was looked at before each load and said ANONYMOUS; `3 --only 4` stays at the title and loads nothing. The first command deployed both files, `3` the run file alone, the other four ran with `--no-deploy`. Whole output: `output-*.txt`. Every picture named below was looked at.

| Command | Result | What was seen |
|---|---|---|
| `19 --alone --only 1m 1p` | PASS, 18 of 18 | below |
| `45 --alone --only 6k` | PASS, 14 of 14 | RUN LINES' own rows by the real mouse: Keep after fail, BY SPEED, Next seconds only (slider 5 to 42, tick off), DOTS, LABELS, TIME / DELTA / SPEED, Best, Last, Best segments; each wrote its setting, the 6 settings behind them held over a new start (`run-lines-clicked.jpg`) |
| `15 --alone --only 1m` | PASS, 1 of 1, 2 pictures | the mouse on NEW SPOT HERE: cap and word gold together; on the grey TIMES: "Timing is off - Settings > GENERAL", near-black box, thin grey edge, beside the word (`hint-box.jpg`) |
| `15 --only 1 5` | PASS, 23 of 23 | "No spots yet" in grey at the title and in a game, NEW SPOT HERE dim, then white; long names end in dots, nothing over another at 1920x1080 and 1024x768; all lines 1 px |
| `17 --only 1b 2` | PASS, 11 of 11 | the online page, its two empty lines, DOWNLOAD in its place beside WATCH; a split renamed on the local website came into the copy with nothing pressed (`online-by-line.jpg`) |
| `3 --only 4` | PASS, 4 of 4 | RUN NOT STARTED "the site's save is not the official one, tell the moderators" and "the site does not have this run spot"; no checksum, no exception text (`run-not-started.jpg`) |

`1m`, by its three modes:
- **Zone editor** (`zone-f5-and-hints.jpg`): F5 leaves the title line and the white dot (by design), again brings all back. KEY HINTS off: no key at the foot, the title END and FIRST CORNER stay.
- **Freecam** (`freecam-f5-hints-f2.jpg`): the same, only the title line under F5. F2 opens the menu and the HUD is no longer held back; F2 again: the freecam as before.
- **Paused replay** (`replay-f5-and-value.jpg`): F5 leaves only the title line, again brings bar, timer and keys back.
- A placed value (Speed) is there in play, gone in the zone editor and the freecam, there again after.

`1p` (`paint-cross.jpg`): paint held: a red dot at the middle, the brush's default red; erase held: a white one; none after. The timer stays, no title, no key row. The dots it leaves can't be made out in the pictures (the first lies under the cross), so the colour was compared with the brush's red on Settings > PAINT (`../pc-2026-12-31-tester-2-t/paint-dotless.jpg`).

## The tasks

- **Closed: T-0783, T-0810, T-0956, T-0984, T-0985, T-0814.**
- T-0984 rests on two days: no Refresh row on GENERAL was read by round 53 (2i) on 25 December, not today. The list's age was set by the script; the page then read it by itself.
- T-0814: the box was seen today on Practice and Views (RUN LINES), on Edit HUD's Inputs page in `../pc-2026-12-31-tester-1-gate536/hints-1280x720.jpg`. Edit HUD > VALUES itself was not pictured.
- **Open: T-0826.** Its list names the line while the website is asked ("Asking the website..."): in no picture or note. The rest was seen: today no spots, no online times, times that can't be read; before, "Pick a spot first." (15 step 2), "No times yet" (16), Online off (17 step 4), "No spot matches." (17 step 6). A spot that is not timed opens EDIT now.
- **Open: T-0988.** 1 px was read on Practice, LOCAL and ONLINE, and measured on Views > RUN LINES' picture (both ways, the same grey). It also names the Runs tab: no measurement found, code review only.
- **Open: T-0543.** The words are plain. Two things it asks for are missing: the second refusal does not say what to do, and a failed game save was never seen. Whether that is enough is the coordinator's call.

The scripts say `closes T-0826, T-0988, T-0543` by their own pictures; the lines above are what the tasks ask for beyond them.

## Script faults

None that stopped a step. `17` says "the saved window size was 1920x1080" like every round: known.

## The PC afterwards

Game closed, Steam runs and was not restarted, locks free, window 2560x1664, saves 0 of 48 changed, the nested `TheForest\TheForest` not touched, `game-copy.py off` run here. **Copy 2 holds the run file alone** (round 3 deployed it): deploy before a round with `--no-deploy`. The saves' backup: `C:\ForestCopies\keep-tester2-1231-adz`.
