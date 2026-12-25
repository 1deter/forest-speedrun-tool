# T-2114 on the PC, 25 December 2026, tester-1: candidate 83367c77c (Dev build, game copy 2, slot 5, saves folder 0)

## Session 1, the gate: PASS

- **T-2545, T-2554, T-2555, T-2556** PASS (round 54, steps 1 and 2; a-round54.jpg). Before any run: good 0:00.750, cut NOT READ, older OLDER VERSION, none NO RUN YET. The cut one keeps NOT READ after a run given up and with F2 open in its run. Played: cut 3.467, older 3.876, good stays 0.750, run spot 3.287; the same while the timer holds another category and after a restart of the game. Both pages: NO RUN TO SHOW with one line under it, nothing over another text.
- **T-2550** PASS (round 54 step 3, a-load-in-run.jpg). Ended once, "a game was loaded outside the run", its page "another game loaded", 11 steps with a place and none in the save's game (1353 m off), the title screen ends nothing again, the next START RUN has its own codes. No code and no timer after the load. As before: round 4 steps 2 and 5 all 8 pass, attempts ended by "death" only; the restart key 3 pass (a-restart-key.jpg).
- One FAIL line, the script's own fault: 2-28 read "best 3.287." with the sentence's dot in the number. The line itself is right. Fixed in tests/rounds/54_own_best.py (not replayed).
- No exception names RunModeModule, OwnRunsReader, RunsTabModule or AttemptFormat.

(zz-cut "0 saved" is the first start, before the made runs were put there.)

The log, "Runs tab: own runs of ...", each different line of round 54 (how often):

    1x  zz-cut: 0 saved, 0 the runner's, 0 finished, best none.
    1x  zz-cut: 1 saved, 0 the runner's, 0 finished, best none, 1 not read.
    5x  zz-cut: 2 saved, 1 the runner's, 1 finished, best 3.467, 1 not read.
    4x  zz-older: 1 saved, 1 the runner's (1 on an older route), 0 finished, best none.
    4x  zz-older: 2 saved, 2 the runner's (1 on an older route), 1 finished, best 3.876.
    5x  zz-good: 1 saved, 1 the runner's, 1 finished, best 0.750.
    3x  zz-good: 2 saved, 2 the runner's, 2 finished, best 0.750.
    10x zz-empty: 0 saved, 0 the runner's, 0 finished, best none.
    6x  zz-run: never started in run mode here, 0 saved, 0 the runner's, 0 finished, best none.
    3x  zz-run: 1 saved, 1 the runner's, 1 finished, best 3.287.

## Session 2: PASS

- **T-2551** PASS (round 1 step 1r: 10 pass, b-round1-1r.jpg): a runner's row picked, TOTAL 5:50.000 / own 0:01.858 / -5:48.142, no SPLIT row holds it. ZZ Alpha's rank #14 beside the own best. COMPARE TO, by its method, not by the mouse (b-compare.jpg): LAST 0:04.674, AVERAGE 0:04.760, BEST SEGMENTS 0:01.864, BEST 0:01.864, each in TOTAL's row with its own difference. The board's DELTA column on the left stays against the own best whatever is picked. Not seen: a board run with splits beside own runs (`-` under BEST).
- **T-2552** PASS (round 3 step 4: 4 pass, b-not-started.jpg): "the site's save is not the official one, tell the moderators"; for the spot the site does not have "the site did not answer, try again". One line each. The log has both checksums ("its save is 24d10b415b9e, the category names abababababab"). Remark: the site did answer (HTTP 404), so "try again" does not help there.
- **T-2552 with T-2544** PASS (b-notice-places.jpg, 1920x1080): card at the top centre with the box at its usual place, card right under the box, box at the bottom. ATTEMPT N STARTED (three pictures in a row each) and RUN NOT STARTED stand right under the card, clear of both, the same place each time. The places were set as numbers, not dragged; the card had one row (END).
- **I-1265** not seen again (1366x768, b-over-menu-768.jpg). With F2 open the notice is there at box y 26, 50 and 90, but moves: at 26 to the bottom of the screen, at 50 and 90 to the top edge; two at once go to the bottom each time. Easily missed there, likely what was seen.
- **T-2545, sent** PASS (round 3 step 3: 9 pass): hits, boxes on the map and the run marks on the page as before.

tools/90_notice_places.py is the small round for the hand part: copy it to tests/rounds/ to play it. Its first play stopped by its own mistake (the command line needs the pause menu), then passed.
The round 1 report's "git status changed" is these notes, written meanwhile.

## Session 3: the suite PASS, the rest not played

- **Item 10** PASS (round 52): e2e runmode 5 of 5, launch 5 of 5 with each file, timed 8 of 8, restores 10 of 10, tabs 8 of 8 (c-tabs.jpg). "No bush within 6 m" did not come.
- Two lines were NOT READ at first by the script's own mistake: it looked for "Profile: Race", which is a setting, not the run file. Fixed in tests/rounds/52_suite.py and played again, 4 of 4: the run file alone 23 modules and 203 patched methods, both files 39 and 261.
- **Not played**: item 11 (a practice spot twice, WATCH, a restart, an older run without an end line), item 12 (round 53), item 13 (how often the own-runs line comes).

## The PC at the end

Game closed, Steam running, locks free, game copy 2 freed. The main install was not touched: both files are v0.24.512's release files (md5 equal to the release's), BorderlessWindowed = true, the saved size put back to 2560x1664 (the copy had left 1920x1080). No save of denis's changed. Nothing was sent outside the PC's own local sites.
