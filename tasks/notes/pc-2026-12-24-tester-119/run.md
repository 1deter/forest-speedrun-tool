# v0.24.508 (T-2103), "tester-1", third session, 2026-12-24 from 17:50 UTC

Goes on from `pc-2026-12-24-tester-118/run.md` (branch claude/project-thread-bki98h): same install, scratchpad and tools. Dev build of 5952af4f4, saves folder 0 (slot list says ANONYMOUS, compared before each load), slot 1 borrowed, sends off, keys empty.

## Gate 4, frame time: PASS
WATCH of `e2e-hitC` at x1, free camera at 690,110,-693, 1920x1080, no other game. A fresh start for each pass, in the order below. 72 animals put down at once and 24 more before each of 4 windows of 4 s (the pool gives fewer); 20 to 37 of them in the camera's view, counted before and after each window by the same probe in both builds (`tools/g4s.py`, `Gv1.cs.txt`).
v0.24.507 = the Dev build of its tag (`t/dll/tag507`). `dev507` is an older one that calls itself v0.24.506: not used.

| Pass | Mean ms, four windows | Mean | Worst frame |
|---|---|---|---|
| 507 a | 3.38 3.87 3.81 4.02 | 3.77 | 10, once 43 |
| 508 b | 3.38 3.97 3.95 3.99 | 3.82 | 10, once 38 |
| 508 c | 3.49 4.31 4.39 4.35 | 4.14 | 14 |
| 507 b | 3.48 3.80 3.64 3.91 | 3.71 | 11 |

- v0.24.508 is 0.24 ms a frame slower on average (3.98 against 3.74); its slower pass against 507's faster one: 0.43. The limit is 0.5. The two 508 passes differ by 0.32 between themselves, so the size of the difference is not sure. 507's second pass also had fewer animals in view (20 to 27, the others 23 to 37).
- Memory made: 0.3 to 2.3 kB a frame in both (it includes the bridge's own share).
- Pictures `shots/g4-pair.jpg`: 507 above, the animals drawn; 508 below, none.
- An earlier pass of 508 with the old script (animals growing from 12 to 40): 2.85 to 4.16 ms, not in the table.

## Gate 7, T-0816 list 4 and the last point of list 3: PASS
a, b, d and the doors: own Release build of 5952af4f4 (`rel508`), real clicks and a real E, times read from a film of the window (about 12 pictures a second). c: the **Dev** build over the bridge, because the Release files have no way to read values.

| Files | Continue, click to world | Vault door | Log |
|---|---|---|---|
| Run file alone | about 12 s | still for 4.59 s | no background line |
| Both, row off | about 8 s | no stretch of 0.4 s without a change | `the save load's 0.5 s wait runs at full speed`, `endgame loaded in the background in play` |
| Both, row on | about 12 s | still for 4.59 s | neither line |
| Both, row off again | about 8 s | no still stretch | both lines again |

- **a.** Three old keys `true`: each `the saved 'on' of '...' is dropped`, all gone from the config, no patch line for them. No row, also with `GameLoadTimes = true` (`shots/r4.jpg`). The next two starts had no such line (both files in; a second start of the run file alone was not made).
- **b.** Three `on.` lines; the row is there, off, label, tick and tip whole, like its neighbours (`shots/r9.jpg`, `r10s.jpg`). Looked at in 1920x1080 at the text size in the config only: **other text sizes not looked at**.
- **c.** Three Full loads each, row off and on: health, held item, enemies, buildings, place and the picture at control are alike (`shots/c7all.jpg`, `c7cav.jpg`). Off is 5 to 7 s shorter. Enemies on the surface go from 12 at control to 16 to 25 two seconds later, both ways.
  - The state `zz-cave` (rows 3 and 4 of `c7all.jpg`) is at a cave's mouth, outside; `zz-cav` is the real one, in Cave 5 with the plane axe in hand. The pickups count in the script stops at 100, so it proves nothing.
  - A death that reloads the save (`OnDeath = ReloadSave`), once each way: 100 health, same place, 28 buildings, 12 enemies (`shots/dies.jpg`).
  - The film crew's tape (`TapeSticky`), taken before the capture: gone after a Full load, both ways. After a Quick load it is there for a moment and gone when looked at 4 s later (`removed 1 that appeared late`), both ways.
  - Three Quick loads near buildings: 28 buildings, 0 problems, no exception.
  - Continue, then Take and Quick load at once (T-2299): no `removing story-spot pickups failed`.
- **d.** The row on: two `off.` lines and `load times as in official runs on.` at once; off: both back without a restart. The value survives a restart (`shots/r19s.jpg`).

Seen besides, **not new**: the second Continue of a process, after the vault door and the title, logs `NullReferenceException at UnityEngine.Component.GetComponent[Renderer]`. With the row on and off, and in the released v0.24.507 as well (once each).

## End
v0.24.507's release files, config, patchers, saves, `runner.txt` and `steam_appid.txt` compared with the start; game closed; window 2560x1664 in the real registry, read back; Steam running. Nothing sent to speedrun.com or the live site.

## Set up again
As in `pc-2026-12-24-tester-118/run.md`. For the Release files: `bash rel7.sh [run]`, then `rk.py` (NOINPUT away for that one script). The game's `slot-vault` works: a Continue stands at the door with the E showing.
Left to do: tag v0.24.508 once the coordinator sends its commit (denis's standing go for tags: his message of 2026-12-13).
