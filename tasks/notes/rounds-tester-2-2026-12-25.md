# Test plan rounds, tester-2, 2026-12-25 (sources of 8cfc11165, game copy 2)

Reports: tests/e2e/reports/round01-*, round02-*, round06-* in this checkout (not in git).

## Played
- Round 6 without `--alone`: all steps; every picture looked at. 12 tasks confirmed with round 1's.
- Round 1 without `--alone`: all steps but the last part of 1r (abort, then the next run at once).
- Round 2: stopped at its start by a script fault (below). Nothing seen, nothing recorded.
- Not played: 5, 3, 4, and every `--alone` step.

## Script faults, fixed here
- Round 6: Delta column is off in a new profile, the script took it as on (1, 2, 6; played again, right). The live delta's
  best came from another step's runs, and the stop was asked for by position, 3 m late (3; played again, right).
  The bound of "back on the path" (3i) was wrong twice; the last correction is not played.
- Round 1: the code box says MODS LOADED, not the mod's name; the crop missed the box; Any% was aborted before its
  clock ran, which only arms it again. The last correction (a first input, so that the clock starts) is not played.
- `play-round.py`: `newrun` knew no category until Runs had been opened (round 2 whole, 1r played by itself). The
  round player now opens Runs first. Not played; rounds 2, 3 and 4 need it.

## Script faults, left
- Round 1, 6e: the run file has no Settings > GAME page, the picture shows DEATHS again.
- Round 1, 1rd: the site's four test splits are all named END on the page (the fixture's).
- `--wait` doesn't wait for a round of the same `--by`: it goes on beside it. One round at a time per name.

## Faults of the tool, or questions for the author
- ATTEMPT N STARTED and other notices lie over the run's code box at the top centre and cover the code for some seconds.
- Timer: the mock has a thin rule between the last split and the clock, the game has none (T-0742).
- Finish screen with all five columns off: the bare split names and their rules stay (T-1273).
- Decimals 0: the finish screen's big time still shows two (2.31); small deltas read -0 / -0.0 in green (T-0922).
- 1024x768: with the plane spawn list open the board below it is gone until the list closes.

## Confirmed
T-1274 T-0994 T-1290 T-0995 T-1270 T-0861 T-1272 T-0893 T-0745 (round 6), T-1012 T-1015 T-0738 (round 1).

## Named by the rounds, left open
- T-0742, T-1273, T-0922: above. T-1073: COMPACT and profiles are not in round 6. T-1068: only the checkpoint line seen.
- T-0593: 1440p, 4K and the other tabs are not in round 1. T-2503 T-1394 T-0694 T-0740 T-2194: the end of 1r.
- The rest wait for `--alone`.

## Next
`play-round.py 1 --only 1r`, `6 --only 3`, `2`, `5`, then `--alone` for 6 1 2 5, then 3 and 4.
