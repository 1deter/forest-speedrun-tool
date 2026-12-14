# Run 36 - PR 39 in game (a2aaba7a, Dev build v0.24.468, bridge 2026-12-14)

Shots: tasks/notes/shots/run36-NN-*.png. Real mouse drags via sendinput (click hold + concurrent move). Site Url pointed at localhost:5085; backups restored (config, slots, categories, SKS reg).

## Edit HUD (T-0743) - PASS
- List (Timer / Finish screen / Values 11 / Inputs, Profile row, Done, key hints): PASS (01)
- Timer page, live redraw + SAMPLE panel, dashed frame: ticking Segment time redraws panel at once: PASS (02, 03)
- Reorder lines under the clock by the grip: Best possible time dragged to top, HUD follows: PASS (04)
- Untick Sum of best hides it; left-edge drag widens the frame: PASS (05); corner drag grows width+height: PASS (06)
- Finish screen picked, SAMPLE, own frame, columns/lines page: PASS (07)
- Values page, dashed frame on the speed value, value dragged out: PASS (08, 09)
- Profile page (Default, New, Duplicate, ..., Reset to a new profile, tooltip): PASS (10)
- Persistence over a game restart: dragged speed, hidden Sum of best, Segment time column, panel size, Inputs on all kept (18); hud/Default.txt holds them: PASS

## Inputs (T-0746) - PASS
- Old Layout carried over on first run: log "Inputs: keys taken from the old layout: W,A,S,D,LeftShift,Space,LeftControl." block + M1/M3/M2 stack shown (11, 12): PASS
- Pick key -> REMOVE button (13), REMOVE drops W (14), ADD KEY "Press the key to add / Esc cancels" (15), Q added and lands at its keyboard spot (16): PASS
- DEFAULT KEYS: W,S,D,A,Space,LeftShift,LeftControl (17): PASS
- First run with empty Keys and Layout: log "keys taken from the game's default keys: ...LeftControl" (crouch): PASS
- Keys survive restart: PASS

## 1024x768 pass (19-22)
Layout OK: Edit HUD list, Timer, Inputs pages fit; scroll bar on Timer. Faults below.

## Faults (minor, all seen at 1080 and 768)
1. Timer page LAYOUT buttons clipped: "TRANSPARENT" shows "ANSPARI", "COMPACT" shows ":OMPAC" (02, 21). Fix: button width / font in the Timer page layout row (EditHud draw in src/Modules/RunTimerModule.Splits.cs).
2. Blank gap under the LAYOUT heading before the buttons (02, 21).
3. Changing the resolution with Edit HUD open closes Edit HUD and leaves the window blur (19); Settings tab reopened it fine. Low priority.
4. Inputs block seeded from the old layout origin (y=1024) sits against the bottom edge, at 768 its frame is clipped (22) (src/Modules/InputOverlayModule.cs seeding, ~l.142-155: clamp the origin to the screen).

## e2e --smoke --by forest-tester
First two tries FAIL at "launch" (Steam "App Running" stuck after the previous close, not the build); after steam.exe -shutdown: PASS 2/2 (20261214-000909.smoke.md). Slot unchanged, git status unchanged, tasks.jsonl did not leak.

## Left / not done
- Finish-screen page was ticked (Total playtime) but its effect on the SAMPLE not inspected separately.
- Not compared against the mock pixel by pixel; Action names on a key not ticked; Inputs mock in docs/mocks was not found as a separate file (T-0712-edithud.html holds the Inputs pages).
- Temp worktree C:/Users/user/AppData/Local/Temp/wt-run36 could not be deleted (locked); `git worktree remove` it later.
