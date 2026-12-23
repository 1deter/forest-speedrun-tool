# PC tester "tester-1", part 78, 2026-12-23: 0bcee216e, finish screen, Runs tab with a board, old config

Main install, Dev build of 0bcee216e (calls itself v0.24.497), started from its exe, uploads off. Follows `pc-2026-12-23-tester-1ci`.

## T-1613.md step 3 (T-1615, finish screen): PASS
Real mouse in Edit HUD; edges read from the panel's own rectangle, for the default also from the pictures (within 1 px).

| Check | Result |
|---|---|
| Default (`ResultsX = -1`) at 1920x1080, 1440x1080, 1280x960, 1024x768, 1366x768, 1680x1050 | **PASS**: same room left and right at all six (`T1615-default-sizes.jpg`); at its narrowest at 1440x1080 and 1024x768 too |
| denis' saved place (960, layout made at 2560x1440) | **PASS**: in the middle at all six |
| Dragged to the right edge at 1920x1080 | **PASS**: 0 px from the right edge at the other five (`T1615-right-edge-sizes.jpg`) |
| Dragged to the left edge, then to the middle, at 1920x1080 | **PASS**: 0 px from the left edge / 0.0 px off the middle at the other five |
| Dragged at 1440x1080 by 163, 97 | **PASS**: moved by exactly that and stayed |
| Resized there: right edge wider, left edge, right edge as narrow as it goes, rows by the bottom edge | **PASS**: the other side stayed where it was on each release |
| Game restarted | **PASS**: same place and size, to 0.1 px (`T1615-after-restart.jpg`) |
