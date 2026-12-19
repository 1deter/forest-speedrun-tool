# T-0955 / PR 88 in-game check (PC tester, 2026-12-19)

Head 65da0cde (also holds T-0956; only T-0955's pages were checked here). Stacked on the older PR 87 head, so GENERAL
there is the single-column one. Method as in T-0954-check.md: v0.24.481 Dev baseline vs the PR 88 Dev build, window
2560x1664, scroll 0 / 5 / 20, mouse parked, PIL pixel counts.

## Pixel diffs (v0.24.481 vs 65da0cde)
Practice file: DEATHS 0 / 0 / 0, GAME 0 / 0 / 0, PAINT 0 / 0 / 0 (scroll 0 / 5 / 20; PAINT with PREVIEW beside, no spot picked).
Run file alone: DEATHS (On death + Cave capture) 0 / 0 / 0.

## Controls write their setting (real clicks by SendInput, every change put back)
Settings: fast building on / off (GAME), logs in the inventory on / off (GAME), item caps on / off (GAME, the band tick),
killed enemies after a restore stay dead / respawn (GAME); Paint: colour 2 picked / colour 0 picked (Settings);
Deaths: on death RestartSpot / GameDeath (Settings).

## NOT CHECKED
- states 3 (ITEM CAPS with a cap added), 4 (in a run: PLAYER greyed, category-forced rows and notes), 5 narrow window
  and MARKS with a spot, CLEAR asking, LOGS FULL / PAINT FULL notices: need a loaded world / a run / another window
  size; the window could not be resized (see T-0954-check.md).
- T-0956 (Views): not run.
- Cave capture / Boss fight / Reload with a death answer picked: shown greyed in the baseline and the PR (same pixels); the
  greying after each pick was not stepped through.
