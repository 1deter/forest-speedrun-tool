# I-1197: why the yellow-door house is 1.35 times too large

2026-12-24, tester-2, copy 2, 54f640de1 (Dev build), 1920x1080. New run `e2e-blueprints-131835`, the shelter at 650, -693, recorded and watched in the same game.
Picture `shots/2026-12-24-i1197-house-505.jpg`: top the run, bottom the replay, at 5, 9 and 30 m. The house was up at 5 m only this time.

## The cause: found, live and in the IL

**`UiFollowTarget` multiplies the card's distance by `Screen.height / _baseMonitorHeight` when `_scaleDepthByMonitorHeight` is on.** We do not read that switch.
It does so after the clamp between `_minDepth` and `_maxDepth` (and after `MasterDepthRatio` 1 and `MasterDepthOffset` 0). Here 1080 / 800 = 1.35, so 2.75 becomes 3.7125.

| At 5 m, paused at the same moment | The run's own card | Our copy |
|---|---|---|
| Distance from its camera | **3.712494** | **2.750000** |
| Scale (`lossyScale`) | 0.002778 | 0.002778 |
| Camera's field of view | 60 | 60 |
| Place on the screen (0 to 1) | 0.487091, 0.481461 | 0.487482, 0.481070 |

3.712494 / 2.75 = 1.35: the whole fault. The place is right to under 1 pixel; the door looked lower because the card grew about its own middle.
At 800 lines the two would be equal, on a taller screen the fault grows (1440 lines: 1.8). Worked out, not tried at another size.

**Two cards of 47 have the switch on**, read from every `UiFollowTarget` in memory: `Buildings/HomeWidget Horizontal` and `Buildings/FlagWidget`, both 800, 2.75, 2.75. All the others have it off, which is why the key prompts are right.
So the fix is: read the switch and the base height with the other fields, and multiply by the watcher's own `Screen.height` at drawing (the picture is drawn on the watcher's screen). Nothing new to record, old runs come right too.

## The questions
| | Answer |
|---|---|
| 1a, 2a | The same with the house up (5 m), off (9, 30 m) and right after the load: `_minDepth` 2.75, `_maxDepth` 2.75, `_viewportOffsetWorld` 0, `_verticalOffsetRatio` 0, `_worldOffset` 0. Class `TheForest.UI.UiFollowTarget`. Only `_target` changes (none before the first house) |
| 1b, 2b | The same: H 1, `lossyScale` 0.002778; every parent 1 but `HUD_Ngui` 0.002778 |
| 1c | At 5 m z 1336.498 in E's own units, x 0.002778 = 3.7125; E's field of view 60, `lossyScale` 0.002778. At 9 and 30 m the card is off and keeps its last place |
| 1d | At 5 m 0.487187, 0.481205, 3.844: the target is 3.84 m off, the clamp makes it 2.75 |
| 3a | `localPosition` -0.070693, -0.060112, 2.75; scale 0.002778; camera 60 |
| 3b | `Near` 2.75, `Far` 2.75, `Screen` 0, `Drop` 0 |
| 3c | The watcher's own card is the same as in 1a and 1b |
| 4 | No picture taken. The holders' cards have the switch off |

9 m in the replay: the house was not up in the run there, so nothing to compare; the 5 m pair and the read of all 47 settle it.
Tools: `pc-2026-12-24r-tester2/tools` (`Ph1` reads the card and our copy, `Ph2` lists every follower, `hc.py` the run, `hr.py` the replay).
