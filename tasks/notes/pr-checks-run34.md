# Run 34 (tester, 2026-12-13): PR 34 recheck at b258eea8 (the delta pad), Dev v0.24.467
Set-up: backup-run34 (saves, config, plugins, sks.reg); fresh profile ([Splits] + hud/ removed); [Site] Url -> http://localhost:5085 (targeted replace, token never read, nothing listening, no attempt-report key), uploads module off, no run finished a second time after the PB run. Spot r34-long (5 checkpoints + end, zones from (814.59 86.2 621.46) to (831.95 87.5 620.12)), TimeOfDay 0 (bright midday). Run 1 fast = PB; run 2 slow (2 s per zone) = red deltas. Yaw 180 faces a sunlit patch behind the panel (run34-1080-yaw180). Measure: PIL, red text pixels (r-g>60, g~b) of one delta vs the median of the non-red pixels in its padded box (= the pad). "top3" = mean of the 3 % reddest pixels, "mean20" = mean of the reddest 20 %, "ideal" = true (255,92,92). Pad colour is ~(4,8,7), nearly the same under every backdrop (it is a pad, not the panel).

## 1. Red delta contrast on its pad
### 1080 (Panel look, yaw 0 / 90 / 180 / 270, plain rows +1.37 +2.77 +4.17)
- top3 4.8-5.9:1, mean20 4.1-4.7:1, ideal 6.3-6.8:1 (all four yaws, backdrop sun / shade alike). Was 3.1-3.2 (run 32).
- Current-row delta on the yellow band (+13.57 ...): pad tinted (17-26,16-27,2-13): top3 3.8-4.8, mean20 3.5-3.9, ideal 5.8-6.3. Under 4.5 by the antialiased mean, over by the peak pixel (4.0-5.0).
- Transparent / Compact over a very sunlit patch (run34-1080-transparent, -compact): clean rows top3 4.5-5.6, mean20 4.1-4.8, ideal 6.6; the row where the box also caught sunlit foliage pixels is not a pad reading (ignored; note the third row of each reads 3.7).
### 1366 (Panel, Transparent, Compact; run34-1366-*)
- Panel: top3 4.3-5.6, mean20 3.8-4.7, ideal 5.5-6.65 (was 2.6 over a lit patch). Current row on yellow: top3 4.7, ideal 5.5.
- Transparent / Compact: clean rows top3 5.2-5.5 / ideal 6.5; rows whose box was wider than the pad (foliage pixels counted as text) read 3.3-3.6 and are a measuring artefact (the pad is visible in every shot).
- Verdict: PASS for the target as the ideal (true colour) ratio, 5.5-6.8:1 at both sizes; the measured antialiased top3 is >= 4.3 on plain rows at both sizes (4.8-5.9 at 1080), the mean of the reddest 20 % of glyph pixels sits at 3.8-4.7 and the current-row (yellow) delta is the weakest, 3.5-4.8. PASS with the yellow-row note.
Shots (all in tasks/notes/shots/): run34-1080-running (Panel, yaw 90), -yaw0, -yaw90, -yaw180, -yaw270, -transparent, -compact; run34-1366-panel, -transparent, -compact. Every shot looked at (contact sheets of the panel crop): pads visible as dark rectangles behind every red delta in all three looks.

## 2. e2e --smoke from the b258eea8 worktree: PASS 2/2 (restart, ...). tasks/notes/run34-e2e-report.md
Blocked twice first: the suite's close + relaunch left Steam at "App Running" so TheForest.exe never started (0/2, launch FAIL after 90 s). `steam.exe -shutdown` and a cold start fixed it; the third run passed. Not a plugin fault.

## Put back
Config, saves, plugins: diff -rq against backup-run34 empty; sks.reg imported; game closed; temp worktree removed; lock released; uploads module back as found (config restored).
