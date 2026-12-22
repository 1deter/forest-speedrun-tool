# PC tester-2, 2026-12-22 from 10:58 UTC

Game copy 2, Slot 4, bridge and probe only, no keyboard or mouse. Follows `pc-2026-12-22zc-tester2`. Uploads off, speedrun.com key empty.

## Handover (stopped at the session's context cap)
Unfinished:
1. **Skinny test: not started.** Fresh launch, `slot.py 4`, FIRST `call player GameObject.SendMessage NotInACave`, then `skinny.py <n> cap,restore,full 543 -240 46`.
2. T-1177 (babies after early restarts) was not tested here; only seen: live counts below, on the head before it.
3. The freeze fault below, once fixed (the release after this one): `hopf.py <n> <tag> male` + `jump.py`, and the boss.

State: game closed, lock game-2 free, the copy's config put back byte for byte from this start's backup, spots and start states out, my 10 recordings deleted, checkout friendly-blackwell-8769f8 unbound. The copy holds the Dev build of f8207493. Saves backup: `C:\ForestCopies\saves-backup-t27-start`. Savestates left as found.
Tools: `C:\ForestCopies\t27\tools`, probe `t27\rprobe\R.cs` (last number 302, `ldr.py <n>`), output `t27\out`. New: `lost.py` (WATCH, then a restart / load at the replay's clock), `norep.py`, `stops.py` (sudden stops), `thr.py`, `dflt.py`, `rec.py`; `hopf.py` kinds `male` and `thr`; probe `Lo` kind `spot`, `Tr Bo true` (logs the boss). The boss: `SetCanLoad true` + `ForceLoad` on the SceneLoadTrigger of `EndgameEntrance/LoadEndgame`, `tp -398 -348 432 180`, `tp -398 -350 404 180`, 65 s, `bossrun.py`. For an 18-enemy start: `restore qlb26` at t19 long, `Rep Cap`; that start state is deleted again.

## T-1175 at 6124d84a: PASS (one fresh launch; the old head was not run in it)
Live enemies (probe: awake `mutantAI`), 10 s after. RESTART called by the probe (`RestartTarget`), not clicked.
| Case | At | Live | Wait logged |
|---|---|---|---|
| WATCH, RESTART, start of 18 | 0.80, 0.80, 0.86, 0.89, 0.93, 0.96 s | 18, 6 of 6 | none |
| the same | 0.11 / 0.41 / 0.67 s | 18 / 18 / 18 | 26 ms for 15 / none / none |
| WATCH, quick load of 18, start of 8 | 0.15 / 0.33 / 0.90 s | 18 / 18 / 18 (c8de7b84: 13, 13, 18) | 17 ms for 5 / 91 ms for 5 / none |
| no replay, restart, quick load of 18 after 0.3 s | twice | 18, 18 | 57, 60 ms for 15 |
| the same, state of 8 | twice | 8, 8 (was 7) | 41 ms for 15, 15 ms for 5 |
| plain restart alone | 3 times | 18, 18, 18 | none, "setup run" with no lock |
| WATCH, Full load, state of 5 cannibals | 0.41 s | 5, then 15 about 4 s later | none |
| Full load, no replay (control) | | the same: 5, then 15 | none |

`EnemyKeeper: waited 26 ms for 15 cannibal(s) of the setup before to despawn - this setup runs after them.` The "still there" warning never came.
**Not the replay's:** a Full load ends with 10 cannibals more than its state holds.

## Movement at 6124d84a, new recordings
Frames of about 26 ms once a second and 48 ms every 3.3 s made on purpose. A jump = a 33 ms step off by over 0.2 m.
- **Deer, rabbits: PASS.** 0 jumps in two watches, at most 0.14 m apart (was 1.03 m).
- **Running males, sudden stops: PASS** (nm1, nm2, th1). The jumps listed are where the live one itself moves as unevenly, or nearly. 27 stops of males: at most 0.30 m off, the 0.28 to 0.30 ones as the spawned males appear, the rest at most 0.19.
- **Thrown: PASS** for 4 blasts at 14 m (the game's own `Explosion`, called by the probe) on 2 males, alive after. Under 10.5 m it blows them to pieces: NOT CHECKED.
- **Boss: PASS at 7 to 50 ms frames** (watched once).
- **FAIL when a frame of 160 ms or more was recorded:** the copy runs straight on for the whole gap, then snaps back. Boss 0.8 to 4.59 m at 9 freezes (my screenshots and probe made them), a female 0.81 m at a 199 ms one (cause not known). Boss: keys at 1.794 s (21.9 m/s in x) and 1.962 s; live x -396.45 at 1.963, the copy at -393.44 at 1.938 and -396.46 at 1.964. The next key is in the file.

`thr-boss.jpg`: the blasts live and WATCH at the same time; the boss, her live pictures up to 0.25 s off their time.

## Recording on by default (release branch f8207493): PASS
Line taken out of the copy's config (not a whole new config, so uploads stayed off): `RecordActors = true` written back, "recording is on", a 6.0 s run near enemies has 125 enemy lines. `= false`: "recording is off ([Runs] RecordActors = false in the config file)", 0 enemy lines of 409. The same on 338bf46a: 121 lines (off not run there).

## Full e2e at f8207493: PASS, 7 of 7 journeys
Recording on by default (no line in the config). Slot 4, config values and git unchanged; the 7 tab pictures looked at. `runmode` ran with the practice file, so it checked that an official run is refused; the run file alone was NOT RUN.
