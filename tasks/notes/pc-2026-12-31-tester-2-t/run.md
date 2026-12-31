# Session T: round 56, steps 1f, 2, 3. "tester-2", 2026-12-31, 07:33 to 07:38 UTC

Dev build of acc313e5a (it calls itself v0.24.536), test copy 2, slot 5, one start, beside tester-1 on the main install. Started through `pc-2026-12-31-tester-2-abc/tools/round-looked.py`: nothing loaded before the slot list was looked at, ANONYMOUS (`slot-list.jpg`). Reports, uploads and sends off, speedrun.com key and site token empty. Whole output: `output-56.txt`, 41 pass, 7 look, 0 FAIL.

| Step | Result | What was seen |
|---|---|---|
| 1f, the menu at 2560x1664 | **PASS** for five pages, **RUN LINES not measured (the script's fault)** | the window was really 2560x1664; every fixed word at its 1080p place times 1.541, no line over the first row (`menu-2560x1664.jpg`). By hand from the same measurements: tab names' middle at 114.1 mock px in both sizes, first rows within 1.5 |
| 2, the notices | **PASS** by the script, one small flaw by eye | nothing cut, all in the middle, yellow and red edges right, long texts whole in 4 and 5 lines, three at once 6 px apart, the fourth sends a plain one away; the last picture catches CATEGORIES UPDATED half faded (`notices.jpg`). The flaw: COMPARE TO, below |
| 3, PAINT without dots | **PASS** | MARKS: "No dots on e2e-r56-dotless", no CLEAR beside it (`paint-dotless.jpg`) |

## Tasks

- **T-0880 closed.** 1080p: heights within 2 px (round 49 step 3, `rounds-tester-2-2026-12-26b.md`); 2560x1664: here. "Skip bigger than" and its slider are gone from WORLD since 22 December.
- **T-0900 closed.** Deaths and Views > WORLD: no line, read here at both sizes. REPLAY: none over "Camera" in the picture of 25 December (`pc-2026-12-25f-tester2/18-steps-6-9/sheet1.jpg`, 9b).
- **T-0881 open:** it asks for every tab at 1920x1080 too, and I found no measurement of UPDATES at that size (2560x1664: `pr-checks-pr73.md` step 1). The rest is seen.
- **T-0761 open:** the notices look as drawn but for COMPARE TO.
- **T-0815 open:** CAPTURED and START STATE NOT RESTORED with long texts are right. Its note also asks for a look at the pinned "Waiting for the first move" in capitals; round 56 does not show it and I found no note of it.
- T-1052: step 3's part seen; 3k (session U) is left.

## The flaw

COMPARE TO, "personal best": 61 px of empty strip after the last letter, 20 to 21 on the others; "restart the game" has 33. `NoticeView.Measure` gives the grey part at least 160 px (`Mathf.Max(..., 160 * _s)`), meant for long texts by its look; "personal best" is 119 wide. The strip stands in the middle, the words do not.

## Script faults

- **`views-lines` opens WORLD.** `tests/rounds/mocks/pages.json` has "open views" for it and round 18 sets the page after that; round 56 `1f` does not, so 1fj and 1fk measured WORLD a second time. Round 49 step 3 opens it the same way.
- The round ended with a PROBLEM line about the window size (1920x1080 before the round). The real one was 2560x1664 before and after (`window-size.py show`), so the line is about the Claude app's own copy of the registry, as in earlier notes: my reading, not proved.

## The PC

Game closed by the round, game-2 free, Steam running. Slot 5 is as it was. `keep-saves.py back` was **not** run: the kept folder (`C:\ForestCopies\t2-session-t-1231\saves-start`) holds tester-1's test slot of that moment and would bring it back; compared instead, the only files that differ are in tester-1's `Slot1.e2e-backup`, none new. Tester-1 put the window size back: 2560x1664. Copy 2 now holds the plugin files of acc313e5a.
