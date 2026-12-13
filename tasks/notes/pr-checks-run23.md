# Run 23 (tester, 2026-12-13): T-0744 fresh check, PR 33 head 40cba55f (Dev build v0.24.467)
Set-up: backup-run23 (config, saves, sks.reg); [Site] Url = http://127.0.0.1:1; Slot 1 loaded via bridge; 1920x1080 windowed; real clicks / F2 via sendinput, Esc via bridge `press Esc`. Every shot looked at (key ones; shots in tasks/notes/shots/run23-t*, originals in the bridge folder).
_listWasOut = static:PauseMenuEntry _active._listWasOut. Panels: Main #420652, Options #405168 (GameObject.activeSelf).
1 PASS: pause, OPTIONS (Main off, Options on, flag False), Esc -> world clean (t1-b), F2 (flag True), Esc -> world (t1-d, flag False), Esc -> Options page alone, no list text (t1-e).
2 PASS: OPTIONS, BACK -> list (Main on, Options off, flag False; t2-a), Esc, F2 (flag False), Esc, Esc -> list alone (t2-e).
3 PASS: Options open, F2 (flag True; t3-a), overlay BACK -> Options page alone, flag False (t3-b).
4 PASS: list > OPTIONS click, F2 ~0.5 s later (t4-b) and again with a ~0.05 s gap via a one-process script (t4c-a, t4c-b): flag True at F2, Esc -> Options page alone, Main off, Options on, flag False. Not a one-frame gap (SendInput cannot do better than ~20 ms); the earlier failing case was one frame.
5 PASS: list > F2 (flag False; t5-a) > overlay BACK -> list alone (t5-b).
6 PASS: list > OVERLAY click (overlay opens, t6-a) > Esc -> list, OVERLAY highlighted by the hover only (t6-b).
7 PASS: world > F2 (t7-b) > Esc -> world clean (t7-c) > Esc -> list (t7-d).
e2e (from the temp worktree of 40cba55f): 6/7. runmode FAIL "no Run mode: attempt \d+ started within 120 s" = the known one (as runs 13-21). First start failed 0/7 on the Steam launch quirk; Steam restarted (-shutdown, start) and rerun. Report: tasks/notes/run23-e2e-report.md.
Put back: game closed; config diff -rq empty; saves diff empty; sks.reg imported; temp worktrees removed; Dev build of origin/main 197dd456 deployed; lock released. Token untouched.
Evidence line (not added to the branch task file): "in game run 23 (Dev 40cba55f): checks 1-7 PASS incl. edge with a 0.05 s gap, _listWasOut read at each F2; e2e 6/7 (runmode as on main); shots run23-t1-e, t4c-final, t5-b, t7-d"
