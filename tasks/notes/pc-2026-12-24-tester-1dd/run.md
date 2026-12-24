# PC tester "tester-1", 2026-12-24 08:25 to 08:50 UTC: v0.24.504's gates, second part (stopped at the 250k context cap)

Main install, Dev build of f3e457d8e (calls itself v0.24.503), folder 0, borrowed Slot 1, 1920x1080. Key and token empty, sends off, site and
updates on local servers only. **How:** most lines went into the command line over the bridge (`b.py`: its own Type and Enter, no real input);
"real" below = real keys or mouse, in two `alone` windows (08:42:03 to 08:43:08, 08:43:34 to 08:45:02).

## Fault: I-1172
DELETE's box open, `/`, a command, ENTER (real, 2 of 2): **the box takes the ENTER, the spot is deleted, the command does not run** and its line stays open.
Typed `edit Type one` and `hud speed`. The tab's keys (`MenuKeysOutsideWindow`) are read before the line's. That code is the same in v0.24.503, so not new by reading;
not run there. CLEAR TIMES, Updates' restart and switch boxes have the same path by reading, not tried.

## Results
| Task | Result |
|---|---|
| T-2197 open question | not a bug: this config has Restart on **R**, so F7 does nothing. Real R after `duplicatespot` goes to the copy, with its `Restart` line |
| T-2197 1 | PASS with letters in Find, ONLINE open, the group folded; **FAIL with DELETE's box open** (I-1172) |
| T-2197 2, 3, 5 | PASS, also after a game restart; a full run isn't offered; a downloaded spot duplicated |
| T-2197 4 | PASS; real ENTER held 2 s: nothing more, the next ENTER saves; at the title `load a game first`. A full run's refusal not tried |
| T-2197 6 | PASS; `its zones are being edited` refused (real) |
| T-2195 1, 2 | PASS. The test spot's made-up save can't be restored (`START STATE NOT RESTORED`), so "loads it" was seen as a teleport only |
| T-2195 3 | PASS; "No downloaded spot" not seen, the install has downloaded copies |
| T-2195 4, 5, 6, 9 | PASS on the local site. The tick after the send: my gateway served a fixed list at first, so it was seen only after I made the plugin ask again (`WebInvalidate`) |
| T-2196 1, 7 | PASS |
| T-2196 3 | PASS, 12 items refused; but **at the title, fresh start, `hud ro` lists new items**. The note says none; not looked into which is meant |
| T-2196 4 | PASS (paint, timing) |
| T-2196 5 | PASS. 6: real shift + F6 aborts, `w` and `mouse 0` as said. **Keypad 5 open:** bound, but the real press did not abort; Num Lock was off, so likely the test's |
| T-2198 1, 2, 5, 6 | PASS; real ENTER held 2 s: no restart; Esc: nothing changed. In a run and by mouse not tried |
| T-2198 3 | PASS as far as the box (held ENTER, over Updates open, `tool practice` refused). **Left: let go, ENTER: it switches** (restarts through Steam: denis's saves folder, load nothing) |
| T-2230 7, real ESC | PASS in Cave 5's door, the way in, 0.6 and 2.0 s after Take: `off - Esc`, back at the door outside, in caves False, axe back, walks. Not the way out. At 2.0 s one `ArgumentOutOfRangeException` as Cave 5's scenes unloaded: like I-0972, the game's own |

## NOT done
- T-2194 1 to 3, 8 (run file alone; `t/gw/cats.off` has made-up categories, it needs one with several difficulties and one with one).
- T-2198 3's switch, 4 (a practice file that does not load). T-2196 6 keypad 5 with Num Lock on.
- `e2e.py` whole; `launch` and `runmode` with the run file alone.
- ALONE steps (item 12, T-2154 2), after the coordinator's word.

## How to go on
Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\457014384553\scratchpad\r`: copy it without `bak`, replace `457014384553` and `focused-hertz-f94918`; the rest as in
`../pc-2026-12-24-tester-1da/run.md`. New in `t/tools`: `b.py` (`B("line","pic",twice=True)`), `alone.sh <wait s> <cmd>` (takes `alone`, sends nothing if refused, frees it),
`w1.py`, `upd.py` (local release on 8765, `../upd/mode.json`; config `Network.DevUpdateBaseUrl`). After a test download remove `plugins\*.pending` before the next start.
A local send rewrites `%APPDATA%\ForestOverlay\runner.txt`: put it back from `bak`.

## End
Game closed, local servers stopped, locks free. Plugins (v0.24.503's release files), config, patchers, `steam_appid.txt`, saves and runner.txt equal to the start; borrowed save out;
2560x1664 set in the real registry; Steam left running. Nothing sent outside this PC. New id: I-1172.
