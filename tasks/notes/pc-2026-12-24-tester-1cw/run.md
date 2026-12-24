# PC tester "tester-1", 2026-12-24 from 03:25 UTC: T-2090 (v0.24.502's gate) and the IL read T-2151

Main install, alone on the PC. d164887a2, Dev build (calls itself v0.24.501), exe start, Steam closed, saves folder 0 (borrowed Slot 1), 1920x1080,
`SpikeMs 20`, switch 30 OFF. Sends off, key and token empty.

## T-2092 item 3, T-2090: PASS

| Step | Result |
|---|---|
| 1, entries on foot at the Cave 5 door | **PASS, 11 of 11**: one clean-up frame each, 353 to 360 ms, about 600 frames after the key; every one logs `asset clean-up left to the one queued after it.` |
| 2, a clean-up by hand 10 s later | **PASS, 3 of 3**: 0 textures, meshes, materials, objects freed; private memory 2672, 2692, 2692 MB |
| 3, exits | **PASS**, 11 on foot, no exception |
| 3, Quick load (a savestate at 650 95 -693) 0.6 and 1.0 s after an entry, 0.8 s after an exit | the restore: 0 problems, `the later one did not come` never logged. **The player is not at the spot: I-1170, old** |
| 3, a game save on the surface after an entry and an exit | **PASS**: files written, no exception, the picture whole |

Exceptions: `ArgumentOutOfRangeException ... List<GameObject>.get_Item` once a game start, at a door or load (I-0972, the game's own).

## New

- **I-1170** A Quick load within about a second of a cave door's key throws the player away: 0.6 s after it (1166, 70, -799) and still in cave state, with the caves loaded; 1.0 s after it (1219, 72, -806);
  0.8 s after an exit (-2, 73, -603). The spot was (650, 95, -693). The door's own walk goes on after the restore: `MoveWatch: a cave entrance let go of the player at (1219.3, 72.4, -806.3), ... 1851.1 m from
  where it took hold`. **The same on 624ae72d1 (v0.24.499)**, so not T-2090's. The same restore without a door puts the player right. `q4.py 1.0 0.6` shows it in 40 s.
- With it, `IndexOutOfRangeException` in `CaveMapDrawer.<RevealMapRoutine>` (both builds) and once a `NullReferenceException` in `exitClimb.OnTriggerStay`, after the Quick load that followed an exit
  (seen on d164887a2 only; that case was not run on the older build).
- A timed spot without a start state (`Restart: no start state - teleport only`) in the same second leaves the player in cave state under the terrain, falling. Not run on the older build.

## T-2151
Answers in `tasks/notes/T-2151-answers.md` (a5f06c5d2). Open: which unmarked public fields sit on saved objects.

## NOT done (stopped at the session's 250k context cap)
T-2092 item 8: the cost (T-1588 32 and 35) and T-1670 short step 6. About 15 min with the PC quiet.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\049157545572\scratchpad`, ids already replaced: copy it without `bak`, replace that id and `optimistic-lehmann-75cb81`, take your own `bak`
  (config, plugins, patchers, LogOutput.log, steam_appid.txt, saves = the whole `TheForest` folder, appdata\runner.txt). `t/dll`: `f502`, `b624`. `rel501` = the release.
- Steam off, `slot1-out` as `0\SinglePlayer\Slot1`; in `t/tools`: `tc.sh`, `spots0.py`, `go2.sh f502 false` (35 s to a playable slot 1).
- Item 8: in `b8`: `python -u c8.py new`, then the b624 DLLs in and `c8.py old`, about 7 min each. Do not kill it: it leaves `Slot1.e2e-backup` in both saves folders. `tc.sh` after it (CompareTo).
- Saving over a used slot by bridge: `Stats.JustSave`, `OnSlotSelection Slot1`, wait 1, `OnSlotConfirmed`.
- Back: `restore.py`, read the list, `restore.py go`, Slot1 out, `realreg.ps1` against the start, Steam with `launch_out.py steam` from the terminal panel.
- Never list or search `game-src` / the readable listing without a cut: 3,680 file names. It is at `...\claude\s\207223086664\scratchpad\src`; the place docs/knowledge-bot.md names does not exist now.

## End
Game closed. v0.24.501's release files installed (hashes equal), config, plugins, patchers, saves, runner.txt and `steam_appid.txt` equal to the start, borrowed save out,
window 2560x1664 in the real registry view. Nothing sent.
