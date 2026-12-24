# Released tasks and where their evidence from the game is

Made by the desk sweep of 2026-12-24 at v0.24.506. These were candidates for `confirmed`, read by a cloud thread that saw no game; nothing here is a tester's sign-off.

**Confirmed on 2026-12-24 (author, 18:11 UTC: bulk is fine where the result is positive and all is in the clear): 92.** Each was read again first: every step seen, no failed or unseen part, no open finding against it, no commit after the test. 91 rest on the tester's evidence on the task; T-1011 on a citation written as overlay-thread's:
T-0532 T-0755 T-0758 T-0769 T-0778 T-0797 T-0859 T-0882 T-0886 T-0887 T-0888 T-0889 T-0890 T-0891 T-0897 T-0929 T-0930 T-0931 T-0932 T-0933 T-0935 T-0937 T-0938 T-0967 T-0976 T-1011 T-1014 T-1030 T-1033 T-1034 T-1037 T-1047 T-1055 T-1067 T-1081 T-1105 T-1106 T-1133 T-1134 T-1136 T-1137 T-1139 T-1140 T-1142 T-1144 T-1145 T-1146 T-1147 T-1148 T-1170 T-1236 T-1295 T-1320 T-1341 T-1347 T-1350 T-1361 T-1362 T-1364 T-1365 T-1382 T-1390 T-1393 T-1403 T-1405 T-1409 T-1411 T-1414 T-1415 T-1419 T-1522 T-1560 T-1561 T-1562 T-1564 T-1590 T-1591 T-1596 T-1606 T-1608 T-1609 T-1610 T-1612 T-1614 T-1615 T-1620 T-1623 T-1691 T-1711 T-1770 T-1971 T-2191.
All others stay as they were; the reason for each is in `confirmation-sweep.md`, sections 9 and 10.

`x.md:12 at abc123` is a note that is on a branch only, at that commit. "(matched)" marks a note that does not name the task: this sweep matched it by what was tested (65 rows; weakest are the seven removals of dead code, T-0564 to T-0567, T-0660, T-0732, T-0733, which rest on the e2e suite alone). "review owed" marks a task with commits its accepted review did not see. Line numbers in tasks.jsonl are those of main c05e2d502.
What has a step missing: `confirmation-sweep.md`.

## 1. Tester evidence already on the task: 281

| Task | Citation | What it says |
|---|---|---|
| T-0262 | tasks/tasks.jsonl:262, evidence 1 (forest-tester, 2026-11-30) | F7 rebound to J: HUD tip 'The spot J restarts.' (t262-d); reset to F7 logged. Run-mode refusal text not tried |
| T-0451 | tasks/tasks.jsonl:451, evidence 14 (forest-tester, 2026-12-22) | In game: PR 105 at cf0804a8 (qa 15, 16, 18-20) and the release build 0fe5eb12 (qa 22, 24; 23 typed Go to) pass, tasks/notes/pc-2026-12-22-tester-1f/run.md; the replay's ... |
| T-0471 | tasks/tasks.jsonl:471, evidence 6 (forest-tester, 2026-12-12) | 2026-12-12 v0.24.460: General.Profile=Race -> 'Profile: Race, 16 modules built, 2 skipped (Practice and Dev kinds), 74 patched methods' (Practice profile Release both ... |
| T-0500 | tasks/tasks.jsonl:500, evidence 2 (forest-tester, 2026-12-12) | 2026-12-12 NOT CHECKED guard half: opened a live session (LiveLinkModule.OpenSession, code KJ8BKN) but the forest live_connect tool is not available to this agent and ... |
| T-0517 | tasks/tasks.jsonl:517, evidence 11 (e2e, 2026-12-18); tasks/notes/pr-checks-2026-12-12.md:114 | PASS in game |
| T-0532 | tasks/tasks.jsonl:532, evidence 2 (forest-tester, 2026-12-19) | PASS v0.24.481+fix dca1bd2a Dev (forest-tester, bridge 2026-12-19): capture at (428,78,-4) with 17 Rock_ pickups within 60 m, Full load x5: all 5 logs 'pickups - none ... |
| T-0552 | tasks/tasks.jsonl:552, evidence 1 (forest-tester, 2026-12-12) | Dev build of 55bef949 (v0.24.457), bridge 2026-12-12 (practice file loaded, so the run spot loads as practice: 'Run mode: ... loads as practice'): run spot over ... |
| T-0554 | tasks/tasks.jsonl:554, evidence 10 (forest-tester, 2026-12-12) | Dev build of 55bef949 (v0.24.457), bridge 2026-12-12, Practice profile: the Core 'deaths' module (DeathReloadModule, _hooksShown '2/2 death hooks') did a real death with ... |
| T-0743 | tasks/tasks.jsonl:709, evidence 9 (forest-tester, 2026-12-16) | in game run 40 (PR 39 at 7a6a0681, Dev v0.24.469 + practice): PASS - Edit HUD LAYOUT buttons wrap and fit at 1080 and 1024x768, no gap, finish-screen sample adds Total ... |
| T-0744 | tasks/tasks.jsonl:710, evidence 5 (forest-tester, 2026-12-13) | in game run 23 (Dev 40cba55f, fresh forest-tester): checks 1-7 PASS incl. edge with a 0.05 s gap, _listWasOut read at each F2; e2e 6/7 (runmode as on main); shots ... |
| T-0746 | tasks/tasks.jsonl:712, evidence 3 (forest-tester, 2026-12-16) | in game run 40 (PR 39 at 7a6a0681): PASS - Inputs block seeded from the old layout, on screen with its frame at 1080 and 768, action names inside keys, pick W shows ... |
| T-0748 | tasks/tasks.jsonl:714, evidence 11 (forest-tester, 2026-12-16) | in game runs 39 (PR 41 at 8b3ea19b), 44 (PR 50 at 8e10df3d) and 46 (PR 50 at 8bdd1555): PASS - merge notice on the title screen, HOLD TO RESTART sliders on KEYS at 1080 ... |
| T-0749 | tasks/tasks.jsonl:715, evidence 5 (forest-tester, 2026-12-16) | in game run 39 (PR 41 at 8b3ea19b, carried unchanged in PR 50): PASS - free timer starts on its key, arming a spot stops and hides it with the notice, show/hide key ... |
| T-0752 | tasks/tasks.jsonl:718, evidence 23 (forest-tester, 2026-12-16) | in game run 45 (PR 43 at c618d40f, practice file): PASS - 100% tab ALL / MISSING whole at 1080, 1366x768, 1024x768; held Missing panel all six blocks; Rope value page ... |
| T-0755 | tasks/tasks.jsonl:721, evidence 4 (forest-tester, 2026-12-16) | in game run 44 (PR 50 at 8e10df3d): PASS - DEVELOPER tab fits at 1024 with the practice file; 15 resolution changes (1024 / 1920 / 1280) with Settings or Edit HUD open ... |
| T-0756 | tasks/tasks.jsonl:722, evidence 7 (forest-tester, 2026-12-16) | in game run 42 (PR 44 at 6f6e38e8, practice file): PASS - T-0756 fresh slate resets HUD and 8 keys, backup folder written (toast not seen, I-0155); T-0757 placed values ... |
| T-0757 | tasks/tasks.jsonl:723, evidence 8 (forest-tester, 2026-12-16) | in game run 42 (PR 44 at 6f6e38e8, practice file): PASS - T-0756 fresh slate resets HUD and 8 keys, backup folder written (toast not seen, I-0155); T-0757 placed values ... |
| T-0758 | tasks/tasks.jsonl:724, evidence 8 (forest-tester, 2026-12-16) | in game run 42 (PR 44 at 6f6e38e8, practice file): PASS - T-0756 fresh slate resets HUD and 8 keys, backup folder written (toast not seen, I-0155); T-0757 placed values ... |
| T-0760 | tasks/tasks.jsonl:726, evidence 3 (forest-tester, 2026-12-16) | in game run 43 (PR 45 at 55628df5): PASS - Updates tab states up to date / available / downloading / downloaded / failed / could not check, long changelog scrolls, tool ... |
| T-0761 | tasks/tasks.jsonl:727, evidence 5 (forest-tester, 2026-12-16) | in game run 47 (PR 47 at 17ed46bc, Dev v0.24.469): PASS - every notice of the mock's last screen at 1080 and 1366x768 (floor 0.85, nothing clipped), real F7 refusal with ... |
| T-0767 | tasks/tasks.jsonl:733, evidence 4 (forest-tester, 2026-12-16) | in game run 46 (PR 49 at e3df6101): PASS - / search at the title lists tabs, actions, help, keys; HUD toggle, key row action, open tab and Edit HUD via Enter work; HELP ... |
| T-0769 | tasks/tasks.jsonl:735, evidence 6 (forest-tester, 2026-12-16) | in game run 48 (PR 52 at c1d25168, practice spot armed): PASS - held Missing list ends clear of the splits panel at 1080 (873 vs 998), 1366 (932 vs 1065) and 1024 (714 ... |
| T-0772 | tasks/tasks.jsonl:738, evidence 5 (forest-tester, 2026-12-16) | in game run 49 (PR 55 at 6f039a87): PASS - default window unchanged, e2e --smoke 2/2, no panels.txt in Window mode; Panels mode: launcher and Settings panel places ... |
| T-0777 | tasks/tasks.jsonl:743, evidence 7 (forest-tester, 2026-12-17) | in game run51: Shift + \ bound; pair fires undo split, \ alone not (log Free timer lines); notes tasks/notes/pr-checks-run51.md |
| T-0778 | tasks/tasks.jsonl:744, evidence 11 (forest-tester, 2026-12-17) | in game run51: Tab / Shift + Tab zD marks, camera faces zones incl. cave (shots run51-p56-13, 15) |
| T-0786 | tasks/tasks.jsonl:751, evidence 8 (forest-tester, 2026-12-17) | in game run51: older config all off, box once, A all / Enter continue, no Map tab, Timing off mid-attempt drops the attempt (shots 02, 04, 49); partial, see notes |
| T-0790 | tasks/tasks.jsonl:755, evidence 15 (forest-tester, 2026-12-17) | Round 4 in game (a6671a98, Dev run file alone, 2026-12-17): site 8 x3 default 176/176 trees CGR 415 slots 512 (vanilla 178/416/512); x1.1 179/179; x3 old step 0.1667 ... |
| T-0793 | tasks/tasks.jsonl:758, evidence 4 (forest-tester, 2026-12-17) | P1/P4 tool (switch on) vs vanilla n3: 0 different 0 undecided; full-speed line seen; e2e smoke 2/2; pr-checks-pr60.md Round 2 |
| T-0797 | tasks/tasks.jsonl:762, evidence 5 (forest-tester, 2026-12-17) | bridge 2026-12-17 forest-tester: affinity 0x55 / 85 on, 65535 off, applied at startup, Frame 3.67 -> 2.46 ms standing (EXPO off); shots tasks/notes/shots/pr60 |
| T-0832 | tasks/tasks.jsonl:797, evidence 6 (forest-tester, 2026-12-17) | round 6 dfd89702: site 8 after a Slot 3 load 180,179,180,180,180 (vanilla 179-185), control +2.0 s; tasks/notes/pr-checks-pr60.md Round 6 |
| T-0839 | tasks/tasks.jsonl:804, evidence 4 (forest-tester, 2026-12-17); tasks/notes/pr-checks-pr60.md:287-297 | round 8 PASS |
| T-0859 | tasks/tasks.jsonl:824, evidence 2 (forest-tester, 2026-12-17) | PR 66 at 2e7092bd, Dev v0.24.474 in game: Edit HUD finish sample headline keeps 2 decimals at Decimals 0/1 (3 at 3), Load-removed time line shows when ticked and goes ... |
| T-0877 | tasks/tasks.jsonl:842, evidence 3 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17: Edit HUD steps 4-7 pass (log TitleMenuHide, Esc ladder, Values/Timer/Inputs; tasks/notes/pr-checks-pr73.md); Esc from inventory-F2 and Speed m/s ... |
| T-0878 | tasks/tasks.jsonl:843, evidence 4 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17: step 9 ENTER and click make spot, steps 10-11 TIMES page / pin / watch (pr-checks-pr73.md) |
| T-0880 | tasks/tasks.jsonl:845, evidence 4 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17 2560x1664: frame/row heights measured vs mock (tasks/notes/pr-checks-pr73.md step 1-3) |
| T-0881 | tasks/tasks.jsonl:846, evidence 4 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17 2560x1664: frame/row heights measured vs mock (tasks/notes/pr-checks-pr73.md step 1-3) |
| T-0882 | tasks/tasks.jsonl:847, evidence 6 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17 2560x1664: frame/row heights measured vs mock (tasks/notes/pr-checks-pr73.md step 1-3) |
| T-0883 | tasks/tasks.jsonl:848, evidence 3 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17 2560x1664: frame/row heights measured vs mock (tasks/notes/pr-checks-pr73.md step 1-3) |
| T-0884 | tasks/tasks.jsonl:849, evidence 9 (forest-tester, 2026-12-17); tasks/notes/pr-checks-pr73.md, the re-check | PASS |
| T-0885 | tasks/tasks.jsonl:850, evidence 3 (forest-tester, 2026-12-17) | PR73 part B in game, Dev 7763e70c, 2560x1664, bridge 2026-12-17: see tasks/notes/pr-checks-pr73.md |
| T-0886 | tasks/tasks.jsonl:851, evidence 7 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0887 | tasks/tasks.jsonl:852, evidence 2 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17 2560x1664: frame/row heights measured vs mock (tasks/notes/pr-checks-pr73.md step 1-3) |
| T-0888 | tasks/tasks.jsonl:853, evidence 2 (forest-tester, 2026-12-17) | PR73 part B in game, Dev 7763e70c, 2560x1664, bridge 2026-12-17: see tasks/notes/pr-checks-pr73.md |
| T-0889 | tasks/tasks.jsonl:854, evidence 2 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17 2560x1664: frame/row heights measured vs mock (tasks/notes/pr-checks-pr73.md step 1-3) |
| T-0890 | tasks/tasks.jsonl:855, evidence 5 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17: Edit HUD steps 4-7 pass (log TitleMenuHide, Esc ladder, Values/Timer/Inputs; tasks/notes/pr-checks-pr73.md); Esc from inventory-F2 and Speed m/s ... |
| T-0891 | tasks/tasks.jsonl:856, evidence 4 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17: Edit HUD steps 4-7 pass (log TitleMenuHide, Esc ladder, Values/Timer/Inputs; tasks/notes/pr-checks-pr73.md); Esc from inventory-F2 and Speed m/s ... |
| T-0893 | tasks/tasks.jsonl:858, evidence 3 (forest-tester, 2026-12-17) | PR73 part B in game, Dev 7763e70c, 2560x1664, bridge 2026-12-17: see tasks/notes/pr-checks-pr73.md |
| T-0894 | tasks/tasks.jsonl:859, evidence 5 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0895 | tasks/tasks.jsonl:860, evidence 7 (forest-tester, 2026-12-17); tasks/notes/pr-checks-pr73.md, the re-check | PASS |
| T-0896 | tasks/tasks.jsonl:861, evidence 6 (forest-tester, 2026-12-17); tasks/notes/pr-checks-pr73.md, the re-check | PASS |
| T-0897 | tasks/tasks.jsonl:862, evidence 4 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17: step 9 ENTER and click make spot, steps 10-11 TIMES page / pin / watch (pr-checks-pr73.md) |
| T-0898 | tasks/tasks.jsonl:863, evidence 3 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17: step 9 ENTER and click make spot, steps 10-11 TIMES page / pin / watch (pr-checks-pr73.md) |
| T-0899 | tasks/tasks.jsonl:864, evidence 3 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17 2560x1664: frame/row heights measured vs mock (tasks/notes/pr-checks-pr73.md step 1-3) |
| T-0900 | tasks/tasks.jsonl:865, evidence 3 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17 2560x1664: frame/row heights measured vs mock (tasks/notes/pr-checks-pr73.md step 1-3) |
| T-0902 | tasks/tasks.jsonl:867, evidence 5 (forest-tester, 2026-12-17) | PR73 part B in game, Dev 7763e70c, 2560x1664, bridge 2026-12-17: see tasks/notes/pr-checks-pr73.md |
| T-0905 | tasks/tasks.jsonl:870, evidence 1 (forest-tester, 2026-12-17); tasks/notes/pr-checks-pr73.md:62 | PASS: edges 227,195,0 and 235,80,60 |
| T-0909 | tasks/tasks.jsonl:874, evidence 1 (forest-tester, 2026-12-17) | log: Module 'collectibles' disabled after throwing in DrawScreen IndexOutOfRange HundredLayout.Fit (v0.24.477); shot tasks/notes/shots/2026-12-17-uisweep5-peek.jpg |
| T-0910 | tasks/tasks.jsonl:875, evidence 7 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0912 | tasks/tasks.jsonl:877, evidence 5 (forest-tester, 2026-12-17) | PR73 in game 2026-12-17: Edit HUD steps 4-7 pass (log TitleMenuHide, Esc ladder, Values/Timer/Inputs; tasks/notes/pr-checks-pr73.md); Esc from inventory-F2 and Speed m/s ... |
| T-0922 | tasks/tasks.jsonl:887, evidence 4 (forest-tester, 2026-12-23) | PC PASS at 67531306a, step 1; tasks/notes/pc-2026-12-23-tester-1cf/run.md |
| T-0923 | tasks/tasks.jsonl:888, evidence 4 (forest-tester, 2026-12-23) | PC PASS at 67531306a, step 2 at 1080p, 1440p and 2560x1664; open: finish screen, 1440x1080, 1024x768; tasks/notes/pc-2026-12-23-tester-1cf/run.md |
| T-0929 | tasks/tasks.jsonl:894, evidence 2 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0930 | tasks/tasks.jsonl:895, evidence 2 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0931 | tasks/tasks.jsonl:896, evidence 2 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0932 | tasks/tasks.jsonl:897, evidence 2 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0933 | tasks/tasks.jsonl:898, evidence 3 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0934 | tasks/tasks.jsonl:899, evidence 2 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0935 | tasks/tasks.jsonl:900, evidence 2 (forest-tester, 2026-12-18) | v0.24.478 Dev, bridge 2026-12-18: PASS, see tasks/notes/pr-checks-pr73.md 'Re-check on v0.24.478' |
| T-0937 | tasks/tasks.jsonl:902, evidence 2 (forest-tester, 2026-12-23) | PC PASS at 67531306a, step 5; tasks/notes/pc-2026-12-23-tester-1cg/run.md |
| T-0938 | tasks/tasks.jsonl:903, evidence 3 (forest-tester, 2026-12-23) | PC PASS at 67531306a, step 6; tasks/notes/pc-2026-12-23-tester-1cg/run.md |
| T-0946 | tasks/tasks.jsonl:911, evidence 2 (forest-tester, 2026-12-19) | In game, Dev build (PR 81+82), bridge 2026-12-19: run timer HudClock ticks 3.013 -> 5.025 over 2 s in a timed spot, HudLast 00:03.491 = the e2e timed finish; e2e timed + ... |
| T-0967 | tasks/tasks.jsonl:931, evidence 5 (forest-tester, 2026-12-20) | PR 91 head 5da5e2ce in game 2026-12-19/20 (bridge): perf.phase of a-adacdec4cdec46dd sums to perf.area and matches Frame lines (wait .010, render 2.84, physics+scripts ... |
| T-0970 | tasks/tasks.jsonl:934, evidence 5 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-0971 | tasks/tasks.jsonl:935, evidence 3 (forest-tester, 2026-12-22) | In game: PR 120 at 421c4f85, steps in tasks/notes/pc-2026-12-22n-tester2/run.md; on 0fe5eb12 real live keys do not show in a replay and light again after it (tester-1's ... |
| T-0972 | tasks/tasks.jsonl:936, evidence 9 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-0974 | tasks/tasks.jsonl:938, evidence 4 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-0975 | tasks/tasks.jsonl:939, evidence 6 (forest-tester, 2026-12-22) | In game: PR 118 at bf9a9c3f PASS, e2e 6/6 (tasks/notes/pc-2026-12-22n-tester2/run.md); on the release build 0fe5eb12 WATCH, typed Go to and RESTART during a replay pass ... |
| T-0976 | tasks/tasks.jsonl:940, evidence 3 (forest-tester, 2026-12-19) | WATCH closes overlay+pause menu, Esc ends replay, cursor locked; bridge 2026-12-19 pr93-11/12 |
| T-0977 | tasks/tasks.jsonl:941, evidence 7 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-0978 | tasks/tasks.jsonl:942, evidence 3 (forest-tester, 2026-12-23) | At 4e8df1e25: T-1016.md steps 4 and 5 PASS: the mouse works after a replay ends under the pause menu and from the title (tasks/notes/pc-2026-12-23d-tester2/run.md) |
| T-0979 | tasks/tasks.jsonl:943, evidence 9 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-0980 | tasks/tasks.jsonl:944, evidence 4 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-0982 | tasks/tasks.jsonl:946, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-0996 | tasks/tasks.jsonl:960, evidence 8 (forest-tester, 2026-12-20) | PC tester n966il 2026-12-20 on 59d6c0eb (tasks/notes/pc-2026-12-20e/findings.md 'PR 93 at 59d6c0eb'): pause menu DISPLAY / GAMEPLAY / CONTROLS draw ours only; click into ... |
| T-1000 | tasks/tasks.jsonl:964, evidence 3 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-1004 | tasks/tasks.jsonl:968, evidence 3 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-1010 | tasks/tasks.jsonl:974, evidence 5 (forest-tester, 2026-12-20); tasks/notes/pc-2026-12-20f/src-send.md | PASS: a real send, the run stood on speedrun.com as new |
| T-1014 | tasks/tasks.jsonl:978, evidence 4 (forest-tester, 2026-12-19) | RULES padding + single Esc closes RULES only; pr93-15/16, bridge 2026-12-19 |
| T-1016 | tasks/tasks.jsonl:980, evidence 5 (forest-tester, 2026-12-23) | At 4e8df1e25: steps 1 to 5 PASS with real mouse and keys; the log line of the hand-back never came, so it is not proved that HandBack ran ... |
| T-1030 | tasks/tasks.jsonl:994, evidence 9 (forest-tester, 2026-12-20) | PC tester n966il 2026-12-20 on 59d6c0eb: PASS - first open lists 3 rows with the pick left out, again after another list; pick follows; list pixels equal the closed ... |
| T-1033 | tasks/tasks.jsonl:997, evidence 7 (forest-tester, 2026-12-23) | At b3065355: T-1033-pc.md steps 17 and 18 PASS against the stand-in (tasks/notes/pc-2026-12-23-tester-1bx/run.md) |
| T-1034 | tasks/tasks.jsonl:998, evidence 8 (forest-tester, 2026-12-23) | At b3065355: T-1033-pc.md steps 17 and 18 PASS against the stand-in (tasks/notes/pc-2026-12-23-tester-1bx/run.md) |
| T-1037 | tasks/tasks.jsonl:1001, evidence 8 (forest-tester, 2026-12-23) | At b3065355: T-1033-pc.md steps 17 and 18 PASS against the stand-in (tasks/notes/pc-2026-12-23-tester-1bx/run.md) |
| T-1042 | tasks/tasks.jsonl:1006, evidence 4 (forest-tester, 2026-12-20); tasks/notes/pc-2026-12-20f/src-send.md:19 | PASS: title, day, night |
| T-1046 | tasks/tasks.jsonl:1010, evidence 12 (forest-tester, 2026-12-22) | Dev build of 88a778ee, PC 2026-12-22, all steps passed: frames of 10 ms and more after a surface restart sum to 365-522 ms, 3-4 frames over 50 ms; cannibals 17 of 17 ... |
| T-1047 | tasks/tasks.jsonl:1011, evidence 12 (forest-tester, 2026-12-22) | Dev build of 88a778ee, PC 2026-12-22, all steps passed: bag counts 38 of 38 (axe 1, lighter 1, stick 20), held ids right after the door and pickup restarts ... |
| T-1055 | tasks/tasks.jsonl:1019, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1063 | tasks/tasks.jsonl:1024, evidence 5 (forest-tester, 2026-12-22) | 717fc900 in game (tester-1, relayed by the coordinator 2026-12-22): PASS on every requested step - bomb with Quick load, teleport and kept restart, blast in the air, ... |
| T-1066 | tasks/tasks.jsonl:1027, evidence 7 (forest-tester, 2026-12-23) | In game: static shapes pass at 22153e96; moving shapes come back (known) |
| T-1067 | tasks/tasks.jsonl:1028, evidence 3 (forest-tester, 2026-12-22) | Correction: step 3 (Full load) PASSES at 717fc900, no fault. The earlier reading was 1 s after the load, and the script's next load caused the 'no player' line; the ... |
| T-1068 | tasks/tasks.jsonl:1029, evidence 7 (forest-tester, 2026-12-22) | In game: PR 106's steps with real clicks on the local site, tasks/notes/pc-2026-12-22-tester-1c, 1d and 1e/run.md; pages right at 2560x1664, 1920x1080, 1366x768 on ... |
| T-1072 | tasks/tasks.jsonl:1030, evidence 3 (forest-tester, 2026-12-22) | PR 114 at 6ec7d105 passed in game (tester-2, b1fbff9a on claude/project-thread-t18xe1, tasks/notes/pc-2026-12-22h-tester2/run.md): black boxes 18 meshes at the lab, 12 ... |
| T-1073 | tasks/tasks.jsonl:1031, evidence 5 (forest-tester, 2026-12-22); tasks/notes/pc-2026-12-22-tester-1i/run.md:9 | PASS: Panel, Compact and Clock in a run, no box behind a delta |
| T-1074 | tasks/tasks.jsonl:1032, evidence 9 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1075 | tasks/tasks.jsonl:1033, evidence 7 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1079 | tasks/tasks.jsonl:1034, evidence 7 (forest-tester, 2026-12-24) | in game: T-1079-in-game.md 1 to 5 PASS at 4f14356a9, two official runs with the run file alone, bl/ lines too, none with RecordRunner off (1co); 6 no measurable cost ... |
| T-1081 | tasks/tasks.jsonl:1036, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1090 | tasks/tasks.jsonl:1037, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1100 | tasks/tasks.jsonl:1039, evidence 4 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-1101 | tasks/tasks.jsonl:1040, evidence 6 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-1102 | tasks/tasks.jsonl:1041, evidence 5 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-1105 | tasks/tasks.jsonl:1044, evidence 5 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1106 | tasks/tasks.jsonl:1045, evidence 9 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1110 | tasks/tasks.jsonl:1046, evidence 3 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-1130 | tasks/tasks.jsonl:1047, evidence 3 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-1131 | tasks/tasks.jsonl:1048, evidence 3 (forest-tester, 2026-12-22) | Its pull request's head passed in game (coordinator's relays of 2026-12-22, T-1101 partly on the combined build). In game on the combined branch b8d58ee8: PASS, both PC ... |
| T-1133 | tasks/tasks.jsonl:1049, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1134 | tasks/tasks.jsonl:1050, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1135 | tasks/tasks.jsonl:1051, evidence 6 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1136 | tasks/tasks.jsonl:1052, evidence 5 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1137 | tasks/tasks.jsonl:1053, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1138 | tasks/tasks.jsonl:1054, evidence 8 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1139 | tasks/tasks.jsonl:1055, evidence 5 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1140 | tasks/tasks.jsonl:1056, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1141 | tasks/tasks.jsonl:1057, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1142 | tasks/tasks.jsonl:1058, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1143 | tasks/tasks.jsonl:1059, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1144 | tasks/tasks.jsonl:1060, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1145 | tasks/tasks.jsonl:1061, evidence 2 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1146 | tasks/tasks.jsonl:1062, evidence 2 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1147 | tasks/tasks.jsonl:1063, evidence 2 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1148 | tasks/tasks.jsonl:1064, evidence 2 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1149 | tasks/tasks.jsonl:1065, evidence 8 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1150 | tasks/tasks.jsonl:1066, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1151 | tasks/tasks.jsonl:1067, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1152 | tasks/tasks.jsonl:1068, evidence 16 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1170 | tasks/tasks.jsonl:1070, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1171 | tasks/tasks.jsonl:1071, evidence 7 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1172 | tasks/tasks.jsonl:1072, evidence 7 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1175 | tasks/tasks.jsonl:1075, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1176 | tasks/tasks.jsonl:1076, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1177 | tasks/tasks.jsonl:1077, evidence 2 (forest-tester, 2026-12-22) | In game on the combined branch f8207493: PASS, tester-1 and tester-2 (relayed by the coordinator 2026-12-22; notes from claude/project-thread-57m04a, i4cgz9, yu94zx and ... |
| T-1178 | tasks/tasks.jsonl:1078, evidence 7 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1179 | tasks/tasks.jsonl:1079, evidence 8 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1180 | tasks/tasks.jsonl:1080, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1181 | tasks/tasks.jsonl:1081, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1183 | tasks/tasks.jsonl:1083, evidence 5 (forest-tester, 2026-12-22); tasks/notes/pc-2026-12-22-tester-1x/run.md, tasks/notes/pc-2026-12-23-tester-1co/run.md:29 | PASS: PR 142 steps 8, 11, 12: molotov, flare, burning axe; later the lighter with its flame in the hand |
| T-1185 | tasks/tasks.jsonl:1085, evidence 6 (forest-tester, 2026-12-23); tasks/notes/pc-2026-12-22zv-tester2/run.md:12 | PASS: PR 142 step 18 |
| T-1187 | tasks/tasks.jsonl:1086, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1190 | tasks/tasks.jsonl:1089, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1191 | tasks/tasks.jsonl:1090, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1193 | tasks/tasks.jsonl:1092, evidence 5 (forest-tester, 2026-12-23) | review owed: In game at 79304915: passes |
| T-1196 | tasks/tasks.jsonl:1095, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1212 | tasks/tasks.jsonl:1098, evidence 2 (forest-tester, 2026-12-22) | review owed: In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1216 | tasks/tasks.jsonl:1102, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1225 | tasks/tasks.jsonl:1111, evidence 5 (forest-tester, 2026-12-23) | On v0.24.493: PASS with empty hands, own map, compass, axe and lighter; not in a cave, own map after ESC not looked at (tasks/notes/pc-2026-12-23-tester-1bt/run.md) |
| T-1227 | tasks/tasks.jsonl:1113, evidence 6 (forest-tester, 2026-12-23) | On v0.24.493: a gate from before the run PASS; a gate built in the run opened in the run at 15.0 s, in the replay only at its first use at 16.1 s: T-1580 ... |
| T-1230 | tasks/tasks.jsonl:1115, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1231 | tasks/tasks.jsonl:1116, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1236 | tasks/tasks.jsonl:1121, evidence 2 (forest-tester, 2026-12-23) | In game: no freeze in 9 finishes at 45c5a6e9 (v0.24.490: 3 of 9) |
| T-1250 | tasks/tasks.jsonl:1125, evidence 7 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1251 | tasks/tasks.jsonl:1126, evidence 5 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1252 | tasks/tasks.jsonl:1127, evidence 4 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1253 | tasks/tasks.jsonl:1128, evidence 5 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1270 | tasks/tasks.jsonl:1132, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1271 | tasks/tasks.jsonl:1133, evidence 7 (forest-tester, 2026-12-22) | review owed: In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1272 | tasks/tasks.jsonl:1134, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1273 | tasks/tasks.jsonl:1135, evidence 3 (forest-tester, 2026-12-22) | In game on the combined branch a88d7165: PASS (testers 1 to 3, relayed by the coordinator 2026-12-22 19:03 UTC; notes tasks/notes/pc-2026-12-22-*): every PR's own steps, ... |
| T-1280 | tasks/tasks.jsonl:1142, evidence 4 (forest-tester, 2026-12-23) | In game: passes with the real ModAPI and the live install.ps1 |
| T-1284 | tasks/tasks.jsonl:1146, evidence 5 (forest-tester, 2026-12-23) | In game: PR 150 b to f pass |
| T-1285 | tasks/tasks.jsonl:1147, evidence 4 (forest-tester, 2026-12-23) | In game: PR 150 b to f pass |
| T-1293 | tasks/tasks.jsonl:1152, evidence 6 (forest-tester, 2026-12-23) | In game: freecam then Esc / title, mouse works |
| T-1294 | tasks/tasks.jsonl:1153, evidence 3 (forest-tester, 2026-12-23) | In game: title sliders pass |
| T-1295 | tasks/tasks.jsonl:1154, evidence 3 (forest-tester, 2026-12-23) | In game: PR 152 steps pass (F9 WATCH on the finish screen) |
| T-1296 | tasks/tasks.jsonl:1155, evidence 5 (forest-tester, 2026-12-23) | In game: fire sounds pass (axe, molotov) |
| T-1302 | tasks/tasks.jsonl:1159, evidence 9 (forest-tester, 2026-12-23) | In game: cave WATCH passes at 589203dd |
| T-1320 | tasks/tasks.jsonl:1165, evidence 3 (forest-tester, 2026-12-23) | In game: PR 158 all steps pass at 589203dd |
| T-1321 | tasks/tasks.jsonl:1166, evidence 5 (forest-tester, 2026-12-23) | In game: PR 158 all steps and DELETE ONLINE pass |
| T-1340 | tasks/tasks.jsonl:1167, evidence 10 (forest-tester, 2026-12-23) | At fa20b25b, PR 166's look: Kind shows ITEM and EVENT only, an old KEY row still works, the Clock row at 1024x768, zones (tasks/notes/pc-2026-12-23-tester-1bs/run.md) |
| T-1341 | tasks/tasks.jsonl:1168, evidence 4 (forest-tester, 2026-12-23) | In game: pause menu and title sliders pass |
| T-1342 | tasks/tasks.jsonl:1169, evidence 4 (forest-tester, 2026-12-23) | review owed: In game: pale cannibal passes at 22153e96 |
| T-1343 | tasks/tasks.jsonl:1170, evidence 2 (forest-tester, 2026-12-23) | In game: sign-in without a linked account passes at febe9378 (local site) |
| T-1346 | tasks/tasks.jsonl:1173, evidence 7 (forest-tester, 2026-12-23) | In game: held keys 10/10 at 22153e96 |
| T-1347 | tasks/tasks.jsonl:1174, evidence 3 (forest-tester, 2026-12-23) | In game: no false fall at 22153e96 |
| T-1348 | tasks/tasks.jsonl:1175, evidence 10 (forest-tester, 2026-12-23) | In game: zones C1 to C6 pass at 22153e96 |
| T-1349 | tasks/tasks.jsonl:1176, evidence 4 (forest-tester, 2026-12-23) | In game: merged build passes at 22153e96 |
| T-1350 | tasks/tasks.jsonl:1177, evidence 5 (forest-tester, 2026-12-23) | In game: own inventory back passes at 22153e96 |
| T-1351 | tasks/tasks.jsonl:1178, evidence 5 (forest-tester, 2026-12-23) | In game: carried logs back (with T-1550) at e394938e |
| T-1354 | tasks/tasks.jsonl:1181, evidence 2 (forest-tester, 2026-12-23) | In game: the bigger bag comes back after a replay |
| T-1355 | tasks/tasks.jsonl:1182, evidence 3 (forest-tester, 2026-12-23) | In game: RESTART picture passes at 589203dd |
| T-1361 | tasks/tasks.jsonl:1188, evidence 3 (forest-tester, 2026-12-23) | In game: passes at 79304915 |
| T-1362 | tasks/tasks.jsonl:1189, evidence 2 (forest-tester, 2026-12-23) | In game: passes at 79304915 |
| T-1363 | tasks/tasks.jsonl:1190, evidence 4 (forest-tester, 2026-12-23) | In game: passes at 79304915; co-op not tested |
| T-1364 | tasks/tasks.jsonl:1191, evidence 3 (forest-tester, 2026-12-23) | In game: passes at 79304915 |
| T-1365 | tasks/tasks.jsonl:1192, evidence 3 (forest-tester, 2026-12-23) | In game: passes at 79304915 |
| T-1369 | tasks/tasks.jsonl:1196, evidence 3 (forest-tester, 2026-12-23) | In game: the pickup that starts a run passes |
| T-1382 | tasks/tasks.jsonl:1199, evidence 4 (forest-tester, 2026-12-23) | At fa20b25b, 4 of 4: a refused log kept aside, a register once after a 503, the unknown install named and sent later, a hanging speedrun.com send ends at 30 s ... |
| T-1385 | tasks/tasks.jsonl:1202, evidence 3 (forest-tester, 2026-12-23) | In game: tape roll and panels pass; the sapling was the game's draw distance |
| T-1389 | tasks/tasks.jsonl:1206, evidence 2 (forest-tester, 2026-12-23) | In game: 26 tries with real keys, the restart key, event and zone starts pass at febe9378; left: a checkpoint restart, Esc out of WATCH with a key down |
| T-1390 | tasks/tasks.jsonl:1207, evidence 2 (forest-tester, 2026-12-23) | In game: passes, both orders |
| T-1392 | tasks/tasks.jsonl:1209, evidence 2 (forest-tester, 2026-12-23) | In game: 5 of 6 pass at e394938e; F7 in a death reload fixed as T-1560 |
| T-1393 | tasks/tasks.jsonl:1210, evidence 2 (forest-tester, 2026-12-23) | In game: passes |
| T-1401 | tasks/tasks.jsonl:1214, evidence 3 (forest-tester, 2026-12-23) | In game: passes |
| T-1402 | tasks/tasks.jsonl:1215, evidence 2 (forest-tester, 2026-12-23) | In game: passes at 1366x768 and 1024x768 |
| T-1403 | tasks/tasks.jsonl:1216, evidence 2 (forest-tester, 2026-12-23) | In game: passes |
| T-1405 | tasks/tasks.jsonl:1218, evidence 2 (forest-tester, 2026-12-23) | In game: passes |
| T-1406 | tasks/tasks.jsonl:1219, evidence 2 (forest-tester, 2026-12-23) | In game: passes |
| T-1409 | tasks/tasks.jsonl:1222, evidence 3 (forest-tester, 2026-12-23) | In game: passes |
| T-1411 | tasks/tasks.jsonl:1224, evidence 3 (forest-tester, 2026-12-23) | In game: passes |
| T-1413 | tasks/tasks.jsonl:1226, evidence 2 (forest-tester, 2026-12-23) | In game: passes; an enemy dying meanwhile not made |
| T-1414 | tasks/tasks.jsonl:1227, evidence 2 (forest-tester, 2026-12-23) | In game: passes |
| T-1415 | tasks/tasks.jsonl:1228, evidence 3 (forest-tester, 2026-12-23) | In game: passes |
| T-1416 | tasks/tasks.jsonl:1229, evidence 3 (forest-tester, 2026-12-23); tasks/notes/pc-2026-12-24-tester-1df/run.md:10 | PASS: the run file alone starts, launch and runmode 2/2 |
| T-1418 | tasks/tasks.jsonl:1231, evidence 2 (forest-tester, 2026-12-23) | In game at b943a754: passes |
| T-1419 | tasks/tasks.jsonl:1232, evidence 6 (forest-tester, 2026-12-23) | In game at b943a754: PR 142 steps 27 to 30 pass |
| T-1520 | tasks/tasks.jsonl:1246, evidence 5 (forest-tester, 2026-12-23) | In game at 79304915: passes |
| T-1522 | tasks/tasks.jsonl:1248, evidence 3 (forest-tester, 2026-12-23) | In game at 79304915: passes |
| T-1523 | tasks/tasks.jsonl:1249, evidence 2 (forest-tester, 2026-12-23) | In game at 79304915: passes |
| T-1550 | tasks/tasks.jsonl:1251, evidence 2 (forest-tester, 2026-12-23) | In game: passes at e394938e |
| T-1560 | tasks/tasks.jsonl:1254, evidence 3 (forest-tester, 2026-12-23) | In game: passes at fa20b25b |
| T-1561 | tasks/tasks.jsonl:1255, evidence 3 (forest-tester, 2026-12-23) | In game: passes at fa20b25b |
| T-1562 | tasks/tasks.jsonl:1256, evidence 3 (forest-tester, 2026-12-23) | In game: passes at fa20b25b |
| T-1564 | tasks/tasks.jsonl:1258, evidence 3 (forest-tester, 2026-12-23) | In game: passes at fa20b25b |
| T-1565 | tasks/tasks.jsonl:1259, evidence 3 (forest-tester, 2026-12-23) | At b3065355: PASS, a read-only old spot file: the delete is refused in words, the spot stays with its new name after a restart ... |
| T-1570 | tasks/tasks.jsonl:1260, evidence 3 (forest-tester, 2026-12-23) | At b3065355: every line PASS, at the title, in a game and over the pause menu (tasks/notes/pc-2026-12-23-tester-1bx/run.md) |
| T-1571 | tasks/tasks.jsonl:1261, evidence 4 (forest-tester, 2026-12-23) | At b3065355: e2e 7 of 7 (tasks/notes/pc-2026-12-23-tester-1bx/run.md) |
| T-1580 | tasks/tasks.jsonl:1264, evidence 5 (forest-tester, 2026-12-23) | At 74a183ad: a spike trap and a deadfall built in the run move as in the run (relayed by the coordinator) |
| T-1581 | tasks/tasks.jsonl:1265, evidence 3 (forest-tester, 2026-12-23) | At 74a183ad, T-1210.md step 16 (relayed by the coordinator): a door built in the run is right in the replay, shut and open; spike trap, deadfall, noose and door do not ... |
| T-1582 | tasks/tasks.jsonl:1266, evidence 5 (forest-tester, 2026-12-23) | At 645778b6a, T-1210.md step 17: a, b, d and e PASS; c FAILS for a gate from before the run (two outer logs), and a stick in a blueprint is black: T-1585 ... |
| T-1583 | tasks/tasks.jsonl:1267, evidence 4 (forest-tester, 2026-12-23) | At 4e8df1e25: two seeds in a garden, both plants there once grown and absent before, both watches: PASS (tasks/notes/pc-2026-12-23e-tester2/run.md) |
| T-1584 | tasks/tasks.jsonl:1268, evidence 2 (forest-tester, 2026-12-23) | At 4e8df1e25: the bow, the food holder and the drying rack PASS, before and after a load. FAIL: armour on the mannequin is not recorded, MultiItemRack's _renderers holds ... |
| T-1586 | tasks/tasks.jsonl:1270, evidence 4 (forest-tester, 2026-12-23) | PC: the script ran every blueprint, 125 of 129 kinds built; tasks/notes/pc-2026-12-23f-tester2/run.md |
| T-1587 | tasks/tasks.jsonl:1271, evidence 5 (forest-tester, 2026-12-23) | PC PASS at 67531306a: armour on, two pieces, one off, the food holder; tasks/notes/pc-2026-12-23g-tester2/run.md |
| T-1589 | tasks/tasks.jsonl:1273, evidence 6 (forest-tester, 2026-12-23) | PC PASS at 67531306a: 11 kinds hit once, no heap; a bonfire with a real axe; not tried: a cross with a real axe, a raft hit and steered; ... |
| T-1590 | tasks/tasks.jsonl:1274, evidence 7 (forest-tester, 2026-12-23) | At b3065355: all 10 steps PASS but two small faults: 'set timer backdrop' answers with the old value, and help set's example is refused ... |
| T-1591 | tasks/tasks.jsonl:1275, evidence 6 (forest-tester, 2026-12-23) | At 645778b6a: both steps PASS, before and after Edit HUD (tasks/notes/pc-2026-12-23-tester-1cb/run.md) |
| T-1593 | tasks/tasks.jsonl:1277, evidence 3 (forest-tester, 2026-12-23) | 32 of 32 restarts from inside the sinkhole land on solid ground, step 2's heights near y 0 and the floor included; steps 1 to 7 PASS but the yacht was not tried and the ... |
| T-1596 | tasks/tasks.jsonl:1280, evidence 3 (forest-tester, 2026-12-23) | At 645778b6a: no Mods line in the log, on the HUD or in the next run's file after a WATCH (tasks/notes/pc-2026-12-23-tester-1cb/run.md) |
| T-1598 | tasks/tasks.jsonl:1282, evidence 2 (forest-tester, 2026-12-23) | At 4e8df1e25: PASS with the stand-in for a shark and a real drowning, in a run, at a spot, in noclip and in the first-move wait; a real shark not tried. I-0631 and ... |
| T-1600 | tasks/tasks.jsonl:1284, evidence 2 (forest-tester, 2026-12-23) | At 4e8df1e25 in game: all joined parts but the mannequin's armour PASS (tasks/notes/pc-2026-12-23d-tester2/run.md, tasks/notes/pc-2026-12-23e-tester2/run.md) |
| T-1601 | tasks/tasks.jsonl:1285, evidence 5 (forest-tester, 2026-12-23) | PC PASS at 77fd012bc, steps 1 to 9; tasks/notes/pc-2026-12-23-tester-1ce/run.md |
| T-1602 | tasks/tasks.jsonl:1286, evidence 2 (forest-tester, 2026-12-23) | PC PASS at 77fd012bc: one Death line per drowning, practice file and run file alone; an aborted run's file holds no event to read; ... |
| T-1605 | tasks/tasks.jsonl:1289, evidence 2 (forest-tester, 2026-12-23) | PC PASS at 67531306a; tasks/notes/pc-2026-12-23-tester-1cg/run.md |
| T-1606 | tasks/tasks.jsonl:1290, evidence 4 (forest-tester, 2026-12-23) | PC PASS at 77fd012bc: shark and drowning, restart at 3 s and 9 s, book open, no saved start; tasks/notes/pc-2026-12-23-tester-1ce/run.md |
| T-1607 | tasks/tasks.jsonl:1291, evidence 3 (forest-tester, 2026-12-23) | PC: the joined parts passed in game at 77fd012bc and 67531306a, see each task; I-0638 not seen at 2560x1664 |
| T-1608 | tasks/tasks.jsonl:1292, evidence 2 (forest-tester, 2026-12-23) | PC PASS at 67531306a: T-1603.md step 5; tasks/notes/pc-2026-12-23g-tester2/run.md, tasks/notes/pc-2026-12-23-tester-1cg/run.md |
| T-1609 | tasks/tasks.jsonl:1293, evidence 4 (forest-tester, 2026-12-23) | PC PASS at 0bcee216e, six sizes, new and old run, SHOW HUD off; tasks/notes/pc-2026-12-23-tester-1ci/run.md |
| T-1610 | tasks/tasks.jsonl:1294, evidence 3 (forest-tester, 2026-12-23) | PC PASS at 0bcee216e; tasks/notes/pc-2026-12-23-tester-1ci/run.md |
| T-1612 | tasks/tasks.jsonl:1296, evidence 2 (forest-tester, 2026-12-23) | PC PASS at 0bcee216e, steps 1 to 4; tasks/notes/pc-2026-12-23-tester-1ci/run.md |
| T-1613 | tasks/tasks.jsonl:1297, evidence 2 (forest-tester, 2026-12-23) | PC PASS at 0bcee216e; open: SEND's colour, it did not show with the speedrun.com key empty; tasks/notes/pc-2026-12-23-tester-1ci/run.md, ... |
| T-1614 | tasks/tasks.jsonl:1298, evidence 2 (forest-tester, 2026-12-23) | PC PASS at 0bcee216e, an empty board and one with a run; tasks/notes/pc-2026-12-23-tester-1ci/run.md, tasks/notes/pc-2026-12-23-tester-1cj/run.md |
| T-1615 | tasks/tasks.jsonl:1299, evidence 3 (forest-tester, 2026-12-23) | PC PASS at 0bcee216e, six sizes, drags, resizes, a restart; tasks/notes/pc-2026-12-23-tester-1cj/run.md |
| T-1616 | tasks/tasks.jsonl:1300, evidence 2 (forest-tester, 2026-12-23) | PC PASS at 0bcee216e, e2e smoke 2/2 and each joined task; tasks/notes/pc-2026-12-23-tester-1ci/run.md, tasks/notes/pc-2026-12-23-tester-1cj/run.md |
| T-1620 | tasks/tasks.jsonl:1304, evidence 2 (forest-tester, 2026-12-23) | The five steps of tasks/notes/T-1620.md pass in game on 4eea80cb4's Dev build: config true / false kept and written into the file, no second log line; switched to: on, a ... |
| T-1622 | tasks/tasks.jsonl:1306, evidence 3 (forest-tester, 2026-12-23) | PC PASS at 9b17a2e09 and ee5fecee3: nothing twice (step 12), first reading 0.437 ms at worst (step 13), about 0.02 ms a frame (step 4); ... |
| T-1623 | tasks/tasks.jsonl:1307, evidence 4 (forest-tester, 2026-12-23) | PC PASS of the join at eaf59f390 (part 80) and a5228022c: smoke, a new run with a hit building in both views, an older run, the run's page on a local site; ... |
| T-1624 | tasks/tasks.jsonl:1308, evidence 4 (forest-tester, 2026-12-23) | PC PASS at a5228022c, steps 17 to 20; open: one broken after a load, I-0666; known: a lit fire's flames stay after it breaks; tasks/notes/pc-2026-12-23k-tester2/run.md |
| T-1671 | tasks/tasks.jsonl:1317, evidence 2 (forest-tester, 2026-12-24) | in game at 93f7075f4: the pages after a load, the numbers, WINDOWED, hand and both blurs, no lines over the menu PASS (pc-2026-12-24a-tester2) |
| T-1691 | tasks/tasks.jsonl:1319, evidence 5 (forest-tester, 2026-12-24) | in game at 93f7075f4: T-1691-in-game.md 1 to 5 PASS, 0.22 and 0.75 ms at the most where it was 1.81 and 2.28 (1ct) |
| T-1711 | tasks/tasks.jsonl:1321, evidence 2 (forest-tester, 2026-12-24) | in game: part 3 PASS at afd73c42e, 4 to 5 collections of 105 ms after a door before, 0 or 1 after; all 441 colours equal (1cn); a cell never visited and a new game's map ... |
| T-1713 | tasks/tasks.jsonl:1323, evidence 3 (forest-tester, 2026-12-24) | in game at 93f7075f4: step 2 PASS, a clean-up by hand 10 s after the door frees nothing; 3 PASS; 1: one frame in 6 of 11 entries, v0.24.500 1 of 4 (1cu). The other five: ... |
| T-1750 | tasks/tasks.jsonl:1324, evidence 6 (forest-tester, 2026-12-24) | in game at 4f14356a9: PASS, Steam stuck: exe started 15.5 s after the old game was gone, build id 20229486, no refused ask; Steam free: started by Steam after 1.8 s (1cq) |
| T-1770 | tasks/tasks.jsonl:1325, evidence 3 (forest-tester, 2026-12-24) | in game at 93f7075f4 and 35bcedacd: all five cases PASS (pc-2026-12-24a-tester2, pc-2026-12-23n-tester2) |
| T-1772 | tasks/tasks.jsonl:1327, evidence 2 (forest-tester, 2026-12-24) | in game at 93f7075f4: items 1, 2, 4, 5, 6, 7 of tasks/notes/T-1772.md PASS, item 3 PASS but for one frame an entry (pc-2026-12-24-tester-1cs, -1ct, -1cu, ... |
| T-1970 | tasks/tasks.jsonl:1331, evidence 3 (forest-tester, 2026-12-24) | in game: tasks/notes/T-1970.md, d164887a2: steps 1 and 3 PASS on DISPLAY; step 2 FAIL as I-1192, the first step after the mouse moved lights nothing (T-2191). Relayed by ... |
| T-1971 | tasks/tasks.jsonl:1332, evidence 3 (forest-tester, 2026-12-24) | in game: tasks/notes/T-1970.md step 6 PASS on d164887a2 at 1366x768, 1920x1080, 2560x1440 (pc-2026-12-24d-tester2) |
| T-2030 | tasks/tasks.jsonl:1334, evidence 2 (forest-tester, 2026-12-24) | in game: tasks/notes/T-2030.md steps 1 to 5 PASS on d164887a2 (pc-2026-12-24d-tester2); not looked at: own blueprints in the world, the hand over a swatch |
| T-2095 | tasks/tasks.jsonl:1341, evidence 4 (forest-tester, 2026-12-24) | In game, frozen f3e457d8e: items 1 to 10 done, let through with I-1172, I-1200 to I-1203 and I-1205 known (fixed in the next two versions); item 9 PASS, left by the ... |
| T-2099 | tasks/tasks.jsonl:1345, evidence 5 (forest-tester, 2026-12-24) | In game: gates 1 to 10 PASS, 11 fell away with T-2331. 1 at cce96caf0 (e2e 7/7, launch and runmode 2/2 with the run file alone; tasks/notes/pc-2026-12-24-tester-1dk), 2 ... |
| T-2151 | tasks/tasks.jsonl:1349, evidence 6 (forest-tester, 2026-12-24) | Step 6 PASS at f3e457d8e: a save made after a replay loads with fuel, food, effigies and bag meat going on from where they were. tasks/notes/pc-2026-12-24h-tester2/run.md |
| T-2154 | tasks/tasks.jsonl:1352, evidence 5 (forest-tester, 2026-12-24) | In game: tasks/notes/T-2154.md 1, 3, 4 PASS at f3e457d8e (tasks/notes/pc-2026-12-24h-tester2/run.md). 2, game alone: longest frame at WATCH 201, 203, 322, 186 ms against ... |
| T-2191 | tasks/tasks.jsonl:1354, evidence 3 (forest-tester, 2026-12-24) | in game: tasks/notes/T-1970.md steps 1 to 3 PASS on 947312b0a, real mouse, the first step after a move lights its row (pc-2026-12-24f-tester2) |
| T-2193 | tasks/tasks.jsonl:1356, evidence 2 (forest-tester, 2026-12-24) | in game: tasks/notes/T-2193.md on 947312b0a: 1 to 5 PASS, 34 pictures equal to v0.24.502 (coordinator's word, notes follow) |
| T-2230 | tasks/tasks.jsonl:1363, evidence 7 (forest-tester, 2026-12-24) | In game (tasks/notes/T-2230.md), v0.24.504's frozen build f3e457d8e: steps 1 to 13 PASS; 7's real ESC on the way in only (0.6 and 2.0 s), the way out by the camera's ... |
| T-2250 | tasks/tasks.jsonl:1364, evidence 3 (forest-tester, 2026-12-24) | in game: tasks/notes/T-2250.md on 947312b0a: 1 to 5 PASS (pc-2026-12-24e-tester2c); not covered: single frames, a count over a building, a key prompt |
| T-2251 | tasks/tasks.jsonl:1365, evidence 2 (forest-tester, 2026-12-24) | In game: tasks/notes/T-2251.md 1 to 4 PASS at f3e457d8e (hits by hitFromEnemy over the bridge, not a cannibal's). tasks/notes/pc-2026-12-24k-tester2/run.md |
| T-2252 | tasks/tasks.jsonl:1366, evidence 3 (forest-tester, 2026-12-24) | In game: tasks/notes/T-2252.md 1 to 4 and 6 PASS at f3e457d8e; 5 FAIL: the open bag is nearly clean where the run's was red (I-1205, from the recording; T-2253), let ... |
| T-2270 | tasks/tasks.jsonl:1368, evidence 3 (forest-tester, 2026-12-24) | In game (its PC steps) at f3e457d8e: log, start and places of the flames, 3 played, 4, 5, 6 PASS. FAIL, let through by the coordinator: the flames end a few seconds late ... |
| T-2271 | tasks/tasks.jsonl:1369, evidence 4 (forest-tester, 2026-12-24) | In game (its PC steps) at f3e457d8e: 1, places in 2, 3 played, 4, 5 PASS. FAIL, let through by the coordinator: 1b and the end of the flames (I-1200, 3 to 9 s late), 10% ... |
| T-2295 | tasks/tasks.jsonl:1376, evidence 3 (forest-tester, 2026-12-24) | In game (its part of tasks/notes/T-2153.md, and step 6) at cce96caf0: PASS, bent to 70 % within 0.6 s, no snap; in step 6 the rabbit trap was sprung before and shows ... |
| T-2311 | tasks/tasks.jsonl:1379, evidence 4 (forest-tester, 2026-12-24) | In game at e41b93561: 1, 2, 3, 5 PASS (out at 19.69 / 27.69 / 24.95 / 58.41 s against the run's 19.60 / 27.71 / 24.88 / 58.42); a paused jump to 1.0 s before the end ... |

## 2. Only in the testers' notes, not on the task: 144

| Task | Citation | What it says |
|---|---|---|
| T-0246 | tasks/notes/pc-2026-12-22zq-tester2/run.md:14 at 877f8d4f6 | PASS: real ModAPI with UltimateCheatmenu, title reached, the overlay loaded |
| T-0564 | tasks/notes/pc-2026-12-24-tester-1dk/run.md:8, tasks/notes/pc-2026-12-24-tester-1df/run.md:10 | (matched) the e2e suite passes 7/7 and 2/2 with the run file alone on builds without the removed code: launch, saved starts, timed spots, tabs and the new-game run all work |
| T-0565 | tasks/notes/pc-2026-12-24-tester-1dk/run.md:8, tasks/notes/pc-2026-12-24-tester-1df/run.md:10 | (matched) the e2e suite passes 7/7 and 2/2 with the run file alone on builds without the removed code: launch, saved starts, timed spots, tabs and the new-game run all work |
| T-0566 | tasks/notes/pc-2026-12-24-tester-1dk/run.md:8, tasks/notes/pc-2026-12-24-tester-1df/run.md:10 | (matched) the e2e suite passes 7/7 and 2/2 with the run file alone on builds without the removed code: launch, saved starts, timed spots, tabs and the new-game run all work |
| T-0567 | tasks/notes/pc-2026-12-24-tester-1dk/run.md:8, tasks/notes/pc-2026-12-24-tester-1df/run.md:10 | (matched) the e2e suite passes 7/7 and 2/2 with the run file alone on builds without the removed code: launch, saved starts, timed spots, tabs and the new-game run all work |
| T-0579 | tasks/notes/pr-checks-2026-12-12.md:56 | PASS in game |
| T-0580 | tasks/notes/pr-checks-2026-12-12.md:57 | PASS in game |
| T-0581 | tasks/notes/pr-checks-2026-12-12.md:56 | PASS in game |
| T-0582 | tasks/notes/pr-checks-2026-12-12.md:59 | PASS in game |
| T-0583 | tasks/notes/pr-checks-2026-12-12.md:60 | and :166, PASS in game |
| T-0585 | tasks/notes/pr-checks-2026-12-12.md:56 | PASS in game |
| T-0586 | tasks/notes/pr-checks-2026-12-12.md:56 | PASS in game |
| T-0588 | tasks/notes/pr-checks-run5.md:127-130 | (matched) the options menu's lists open on one click, pick, close on a click outside, Esc as it must; PASS in game after the fixes |
| T-0593 | tasks/notes/pr-checks-run5.md:129 | PASS in game |
| T-0594 | tasks/notes/pr-checks-2026-12-12.md:156 | and :161, PASS in game |
| T-0597 | tasks/notes/pr-checks-2026-12-12.md:53 | and :147, PASS in game |
| T-0600 | tasks/notes/pr-checks-2026-12-12.md:146 | and :163, PASS in game |
| T-0601 | tasks/notes/pr-checks-2026-12-12.md:145 | PASS in game |
| T-0602 | tasks/notes/pr-checks-watermark.md | (matched) the version beside BUILD ID on the title and in the HUD line, seen in game |
| T-0603 | tasks/notes/pr-checks-2026-12-12.md:52 | PASS in game |
| T-0638 | tasks/notes/pr-checks-run4.md:41 | PASS in game |
| T-0644 | docs/confirmed.md:626 | confirmed in game |
| T-0647 | tasks/notes/pr-checks-2026-12-12.md:125 | and :172, PASS in game |
| T-0660 | tasks/notes/pc-2026-12-24-tester-1dk/run.md:8, tasks/notes/pc-2026-12-24-tester-1df/run.md:10 | (matched) the e2e suite passes 7/7 and 2/2 with the run file alone on builds without the removed code: launch, saved starts, timed spots, tabs and the new-game run all work |
| T-0693 | tasks/notes/pr-checks-2026-12-12.md:155 | PASS in game |
| T-0695 | docs/confirmed.md:628 | confirmed in game |
| T-0696 | tasks/notes/pr-checks-2026-12-12.md:184 | PASS in game |
| T-0699 | tasks/notes/pr-checks-run5.md:127-130 | (matched) the options menu's lists open on one click, pick, close on a click outside, Esc as it must; PASS in game after the fixes |
| T-0709 | tasks/notes/pr-checks-run5.md:163 and tasks/notes/pr-checks-watermark.md | PASS in game |
| T-0726 | tasks/notes/pr-checks-run33.md:11 | PASS in game |
| T-0728 | tasks/notes/pr-checks-run33.md:12 | PASS in game |
| T-0731 | tasks/notes/pr-checks-run29.md:25 | PASS in game |
| T-0732 | tasks/notes/pc-2026-12-24-tester-1dk/run.md:8, tasks/notes/pc-2026-12-24-tester-1df/run.md:10 | (matched) the e2e suite passes 7/7 and 2/2 with the run file alone on builds without the removed code: launch, saved starts, timed spots, tabs and the new-game run all work |
| T-0733 | tasks/notes/pc-2026-12-24-tester-1dk/run.md:8, tasks/notes/pc-2026-12-24-tester-1df/run.md:10 | (matched) the e2e suite passes 7/7 and 2/2 with the run file alone on builds without the removed code: launch, saved starts, timed spots, tabs and the new-game run all work |
| T-0735 | tasks/notes/pr-checks-run21.md:6 and :13 | PASS in game |
| T-0736 | tasks/notes/pr-checks-run33.md:10, tasks/notes/pr-checks-run29.md:4 | PASS in game |
| T-0738 | tasks/notes/pr-checks-run33.md:3, tasks/notes/pr-checks-run29.md:21 | PASS in game |
| T-0740 | tasks/notes/pr-checks-run25.md:22, tasks/notes/pr-checks-run28.md:30 | PASS in game |
| T-0762 | docs/confirmed.md:636 | confirmed in game |
| T-0763 | docs/confirmed.md:636 | confirmed in game |
| T-0774 | tasks/notes/pr-checks-pr73.md:32 (step 15) and tasks/notes/pr-checks-run51.md item 3 | (matched) PASS: the list opens in place, typing narrows it, Esc closes only the list |
| T-0775 | tasks/notes/pr-checks-pr73.md:60 (step 3) | (matched) PASS: KEYS wheeled to its end, bands stick one at a time, no half row; also pr-checks-run51.md item 3 |
| T-0776 | tasks/notes/pr-checks-run51.md item 1 | (matched) PASS: PAINT, zone editor and timer keys rebound, their key rows follow |
| T-0781 | tasks/notes/PR88-check-part1.md, items 3 to 6 | (matched) PASS: GAME and PAINT as declared, caps added by typing, the rows write |
| T-0783 | tasks/notes/pr-checks-run51.md item 2 | (matched) PASS: zone editor and freecam without blocks, title top left, one key row |
| T-0784 | tasks/notes/pr-checks-run51.md, run 51b item 6 | (matched) PASS: PAINT FULL and LOGS FULL open Settings on their page with the row lit |
| T-0801 | tasks/notes/pr-checks-pr61.md:165 | PASS in game |
| T-0803 | tasks/notes/pr-checks-pr61.md:166 | PASS in game |
| T-0805 | tasks/notes/pr-checks-pr61.md:7 | PASS in game |
| T-0806 | tasks/notes/pr-checks-pr61.md:10 | and :41, PASS in game |
| T-0807 | tasks/notes/pr-checks-pr61.md:9 | and :40, PASS in game |
| T-0808 | tasks/notes/pr-checks-pr61.md:11 | PASS in game |
| T-0809 | tasks/notes/pr-checks-pr61.md:12 | PASS in game (the exit fault was T-0817) |
| T-0810 | docs/confirmed.md:636 | confirmed in game |
| T-0811 | tasks/notes/pr-checks-pr61.md:14 | PASS in game |
| T-0812 | tasks/notes/pr-checks-pr61.md:39 | PASS in game |
| T-0815 | tasks/notes/pr-checks-pr73.md:62 (step 23) | (matched) PASS: a notice's edge is the mock's yellow or red to the value |
| T-0818 | docs/confirmed.md:636 | confirmed in game |
| T-0819 | tasks/notes/pr-checks-pr61.md:132 | PASS in game |
| T-0821 | tasks/notes/pr-checks-pr61.md:114 | PASS in game |
| T-0822 | tasks/notes/pr-checks-pr61.md:128 | PASS in game |
| T-0823 | tasks/notes/pr-checks-pr61.md:130 | PASS in game |
| T-0824 | tasks/notes/pr-checks-pr61.md:131 | PASS in game |
| T-0825 | tasks/notes/pr-checks-pr61.md:127 | PASS in game |
| T-0826 | tasks/notes/pr-checks-pr61.md:110-114 | PASS in game |
| T-0828 | tasks/notes/pr-checks-pr61.md:121 | PASS in game |
| T-0829 | tasks/notes/pr-checks-pr61.md:128 | PASS in game |
| T-0830 | tasks/notes/pr-checks-pr61.md:134 | PASS in game |
| T-0835 | tasks/notes/pr-checks-pr61.md:167-168 | PASS in game |
| T-0836 | tasks/notes/pr-checks-pr61.md:169 | PASS in game |
| T-0840 | tasks/notes/pr-checks-pr61.md:197 | PASS in game |
| T-0841 | tasks/notes/pr-checks-pr61.md:201 | PASS in game |
| T-0845 | tasks/notes/pr-checks-pr61.md:199 | PASS in game |
| T-0846 | tasks/notes/pr-checks-pr61.md:200 | PASS in game |
| T-0847 | tasks/notes/pr-checks-pr61.md:216 | and :243, PASS (only the small names on is a cosmetic fault) |
| T-0848 | tasks/notes/pr-checks-pr61.md:223 | and :250, PASS in game |
| T-0849 | tasks/notes/pr-checks-pr61.md:253 | PASS in game |
| T-0861 | tasks/notes/pr-checks-pr69.md, rows 1a to 1d | (matched) PASS: five columns widen the panel, back to 640, a long name ends in "..." |
| T-0862 | tasks/notes/pr-checks-pr69.md, rows 2a to 2e | (matched) PASS in game |
| T-0863 | tasks/notes/pr-checks-pr69.md, rows 3a to 3e | (matched) PASS in game |
| T-0864 | tasks/notes/pr-checks-pr68.md | PASS in game |
| T-0865 | tasks/notes/pr-checks-pr69.md, rows 4a to 4d | (matched) PASS in game |
| T-0866 | tasks/notes/pr-checks-pr69.md, rows 5a, 5b, 5d | (matched) PASS: reasons in sentence case, F7 STARTS A NEW RUN after an abort, the line follows a rebind |
| T-0867 | tasks/notes/pr-checks-pr69.md, rows 6a to 6c | (matched) PASS in game |
| T-0875 | tasks/notes/pr-checks-pr71.md:8 | PASS in game |
| T-0879 | tasks/notes/pr-checks-pr73.md:34 (step 17) | (matched) PASS: no doubled values |
| T-0892 | tasks/notes/pr-checks-pr73.md:37 (step 20) | (matched) PASS: pitch 19.0 as the mock |
| T-0901 | tasks/notes/pr-checks-pr73.md:21 (step 14) | (matched) PASS in game |
| T-0904 | tasks/notes/pr-checks-pr73.md:33 (step 16) | (matched) PASS in game |
| T-0906 | tasks/notes/pr-checks-pr73.md:41 (step 24) | (matched) PASS in game |
| T-0907 | tasks/notes/pr-checks-pr73.md:41 (step 24) | (matched) PASS in game |
| T-0911 | tasks/notes/pr-checks-pr73.md:36 (step 19) | (matched) PASS in game (that tab keys do nothing was not driven) |
| T-0918 | tasks/notes/pr-checks-pr73.md:14 (step 6) | (matched) PASS in game |
| T-0924 | tasks/notes/pr-checks-pr73.md:20 (step 12) | (matched) PASS: UPDATE stays at the same place |
| T-0925 | tasks/notes/pr-checks-pr73.md (step 10) | (matched) PASS: the hover text |
| T-0927 | tasks/notes/pr-checks-pr73.md, re-check item 2 | PASS in game (the name printed over it became T-0942) |
| T-0942 | T-0945 (its smoke evidence of v0.24.480) | (matched) PASS on the released v0.24.480: a long name is cut with ... in the title, the row and TIMES |
| T-0947 | tasks/notes/T-0947-check.md | PASS: Mouse X injected through the cover, the yaw at control unchanged |
| T-0953 | tasks/notes/PR91-check.md, parts 1 to 3 | (matched) the timed attempt's perf lines match the Frame lines, hitch rows are there, the overlay's tick 0.01 ms in both builds; the site's admin page showed the summary |
| T-0954 | tasks/notes/PR88-check-part2.md item 17; tasks/notes/PR95-check.md:1; tasks/notes/pc-2026-12-22-tester-1i/run.md:11 | (matched) PASS: GENERAL in both files, wide and narrow; first-start box whole at four sizes |
| T-0955 | tasks/notes/PR88-check-part1.md, items 1 to 6 | (matched) PASS: DEATHS, GAME, PAINT beside v0.24.481, no row moved, each control writes |
| T-0956 | tasks/notes/PR88-check-part1.md, items 7 to 9 | (matched) PASS: RUN LINES and REPLAY beside v0.24.481, the rows write |
| T-0957 | tasks/notes/PR88-check-part2.md, items 10 to 13 | (matched) PASS: Edit HUD and Practice EDIT the same as v0.24.481 |
| T-0958 | tasks/notes/PR88-check-round3.md item 1, tasks/notes/PR88-check-round4.md item 1 | (matched) PASS: `setting` lists and sets, the search menu offers the rows and opens them lit |
| T-0960 | tasks/notes/PR88-check-part2.md item 17; tasks/notes/PR95-check.md:1; tasks/notes/pc-2026-12-22-tester-1i/run.md:11 | (matched) PASS: GENERAL in both files, wide and narrow; first-start box whole at four sizes |
| T-0962 | tasks/notes/PR92-check-final.md | (matched) PASS: the Edit HUD ESC cap is whole at both sizes, corners clean, the rest pixel for pixel as before |
| T-0964 | tasks/notes/PR88-check-round4.md item 2 | (matched) PASS: columns split at page open, nothing jumps |
| T-0969 | tasks/notes/PR92-check-final.md | (matched) PASS: the Edit HUD ESC cap is whole at both sizes, corners clean, the rest pixel for pixel as before |
| T-0981 | tasks/notes/pc-2026-12-20e/findings.md:33 and :125 | PASS: no WATCH row on Views, ONLINE's WATCH starts a replay |
| T-0993 | tasks/notes/pc-2026-12-20e/findings.md:28 | PASS in game |
| T-0994 | tasks/notes/pc-2026-12-20e/findings.md:28 | PASS in game |
| T-0995 | tasks/notes/pc-2026-12-20e/findings.md:29 | PASS in game |
| T-0997 | tasks/notes/pc-2026-12-20e/findings.md:87 | PASS in game |
| T-0999 | tasks/notes/pc-2026-12-20e/findings.md:30 | PASS in game |
| T-1001 | tasks/notes/pc-2026-12-20e/findings.md:31 | PASS in game |
| T-1002 | tasks/notes/pc-2026-12-20e/findings.md:32 | PASS in game |
| T-1006 | tasks/notes/pc-2026-12-22-tester-1i/run.md:12 | (matched) PASS: the action list scrolls, the tint follows |
| T-1009 | tasks/notes/pc-2026-12-22-tester-1i/run.md:15 | (matched) PASS: PAINT says No dots |
| T-1011 | tasks/notes/pc-2026-12-20e/findings.md:89 | PASS in game |
| T-1023 | tasks/notes/pc-2026-12-22-tester-1i/run.md:9 | PASS: Panel, Compact and Clock in a run, no box behind a delta |
| T-1026 | tasks/notes/pc-2026-12-20e/findings.md:24 | PASS in game |
| T-1027 | tasks/notes/pc-2026-12-20e/findings.md:36 | PASS in game |
| T-1044 | tasks/notes/pc-2026-12-22-tester-1i/run.md:19 | PASS: every tab opened, no exception |
| T-1049 | tasks/notes/pc-2026-12-22-tester-1i/run.md:10-11 | PASS in game |
| T-1050 | tasks/notes/pc-2026-12-22-tester-1i/run.md:12-14 | (matched) PASS: the tint, no ENTER cap in an open attempt; ENTER on the tinted row failed here and passed as T-1105 (pc-2026-12-22-tester-1m/run.md:17) |
| T-1052 | tasks/notes/pc-2026-12-22-tester-1i/run.md:15 | (matched) PASS in game |
| T-1053 | tasks/notes/pc-2026-12-22-tester-1i/run.md:17-18 | PASS: NEW LOOK ten seconds at the title, the title line whole |
| T-1184 | tasks/notes/pc-2026-12-22zv-tester2/run.md:10 | (matched) PASS at 22153e96: PR 142 step 24, the skin; the rest passed at df88c7e2 (tester3k). A cold skin was not covered |
| T-1188 | tasks/notes/pc-2026-12-22-tester3k/run.md:8 at 01ea85faf | (matched) PASS: PR 142 step 16 |
| T-1189 | tasks/notes/pc-2026-12-22-tester3k/run.md:13 at 01ea85faf | (matched) PASS: PR 142 step 22 |
| T-1194 | tasks/notes/pc-2026-12-23-tester3q/run.md:6 | (matched) PASS: the bag with its hover card beside the run at the live stops |
| T-1221 | pc-2026-12-22zs-tester2 at 36cb53d4b and tasks/notes/pc-2026-12-23b-tester2/run.md:7 | (matched) PASS: night and clothing in a replay |
| T-1232 | tasks/notes/pc-2026-12-22zp-tester2/run.md at c172cd0a5; tasks/notes/pc-2026-12-23-tester3q/run.md:6 | (matched) PASS: PR 145 steps 8 to 12, a run of over two minutes with 12 actors, packed at once, watched whole |
| T-1234 | tasks/notes/pc-2026-12-22zp-tester2/run.md at c172cd0a5; tasks/notes/pc-2026-12-23-tester3q/run.md:6 | (matched) PASS: PR 145 steps 8 to 12, a run of over two minutes with 12 actors, packed at once, watched whole |
| T-1238 | tasks/notes/pc-2026-12-24-tester-1cu/run.md:33-40 | (matched) one Run memory line a run, tracker on and off |
| T-1274 | tasks/notes/pc-2026-12-22zm-tester2/run.md, PR 147 | (matched) PASS at 73ba00fe: no checkpoints no table, deltas as asked; the rules at 25 scales, none missing |
| T-1290 | tasks/notes/pc-2026-12-22zm-tester2/run.md, PR 147 | (matched) PASS at 73ba00fe: no checkpoints no table, deltas as asked; the rules at 25 scales, none missing |
| T-1292 | tasks/notes/pc-2026-12-22zp-tester2/run.md at c172cd0a5; tasks/notes/pc-2026-12-23-tester3q/run.md:6 | (matched) PASS: PR 145 steps 8 to 12, a run of over two minutes with 12 actors, packed at once, watched whole |
| T-1356 | tasks/notes/pc-2026-12-23-tester-1bs/run.md:13-14 | (matched) PASS: ITEM and EVENT only, the old KEY checkpoint still splits |
| T-1359 | tasks/notes/pc-2026-12-23-tester-1bs/run.md:15 | (matched) PASS at 1024x768 |
| T-1421 | tasks/notes/pc-2026-12-23-tester-1bs/run.md:16 | (matched) PASS: the view faces the start zone |
| T-1481 | tasks/notes/pc-2026-12-23-tester-1bi/run.md | (matched) v0.24.492, the release that holds the seam: e2e smoke 2/2, its files start, run and replay |
| T-1521 | tasks/notes/pc-2026-12-23-tester-1bx/run.md:5 (e2e 7 of 7 on a build holding it) | (matched) PASS, and WATCH with logs carried twice in a row passed as T-1550 |
| T-1594 | tasks/notes/pc-2026-12-23-tester-1cc/run.md:9-14 | (matched) v0.24.495, which holds the seam: e2e smoke 2/2, runmode 1/1, spot, WATCH, death and restart PASS |

## 3. Seen by the author or a runner, but written on the task by its maker: 3

| Task | Citation | What it says |
|---|---|---|
| T-0021 | tasks/tasks.jsonl:21, evidence 2 | the author in game 2026-10-11 on the ui-redesign build (this task's evidence): square boxes, outline off, solid yellow on, "All good" |
| T-0022 | tasks/tasks.jsonl:22, evidence 1 | the author in game 2026-10-11 on the ui-redesign build (this task's evidence): a value at 4.5x to 6x crisp, no flicker, no shadow, "All good" |
| T-0490 | tasks/tasks.jsonl:490, evidence 2 | a live session over the site, code A7SNBM, v0.24.406: the overlay's own objects refused, the banner on the runner's screen (this task's evidence, live-side-session) |

## 4. Site tasks seen on the live site: 12

| Task | Citation |
|---|---|
| T-0194 | maks, 2026-10-08: the live site serves the spot's start state (evidence 2) |
| T-0488 | the live session A7SNBM went over the live site (T-0490, last evidence) |
| T-0639 | live look 2026-12-18, 36 speedrun.com rows on the board |
| T-1059 | live site 2026-12-22, four ids joined into one |
| T-1182 | tasks/notes/pc-2026-12-22-tester-1bd/run.md:10, live Follow at a cave spot |
| T-1283 | tasks/notes/pc-2026-12-23-tester-1bt/run.md:11, live pages load in the new frame |
| T-1289 | tasks/notes/pc-2026-12-23-tester-1cm/run.md:10, a live spot page plays |
| T-1300 | tasks/notes/pc-2026-12-23-tester-1bt/run.md:11, a live category's times |
| T-1311 | tasks/notes/pc-2026-12-23-tester-1bt/run.md:11, the live practice list |
| T-1430 | tasks/notes/pc-2026-12-23-tester-1bz/run.md:18, on a local site; the live account.js is the same file |
| T-1524 | tasks/notes/pc-2026-12-23-tester-1bt/run.md:11, an unknown live address says NOT FOUND |
| T-1573 | tasks/notes/pc-2026-12-23-tester-1bz/run.md:17, no newgame- spot on the live lists; BEST RUNS there not seen |

## 5. Harness, docs and research tasks whose steps all have evidence: 16

T-0546, T-0706, T-0707, T-0714, T-0715, T-0716, T-0720, T-0721, T-0764, T-0766, T-0771, T-0874, T-1021, T-1054, T-1060, T-1276: the task's own evidence.
T-0721 also: tasks/notes/pc-2026-12-22-tester-1i/run.md:8.
T-0874 also: tasks/notes/pc-2026-12-22-tester-1i/run.md:8, timed 5 more times, 5/5.

## 6. Smoke tasks with a recorded result: 26

| Task | Citation |
|---|---|
| T-0857 | on the task, tasks/tasks.jsonl:822 |
| T-0860 | on the task, tasks/tasks.jsonl:825; tasks/notes/e2e-smoke-475-report.md |
| T-0873 | on the task, tasks/tasks.jsonl:838 |
| T-0939 | on the task, tasks/tasks.jsonl:904 |
| T-0941 | on the task, tasks/tasks.jsonl:906 |
| T-0945 | on the task, tasks/tasks.jsonl:910 |
| T-1032 | on the task, tasks/tasks.jsonl:996 |
| T-1041 | on the task, tasks/tasks.jsonl:1005 |
| T-1043 | on the task, tasks/tasks.jsonl:1007; e2e only; the release files were not started |
| T-1062 | on the task, tasks/tasks.jsonl:1023 |
| T-1104 | tasks/notes/pc-2026-12-22-tester-1h/run.md:8-16 |
| T-1153 | tasks/notes/pc-2026-12-22-tester-1k/run.md:18, tasks/notes/pc-2026-12-22-tester-1q/run.md:50 |
| T-1217 | tasks/notes/pc-2026-12-22-tester-1r/run.md:26, tasks/notes/pc-2026-12-22-tester-1s/run.md:5-16 |
| T-1297 | tasks/notes/pc-2026-12-22-tester-1bc/run.md:13-16 |
| T-1425 | on the task, tasks/tasks.jsonl:1237 |
| T-1572 | on the task, tasks/tasks.jsonl:1262; tasks/notes/pc-2026-12-23-tester-1bt/run.md:9-11 |
| T-1592 | on the task, tasks/tasks.jsonl:1276 |
| T-1599 | on the task, tasks/tasks.jsonl:1283; tasks/notes/pc-2026-12-23-tester-1cc/run.md:9-13 |
| T-1604 | on the task, tasks/tasks.jsonl:1288 |
| T-1611 | on the task, tasks/tasks.jsonl:1295 |
| T-1621 | on the task, tasks/tasks.jsonl:1305 |
| T-2091 | on the task, tasks/tasks.jsonl:1337 |
| T-2093 | on the task, tasks/tasks.jsonl:1339 |
| T-2097 | on the task, tasks/tasks.jsonl:1343 |
| T-2098 | on the task, tasks/tasks.jsonl:1344 |
| T-2100 | on the task, tasks/tasks.jsonl:1346 |

## 7. Smoke tasks without a full result: 8

- T-0834: v0.24.473
- T-0876: v0.24.477
- T-0948: v0.24.481
- T-0968: v0.24.482
- T-1022: v0.24.483
- T-1627: v0.24.499: release files passed, the e2e smoke was not run
- T-1892: v0.24.500: release files passed, the e2e smoke was not run
- T-2102: v0.24.506: a pass was relayed, its notes are not on main or in this table

## 8. Other built tasks, a step still open: 35

Live site, admin page or Discord look owed, an evaluation of the paused bot, or research with steps not run:
T-0037, T-0084, T-0096, T-0155, T-0158, T-0163, T-0223, T-0232, T-0250, T-0285, T-0286, T-0287, T-0288, T-0294, T-0311, T-0456, T-0476, T-0478, T-0479, T-0645, T-0795, T-0796, T-1020, T-1065, T-1235, T-1239, T-1280, T-1303, T-1304, T-1353, T-1391, T-1480, T-1482, T-1483, T-1597.
