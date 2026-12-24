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

## Gate 5, T-2255 1 and 3, run `e2e-seamT`: PASS, one key press open
- WATCH, runner's eyes, paused at each second: the "eat" picture and its key are over the cooked piece from 1 to 4 s, gone at 4.6 s when the runner has eaten; then the fire's own key (C) as usual (`shots/g5-watch-1-to-9s.jpg`). Jump 12 s -> 3 s: back, once.
- Left at 12 s by ESC, RESTART, Quick load, and at the replay's end (46.7 s): each time the own picture and key are over the own cooked piece (`shots/g5-ways-out.jpg`). They go and come with the distance.
- Open: eating it with a real E. `alone` was refused (tester-2's game up); no real input sent.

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
