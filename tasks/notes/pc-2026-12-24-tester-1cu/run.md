# PC tester "tester-1", 2026-12-24 from 01:52 UTC: v0.24.501, T-1772.md item 3, then T-1710.md part 2

Main install, frozen 93f7075f4, Dev build (calls itself v0.24.500), exe start, Steam closed, build id 12345678, 1920x1080. Sends off, key and token empty in
the test config. Follows `pc-2026-12-24-tester-1ct`. Cave 5 door on foot, switch 20 on, 30 off, `SpikeMs 20`.

## T-1713
| Step | Result |
|---|---|
| 2, nothing left behind | **PASS**, 3 entries. A clean-up by hand 10 s after the door frees 0 textures, meshes, materials, clips, objects; native memory 0 to 1.9 MB, private MB 0 to 2.4 |
| 2, can the measurement see a leak? | Yes: with the clean-up skipped (switch 30 on) the same one by hand frees 138 textures, 171 meshes, 77 materials, 17 clips, 666 objects, 13.3 MB |
| 1, one frame an entry | **FAIL in 5 of 11 entries**: two frames of about 368 ms, 2 frames apart, no `merged` line. The other 6 have one (366 to 447 ms) with `merged into the one running`. v0.24.500: two frames in 3 of 4. No `one more` line in either |
| 3, exits, a Quick load | **PASS**: private MB after three exits 2698, 2706, 2697; a savestate restored in place from the cave door: no exception, 2689 before and 2679 after |

- Two frames, the entry whose log I read: the game's first clean-up (`GreebleZonesManager.DelayedCleanUp`) was over when `SceneUnloadInCave.DelayedCleanUp` asked for the
  second, so nothing was running to merge into. Both are the game's own.

## ArgumentOutOfRangeException at the door: the game's own, in both versions
At the first entry after the game's start and load, not at the later ones: v0.24.501 2 of 2 starts, v0.24.500 1 of 1, the same stack. `unity.log` has the same line from
v0.24.486 on 2026-12-21 23:29:25. The plugin's logs keep only the first line of a stack; this whole one is from a log hook of mine (`exc.sh`, `Mem1.cs.txt`):

```
ArgumentOutOfRangeException: Argument is out of range.
Parameter name: index
System.Collections.Generic.List`1[UnityEngine.GameObject].get_Item (Int32 index)
mutantController+<updateCaveSpawns>c__Iterator4.MoveNext ()
UnityEngine.SetupCoroutine.InvokeMoveNext (IEnumerator enumerator, IntPtr returnValueAddress)
```

No method of the overlay is in it. Not checked: the game without the overlay.

## T-1710 part 2: collections while a run is recorded (`rm.py`)
Alone on the PC, Steam closed, `t28 flat`, 60 s of swings, turns and steps by the clock, four cannibals spawned awake before each restart, earlier ones killed first.
Each row's build in a fresh start. Whole `Run memory` lines:

| Run | Line |
|---|---|
| v0.24.501, tracker on, 1 | `63.9 s, heap 342.8 to 363.9 of 377.3 MB, GC x0; 269 KB/s, 16.8 MB: the game and the rest 10.5, packing 5.3, the runner 0.3, icons over buildings 0.2, enemies, kept 0.2, enemies, read 0.1, buildings 0.1, sounds 0.1, 11 small.` |
| 2 | `63.7 s, heap 369.5 to 333.6 of 377.3 MB, GC x1 at 38.6 s (7.0 MB after the start); 193 KB/s, 12.0 MB: the game and the rest 10.6, packing 0.5, the runner 0.2, enemies, kept 0.2, icons over buildings 0.1, enemies, read 0.1, buildings 0.1, item cards 0.0, 11 small.` |
| 3 | `63.5 s, heap 336.9 to 345.5 of 377.3 MB, GC x0; 173 KB/s, 10.8 MB: the game and the rest 9.8, packing 0.3, the runner 0.2, enemies, kept 0.1, icons over buildings 0.1, buildings 0.1, 13 small.` |
| v0.24.501, tracker off, 1 to 3 | `63.4 s, heap 400.4 to 357.3 of 409.0 MB, GC x1 at 39.7 s.` / `63.8 s, heap 361.5 to 373.2 of 409.0 MB, GC x0.` / `63.6 s, heap 377.9 to 392.1 of 409.0 MB, GC x0.` |
| v0.24.499, tracker on, 1 | `63.4 s, heap 415.0 to 429.1 of 441.0 MB, GC x0; 216 KB/s, 13.4 MB: the game and the rest 11.6, item cards 0.9, the runner 0.3, packing 0.3, buildings 0.1, enemies, kept 0.1, enemies, read 0.1, 11 small.` |
| 2 | `63.8 s, heap 434.8 to 362.3 of 441.0 MB, GC x1 at 28.0 s (5.9 MB after the start); 251 KB/s, 15.7 MB: the game and the rest 14.6, the runner 0.3, enemies, kept 0.2, packing 0.2, enemies, read 0.1, buildings 0.1, sounds 0.1, 11 small.` |
| 3 | `63.6 s, heap 366.5 to 378.1 of 441.0 MB, GC x0; 222 KB/s, 13.8 MB: the game and the rest 13.0, the runner 0.2, packing 0.2, enemies, kept 0.1, enemies, read 0.1, buildings 0.1, item cards 0.0, 11 small.` |

| | v0.24.501 | v0.24.499 |
|---|---|---|
| Collections, three runs of 60 s | 1 with the tracker on, 1 with it off: 0.3 a minute | 1: 0.3 a minute |
| A collection's frame | 108 ms, 103 ms | 104 ms |
| KB/s | 269, 193, 173 | 216, 251, 222 |
| ms a frame, tracker on | 2.930, 2.885, 2.954 | 2.899, 2.967, 2.904 |

- The recording's own part without `packing` is 1 MB or less a minute in every run but v0.24.499's first (item cards 0.9). Run 1's `packing 5.3` on v0.24.501 came once; not looked into.
- The heap holds more before a collection at some times than others, so three runs say no more than "no more collections than before".
- `Replay sounds: watching the game's sounds.` in all three starts; it names no call left to reflection.
- Kinds of sound, by the run files (two kept of v0.24.501 tracker off, three of v0.24.499): 23 in both; only v0.24.501 five (cannibals climbing a tree, landing, breathing);
  only v0.24.499 two (`mutant_scream`, `mutant_threaten_player`). All are cannibal sounds that hang on what they did. The WATCH's sounds and loops: **NOT TESTED**.
- One `NullReferenceException ... at wormHealth.Die ()`: from my console command that kills all enemies. No `playFMODEvent` exception.

### The six minutes across the map, v0.24.501, tracker on
`372.0 s, heap 387.4 to 366.0 of 392.4 MB, GC x2 at 12.6 s (4.7 MB after the start), 222.1 s (59.2 MB after the last); 226 KB/s, 82.1 MB: the game and the rest 78.1, the runner 1.4, item cards 0.9, packing 0.4, enemies, kept 0.3, bodies 0.2, sky 0.1, enemies, read 0.1, buildings 0.1, sounds 0.1, sounds, as they start 0.1, 8 small.`

- 2 collections in 6.2 minutes, 0.3 a minute; frames of 101 ms and, by the time it fits, 179 ms; 2.886 ms a frame. The recording's own parts together about 4 MB in 372 s.
- The runner went about 575 m west (650 to 75), then moved to and fro among rocks there, stuck 14 times: less than a run across the whole map. Not run on v0.24.499. No exception.
- Two earlier tries ended early in the spot's end box (2.4 s and 11.7 s); its end was moved to 300 m height for this one.

## Not done
- T-1710 part 2: the WATCH's sounds against the run. T-1670.md short step 6, T-1551.md step 10 (frame time near 20 or more buildings).
- The tag v0.24.501 (main 834d9e9ca): the push was blocked by auto mode, nothing was tagged. After it T-2091, the smoke: v0.24.500 updates itself, RESTART TO INSTALL with
  `steam_appid.txt` put aside, a timed spot, WATCH, ESC, the log; leave v0.24.501 installed. Then v0.24.502.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\800718688494\scratchpad`: copy it without `bak`, replace that id and `funny-rubin-7e44bf`, take your own `bak`.
  `dotnet build tools/BridgeMcp -c Release` once per checkout, or `m.py` cannot close the game and a second one starts.
- Steam off, `slot1-out` as `0\SinglePlayer\Slot1`, `t/tools`: `tc.sh`, `spots0.py`, `go2.sh <build in t/dll> <tracker true|false>` (closes, installs, starts, loads slot 1).
- `_spawnmutant` needs `Cheats.DebugConsole` on before the save loads (`go2.sh` does it).
- For the smoke's restart: `sw2.sh`, `mon.py`; earlier results in `pc-2026-12-24-tester-1cs/run.md`, first table, and the notes on the restart script.

## End
Game closed. Config, plugins (v0.24.500's release files), patchers, runner.txt, saves and `steam_appid.txt` compared equal to the start; borrowed save out; window size
2560x1664 written in the app's and the real registry view; nothing sent. Steam started from the terminal panel.
