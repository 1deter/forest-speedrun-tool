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
