# Run 30 (tester, 2026-12-13): PR 34 recheck at head 14a49cbf (ls-remote unchanged), Dev v0.24.467
Set-up: backup-run30 in %LOCALAPPDATA%\ForestOverlay (config, plugins, saves, sks.reg); [Site] Url = http://127.0.0.1:1 (targeted replace, token never read); uploads module off; fresh profile ([Splits] + [HUD] removed from the cfg, hud/ removed); practice file; spots in segments/my-segments.txt (r30-nopb 5 splits, r30-long 14 splits), zones at A (814.59 86.20 621.46) / B (831.95 87.50 620.12), spawn moved 6 m off the start zone (a spawn inside the start zone never starts the clock: noted, not a bug claim). Sun: TimeOfDay 0 = bright midday here; the forest east of the plane at yaw 90 has lit sky behind the panel (worst case). Shots: tasks/notes/shots/run30-*.png (16, full game frames). PIL contrast = brightest 97% pixel of the text box vs the median pixel of the box (rough, antialiasing of small glyphs lowers it at 1366: a lower bound).

## 1. Contrast over bright forest: PASS at 1080, borderline-but-better at 1366
Finish screen (backdrop now ~.86, like the mock; was ~.6):
- 1080 (run30-1080-nopb-finish): SPLIT TIME heading 9.7:1, BEST POSSIBLE TIME 9.3, ATTEMPTS 9.3, split names 16, time 14. Run27/28 estimate was 2.7-3.4. Grey = (179,179,179).
- 1366 (run30-1366-panel-finish): VS PREVIOUS PB 4.8, SPLIT TIME 5.6, DELTA 4.0, BEST POSSIBLE TIME 3.9, ATTEMPTS 3.9 (grey (122-139) as measured; small 6-7 px glyphs, true colour is the same grey as at 1080, so the number is a lower bound). Rows 7:1. Red delta (+0.198 / +0.003) is the weakest: 2.1:1 at 1366 (130,36,36 measured), ~1.7 at 1080 timer delta over a lit panel (run30-1080-panel-pb-running). FAIL for the red delta only: red on a dark-red outline, no lift on a lit backdrop.
- Timer, Panel look, 1080 (run30-1080-panel-pb-running): VS line 9.5, current row 15.8, future rows 8.3 (name) / 6.6 (time); future rows are now solid (168 grey) not faded translucent. Backdrop over a very bright patch is grey (~.6 seen at the right half) but text holds. 1366 panel: VS 6.4, future names 5.0-5.3, future times 2.3 (the time column sits over the lit half of the panel; run30-1366-panel-running).
- Transparent / Compact over glare (run30-1080-transparent-running, -compact-, 1366 same): text is outlined; future rows (168 grey) and "VS YOUR PB" are readable at 1080, thin at 1366 (rows ~8 px physical); Compact the most readable (heavier outline). Clock-only fine in all. Red deltas "-0.00 / -0.20" over glare are the least legible thing in transparent / compact.
- Text heights (ux.md check 25, cap-to-baseline incl. descender, physical px): 1080: grey lines 10, rows 11-12, finish time 40 (was 28 cap in run 27: bigger), timer rows 12, clock ~22 high at 1366 / bigger at 1080. 1366: grey lines 6-7, rows 8-9, timer rows 8-9, finish time 29. None of the grey lines / rows reaches 18 px at either size; only the time does. Not a regression vs run 27 (same sizes), but check 25 still fails for rows.
- Small: timer delta shows "-0.00" in red for a +0.003 split (run30-1366-panel-running: "-0.00"; finish shows +0.003). A rounding of the sign.

## 2. Finish with NO PB: PASS
Fresh spot r30-nopb, first finish (run30-1080-nopb-finish): title, 21.680, PERSONAL BEST tag, one column SPLIT TIME only, no DELTA column, no "VS YOUR PREVIOUS PB" line, F3 HIDE. A run with a PB shows both (run30-1366-panel-finish: VS YOUR PREVIOUS PB, SPLIT TIME + DELTA, deltas coloured). While running with no PB (run30-1080-panel-running): no delta column, but the title line still reads "VS YOUR PB" (nothing to compare: differs from the finish screen; minor).

## 3. All columns + lines on at 1366: FAIL (headings), rest PASS
All five columns (split time, delta, segment, best segment, saved/lost) and five lines (best possible, attempts, PB chance, playtime, golds), r30-long (14 splits, 10 rows shown), 1366 and 1080 (run30-1366-long-all-top, -bottom, run30-1080-long-all-bottom):
- Headings overlap / clip: "DELTA" runs into "SEGMENT TIME", which runs into "BEST SEGMENT": shown as "DELTAEGMENT TIMEEST SEGMENT SEGMENT" at 1366 (run30-1366-long-all-headings-zoom) and "DELTA:EGMENT TIME / EST SEGMENT" at 1080 (leading letters clipped). Values in the rows fit, nothing overlaps there. Likely code: RunResultsModule column heading draw (right-aligned labels, no width fit) with the panel at 640 / 455 wide.
- The five lines stack cleanly under the rows, F3 HIDE / UP DOWN SCROLL fit, panel grows (no clipping at the bottom). Position bar right edge: top at the top, at the end after a 1.8 s Down hold (scancode 0x50): last rows FINISH visible, bar at the bottom. Scroll PASS.

## Earlier differences, which changed
- Running panel at 1080: now x 1450-1880 (430 wide), top 40, right 40 = the mock (was 300 wide, top 140, 9 px from the edge). CHANGED.
- Finish panel at 1080: 640 wide, top 150 = mock (was 478). Backdrop ~.86 (was .6). CHANGED. Time bigger (40 px digits, mock 56 font), still 3 decimals (mock 2): sub-lines still 12 px (mock 14). Partly changed.
- Clock white (mock) now; was red behind. Future rows solid grey. CHANGED.
- VS header on the finish screen still "VS YOUR PREVIOUS PB" (mock VS YOUR PB): same.
- Results panel offline "Last code" / "Receipt" lines: NOT CHECKED (needs the run file alone and a run-mode run; not done this run).
- Still different from the mock: the finish screen's 1366 text is small; red deltas.

## e2e: PASS 2/2 (timed, tabs) from the head worktree: tests\e2e\reports\20261213-221134.md. Hygiene lines all ok.

## Draft evidence line (T-0742)
"in game run 30 (Dev 14a49cbf): finish screen backdrop .86, 640 wide; grey lines 9.3-9.7:1 at 1080, 3.9-5.6 at 1366 (lower bound), timer future rows 5-8:1; no-PB finish has no DELTA column / VS line (run30-1080-nopb-finish); all columns on: headings overlap at 1080 and 1366 (run30-1366-long-all-headings-zoom), red deltas 1.7-2.1:1; four looks 1080 + 1366 run30-*-running; e2e timed + tabs 2/2"

## Put back
Game closed, config + saves diff -rq empty, sks.reg imported, Dev build of origin/main 8009ea5a deployed, temp worktrees removed, lock released, Steam restarted. Nothing uploaded.
