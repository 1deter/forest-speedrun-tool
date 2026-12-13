# Results (forest-tester, 2026-12-13, run 20): T-0735 retest + pause-menu text report

Set-up: backup-run20 in %LOCALAPPDATA%\ForestOverlay (BepInEx/config, saves, sks.reg). [Site] Url = http://127.0.0.1:1; nothing to forest.deter.cloud.
Dev build of origin/claude/project-thread-uvmgpz 809924eb ("tasks: T-0735 accepted", plugin 0.24.464) from a temp worktree. Steam restarted before each launch.

## Job A: T-0735 FAIL (header and list cubes too dark, not as the contract expects)
Pause > Options > Gameplay > Ghost Tint (shots run20-gameplay = closed, run20-list / run20-list2 = open). Pixels from the full PNGs:
- Closed row Tint 1: (183,183,183) (expected ~180: OK). Closed Tint 2: dark grey.
- Open header Tint 1: (118,118,118), Tint 2 (51,51,51). Expected ~180 => FAIL (0.64 of the closed row; it dims when opened).
- List cubes: blue (0,26,114), purple (45,0,114), green (11,114,0) on list bg (19,19,19). Expected (0,89,178) / (117,0,178) / (58,178,0) => FAIL.
  Every open-state value is ~0.64 of the expected one (114/178, 118/183), so something multiplies the open dropdown's cubes by ~0.64 (GUI colour / alpha in the open
  state?) or the tint fed in is already dimmed. Likely place: src/Core/CubeIcon.cs Draw/Get (GUI.color or the tint passed), not CubeImage.Shade (0.89 is right).
- Readability: the blue (0,26,114) on (19,19,19) is dim; it reads only as a dark navy square, poor, the purple (45,0,114) likewise. Green is fine. So no, the blue
  does not read well against the dark list. The header Tint 1 now is a mid grey, no longer white, but darker than the closed row.
## e2e (full, same build): 6/7. runmode FAIL "no Run mode: attempt started" (as on main in runs 13-19: practice pack loaded, categories fetch dead port). Others pass. Report: tasks/notes/run20-e2e-report.md.
## T-0735 evidence text (not added; for the relay): "in game run 20 (Dev 809924eb): FAIL - closed Tint 1 183, open header Tint 1 118 (expected ~180), list blue (0,26,114) purple (45,0,114) green (11,114,0) (expected (0,89,178) (117,0,178) (58,178,0)); all open-state cubes ~0.64 of expected; blue dim against the list bg 19; shots run20-gameplay / run20-list / run20-list2; e2e 6/7 (runmode as on main)"

## Job B: pause menu text
- Overlay fullscreen open from the world, Esc: overlay closes, back to the world (run20-b-esc1). Pause open then open_tab Map: overlay opaque, no pause text through it
  (run20-b-pause-then-overlay); Esc closes it to the pause menu.
- REPRODUCED a different thing: once the Options page had been left with Esc, the game's Options > Gameplay page stays drawn under the pause menu; THE FOREST / CONTINUE / OPTIONS /
  OVERLAY / EXIT TO MAIN MENU draw over the GAMEPLAY rows, persisting through Continue + Esc (run20-b-esc2, run20-b-clean-pause, run20-b-clean-pause2). It is the game's menu text, not the
  overlay's fullscreen menu; whether the plugin's Options-page patch causes it was not isolated (no run without the plugin). Filed as inbox I-0080.
- Quit to title (clicking EXIT TO MAIN MENU): clean (run20-b-exit-click). Overlay open on title: clean (run20-b-title-overlay). Quit with the menu open (Application.Quit): the game exits
  before any shot, so not catchable over the bridge: NOT CHECKED.

## Put back
Game closed; config restored (diff -rq empty); saves identical; sks.reg imported; both temp worktrees removed; Dev build of origin/main 48dfe203 (both files) deployed; lock released.
Uncommitted: this note, shots, e2e report, tasks/inbox.jsonl (I-0080).
