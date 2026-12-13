# Results (forest-tester, 2026-12-13, run 21): T-0735 retest (gamma fix) + I-0080 isolation

Set-up: backup-run21 in %LOCALAPPDATA%\ForestOverlay (whole BepInEx/config incl. categories.txt, saves, sks.reg, both DLLs). [Site] Url = http://127.0.0.1:1; nothing to forest.deter.cloud; token untouched.
Dev build of origin/claude/project-thread-uvmgpz 71537f14 ("gotcha 132: a colour texture for IMGUI is created linear", plugin 0.24.464), temp worktree, both files. Steam restarted before each launch.

## Job 1: T-0735 PASS
Pause > Options > Gameplay > Ghost Tint, real clicks (sendinput). Pixels from full PNGs: shots run21-gameplay (closed), run21-list (open).
- Closed row Tint 1 (185,185,185), Tint 2 (58,58,58).
- Open header Tint 1 (181,181,181) = matches the closed row (~180). Open header Tint 2 (77,77,77) (closed 58; I sampled a rotated cube so the spot may differ a little; not part of the contract).
- List cubes: blue (0,89,178), purple (117,0,178), green (58,178,0) = exactly the expected values. List background (7,7,7).
- Readability: blue (0,89,178) on (7,7,7) reads clearly as blue now (run 20: 0,26,114, too dark).
- e2e (full, from the temp worktree: the checkout's csproj is 0.24.466 so its own e2e wants that DLL): 6/7. runmode FAIL "no Run mode: attempt \d+ started within 120 s" - as on main in runs 13-20 (practice pack loaded, categories dead port). Report tasks/notes/run21-e2e-report.md. (Two earlier e2e starts failed only on the Steam launch quirk / the version check from the wrong checkout.)
- T-0735 evidence text (NOT added to a task file): "in game run 21 (Dev 71537f14): PASS - closed Tint 1 (185,185,185), open header Tint 1 (181,181,181), list blue (0,89,178) purple (117,0,178) green (58,178,0) = expected, list bg (7,7,7), blue reads; shots run21-gameplay / run21-list; e2e 6/7 (runmode as on main)"

## Job 2: I-0080 NOT REPRODUCED in any case I could set up; isolation inconclusive
Run 20's trigger is not recorded exactly. Tried (all with real OS keys / clicks; pause = Esc, OPTIONS, GAMEPLAY):
- c) plugin on, OptionMenus on, Esc from the Gameplay page: straight to the world, clean (run21-c-after-esc).
- c) same with the Ghost Tint list open: first Esc closes only the list (page stays, run21-c-esc-list1), second Esc closes everything to the world (run21-c-esc-list2): clean.
- c) bridge `press Esc 3` from the Gameplay page: world, clean (run21-c-press1). Pause > open_tab Map > Esc > OPTIONS > GAMEPLAY > Esc: clean (run21-c-overlay-then-esc). Rapid double Esc with the list open: clean (run21-c-rapid).
- a) OptionMenus uninstalled in session (`BepInEx_Manager OverlayPlugin._host._modules[optionmenus].Shutdown` = OptionMenus.Uninstall, UnpatchSelf; vanilla < > arrows came back). Done while the Tint list was open, then two Esc: the Gameplay page STAYED drawn (no pause text over it, "0.00" overlay only) (run21-a-esc1); a third Esc: world (run21-a-esc2). That odd intermediate state (Options page left drawn after an Esc) is the nearest thing to I-0080 seen today, but it began from a list open when the patches were pulled, so it is contaminated, not proof. Fresh cycle with OptionMenus off: Esc from Gameplay -> world, clean (run21-a-after-esc).
- b) no plugin at all: NOT CHECKED. With no repro on the plugin-on build a vanilla run cannot discriminate, and with no bridge the save would have to be loaded by title clicks (budget).
Verdict: cannot attribute. Run 20's stuck page needs its exact steps (the same session had the overlay fullscreen opened and Esc'd, a Map tab opened over the pause menu, a Continue + Esc, and Esc taken by bridge `press`). If it is to be chased: reproduce in one session with the overlay window opened over the pause menu while the Options page is up, then compare with OptionMenus uninstalled. Code pointers if it recurs: Game/PauseMenuEntry.cs line ~140 (Esc / Back swallowed while an option list is open: `OptionMenus.EscTaken()` sets __result false) and Game/OptionMenus.cs (Uninstall).

## Put back
Shots in tasks/notes/shots/run21-*; game closed; config restored (diff -rq empty), saves identical (diff empty), sks.reg imported, categories.txt inside config; both temp worktrees removed; Dev build of origin/main 48dfe203 (both files) deployed; lock released.
Uncommitted: this note, shots, e2e report.
