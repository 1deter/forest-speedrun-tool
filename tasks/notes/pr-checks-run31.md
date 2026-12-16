# Run 31 (tester, 2026-12-13): PR 38 (T-0745 live positional delta) at head ce14a9d6 (ls-remote unchanged), Dev v0.24.467, 1920x1080, practice file
Set-up: backup-run31 in %LOCALAPPDATA%\ForestOverlay (config, plugins, saves, sks.reg); [Site] Url = http://127.0.0.1:1 (targeted replace, token never read); uploads module off; lean profile ([Splits], [HUD] sections + hud/ removed). Test spot r31-line in segments/e2e.txt: spawn 808.55 85.41 621.46, start zone A (814.59 86.20 621.46 r3), checks (828 87.4 620.5 r5), (842 87.3 619.5 r5), (852 87 619 r5), end (861.34 86.64 618.83 r4); a 47 m line, 3 splits + finish. Runs by real held W (sendinput scancode 0x11; sprint = 0x2A at the same time): #1 W held = 7.632 (PB), #2 pulsed W = 14.084, #3 W + Shift sprint = 3.451 (new PB, the comparison for everything below). Values read straight from the module: `runtimer._pathDelta._shown / _distance / _matchT`, `Run.Recorder.Elapsed`, `HasDelta`. Shots tasks/notes/shots/run31-*.png (full frames; montages of cropped panel: run31-fast-montage, run31-restore-cave-montage, run31-hud-montage, run31-hud-bestseg-montage).

## 1. Live delta in the current split's cell: PASS
- Slow run (pulsed W) against the PB path, `_shown` sampled every 0.3 s: 0, 0.2, 0.3, 0.5, 0.6, 0.8, 0.9, 1.0, 1.2, 1.4, 1.5, 1.8, 1.9, 2.0, 2.1, 2.3, 2.4, 2.6, 2.8, 2.9, 3.0, 3.2, 3.3, 3.5, 3.7, 3.8, 3.9, 4.1, 4.3, 4.4, 4.5, 4.7, 5.0, 5.0, 5.2, 5.3, 5.5, 5.6: positive (behind), one decimal, a new value in nearly every 0.3 s sample (the 4 Hz tick; two samples equal when the player stood still and the EMA had levelled). The values rise while the player is slower and hold when he pauses (matchT 0.69 twice while standing).
- Sprint run against the PB path (shots 1 s apart, run31-fast-montage): current row cell "-1.0" (green) -> "-2.3" -> "-3.3", one decimal, negative = ahead, green; the past rows show the real two-decimal deltas (-1.03, -2.30, -3.20), clock and row colours as expected. `get`: -2.3, -3.5, -3.7 in the next shots.
- Behind in the HUD value and cell (run31-hud-montage): cell "+0.1" -> "+0.6" in red with HUD "Delta +0.1" / "+0.6" at the same moments.
- Note: during the 3 s the 4 Hz tick is a 0.25 s cadence, I could only sample at >= 0.3 s over the bridge, so the rate is "at least ~3.3 values per second", not measured to 4.0.

## 2. Blank off the path, back within 8 m: PASS
Distance (m) / shown on the line x = 825: on path 0.62 -> 0.8; 14.04 off -> NaN (blank); 8.45 off while OFF -> NaN (needs < 8); 6.44 -> 3 (back); 8.45 while ON -> 3.7 (stays: limit 10); 15.04 -> NaN; 0.42 -> 5.2. The hysteresis (10 m off, 8 m back) is as written. In the cave (453 m away) the cell is blank (run31-restore-cave-montage, middle).

## 3. Re-anchors: PASS (anchor effect not separable from the first projection)
- Split: tp into zone One; the cell of the finished row shows its two-decimal delta (+1.22), the new current row shows the live +1.3 at once (run31-anchor-split1-crop); `_shown` 1.0 0.15 s after the split, 1.3 after.
- Checkpoint restore (practice `RestartFromCheckpoint 0`, the T path): matchT 1.2056, shown 1.1 right after (clock 2.35 - 1.21), cell "+1.1" (run31-restore). The match is the position's own projection, so the anchor (comparison's split time) cannot be told apart from it in the numbers; nothing stale, no blank. Side note: after the restore `Run.Recorder.Elapsed` stayed 2.35 for 20 s with the player standing still (the restore's restart hold / clock waits for movement?) - not this PR's concern, mentioned only because the delta stood still with it.
- Jumps >= 25 m (tp 835 -> 809 -> 835, each 26 m): 809: shown 2.3 (matchT 0, distance 3.2, the path's start), back at 835: shown 0.6, matchT 1.7225, distance 1.75 = the same match as before the jump.
- Cave entry (tp 1283.92 -70.59 612.88): blank (distance 453 m), back to the path (835 87.4 620) +0.7 s: shown 0.6, matchT 1.7225, distance 1.75; cell "+0.6" (run31-restore-cave-montage, right). In the cave the row had already moved to THREE (split TWO fired on the earlier 12 m step), cell blank there.

## 4. Greyed with best segments / average, HUD value blank: PASS
ReferenceKind set over the bridge (the Runs tab has no click path on this install for the splits panel; the setting is in Edit HUD > Timer > LOOK, COLUMNS...): with BestSegments and Average the "Live delta" toggle is greyed with "Needs a recording: PB, last run or a runner" under it (run31-edithud3 best segments, run31-avg-greyed-crop average); `HasDelta` False; HUD value absent and the cell back to LiveSplit's running delta with two decimals ("-10.85", header "VS YOUR BEST SEGMENTS", run31-hud-bestseg-montage left); back to Best: HUD "Delta +12.3" and cell "+12.3" (right).

## 5. Free placement: PASS (via Detach, not a mouse drag)
HUD line 20 `ShowRunDelta` shown (`Hud.Settings.SetShows 20 true`) and placed on its own with `Hud.Widgets.Detach 20 1100 700` (the call the drag makes); it draws "Delta +0.1" then "+0.6" at that spot while the splits cell shows the same numbers (run31-hud-montage, right half of each pair), "Delta +12.3" later. A real mouse drag is not possible with sendinput (no button hold + move); I clicked Edit HUD and the LOOK fold by real clicks (run31-edithud, -edithud2). Mistake on the way: index 17 is 'Current spot' (placed and docked back, then off); Delta is 20.

## 6. Frame rate: no measurable cost; hitch at the 25 m re-search not isolated
Perf monitor `Perf (30 s)` lines, standing still in a running split (live delta on, Best) vs ReferenceKind Average (no live delta), same spot and view:
- on: 261.5 / 261.2 / 263.9 fps; off: 265.2 / 267.3 fps; overlay tick 0.05-0.07 ms avg in both; worst frame 10 ms in all of them. Difference ~1.5 %, inside the spread between two windows of the same setting (254-292).
- Jump loop (tp 809 <-> 835 every 0.15 s, 100 pairs = a 26 m re-search each): on 224.2 fps, worst 97 ms (2 over 50 ms), overlay tick 0.12 avg / 21.8 max; off 231.2 fps, worst 14 ms, tick 0.09 avg / 8.4 max. The on window also held a split's checkpoint capture (272 ms of frame work, by design, the same with the delta off) and the restart; so the 97 ms is not attributable to the matcher, but I did not run a window with live delta on and no split / restart in it, so a hitch at the re-search is NOT excluded, only not seen (the 150 re-searches themselves ran at 224 fps, tick 0.12 ms: a few hundredths of a ms more than off).
- Side: an idle player at the line was attacked by cannibals in the second off window (death / capture, cave scenes); those windows (worst 374 ms) are cave streaming, not used.

## e2e: PASS 1/1 (timed) from the head worktree: tests\e2e\reports\20261213-222903.md (hygiene lines ok).

## Not covered / worth a look
- Mouse drag of the HUD value, runner's-run comparison (needs the website), checkpoint-restore anchor in isolation, the I-0094 dash design choice (blank in a cave seen: the cell is empty, the row shows nothing).

## Draft evidence line (T-0745)
"in game run 31 (Dev ce14a9d6, 1080p, practice file, own PB recording by held W / sprint): the current split's cell moves 0 -> 5.6 behind and -1.0 -> -3.3 ahead, one decimal, ~every 0.3 s sampled; blank at 14.0 / 15.0 / 8.4 m (while off) and back at 6.4 / 0.4 m; the same match after a 26 m tp and after a cave round trip; split shows the real delta on the finished row and live on the next; checkpoint restore resumes at +1.1; best segments / average grey the toggle with the reason and blank the HUD value; value placed at (1100, 700) updates with the cell; FPS 261-264 on vs 265-267 off, tick 0.06 vs 0.05 ms; run31-fast-montage, run31-restore-cave-montage, run31-hud-montage, run31-hud-bestseg-montage; hitch at the re-search not isolated; e2e timed 1/1"

## Put back
Game closed, config + saves diff -rq empty, sks.reg imported, Dev build of origin/main 8009ea5a deployed, temp worktrees removed, lock released, Steam restarted. Nothing uploaded.
