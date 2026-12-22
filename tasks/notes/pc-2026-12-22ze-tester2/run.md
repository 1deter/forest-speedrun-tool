# PC tester-2, 2026-12-22 from 11:37 UTC

Game copy 2, Slot 4, bridge and probe only, no keyboard or mouse. Follows `pc-2026-12-22zd-tester2`. Uploads off, speedrun.com key empty.

## Handover (stopped at the session's context cap)
Next, in this order:
1. PR 138, what is left: name tags with three really different runs; the dots and tags with Hidden where terrain or rock is in the way; a replay's line (WATCH, `Rep Watch <file> <spot>`) and an old recording; the line from far away on open sand (`far.py`: the walk hit a rock at x 1322, move the spot's z); dry rope / cave pictures looked at only at the start and once on the way.
2. PR 137: not started.
3. Full e2e on PR 138's head: not started.
4. Skinny test: not started. Fresh launch, `slot.py 4`, FIRST `call player GameObject.SendMessage NotInACave`, then `skinny.py <n> cap,restore,full 543 -240 46`.

State: game closed, lock game-2 free, config, spots and run folders as before this start, checkout fervent-mendeleev-2a2cd6 unbound. The copy holds the Dev build of PR 138 (d4094788). Saves backup `C:\ForestCopies\saves-backup-t28-start`.
Tools `C:\ForestCopies\t28\tools`, probe `t28\rprobe\R.cs` (last number 306, `ldr.py <n>`), output `t28\out`, my walked runs `t28\keep\runs28`, their spots `t28\keep\my-segments.t28.txt` (`spots.py` adds them; box sizes are half extents).
- **Real walking without a keyboard:** the bridge's `axis Vertical 1 <s>`, `axis Horizontal`, `hold Crouch <s>`, `press Take 4` at a rope. `select <spot>` first, or no run line is drawn.
- The scripts call the probe as `RD306`; a new number needs a `sed`. `stairs.py` builds the stairs again after each launch. Deploy through the PowerShell tool (from Git Bash the policy refuses it, and the old build stays in).
- Do not set `TimeOfDay` right before a picture: it goes dark for about 2 s.

## PR 138 (T-1149) at d4094788
**Height: PASS.** Real walked, wavy runs; the drawn comparison line sampled every 25 cm against the colliders under it. Before = PR 137's build (665d3f9b), the same recordings.
| Place | Before | After | Under the ground |
|---|---|---|---|
| Flat meadow | 2.35 m | 0.12 m | 0 |
| Crouched | 2.35 | 0.12 | 0 |
| Slope about 25 deg, up / down | 2.42 to 2.45 / 2.41 to 2.43 | 0.19 to 0.22 / 0.18 to 0.20 | 0 |
| Built stairs | 2.29 to 3.07 | 0.06 to 0.84 | 0 |
| Cave floor of bodies | 2.15 to 2.90 | -0.08 to 0.67 | 3.2 of 9.4 m, up to 8 cm |
| Swimming | 5.17 to 9.20 over the bed | 2.94 to 6.97 | 0 |
| Rope | on the rope | 2.23 lower, on the rope | 0 |

Failed line and finished own line on the meadow: 0.12 m too. The old PB from before the change (recorded on the 137 build) draws at the feet: these are old recordings. Recordings of older versions: NOT CHECKED.

**In the way during a run: PASS.** It no longer crosses the middle of the view; pictures at the start and twice on the way at each place.

**FAULT for the default setting: grass hides it.** Behind scenery = Hidden (the default): in the meadow's grass only short pieces show from the start pose, none beyond about 10 m; on the slope it is broken up; the finished own line and the failed line are nearly gone too. Faint: the whole line reads at the same poses (meadow, slope, cave). `lines-at-feet.jpg`; its "Before" row is the new build with `LineDrop` set to 0, so the dot there is already low. On open sand and over rocks the failed line reads with Hidden.

Dots: seen on the meadow, in the cave and in water with Hidden. Ghost marker (`GhostLook = Marker`): its post stands on the line, seen once with Faint. Flicker: none seen in single pictures while walking; no video was made.
