# Run 40: PR 39 recheck at 7a6a0681 (Dev build v0.24.469 + practice file)

Shots: tasks/notes/shots/run40-*. Screen 1920x1080 windowed. Site Url on localhost:5085 (restored), uploads off for the test (back on), token not read. Backup backup-run40 (config, plugins, saves, SKS reg) restored, diff -rq clean. hud/Default.txt was moved away before launch so the Inputs block seeded from the old Layout (log: "Inputs: keys taken from the old layout: W,A,S,D,LeftShift,Space,LeftControl."). Temp worktree removed, lock released, game closed. Clicks by sendinput (real); the Edit HUD list opened by open_tab Settings after `set ...Hud.Widgets.Editing true`.

## Result: PASS (no new fault; I-0143 reproduced once, details below)

- LAYOUT buttons wrap and fit: PASS. 1080 (run40-02-timer) PANEL / TRANSPARENT, then COMPACT / CLOCK on a second row, full labels; 1024x768 (run40-14-768-timer) same.
- No blank gap under LAYOUT: PASS (02, 14).
- Inputs block seeded from the old layout: PASS. 1080: block at the bottom centre, fully on screen with its dashed frame (run40-09-inputs). 768: whole block and frame on screen, bottom row ends ~2 px above the edge, not clipped (run40-16-768-inputs-page, -15-768-inputsblock). Still tight against the bottom edge, but fine.
- Total playtime tick on the finish-screen sample: PASS. Ticking it adds a "TOTAL PLAYTIME 2:14:05" line under Attempts and the sample grows (run40-07 before, -08 after).
- Action names ticked: PASS. Small action text appears inside each key and mouse key (run40-10); picking W shows "W  FORWARD" with REMOVE, and the key frame highlighted (run40-11).
- Live delta row and hover tip: PASS. Row "Live delta" ticked by default under Delta decimals; tip "Ahead or behind right now, from your place on the comparison's path. Blank off it." (run40-03-livedelta-tip).
- Side note: the sample's Delta / Split time / Segment time columns overlap in the narrow default frame when Segment time is ticked (a stray click of mine ticked it; shot run40-05-finish: "-1.2003:40.10..."). Not in scope; the user can widen the frame. Possibly worth a min-width on the sample.

## Timer extras (flag, not a fail): which rows Edit HUD offers (run40-02, -04)
- Columns: Delta, Split time, Segment time, Segment delta, Best segment, Possible time save, Load-removed split time (LRT), Headings. Only Delta and Split time are on by default.
- Under the clock (all with a grip): Previous segment, Sum of best, Best possible time, Attempts on; Current pace, Possible time save, Personal best, PB chance, Total playtime off.
- So all five asked-about extras are shown as options: segment delta (column), possible time save (column and under-clock row), current pace (under-clock), PB line (Personal best, under-clock), load-removed column (LRT). Finish screen page also offers Segment time, Best segment, Saved / lost, PB chance, Golds, Load-removed time.

## I-0143: window closes on a resolution change
How: bridge `call static:UnityEngine.Screen SetResolution 1024 768 false` (windowed, from 1920x1080), with the overlay window open on the Edit HUD Inputs page (opened via Settings > EDIT HUD).
Result (first time): Edit HUD closed, PanelOpen False, no window, the game still paused (Time.timeScale 0) and the blur stays (run40-12-res768-edithud). Settings tab reopened it fine (open_tab).
Log lines around it (lines 392-397 of LogOutput.log):
```
[Info   :ForestOverlay] Bridge #199: get static:UnityEngine.Screen fullScreen -> ok, 1 line(s)
[Info   :ForestOverlay] Bridge #200: call static:UnityEngine.Screen SetResolution 1024 768 false -> ok, 1 line(s)
[Info   :ForestOverlay] HUD scale: 1024x768 (reference 1920x1200), sizes follow the screen, GUI x0.64.
[Info   :ForestOverlay] PauseEntry: the pause ended under the menu - closed it.
[Info   :ForestOverlay] Bridge #201: wait 3 -> done in 3.00 s
```
No "Module ... disabled" line, no exception.
Not always: two later changes (1024x768 -> 1920x1080 with the Settings tab open; then 1920x1080 -> 1280x720 with Edit HUD on via the bridge) gave "PauseEntry: reopened in the overlay" and the window stayed open (PanelOpen True; Edit HUD ended, Editing False). Log:
```
HUD scale: 1920x1080 ... GUI x0.9.
PauseEntry: reopened in the overlay
HUD scale: 1280x720 ... GUI x0.6.
PauseEntry: reopened in the overlay
```
So the close happens when the pause ends under the menu on the first change ("the pause ended under the menu - closed it"); the reopen path ("reopened in the overlay") works when the window was opened by F2 over the pause menu (log line 404 "PauseEntry: opened by F2 over the pause menu"). Fault location: the PauseEntry guard that logs "the pause ended under the menu" (src/Modules, grep PauseEntry); on a resolution change it should not treat the pause ending as a leave, or should unblur / unpause consistently. Setting PanelOpen false over the bridge also leaves timeScale 0 and the blur (bridge artifact, not a finding).

## e2e --smoke --by forest-tester
Run from the PR branch worktree (this branch's csproj is v0.24.460, so from here it fails on "v0.24.460 expected"): PASS 2/2 (launch, restart 8 s), tasks/notes/run40-e2e-smoke.md. Slot 1 unchanged, config unchanged, git status unchanged.

## Left
- Not compared pixel by pixel against docs/mocks/T-0712-edithud.html (no browser).
- I-0143 not retried on the finish-screen or Values pages.
