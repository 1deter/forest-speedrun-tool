# The game test for v0.24.541, on 192ca4f02. "tester-1", 2026-12-31, 13:56 to 14:11 UTC

Dev build (it calls itself v0.24.540), main install, three starts from the exe at 1920x1080, the slot list ANONYMOUS before the one save load. Reports, uploads and sends off, key and token empty, `RecordActors` on. **One fault: a click on the MOUSE DPI row beside its number does not start the typing (T-2842 step 3). Nothing of what the list says holds the release was seen.**

| Step | State |
|---|---|
| Stored X and Y | **PASS**: unchanged by looking, each unit, each DPI, a click into a number and away, BACK, reopening and a restart. They changed only by a typed number, a drag and the untick (Y 6.6 to X's 7.2, named in the log) |
| T-2842 step 1 | **PASS** at the title: apart with GAME picked (first look; X and Y differed), joined after the untick |
| step 2 | **PASS**: MOUSE DPI NONE, rows below one lower, the game's number stays; on the unit row only a word lights, the DPI label lights whole |
| **step 3** | **FAIL in part.** A click on the label (three times) or the middle of the row starts no typing and at once shows `MOUSE DPI NOT SET 50 to 64000`, though nothing was typed; log: `MOUSE DPI not set - ''`. The same in the pause menu with 400 there (the 400 stays); an ESC after it closes the menu. **A click on the number itself works**: 8, 80, 800 never red, Enter keeps 800; the game's 50 reads 2.8 |
| step 4 | **PASS**: 20, 100000, abc (red); the notice each time, 800 stays |
| step 5 | **PASS by script, no hand and no real mouse**: `sendinput.py` counts. 7.5 cm at 800 DPI = 2362 counts: 359.97 degrees; half of it 179.98. 30.0 cm at 400 DPI = 4724 counts: 359.97. Y at 20.0 cm, 800 DPI: 1000 counts turn 57.15 (wanted 57.15) |
| step 6 | **PASS**: 0.1 stops at 1.5 (stored 1), 500 at 18.3 (stored 0); 36.6 and 36.5 at 400 DPI differ |
| step 7 | **PASS** for X and Y |
| step 8 | **PASS**: 10.2 / 13.3 cm, 4.02 / 5.22 in, back to 7.2 / 6.6, 800 kept |
| step 9 | **PASS** |
| step 10 | **PASS**: 2.8 and 3.5; a distance typed into Y changes only Y; rows three lower, BACK free and pressed at 1366x768 too. With ALL DEVICES unticked the list stays empty (no gamepad here) |
| step 11 | **PASS**: 2.8 / 20.0 after a restart and when the page opens on CONTROLS; 7.5 typed stores 0.1308, right for 7.5 cm. The picture asked for in the frame of the first open shows the plain page (51.3 / 1.3, none of our rows): the known undecided frames; CM is not on it |
| step 12 | the drag **PASS**; arrow keys not played |
| step 13 | BACK and reopen **PASS**; a tab switch and the places after closing not read |
| step 14 | not played |
| T-2843 | **Still different, a blemish** (`names.jpg`, 1080). Left edge the same. Capitals 11 px in the game's names, 10 in ours. Ours have a clearly thinner stroke. Brightest value 255 in ours; the game's full strokes mostly read 243 and 244 (peak 254 or 255) |
| T-2209, `54 --only 4` | **PASS**, 2 of 2 and both pictures: `RUN ABORTED the next run starts at the spot again` (`run-aborted.jpg`), F7 RESTARTS THE RUN |
| Start and loads | **PASS**: Quick loads 166, 167, 168, 167 ms; RESTART twice, 172 and 170 ms; Full load 7.1 s; all 0.00 m off. WATCH and leaving it fine (left by script, not by a real ESC) |
| The log | No plugin error or exception. Unity's `GameObjects can not be made active when they are being destroyed` once at the Full load, in earlier notes too (gate516-2, gate529) |

Not played, for lack of room in this session: `48 --only 3l`, `45 --only 6`, `45 --alone --only 6k` (T-0956).

## The fault, read in the code (not proved by a build)

`OptionMenusModule.DrawSensitivityUnit` passes `open` to `MenuRows.TypedValue` on the press outside the number. `TypedValue` begins the typing and calls `KitKeys` in the same event, which probably takes that same press for a click elsewhere and ends it with ''. The notice then comes from `TryDpi('')`.

`dpi-label-click.jpg`: label, middle, number, each after an 8 was typed. `dpi-label-notice.jpg`: the pause menu. `controls-joined.jpg`: steps 4, 8, 9, 10.

## Where the sensitivity was read

- **denis's own (the real registry, read from the app's Terminal panel, outside the app): X 0.0783984363, Y 0.0845706165, smoothing 0, before the first start and after the last close, the same bytes.** That is what a game started by Steam uses; no such start was made here.
- The app's copy, which these exe starts use: X 0.0721, Y 0.0658, smoothing 0. Changed by the test, written back, read again.
- Config, all missing at the start and at the end: `SeparateMouseXY`, `SensitivityUnit`, `MouseDpi`.

## The PC afterwards

v0.24.540's released files, the updater and denis's config are byte-equal to the start (122 files), saves 0 of 48 changed, window 2560x1664. Game closed, Steam runs and was not restarted, locks free, `game-copy.py off` run. No crash, no Firewall question seen, nothing sent. Logs and pictures: `C:/ForestCopies/t144`; my copy of the config there is deleted.
