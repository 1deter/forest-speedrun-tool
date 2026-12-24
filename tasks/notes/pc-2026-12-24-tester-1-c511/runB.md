# v0.24.511 candidate ee51e3fb7 (T-2110), start B, "tester-1", 2026-12-24, 22:58 to 23:26 UTC

Main install, Dev build with the practice file and the bridge, exe start with Steam closed, slot list ANONYMOUS, saves folder 0, sends off, site token and speedrun.com key empty, `RecordActors = true`, local site.
**Gates 2 and 5 pass. Gate 6 is open: over its limit with the lighter, see below. Gates 7 and 8 were not played** (the session passed the 250k context cap). No evidence was recorded on any task.

| Gate | Result |
|---|---|
| 2, the missing step | **PASS** |
| 5 T-2521 rest | **PASS** |
| 6 T-2520 | steps 1 to 3 played, **limit of 1.6 s missed with the lighter (1.77, 1.76 s)** and in a long session; steps 4 and 5 not played |
| 7 T-2502, 8 T-2331 | **not played** |
| 9 log | no exception in either start (up to gate 6) |

## Gate 2: Settings > Deaths > On death, 2560x1440, real mouse and keys
Value and arrow at the row's right edge, closed and open. The list opens under the row over its whole width, names at the label's left. Down twice lights the next rows, Enter takes the lit one, the mouse lights and a click takes. `g2-settings-dropdown.jpg`. Not compared with a picture of v0.24.510.

## Gate 5 (`tools/07_start_b.py` steps 5s, 5c, 5l)
- Finished run up, Decimals 0 to 3: all five columns follow at once, big time 2.31 / 2.31 / 2.31 / 2.306. Load-removed line comes and goes, nothing else changes.
- Decimals changed while the next run was on: the old run's kept times stayed the same, the new finish was right.
- From checkpoint 2: only the four rows it ran, right at each decimals (`g5-checkpoint.jpg`).
- Within 5 ms, timer and finish screen (`g5-level.jpg`): 3 ms faster green, 3 ms slower red, a best segment gold, level uncoloured; `0` and `0.00` without a sign, `-0.003`, `+0.003`, `-0.003`, `0.000` at 3 decimals.
  The comparison's splits were set by hand in the middle of the run (`tools/L1.cs.txt`), so that the differences were exact.
- Three plays of the checkpoint step failed on the header because the script restarted from a checkpoint that had no state (splits 0.5 s apart, "another savestate action is still running"). Not a fault of the build; the fourth play waits for the captures.

## Gate 6: seconds from the load's end to the world's stop
| Start | Worn | Lighter and axe | Only the axe | Empty hands |
|---|---|---|---|---|
| second, fresh, 6 loads | both | **1.77, 1.76** | 1.32, 1.32 | 1.27, 1.29 |
| first, after gate 5, 9 loads | both | **1.66, 1.62, 2.02** | **1.72**, 0.96, **1.74** | 1.36, 0.99, **1.86** |
| first, the 9 loads after those | nothing | **1.95, 1.99, 2.17** | **4.9, 2.02, 1.73** | 1.32, 1.35, 1.38 |

- Every line with clothes says `SnowShoes (worn), Warmsuit (worn)`, none `Equip refused`. The 2 s are gone: worn is no slower than bare.
- With the lighter the line says the hands came up 0.3 to 0.7 s later (0.5 and 0.4 s in the fresh start). T-2520.md step 1 expects that; the gate's 1.6 s does not allow it.
- **The game slowed with every Full load in one start:** a restart took 9.3 to 12.2 s, then 12.9 to 17.0 s; 5.9 to 8.2 s over the six of the fresh start. One frame of 0.5 to 0.9 s, growing the same way, falls in the measured time from the fourth load on. The 4.9 s has two such frames (0.85, 0.31) and is otherwise unexplained; its line is plain `Axe Plane.`
  Whether v0.24.510 slows the same way was not measured. Nothing else ran on the PC but the idle local site.
- After each load of the fresh start: hands as captured, one snowshoes and one warmsuit owned, both worn; the fur sleeve is on the arm.
- **Lighter's flame:** burning in the picture of the first start, worn and bare; **not burning** in the one picture of the fresh start, worn, load 1 (`g6-lighter-flame.jpg`, middle). One picture each; cause not looked for.
- Not played: step 4 (captured with both on, restarted with neither, and the other way round), step 5 (blueprint). Step `6x` of the script has both; it has never run.

## The e2e test category that showed NO RUN YET
Its one run file (packed) has a `runner` line, and the id equals `[Runs] LocalRunnerId` of start B's config. Start B's log has neither "own runs not read" nor "Could not read". The Runs tab itself was not opened on that category in this start.

## End
Config, plugins (v0.24.510's release files) and patchers equal to the start; borrowed Slot 1 removed, saves equal; 2560x1664, BorderlessWindowed true; game and local site closed, Steam running, `game` and `alone` free. Nothing was sent.

## Set up again
Scratchpad `...\s\277670562708\scratchpad`, as in run511.md *start B*. `sp10.py` puts the runs `e2e-hitC` and `e2e-burnB` in before the start (gates 7 and 8). `tools/07_start_b.py` goes to `tests/rounds/` beside `scripts/play-round.py`, `scripts/round_site.py`, `tests/rounds/` and `tests/e2e/08_first_move.py` of claude/project-thread-d9tmyp; then `play-round.py 7 --only 6x --by tester-1 --no-deploy`. Few loads per start.
`tools/ser.py <log.txt>`: the stall, the restart's length and the long frames of each load.
