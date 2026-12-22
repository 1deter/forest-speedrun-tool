# PC tester "tester-1", part 33, 2026-12-22

Goes on from `pc-2026-12-22-tester-1p/run.md` (branch claude/project-thread-57m04a, f0140ce7). Main install, Slot 1, 1920x1080 window, Dev builds, real keys and mouse unless a row says bridge. Spot zzt119w (saved start, 18 cannibals), `RecordActors = true`.

## Leftover babies after an early RESTART in a replay
Counts are `activeCannibals` / `activeBabies`, a fresh launch each.

| Build | RESTART at (replay's clock) | After each |
|---|---|---|
| main 7c61619f | about 4 s, 3 times | 18/0, 18/0, 18/0 |
| main 7c61619f | 0.91 to 0.92 s, 3 times | 1/4, 18/8, 1/8 |
| 66e82cc4 | 0.82 to 0.93 s, 3 times | 1/4, 18/8, 1/12 |
| f8207493 | 0.52 to 0.57 s, 5 times | 18/0 at 3 s and at 6 s, all 5 |

So both faults are on main, not new. On f8207493 "live enemies 18 hidden" each time and "4 member(s) of the rebuild before this one ... despawned" each time.

## Combined release branch f8207493
| Check | Result |
|---|---|
| Esc 0 and 0.3 s after WATCH, quick load start, spear and rebreather on | PASS 2/2: cancelled, 18 live (12 and 15 moving), both back (`shots/wa_all.jpg`) |
| Esc at 0 s, Full load start (`zzfl`) | PASS, one try. About 3 s after the cancel 0 enemies and nothing in hand, on the next look 18 and the spear |
| Normal end, spear and rebreather | PASS, 18 live, 8 moving. The replay waits on its last frame for Esc |
| Quick load (`restore`, bridge) during a replay | PASS: it ends, the loaded place and that state's lighter, 18 live, Esc then only pauses |
| Checkpoint (`RestartFromCheckpoint 0`, bridge) during a replay | PASS, 18 live |
| RESTART (bridge) 0.4 s after each of those two loads | PASS, 18/0 both |
| WATCH over the inventory, over the book | PASS both (`shots/wgh.jpg`): closed, stays closed; spear, rebreather, god mode, 18 enemies back; walks |
| Views off in Settings > GENERAL during a replay | PASS 4 of 5, see below |
| CIE_LowerRoom panels | PASS: 36 / 34 / 30 at 0.20 / 0.48 / 1.20 s, 36 after a seek back, Esc and a quick load |
| e2e `launch runmode`, run file alone, throwaway local site | PASS 2/2, enemy reader on, no error from it |
| Frame time in an official run | NOT measured alone. The log's 30 s line has loads in it (248.8 fps) |
| Full e2e, recording on by default, `RecordActors = false` | tester-2 has them, not run here |

- WATCH while a run is going is refused, "A run is going - finish or abort it first". A key press starts zzt119w's run, so the inventory and book rows start from `zzzn` (zone start).
- **Open, seen once:** zzpan (cave), RESTART of zzzn (surface), WATCH, window open over it for some minutes, Views off: 18 enemies switched back on, about 3 s later 1 left. Not again in 4 more Views off (one after 91 s with the window open), Esc after 107 s, TimeOfDay set to 325 with and without a replay, 2 more cave to surface tries. Only the failing case had the game's `ArgumentOutOfRangeException` (`List<GameObject>.get_Item`) at the cave to surface restore before it; a link is a guess. Not run on main.
- Once: `NullReferenceException` in the game's `getAnimatorParams.spawnDummy` at a RESTART. Enemies right after it.

## Timed, `alone` held, tester-2's game closed
- **Recorder, in one launch and one fight, on and off in turn** (`rcost.py 8 5`, 5 to 11 followed): 3.304 ms a frame on, 3.307 off; pair difference -0.003, sd 0.132; 32 frames over 10 ms in each. `SampleActors` mean 0.0069 ms, worst 0.10 (limits 0.05 / 0.3). `offchk.py`: the run's key count stands still while off.
- **Surface quick load** (`hitch.py zzt119w`), load done in ms:

| Build | Session | ms | Usual longest frame |
|---|---|---|---|
| f8207493 | fresh | 152, 167, 233, 170, 171 | 127 to 145, 206 in the slow one |
| main 7c61619f | fresh | 153, 166, 172, 170, 170, 173 | 128 to 148 |
| f8207493 | after about 15 minutes of tests | 233, 229, 230, 231, 241, 229 | 201 to 211 |

  The first load of a fresh launch has a frame of 245 ms on both. **To do: main after a long session**, before calling the slow one new.

## v0.24.489, the release's own files
Both DLLs match SHA256SUMS.txt; the tag is on 7c61619f. One start: v0.24.489, practice file loaded, 0 error lines, title and F2 window drawn, no Developer tab. The smoke e2e did NOT run: a release has no bridge.

## Handover, in this order (stopped at the 250k context cap)
1. Main 7c61619f, none started: the `ArgumentOutOfRangeException` (try cave to surface restores), T-1038, T-1042, T-1045, PR 112's plain `game launch` beside the copy, T-0978, T-1016, the Trees pool error, T-1036. Steps: `pc-2026-12-22-tester-1i/run.md`, handover items 3 to 6.
2. Quick load on main after 15 minutes of play; frame time in an official run. Both alone.
3. The vanished enemies above, on main too.

- Tools: part 32's set with these on top, all in `C:\Users\user\AppData\Local\Temp\claude\s\578043310736\scratchpad\t`. Change the session number in `back.py` and `e2e.sh`; `nc.py` / `m.py` use checkout `tester1-110` (f8207493, Dev, its bridge server and site built). `spots.sh` after `p119.sh`, then Reload; `mkcp.py` makes the checkpoint; `pan1.py` makes zzpan.
- A launch of the copy takes the focus: a click then goes nowhere.

## End
Game closed. The install has v0.24.489's own two files; config put back to the copy from the start. `runner.txt` from my game removed (local addresses only). Local site stopped. `game` and `alone` free. No upload, submission or tag.
