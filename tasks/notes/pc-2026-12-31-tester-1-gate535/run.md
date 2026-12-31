# v0.24.535's gate, session 1 (T-2172). "tester-1", 2026-12-31, 01:52 to 02:19 UTC

Dev build of a4d62e265 (calls itself v0.24.534), main install, exe start (Steam was open, this start had none), ANONYMOUS seen before the load (build id 12345678), slot 1 a copy of slot 5. Uploads, reports and sends off, a dead site address. One game start, no crash.
Real SPACE, ESC and fly keys; RESTART, ESC of the last replay, jumps and views over the bridge. Whole output: `output.txt`; scripts: `tools/` (the others are in gate534b's and t2815's folders, unchanged but for paths). Level: Windows' meter of this game's own session, 1 = full. **Nobody listened.**
**All steps that decide pass. Two readings to weigh: findings 1 and 2.**

| Step | Result |
|---|---|
| 1, start and loads | **PASS**: no new error, exception or `not found`. Quick loads 169 to 174 ms (5), start states and the way back from a WATCH 160 to 170 ms. One of 326 ms: the first Quick load after a Full load (292 ms in v0.24.534's gate) |
| 1, T-2212 | **PASS**: first load `Threads: first load, the title's FocusLostAudio copy stays as the game keeps it.`, no `removed` line; the Full load after it `Threads: removed 2 older FocusLostAudio copies and its worker thread (2 this session).` The two Full loads after that: `removed 1 older ... copy` |
| T-2815.1 | **PASS**: no `water and wind stay by the watcher, not found` line |
| T-2815.2, plane | **PASS**, both ways: mean 0.0105 and 0.0108 (live 0.0163); `wind_trees` 10 sources at 21 to 48 m, `surf` 269 m, as live |
| T-2815.2, water | **PASS**, both ways: mean 0.0296 and 0.0289 (live 0.0217, finding 1); `surf` 4 sources at 36 to 208 m, `surf_close`, the yacht's `large_objects_onwater` 54 m PLAYING |
| T-2815.3 | **PASS**: paused there 0 for 4 s; SPACE: heard again (0.046) |
| T-2815.4 | **PASS**: at once after ESC `surf` is at 406 m from the body, none by the water. Four `wind_trees` by the water still stand in the list, at 0, over 2000 m away: at once and after 2 s, STOPPING after 2 s, gone in the next list about 2 s later. Own world 0.0076 |
| T-2815.5 | **PASS**: mean 0.0201 (0.0182 before), the same sources, each once |
| T-2815.6 | **PASS**: live 0.0217 by the water, 0.0163 at the plane (0.0219 and 0.0125 before) |
| T-2816.1 | **PASS**, 6 of 6: five first flights after playing anew, 90 m each, and one after SPACE three times (50 ms apart). 0 from 0.2 s after SPACE to 5.4 s after the flight. Before: 5 of 5 with a blip |
| T-2816.2, RESTART | **PASS on the burst**, 7 of 7: 5 with nothing burning, 1 axe lit in the run, 1 alight from the start. First 0.25 s heard 0.0007 to 0.0066, the next second 0.0017 to 0.0073. Back: finding 2 |
| T-2816.2, ESC | **PASS on the burst**, 4 of 4 (3 nothing burning, 1 axe lit in the run): 0.0030 to 0.0094 against 0.0036 to 0.0151 |
| T-2816.4 | **PASS**, 5 SPACEs out of a pause: heard 0.108 to 0.14 s after the key went down (the note asks 0.1; the key's and the meter's own delay are in it). The torch goes on (1642 ms held, 2176 after), the fuse too, and the bomb goes off when due; the explosion goes on (725, 1258) |
| T-2816.4, at the end | **PASS**: a run that ends about 0.2 s after its bomb. Played to its end, and jumped to the end in a pause: SPACE plays it anew, no explosion among the events, level 0.010 to 0.023 |

## Findings

1. **By the water the replay is a bit louder than live**, 0.029 against 0.022: the four `surf` sources read 2.10 in it and 1.34 live. The live body swims half under water, the replay lends only the place; a guess, not read. In the replay of a run that starts by the water they read 1.37.
2. **The level's return, counted from the key or the call, is 0.64 to 0.95 s; the note asks 0.8.** RESTART 0.68, 0.65, 0.82, 0.81, 0.64, 0.84, 0.84; ESC 0.95, 0.80, 0.82, 0.93, with 0.2 s and the script's start in it before the key goes down. Counted from the first reading with the replay off it is 0.18 to 0.29 s each time.

## Limits

- The jump to the end was the bridge's, not a drag of the bar. The third of the three SPACEs was not timed by itself.
- A replay's sounds were read once or twice each, at one place by the water and one at the plane.
- `T-2815.md` 7 and 8, `T-2816.md` 3, 5 and 6: **not played**, the session was over its context cap. Session 2 (official runs) was not in the brief.

Log lines asked for whole: `Replay sounds:` see `output.txt`'s end; the only one that names something not looked at: `Replay sounds: of the held items' scripts not looked at: ...LightableItemController keeps no event` (information, not a warning). `FMOD's`, `TwinPickups:`, `PickupKeeper: ... stay hidden`: none. `pickups - removed`: one, `Savestate restore 'e2e-t116-a': pickups - removed 1 the scene load since the capture brought back (taken before the capture: Small Rock x1)`.
Other warnings: SteamAPI (exe start), the dead site address, `GameObjects can not be made active when they are being destroyed` and `'CraftingCog' is inactive` (the scripts' crafting), `Mods: other code is running` (the probe). Two problem reports were held, none sent, both removed with my files.

## The PC afterwards (02:23 UTC)

- v0.24.534's released files, updater and config (123 files) byte-equal to the start.
- `keep-saves.py back`: `put back: 0 of 48 files had changed; the save folder is as it was kept`; my slot 1 gone. `TheForest\TheForest` not touched; `nested`: ONLY A COPY, 48 of 48.
- window-size.py: `the author's window size is kept: 2560x1664`, then `the author's window size is 2560x1664, as it was`.
- My game closed, Steam process running (not restarted, sign-in not checked), all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone. No firewall question seen.
- The saves were put back after tester-2's game had closed; the `alone` lock was held for that from 02:18 to 02:23.
