# PR 75 (T-0940) in-game check, head 42e98ffe, Dev build v0.24.478 base, 2026-12-18 (forest-tester)

Real keys through scripts/sendinput.py (F6 = scancode 40). Spots counted before (3) and after (3); Slot 1, cfg and segments restored byte-identical.

| Step | Verdict | Evidence |
|---|---|---|
| 1 Practice > LOCAL, no spot: cap + NEW SPOT HERE yellow | PASS | shots/2026-12-18-pr75-step2.jpg (before: mcp frame), step2-deleted |
| 2 F6, window open: one spot made and picked | PASS | step2: 'spot 12:34:02' at (428,78.48,-3.99), "Saved 'spot 12:34:02'" |
| 3 hold F6 2 s: still one | PASS | step3: one spot 12:34:14 (sendinput sends down, 2 s, up: no OS repeat events) |
| 4 click the line, no spot picked | PASS | step4: one spot 12:34:24 |
| 5 rebind save key: cap follows, new key works, rebind back | PASS | step5-capture, step5-f8 (cap F8; F6 made nothing, F8 made 'spot 12:34:47'), step5-back (F6 restored) |
| 6 click into find line: cap dims, F6 nothing, click on words works | PASS | step6-find (cap dim), spots 3 after F6; step6-click made 'spot 12:35:10' |
| 7 title screen: line grey, click and F6 do nothing | FAIL | title-f6: line and cap yellow at the title; F6 made nothing, but a click (title-click) made 'spot 12:33:08' at (10.7,-9.2,27.9), the title scene's FakeCave object |
| 8 other tab: F6 nothing; window closed: F6 saves | PASS | step8-views (3 spots after F6), step8-closed ('spot 12:35:28') |
| 9 unknown name: ENTER NEW SPOT HERE shows and works | PASS | step9-typed, step9-enter ('zqzq') |

Step 7 fault: PracticeModule.Online.cs FooterSaySpot takes the grey path only when `!Ctx.Player.Found`; at the title scene `Ctx.Player.Found` is true (status: player is the 'FakeCave' object at (10.7,-9.2,27.9), `ScriptSetup is null`), so the yellow clickable line shows and the click saves a spot at a fake position. A better test for "in play" is needed (scene is not TitleScene, or LocalPlayer ScriptSetup present).
Minor (checker note, unchanged): the cap dims for _finding/KitTyping/TypingNow only.

## e2e on 42e98ffe (game tester, 2026-12-18)

6/7: launch, restart, timed, restores, tabs, inventory_fps pass; runmode FAIL (no 'Run mode: attempt started' within 120 s after the Normal run spot's Restart) - the same failure as on PR 73's b0fefb5a and earlier runs (the practice file loaded), not from this PR. Report: tasks/notes/e2e-pr75-42e98ffe-report.md.

## Re-check on c7945a78 (forest-tester, 2026-12-18)

Dev build c7945a78 (run + practice file), real keys / clicks via scripts/sendinput.py (F6 = scancode 40). Slot 1 backed up and restored (582010 bytes), cfg identical (SendRuns false), spot count 4 before and after (my-segments.txt gone again), Steam restarted before launch (script needed `-ExecutionPolicy Bypass`).

| Step | Verdict | Evidence |
|---|---|---|
| 7 title screen, Practice > LOCAL: cap + line grey; click and F6 make no spot | PASS | shots/2026-12-18-pr75b-step7.jpg (taken after a real click on the line and F6: both grey); spots 4 before and after; no spot saved (the title shot before the clicks was grey too) |
| 1 in play (Slot 1, 428,78.48,-3.99), no spot picked: cap + line yellow; one F6 = one spot, picked | PASS | shots/2026-12-18-pr75b-step1.jpg ('spot 12:53:58' picked, "Saved"); count 4 -> 5 |
| 6 click into find line: cap dims, F6 no spot, click on words makes one | PASS | shots/2026-12-18-pr75b-step6-find.jpg (cap dim, words yellow); count 4 -> 4 after F6; shots/2026-12-18-pr75b-step6-click.jpg ('spot 12:54:35', count 5) |

Clean-up: both test spots deleted through the DELETE dialog (shots/2026-12-18-pr75b-deleted.jpg), count back to 4.
Note: the log has no "Saved 'spot" line (the plugin logs "Practice: asked 'Delete this spot?'" etc.); the spot count in segments/*.txt is the proof. No new fault.

## e2e on c7945a78 (game tester, 2026-12-18)

6/7: launch, restart, timed, restores, tabs, inventory_fps pass; runmode FAIL, the same known failure as on 42e98ffe and PR 73's b0fefb5a. Report: tasks/notes/e2e-pr75-c7945a78-report.md. Verdict: PR 75 at c7945a78 is ready for the merge batch.

## Post-release check on v0.24.479 (forest-tester, 2026-12-18)

Released tag v0.24.479 (97f123eb), Dev build (run + practice file), real keys / clicks via scripts/sendinput.py (F6 = scancode 40). Slot 1 backed up and put back (identical, 582010 bytes), cfg identical (SendRuns false, practice.saveSpot F6), local spots 0 before and after (my-segments.txt gone). Proof is the spot count in segments/my-segments.txt.

| Step | Verdict | Evidence |
|---|---|---|
| 1 in play, LOCAL, no spot picked: cap + NEW SPOT HERE yellow | PASS | shots/2026-12-18-pr75r-step1.jpg |
| 2 F6, window open: one spot, picked | PASS (see note) | shots/2026-12-18-pr75r-step2.jpg: count 1 -> 2, new spot picked, "Saved" |
| 3 hold F6 2 s: still one | PASS | shots/2026-12-18-pr75r-step3.jpg: count 2 -> 3 |
| 4 click the line, nothing picked | PASS | shots/2026-12-18-pr75r-step4-click.jpg: count 0 -> 1, picked |
| 5 rebind save key: cap follows, new key works, back to F6 | PASS | step5-capture, step5-f8 (cap F8; F6 made none, 2 -> 2; F8 made one, 2 -> 3), step5-back (reset arrow, cfg F6) |
| 6 click into find line: cap dims, F6 nothing, words work | PASS | step6-find (cap dim, words yellow), step6-f6 (2 -> 2), step6-click (2 -> 3) |
| 7 title screen: line grey; click and F6 make no spot | PASS | step7 (grey after a real click and F6; no my-segments.txt) |
| 8 other tab: F6 nothing; window closed: F6 saves | PASS | step8-views (3 -> 3), step8-closed (3 -> 4) |
| 9 unknown name: ENTER NEW SPOT HERE shows and works | PASS | step9-typed ('zqzq', cap ENTER), step9-enter (4 -> 5, named zqzq) |

Clean-up: all test spots deleted through the DELETE dialog (shots/2026-12-18-pr75r-deleted.jpg), game closed, lock freed.

Note (not from the PR, unexplained): the first three F6 presses in this run (window open on Practice, no spot picked, the game up 0 min after the smoke, no mouse click yet) made no spot, although sendinput reported the events sent. After one real click on the line, F6 worked every time, also with an empty list and nothing picked (checked at the end). Not reproduced on c7945a78. Probably the game window taking its first input only after a click, not the plugin; worth one look if a runner reports "F6 does nothing" right after the window opens.
