# PC tester "tester-1", 2026-12-23 23:27 to 2026-12-24 00:05 UTC: v0.24.500's checks, T-1771.md items 5 and 4 in part

Dev build of the frozen 4f14356a9 (calls itself v0.24.499), main install, 1920x1080, Steam closed, build id 12345678 read at the title, sends off, key and token empty. Follows `pc-2026-12-23-tester-1co`. Compared with the Dev build of v0.24.499 where a step failed. Stopped at the session's 250k context cap.

| T-1771.md | Result |
|---|---|
| 5: T-1588.md 21 | **PASS** |
| 22 | **NOT TESTED** |
| 23 | two fires side by side **PASS**; the raft **NOT TESTED** |
| 24 | small effigy, fire out by itself and lit again, noose broken 11 s after it sprang **PASS**; EffigyHead (did not burn in my run), skull lamp's light (none seen in the run either), sound **NOT TESTED** |
| 25 | **FAIL**, I-0890. v0.24.499 does the same. Skull lamp, raft, second load, unlit save **NOT TESTED** |
| 26 | **PASS** for the fire and the skull lamp that still stand |
| 27 | **FAIL** as worded, I-0891. v0.24.499 does the same |
| 4: T-1626-in-game.md 1 to 4 | **PASS** (1 by the log line only, the file's `bl` lines were not opened) |
| 8 | the figure **PASS** by eye; throw and tree hit **NOT TESTED** |
| 10, 12, 5, 6, 7, 9, 11 | **NOT TESTED** |
| item 3's T-1079 steps 7 and 8, the two map steps of 7, item 6, items 8 to 10 | **NOT TESTED** |

Neither failure is new in v0.24.500, by the same script on both builds for I-0890 and by like measurements for I-0891 (below).

## Item 5
Flames, smoke and light, seconds after the break, run against replay played at 1x:

| | gone in the run between | gone in the replay |
|---|---|---|
| Fire, FireRockPit, FireStand (`s18.py a`) | 1.0 and 1.8 | before the next look, 0.7 s apart |
| Fire beside another (`b23.py a`) | seen gone at 1.13 | 1.00; the other burns on in both |
| small effigy | 1.05 | 0.98 |
| Fire, fuel run out / lit again / broken | 0.99 / burns / 1.12 | 0.96 / burns / 1.02 |

Never twice; a jump back to before the break shows them burning. The small effigy has one particle object more in the replay (`FireEmbers`), small.

- **I-0890, a building that breaks and is brought back by a load is shown again about 1 s after the break**, not from the load on. `b25.py first`: fire built and lit in the run, captured, broken at 21.0 s, `restore` 6.6 s later. Run: no fire from +1.1 to +6.6 s. Replay: its two logs are gone at +0.3 and +0.8, there again from +1.2; its light stays on to +5.8, dark at +6.2, on from +6.6. Seen in `b23.py b` too. v0.24.499, same script: the same logs and light, plus the flames twice in the first second, which v0.24.500 cures.
- **I-0891, broken pieces are there twice for a moment**: the building stays drawn after its pieces fly. v0.24.500: cabin all 133 meshes for 0.1 to 0.28 s, stand 31 for about 0.1 to 0.2 s, noose 14 for 0.25 s. v0.24.499 (`dbl.py`): cabin 0.28 s, stand 0.04 s. `dbl.py` was not run on v0.24.500. In the run no piece is there twice. By eye at 1x I did not see it in the pictures. None was missing for a frame in the samples.
- **I-0892, maybe known:** a fire lit before the run and broken in it burns in the replay only if the watcher's own still stands. If it is gone from the watcher's world, the replay shows it dark. Not compared with v0.24.499.
- **I-0667 came back**, twice on this build (23:32:20 right after `s18.py a` ended its run, 23:46:30 in `b23.py b` as its replay was over) and once on v0.24.499, so it is not new. No run was lost. The log and the problem report hold only one frame, there is no longer stack:
  `ArgumentNullException: Argument cannot be null. / Parameter name: key | at System.Collections.Generic.Dictionary`2[UnityEngine.Mesh,UnityEngine.Vector3[]].ContainsKey (UnityEngine.Mesh key)`
- No FMOD_AnimationEventHandler exception in either log.

## Item 4, first person, metres between the run's camera and the replay's

| | paused median / most | played at 1x median / most | mean along the way |
|---|---|---|---|
| walk, stick .4 | 0.000 / 0.030 | 0.003 / 0.028 | +0.003 |
| run, 8 m/s | 0.051 / 0.170 | 0.060 / 0.408 | -0.004 / +0.034 |
| run in a tight circle | 0.055 / 0.184 | 0.051 / 0.181 | +0.007 / +0.001 |
| run and jump | 0.050 / 0.193 | 0.050 / 0.181 | -0.008 |
| off a roof, 13.9 m down | 0.030 to 0.037 / 0.930 | 0.045 / 0.203 | up +0.015 |

- No steady lead. Single samples go over the hoped-for 0.08 m. The place and the clock are read a frame or so apart, 0.03 to 0.05 m at that speed, which I did not separate out; the 0.93 is one paused sample of the first fall.
- v0.24.499, same script, running: median 0.80, mean 0.6 m along the way. So the change does what it should.
- Log: `311 body place(s)`.

## How to go on
- Order left: T-1588 22, the raft of 23, the rest of 24 and 25; T-1626 10, 12, then 5, 6, 7, 9, 11; T-1079 7 and 8; the two map steps; the restart last (tell the coordinator first); items 8 to 10.
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\409635819196\scratchpad`: copy, replace that id and `kind-kowalevski-224aff`, take your own `bak`. Also build the test CLI: `dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli`. Then as in 1co's run.md. `cam/cfg.py` there pointed at tester-2's game, mended.
- `b23.py a|b`, `b25.py first|pre`, `dbl.py x`, `cam5.py`: each loads the save itself, 1 to 4 minutes; run with `python -u`. `s18b.py` has 22's older way. `s7f.py` is a raft in the sea.
- `cell.py "x y z"` (for the map's unvisited cell) is written and **never run**; it needs `Mp1.dll` loaded and places inside Cave 5.
- An old run for step 10: `runs/newgame-e2e-new-game/20261223_005703_122.323.run.fpk`.

## End
Game closed, test save and captures out; config, plugins (v0.24.499's release files), patchers, saves and runner.txt compared equal to the start; window 2560x1664. Nothing sent. Steam is **closed**, as it was, for tester-2.
