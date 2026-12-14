# Run 32 (tester, 2026-12-13): PR 34 second recheck at head 53c7f771 (ls-remote unchanged), Dev v0.24.467
Set-up as run 30: backup-run32 (config, plugins, saves, sks.reg), fresh profile ([Splits] + [HUD] removed from the cfg, hud/ removed; ColourBehind = #FF5C5C confirmed in the new cfg), [Site] Url -> http://localhost:5083 (targeted replace, token never read, F4 not pressed), uploads module off, practice file. Spots r32-nopb (5 splits) and r32-long (22) in segments/r32-segments.txt, zones A (814.59 86.20 621.46) / B (831.95 87.50 620.12), spawn 6 m off the start zone. Results columns / lines all on by `_resColCfg[2..4]`, `_resLineCfg[2..4]` = true. Resolution via `call static:UnityEngine.Screen SetResolution 1366 768 false`. Shots tasks/notes/shots/run32-*.png (full game frames; heading zooms are crops). PIL contrast: WCAG ratio of the text colour (mean of the 3% most extreme pixels, and the single most extreme pixel) vs the median luminance of the box; "ideal" = true colour (255,92,92) / grey 168-179 vs the measured backdrop beside the text. Small glyphs at 1366 never reach full colour (antialiasing), so measured there is a lower bound.

## 1. All columns + lines on, 22 splits (21 saved + Finish): PASS at 1366 and 1080
Five columns (SPLIT TIME, DELTA, SEG, BEST, SAVED / LOST) and five lines (best possible, attempts, PB chance, playtime, golds); headings are now the short words, none overlaps or clips, every right edge lines up with its column:
- 1080: run32-1080-long-all-top, run32-1080-long-all-headings-zoom (2x crop). 1366: run32-1366-long-all-top, run32-1366-long-all-headings-zoom (3x crop): all five headings whole and separated.
- Rows 10 shown, five lines stack under them, F3 HIDE / UP DOWN SCROLL fit, panel does not clip. Position bar at the top at the start; after a 2.5 s Down hold (scancode 0x50) rows 12-FINISH shown, bar at the bottom (run32-1080-long-all-bottom; the 1366 bottom was looked at as a region shot, not kept).
- Heading contrast (finish, backdrop ~.86): 1080 9.2-9.8:1; 1366 measured 3.0-4.5:1 (7 px glyphs), ideal grey 179 on the measured backdrop 8.2:1.

## 2. Contrast: red delta improved but still under 4.5:1 over a lit patch; rest PASS
Finish screen red delta (+0.298 ...): 1080 6.3-6.4:1 (PASS), 1366 6.2 ideal (measured 2.7 avg / 3.7 peak pixel, AA). Sub-lines, names, times 9-16:1 at 1080; 6-8:1 at 1366.
Timer panel (Panel look, backdrop .62) over a sunlit patch behind the delta column:
- 1080 (run32-1080-long-running): red delta pure-colour pixels 3.1-3.2:1 (was 1.7); backdrop beside the text is darker in places (4.3-4.4:1 over a patch of luminance .03, 2.9 over .07). FAIL for 4.5:1 over a lit patch. Analytic worst case (panel .62 black over pure white): red 2.05:1, grey 168 2.6:1.
- 1366 (run32-1366-long-running): red delta 2.6:1 over the lit patch beside the delta column (backdrop lum .081), 4.9-5.5 over the darker panel parts; peak red pixel (244,88,88) at best. Was 2.1. Still FAIL over a lit patch; fine elsewhere.
- Red on the yellow current-row band (+33.21 style): 3.9:1 at 1080 (run32-yaw45-look), under 4.5.
- Future rows: 1080 names 9.9, times 8.8-9.5:1 (was 6.6); 1366 names 8.7, the time column 7.7 on SPLIT 10 and 4.4-4.9 on the last row FINISH (was 2.3): improved, the last row at 1366 sits just under 4.5 by the measured pixels. "VS YOUR PB" 7.6 at 1366, 9.8 at 1080. Clock white 11.4:1.
- A split a few ms behind reads "+0.00" in the lighter red: PASS (10 attempts, crops of the first row looked at, shots not kept: three read +0.00 red at 1.522 / 1.522 / 1.525 vs PB split 1.520); +0.01 for 1.527-1.535; one ahead-by-sub-centisecond split read "-0.00" in green. The sign follows d<0 (src/Data/SplitTable.cs Delta, ClockText.Signed), so run 30's "-0.00" was a "+0.00" whose plus sign is 3 px at 1366 and looks like a dash there (run32-1366-long-running, 8x zoom): not a sign bug; the plus is hard to tell from a minus at 1366 (minor).
- No fully white / sky backdrop reachable here (canopy; run32-1080-sky-running): the sunlit measures above are partial-sun foliage; a bright open-sky corner would be lower still (analytic 2.05:1).

## 3. No PB: PASS
First finish on a fresh spot, 1080: while running the title has no VS line (run32-1080-nopb-running: "r32-nopb" alone; run 30 had "VS YOUR PB"); the finish has one column SPLIT TIME, no DELTA column, no VS line, PERSONAL BEST tag (run32-1080-nopb-finish). With a PB both appear (run32-1080-long-all-top: "VS YOUR PB" under the title, DELTA).

## e2e: PASS 2/2 (timed, tabs) from the head worktree, hygiene lines ok: tasks/notes/run32-e2e-report.md.

## Not changed / other
- Running panel and finish panel sizes as run 30 (430 / 640 wide at 1080; 455 wide finish at 1366). Rows / grey lines still below the 18 px of ux.md check 25 (not re-measured).
- Fishing for few-ms splits: restart after AbortRun errors "a savestate action is still running"; use `go` instead.

## Draft evidence line (T-0742)
"in game run 32 (Dev 53c7f771, fresh profile): all five columns + five lines on, 22 splits: short headings SPLIT TIME / DELTA / SEG / BEST / SAVED / LOST whole at 1080 and 1366 (run32-*-long-all-headings-zoom), scroll bar right; no PB: no VS line running, no DELTA / VS on the finish (run32-1080-nopb-*); +0.00 in light red reads right; contrast: finish red 6.3:1, future rows 8.7-9.9 (1366 time column 4.4-7.7, was 2.3), timer red delta over a lit patch 3.1 (1080) / 2.6 (1366), still under 4.5; e2e timed + tabs 2/2"

## Put back
Game closed, config + saves diff -rq empty, sks.reg imported, Dev build of origin/main 8009ea5a deployed, temp worktrees removed, lock released, Steam restarted. Nothing uploaded (uploads module off; e2e hygiene ok).
