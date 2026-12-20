# PC tester run pgyn3s, 2026-12-20 (from ~13:55 UTC)

# v0.24.486 tag
- Build check passed on main's merge commit 800cd099 (PR 102); CHANGELOG has the v0.24.486 section; csproj and PluginVersion 0.24.486.
- Tag v0.24.486 pushed on 800cd099 (author's standing go for release tags).

# T-0639 confirmed
- Live look recorded as deploy-watch evidence (deploy 13:16:16 UTC, e2e-new-game board 44 runners with SRC tags, rows link to speedrun.com, no console errors; notes pc-2026-12-20f/src-send.md) and the task set to confirmed in tasks/tasks.jsonl on this branch.

# T-1043 (b) post-release smoke, Dev build of the tag
- deploy.ps1 (Dev) from a worktree at v0.24.486, then `e2e.py --smoke --release v0.24.486 --by pc-tester-pgyn3s`: PASS 2/2 (launch: v0.24.486, Slot 1 in 15 s, no exception; restart: F7 in place, 0.00 m). Report tests/e2e/reports/20261220-135852.smoke.md (local). Hygiene: slot unchanged, uploads off and put back.

## PR 101 head 68532a1e: T-1038 Check A, T-1039 Check B (forest-tester, v0.24.485 Dev, 2026-12-20)
- A PASS: FOV number click + 9 0 (90 shown, Fov 95), F2 opened the window, Esc closed it and left Options open (row 95), a second Esc went to the pause menu. Shots pgy-typing, pgy-f2open, pgy-f2esc, pgy-esc2. Unsettled: whether the edit ended at F2 or at the Esc.
- B NOT PROVEN: real clicks / hover on the FOV bar never reached the game slider (hoveredObject HUD_Ngui), arrows moved nothing (even with selectedObject = slider, scheme Controller). Bar follows a bridge-set UISlider.value (0.5 -> Fov 77.5, bar 78, pgy-valhalf). Gamepad: author. Needs a baseline: does the game slider take the mouse without T-0996's hiding (HideSlider leaves the collider)?
- Slot 1 identical to backup afterwards, uploads module was already off.

# T-1039 baseline on v0.24.484 (before T-0996)
- Dev build of v0.24.484, title > Options > DISPLAY. Real hover over CONTRAST's bar: UICamera.hoveredObject 'Slider' (on 68532a1e it is HUD_Ngui). Real click selects it (selectedObject 'Slider', scheme Mouse).
- Real right arrow x3, left arrow x2 (sendinput E04D / E04B, now extended): UISlider.value stays 0.5192. So the arrow keys never moved the game's sliders with the mouse scheme; T-0996 removes nothing there.
- Open: the hover difference (game slider no longer under the mouse with T-0996) and the gamepad (not drivable here, the author's).
