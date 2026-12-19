# T-0954 / PR 87 in-game check (PC tester, 2026-12-19)

Heads: first pass b2e50b81, rechecked at a22a681f (adds T-0960, GENERAL two columns with the practice file; the code
equals c9b5b0ca). Baseline: v0.24.481 Dev build (tag), PR Dev build, same window (2560x1664 px, overlay scale 2.17),
same scroll (`_frame.S.First` 0 / 6 / 11), mouse parked on a blank spot, shots by the bridge `shot`, compared with PIL
(count of pixels with any channel different). Install = v0.24.481 Release pair, restored at the end.

## Pixel diffs (v0.24.481 vs a22a681f)

Run file alone (GENERAL unchanged, as meant): 21 shots, **0 differing pixels in every one**:
base, Runs on, Hold back first click (confirm words), Hold back on, linked to speedrun.com (name set in memory), each at
scroll 0 / 6 / 11; DELETE typed-phrase box (opened by `OpenDelete`, cancelled, nothing typed or sent); held problem
reports row (11 real held reports, `problems on` for ~10 s, restored: SEND / DELETE row shown, never clicked).
First-start box (inside the box rectangle, the title screen behind it is animated): Runs + updates only (`asked off`),
both questions (`problems unasked` too), Problem reports alone (`asked restore`): **0 / 0 / 0**.

With the practice file (a22a681f): first-start box, three states: **0 / 0 / 0** vs v0.24.481.
GENERAL differs by design now (two columns): DELETE box 352 527 px, held row 334 447 - 557 479 px (layout moved, not a
fault); the shots were inspected instead (montage n-runson-0 / -11, n-held-0, n-holdconfirm-0):
- Runs off: both columns shown, no scroll bar, OVERLAY FEATURES + KEY HINTS left, RUNNER / SENDS / UPDATES / PERFORMANCE right.
- Runs on (Hold back row, note, "Hold back: the next runs will not be shown" second-click words): the page scrolls; each
  column's band sticks (RUNNER / SENDS right, OVERLAY FEATURES left).
- Held row "11 problem reports held on this PC  SEND  DELETE" in the right column, between Problem reports and Personal bests.
- Notice key: `UiMode: opened on the Settings tab (the notice's key, at row.general.runs)`, Runs row lit in the right column.

(The first pass at b2e50b81 with the practice file: GENERAL 1904 - 4407 px different only where the mouse hovered Freecam
in my first PR shots; redone with the mouse parked: the base / Runs-on / hold / linked shots then matched, but that head
is superseded by the two-column change, so those numbers are not kept.)

## Ticks write their setting (practice file, two columns, real clicks by SendInput)
`Settings: check for updates at startup off/on`, `refresh lists automatically off/on`, `key hints in the freecam off/on`
(left column), `Upload: sending finished runs ... on / off (the Runs tab)` (Runs tick, right column). Same four lines as v0.24.481.

## Window sizes 1920x1080 / 1366x768 / 1024x768: NOT CHECKED
The overlay lays out in units of a 768-high screen, so its width is 768 x aspect; the window here is 2560x1664
(1181 units, aspect 1.54) and could not be resized: `Screen.SetResolution` answers done and changes nothing,
`SetWindowPos` on the game window changes nothing, a Steam URL with `-screen-width` did not start the game, and no
registry resolution key was found. At the native size: two columns, no scroll bar with Runs off, sticky bands when it scrolls.

## e2e (`scripts/e2e.py --by pc-tester-juwces`, practice build a22a681f): 5 of 7 pass
FAIL restores (no bush within 6 m of (428, 78, -4): slot content) and runmode (Run mode: 'e2e run (Normal)' loads as
practice - the practice pack is loaded). Both failed identically in the 14:38 and 14:44 reports earlier today.
Pass: launch, restart, timed, tabs, inventory_fps.

Result: PASS for the run file alone and the first-start box (0 px); the practice file's GENERAL checked by eye at the native size; sizes NOT CHECKED.
