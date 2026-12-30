# Session 1 of the 1.0 plan, the rest: round 17 step 1f, round 26 steps 3 and 6, then rounds 42 and 58. "tester-2", 2026-12-30, from 14:50 UTC

Dev build of 7c572ed39 (v0.24.530), test copy 2, slot 5, 1920x1080, Steam closed, no other game. Every load: saves folder 0.

| Round, step | Result | What was seen |
|---|---|---|
| 17, 1f (first play) | PASS, 4 lines, 3 pictures | the ONLINE top time of a Full load spot, Views off, from another spot: its splits, ACTIONS free, FREE CAM; ended: own spot, armed, 0.0 m off, he walks |
| 26, 3 the views (`views-and-wheel.jpg`) | PASS | V, the bar's words, the real wheel over the border six times, FREE CAM and back; Views > REPLAY's Camera offers PLAYER and FREE CAM |
| 26, 3 the keys | PASS | restart spot on F7, then on R: nothing happens in a replay, with the F2 window open too; outside one R restarts. SPACE at the end plays it again |
| 26, 6 the tint (`tint-and-own-menu.jpg`) | PASS | a run with tint and opacity changed, own values other ones: the swatches as in the run at three moments, first WATCH after a load and after own OPTIONS; own row unchanged |
| 26, 6 own menu (`own-menu-views.jpg`) | PASS | over the runner's OPTIONS, in third person, in FREE CAM, playing, at the end: nothing of the runner's, no bar, no words; all back after it |

A white line from top to bottom in these pictures is the edge of the selected spot's own finish box (gone with `ForestOverlay_ZonePreview` off), no fault.
The bridge's `press Esc` opens no own menu in a replay: `Inventory.TogglePauseMenu` does (T-2250.md).

## Round 42, first play: 41 pass, 2 FAIL (the script's), 16 pictures looked at (`updates-beside-mocks.jpg`)

Closed: T-0760 T-0811 T-0864 T-0907. New: I-1625, a notice touches PRACTICE at 1024x768 (`notice-1024.png`).

Script faults of `42`:
- 3a, 3e "a line through ...": the page's vertical rule lies behind the opaque switch box; the check must leave out what a later fill covers.
- The stand-in's notes begin with `## v0.99.1`, which a real release's never do (build.yml cuts it): so the page ends in a stray line "v0.99.1".

Seen, no fault: the actions are white (ux.md 49), the mocks' yellow. The switch box shades the page but not the title and the tabs, the mock shades all: not judged.

