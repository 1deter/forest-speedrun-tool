# Two leftovers and session AF. "tester-2", 2026-12-31, 15:47 to 15:59 UTC

Dev build of 28b9ce440 (it calls itself v0.24.541), test copy 2, slot 5, reports, uploads and sends off, speedrun.com key and site token empty. Four commands, one try each, no crash. Every slot list was looked at before its load (four, all ANONYMOUS). Whole output: `output-*.txt`.

| Command | Result | What was seen |
|---|---|---|
| `5 --only 4` | 6 pass, 1 NOT READ | At 100 health: 5 RESTARTs with a cannibal 3.4 to 3.7 m off in each wait, 100 in the wait and at the first move, no hit took health, no death; hurt after the first move (60). The 40-health half and "option off" were NOT PLAYED: a cannibal killed him during the capture (4g) |
| `1 --only 1` | PASS, 12 of 12, 20 pictures | RULES and THIS RUN WILL NOT BE VALID at 1920x1080 (window and fullscreen), 1366x768, 1024x768: the box's edge is (76, 76, 76) on every pixel of its four sides and corners, the ESC and ENTER caps (106, 106, 106); no corner brighter (`runs-box-corners.png`, 8 times enlarged) |
| `26 --only 5 4s` | 10 pass of 10, 5 pictures | 4s: the game's time runs at 1, 0.1, 0.25, 0.5, 2 with the replay and its clock moves by as much; no LoadWait line; at the end it stands; left from the end speed 1 and he walks. The two pictures at a tenth: 0.26 s of the run apart, leaves and clouds hardly moved, nothing falls. 5: no text over another, cut or off at four sizes, no dial line on the size changes. **No mark's label and no count is in any of the pictures** (`bar-four-sizes.jpg`), see below |
| `26 --only 2n` | PASS, 2 of 2, 1 picture | a run saved without inputs, watched after a restart of the game: "INPUTS: this run has no recorded inputs.", INPUTS and its cap 2 grey, no key tile drawn (`no-inputs.jpg`) |

## The tasks

- **Closed: T-0962.** The Runs boxes were the last part; ESC BACK's cap, the ENTER cap and the boxes Online and Overlay features: session AE (`pc-2026-12-31-tester-2-ae/run.md`, commit 5ac9f241c on claude/project-thread-u1q0yi).
- **Closed: T-0971.** The run without inputs was the last part; a recorded W shown and a real key held during the replay without effect: `pc-2026-12-30-tester-2-s1b/run.md` (30 December).
- **Open: T-1271.** Left: the 40-health half with a cannibal beside him (4g on) and, in the same step, "option off". Both were seen right in session AB, there without the reading that one stood beside him.
- **Open: T-1617.** Its first two verify lines are about a mark's label and a count (x9). Neither was on the screen. The third (no dial line on size changes) is met.
- **Open: T-1216.** The speeds and leaving from the end are right now, paused and a state loaded over it on 25 December. Never tried by anyone: a Full load while paused, flying the free view while paused (`confirmation-sweep.md`; T-1210.md part 0, steps 2 and 7).

## Script faults

1. `5` step 4: at 40 health one hit kills, and the capture is made with god mode off beside a cannibal, so it is luck whether the step gets past it. `make_state` stops at the first death; it could bring him back and capture again.
2. `26` step 5 says "closes T-1617" but cannot show it: a mark's label is drawn only with the pointer on the mark (`src/Modules/PracticeRunModule.ReplayBar.cs:703`), a count only where several actions share a mark, and the round's run has four single ones. It needs the real mouse on the last mark and a run with several actions at one moment.
3. `26` says `open T-1216: step 4 not played`, which was played on 25 December, but names neither the Full load nor the flying while paused.
4. The known line "the saved window size was 1920x1080" (the app's own copy of the registry) at each command.

## The PC afterwards

Game closed by the scripts, Steam runs and was not restarted, window 2560x1664, saves 0 of 48 changed, the nested `TheForest\TheForest` not touched, all locks free, `game-copy.py off` run here. Copy 2 holds both files of 28b9ce440. The saves' backup: `C:\ForestCopies\keep-tester2-1231-af`. No Windows Firewall question was seen.
