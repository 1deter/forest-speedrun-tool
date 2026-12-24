# v0.24.508 (T-2103), "tester-1", second session, 2026-12-24 from 17:21 UTC

Goes on from `pc-2026-12-24-tester-117/run.md`: same install, Dev build of 5952af4f4, saves folder 0 (slot list says ANONYMOUS, looked at before each load), slot 1 borrowed, sends off, keys empty, `RecordActors = true`.

## Gate 2's rest: PASS

| Part | Seen |
|---|---|
| In Cave 2 (`zz-c` paused at 32 s, runner's eyes) | A red bird held 1.5 m before the camera is not in the picture; no pixel differs by more than 40 from the picture without it, also brightened 12 times (`shots/g2-cave-brightened.jpg`, left with, right without). The game itself switches the watcher's birds off in a cave, so I switched this one on by hand. No control picture in the cave |
| Before sky, before fogged trees | Not drawn, no outline; the control (`e2e-burnB`) shows the bird at the same places (`shots/g2-sky-fog-water.jpg`, left hidden, right control) |
| Before water | No hole or outline seen, but the bird was not in the control's picture either (its renderer read not visible): **no control** |
| RESTART from a WATCH (over the bridge) | 19 of 19 animals with the same renderers and materials, `19 live animals are drawn again`, a crow is drawn |
| Quick load from a WATCH | 20 of 20 the same, a bird is drawn (`shots/g2-restart-quickload.jpg`) |
| Title from a WATCH (scene load over the bridge, not the menu), then a load | `20 live animals are drawn again`; after the load a goose is drawn (`shots/g2-title-load.jpg`) |

"Own materials at the end of a frame" stays failed (first session), not measured again. No exception in the log.

## Gate 3, `e2e.py`: PASS
Whole suite 7 of 7 (launch, restart, timed, restores, tabs, runmode, inventory_fps); `launch` and `runmode` with the run file alone 2 of 2. Against a throwaway local site, exe start.

## Gate 5, T-2255 1 and 3, run `e2e-seamT`: PASS
- WATCH, runner's eyes, paused at each second: the "eat" picture and its key are over the cooked piece from 1 to 4 s, gone at 4.6 s when the runner has eaten; then the fire's own key (C) as usual (`shots/g5-watch-1-to-9s.jpg`). Jump 12 s -> 3 s: back, once.
- Left at 12 s by ESC, RESTART, Quick load, and at the replay's end (46.7 s): each time the own picture and key are over the own cooked piece (`shots/g5-ways-out.jpg`). They go and come with the distance.
- Real E held 1.2 s: the own cooked piece is eaten after a RESTART without a replay and after a replay left by ESC alike (2 pieces -> 1, `shots/g5-real-key.jpg`). Held 0.4 s it was not eaten (after a replay; not tried without one).

## Gate 6, T-2296 step 7 with T-2298
Fire at 566,896. Start states `zz-f1` (one raw lizard, 3.0 s old) and `zz-f2` (that one at 9.3 s and a raw cod at 2.8 s). Place and turn read from the pieces 1 s and 5 s after the load, against those at Take (`g6.py`). Pictures: `shots/g6-food.jpg`.

| Before the load | Put on anew | Off after 1 s and 5 s |
|---|---|---|
| RESTART, still raw (twice; once with a second piece on, which goes) | 0, same piece | 0.00 cm, 0.00 degrees |
| RESTART, piece gone (removed by the bridge, not eaten) | 1 | 0.00, 0.00 |
| RESTART, cooked (26 s) | 1, raw and 3.0 s old again | 0.00, 0.00 |
| Full load | 1 | 0.00, 0.00 |
| Two pieces, both gone, RESTART | 2 | 0.00, 0.00 each |
| The same again, both still raw | 0 | 0.00, 0.00 each |
| RESTART, burnt (91 s) | 1, raw and 3.0 s old again | 0.00, 0.00 |
| Two pieces, Full load | 2 | 0.00, 0.00 each |

PASS. No exception.

## Gate 8, the seam, run `e2e-seamT` (records animals): PASS
Both own pieces removed, Quick load (`2 put on anew`, 0.00 cm off), WATCH, 3 s -> 12 s -> 3 s -> 12 s, FREE CAM at the fire at 12 s, ESC, Quick load again. Pictures `shots/g8-seam.jpg`, in that order; a blue bird of the watcher's is held 1.8 m before the camera in all but the two FREE CAM ones.
- In the replay: 20 live animals not drawn, the bird in none of the four pictures; the "eat" picture only while the runner's piece is there, once; none in FREE CAM at 12 s.
- After ESC and after the second Quick load: 20 of 20 animals with the same renderers and materials, the bird drawn, picture and key at the cooked piece, both pieces 0.00 cm off.
- Log: the usual lines only.

## Gate 4, frame time: NOT DONE, no verdict
One pass of the new build only, `e2e-hitC`, free camera at 690,110,-693, five windows of 5 s: mean 2.87 to 3.13 ms, worst 35 ms, about 1.7 kB a frame (the bridge's own share in it).
**It doesn't count:** the animals ran off (2 of them left within 75 m at the end, 20 in view are asked for), and v0.24.507 was not measured. `g4.py` now puts 24 down before each window and counts those in view before and after; it stopped at its first count: `view()` reads `live/g4v.an` before the probe has written it (wait longer than the 0.3 s recording, or see when `An6.Rec` writes).

## Gate 7, Release files: NOT BEGUN, a save for it is ready
`slot-vault` in the scratchpad: a game save made in slot 1 of folder 0, standing at the vault door with the keycard, for a Continue with the Release files (they have no bridge), then a real E. Not loaded yet, so not proved.

## End
v0.24.507's release files, config, patchers, saves, `runner.txt` and `steam_appid.txt` compare equal to the start; my game and local site closed; locks `game` and `alone` freed; window 2560x1664 in the real registry, read back; Steam running. Real input: only E, under `alone`. Nothing sent to speedrun.com or the live site.

## Set up again (gates 4 and 7, PC alone)
Scratchpad as in `pc-2026-12-24-tester-117/run.md`, tools in `t/tools`.
1. Locks `game` and `alone`. Copy `slot1-out` to `0\SinglePlayer\Slot1`. `bash tc.sh http://127.0.0.1:9`; `python cfg.py set Runs.RecordActors=true`.
2. Spots and runs into the config BEFORE the start (a run put in later is not read; the suite deletes `e2e-*` runs): copy 2's `segments/e2e.txt` as `zz-e2e.txt`; `t70/un/e2e-hitC_..._86.776.run` into `runs/e2e-hitC/` as `20261224_085808_86.776.run`, without its `runner|` line.
3. Gate 4: `bash g4one.sh dev508 508a`, `dev507 507a`, `dev508 508b`, `dev507 507b`. It loads slot 1 by itself, and only if ANONYMOUS and the build id look like in `slref.jpg` (`slot.py`).
4. Gate 7: `slot-vault` in place of `slot1-out`; `rel508`; the three old keys of T-0816 list 4 `true` in the config.
5. Real input: move `NOINPUT` away for that one script only, then `touch NOINPUT`.
6. End: close the game, `python restore508.py go`, move `Slot1` out of folder 0 by hand, `setreal.ps1`, free the locks.
