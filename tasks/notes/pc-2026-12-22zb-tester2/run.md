# PC tester-2, 2026-12-22 from 10:13 UTC

Game copy 2, Slot 4, bridge and probe only, no keyboard or mouse. Follows `pc-2026-12-22za-tester2`. Uploads off, speedrun.com key empty.

## PR 133 at c348000e (main 7c61619f already in it; both DLLs carry `c348000e`)
- **T-1139: PASS with one gap.** Three loads from the title (Slot 4), every frame logged (`ld-pr133.txt`, `t1139.py`).
  - 0.1 s and 3 s after the player exists, loading screen up: refused 6 of 6, "the game's loading screen is still up". Each load ended as normal (screen gone 13.4 to 14.7 s on the log's clock, player at the slot's place), and a RESTART after it worked, 3 of 3.
  - During the load from the title with the scene load running: refused (1 of 1).
  - **GAP: right after the slot is picked, NOT refused, 2 of 2.** The loading screen is up from f1229, `LevelLoadingOperation` is null until f1236 (0.36 s; 0.37 s and 0.18 s in the other loads). The slot's first frame takes 1.85 s, so a key pressed in that freeze would land here too (not tried with a key). The RESTART is accepted: "restoring its start state in place", then `with load failed: the title screen's load buttons were not found`, and **START STATE NOT RESTORED, teleported only** stands over the loading screen (`pr133-title-gap.jpg`). The load itself still ended as normal and the player was NOT teleported.
- **T-1140: PASS.** Start holds the axe; spear in hand, inventory open, WATCH: inventory closed, axe in the replay, spear 3 s after leaving. Log: `hands put back - the right hand emptied, Spear (equipped)`.
- **T-1141: PASS, both ways.** Start with rebreather and suit in the bag, neither worn. Rebreather put on, WATCH 3.4 s, left: on, UseRebreather True. In the sea after it: rebreather air 296.1, 3 s later 293.0, lung air 25 throughout. Reverse, start with the suit worn, taken off, WATCH, left: off, ColdArmor 0, model off (in the replay ColdArmor 1).
  - Only a log wording: `taken off: taken off, not worn at the capture: item 299`.
- **T-1142: PASS.** Left by a probe on the replay's clock (`RD<n>Lv Arm`). At 0.20 s twice: the start's own axe equip was logged AFTER the replay was off, the spear came 0.31 s after leaving and stayed for the 5 s watched. At 0.51 s: the same. 0.20 s is the first frame the probe saw, earlier was not possible.
- `pr133-hands-worn.jpg`: spear | inventory | replay | after (1140); rebreather on | after | in the sea; suit after.
- **e2e --smoke: PASS, 2 of 2** (slot, config values and git unchanged).

## T-1017: the start dialog cannot be skipped by arguments
`t1017.py`, 9 s each: no arguments, `-screen-width 1920 -screen-height 1080 -screen-fullscreen 0`, and the same with `-popupwindow`. **'TheForest Configuration' came every time, at 3.1 to 3.2 s**, and stayed. BepInEx's log was not written while it was open, so the plugin is not running yet and cannot press Play itself.
