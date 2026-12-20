# PR 95 real speedrun.com send (T-1010 srcbox), 2026-12-20 ~12:55-13:00 UTC

The author asked for one real test send (they delete the run themselves).
- Dev build of PR 95 at 93dc507f, run file alone (deploy.ps1 -NoPractice). Key already saved (SAVED + x); Finished runs ticked by a real click (yry-general, yry-tick).
- `srcbox 02q88072/5q84dgkl 600 Normal`: box over the title, BRIDGE TEST / NORMAL / 10:00.000 / 2026-12-20 (yry-box).
- Paste: clipboard set to https://example.com/forest-overlay-bridge-test, the box's PasteLink called over the bridge (sendinput sends no Ctrl combos); log "SrcSend: CTRL V - the video link ..." (yry-pasted2).
- ENTER as a real key (sendinput 1C), once: "SrcSend: sent - speedrun.com run y616rqjm, awaiting verification."; box "Sent to speedrun.com  AWAITING VERIFICATION", ENTER OPEN ON SPEEDRUN.COM (yry-result2).
- speedrun.com API GET runs/y616rqjm: status new, PT10M, category 02q88072, video the placeholder, player user 8v6dqw2x. https://www.speedrun.com/the_forest/runs/y616rqjm . PASS.
- Clean-up: Finished runs unticked, key removed with the x (GET KEY / PASTE shown, yry-key-removed); cfg SpeedrunKey empty, SpeedrunSend false; the bridge- line removed from speedrun-sent.txt (header only); v0.24.484 Release pair deployed from the tag; game closed; lock released.
- The run stays on speedrun.com for the author to delete; the key should be regenerated.

# v0.24.485 release, smoke, upkeep (~13:22-13:30 UTC)
- Tag v0.24.485 pushed on 1ec5bb69 (PR 99; build + site checks pass; CHANGELOG section present) after the author's "go" in the thread. ForestOverlay.dll asset attached.
- T-1041 (b) Dev smoke: `e2e.py --smoke --release v0.24.485` PASS 2/2 (tests/e2e/reports/20261220-132311.smoke.md in the pr95r worktree); hygiene clean. Its task-file notes (T-0996, T-1010, T-1030) are in smoke-485-task-notes.patch / smoke-485-T-1010.md here, for the merge thread to apply on main.
- T-1041 (a) Release: deploy.ps1 -Release from the tag, launched via Steam: `ForestOverlay v0.24.485 loading`, `Modules: 29 registered`, `Profile: Practice, 29 modules built, 0 skipped, 125 patched methods`, no Error / Exception at the title. PASS.
- T-0639 live look: watch-deploy site deployed (restarted 13:16:16, badge passing); /api/categories.txt e2e-new-game src 02q88072/5q84dgkl; /category/e2e-new-game 44 runners, SRC tags, rows link to speedrun.com, no console errors.
- Deleted (author's go) the 6 remote branches merged into main with no worktree: project-thread-7v9fvn, dcydgl, dqvu3z, t330qh, vvubue, src-api-tasks-1797771750. Left 8 merged ones a worktree uses (game-tester-pr68, pr69, smoke-475, pr95-check, project-thread-elu3g9, j2uk42, n966il, yry6iq).

# PR 101 (c57d3315, T-1042) two cubes per tint choice: PASS
Dev pair of c57d3315, 2560x1664 borderless, opacity 0. Pixels are 8x8 medians at each cube's centre.
- Title (yry-t1042-title-open, -title-blue): closed row grey (74,74,74) / (16,16,16); list shows the other 3 with two cubes each: blue (0,32,73)/(0,4,16), purple (45,0,73)/(6,0,16), green (17,73,0)/(2,16,0). Blue picked -> row (0,32,73)/(0,4,16): both cubes equal to the choice's.
- Day, pause menu, TimeOfDay 290.85 (yry-t1042-day-open, -day-grey): row blue (0,90,183)/(0,22,54); list grey (185,185,185)/(55,55,55), purple (120,0,182)/(32,0,54), green (56,182,0)/(10,54,0). Grey picked -> row (185,185,185)/(55,55,55): equal.
- Night, TimeOfDay 110 (yry-t1042-night-open, -night-blue): row grey (134,134,134)/(37,37,37); list blue (0,63,132)/(0,13,37), purple (85,0,132)/(21,0,37), green (38,132,0)/(6,37,0). Blue picked -> row (0,63,132)/(0,13,36): equal (1 off in the second cube's B).
- Log: no "tint pictures could not be made", no Preview: line, no Exception. One Unity "Setting mipmap mode of already created render texture" during the slot load (line 208, between Load timing lines, before any tint list opened: not T-1042).
- Not checked: opacity other than 0 (the second cube at a higher opacity).
- Put back: tint grey (BACK stored it), slot not saved; v0.24.485 Release pair deployed from the tag; game closed; lock released.

# PR 101 T-1038 Esc while typing a slider number: PASS (e9202133 and follow-up head 68532a1e)
Real keys (sendinput: click the FOV number, '9' '0', Esc) on both heads, title and Slot 1's pause menu.
- Typed 90: box shows "90" + caret, PlayerPreferences.Fov stays 95 (yry-t1038-title-typed90, yry-t1038b-pause-typed).
- First Esc: number back to 95, Fov 95, Options page stays open (yry-t1038-title-esc1b, -pause-esc1b, yry-t1038b-title-esc1b, -pause-esc1).
- Second Esc: pause menu -> back to CONTINUE / OPTIONS / OVERLAY (yry-t1038-pause-esc2, yry-t1038b-pause-esc2). Title: Options stays, but v0.24.485 does the same (Esc at the title's Options does nothing there: yry-t1038-485-title-esc), so "as before" holds; BACK leaves.
- Not checked: the follow-up's F2-window case (typing left under F2's window ignores its Esc).
- Put back: Fov 95 (never changed), v0.24.485 Release pair, game closed, lock released. Slot not saved.
- Note: remote branch claude/project-thread-dcydgl was deleted at 13:22 as merged (author's go), then re-pushed for PR 101; nothing lost.
