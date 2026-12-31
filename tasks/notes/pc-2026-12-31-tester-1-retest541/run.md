# The short retest for v0.24.541, on 502fdbaf6. "tester-1", 2026-12-31, 14:31 to 14:43 UTC

Dev build of 502fdbaf6 (it calls itself v0.24.540), main install, two starts from the exe at 1920x1080, real mouse and key input by script (`sendinput.py`), the slot list ANONYMOUS before the save load. Reports, uploads and sends off, key and token empty. **a, c and d pass. b: the size and boldness are right, a slightly darker white comes closer.**

| Step | State |
|---|---|
| a. label, then the middle of the row | **PASS**: both times the field empties, the caret blinks in it (`caret.jpg`: five pictures after each click), no notice, nothing in the log. 800 and Enter: 800 kept, X reads 10.2 |
| a. label, click away with nothing typed | **PASS**: no notice, 800 stays |
| a. 20 and Enter | **PASS**: MOUSE DPI NOT SET, 50 to 64000 (`bad-dpi-notice.jpg`), 800 stays |
| a. in the pause menu too | **PASS**: label, then ESC: no notice, the menu stays open, X and Y unchanged |
| b. the names | See below: **change NameWhite to 0.88** |
| c. T-2842 step 7 | **PASS**: into X's number and away, into Y's and away, IN, GAME, CM, DPI 400 and 800, BACK, reopened: 0.0721 / 0.0658 throughout. 12.0 typed into X changed X alone (0.0476), a press and drag on Y's bar changed Y alone, the untick set Y to X's |
| c. T-2842 step 11 | **PASS**: game restarted with CM and 800 saved. Going to CONTROLS and reopening the page on it: 12.0 and 15.0 cm from the first picture that has our rows. 7.5 typed: 7.5 cm, stored 0.1308. See the note on the first frame |
| d. start and loads | **PASS**: two clean starts; slot 5 loaded; Quick loads 166, 161, 164, 162 ms; RESTART twice (first 169 ms); Full load 7.1 s; all 0.00 m off. WATCH and leaving it fine (left by script) |
| d. the log | **PASS** for the second start: no plugin error or exception. The first start (title only) was read through the pieces' own log lines, its file is gone |

## b. The names, measured at 1080

| | capital height | stroke (p25, in full pixels) | mean of lit pixels | brightest |
|---|---|---|---|---|
| The game's X SENSITIVITY, MOUSE SMOOTHING | 11 | 2.10 | 168, 165 | 255, 254 (most full strokes 243, 244) |
| **11, bold, 0.955 (this build)** | 10 | 2.53 | 204 | 244 |
| **11, bold, 0.88** | 10 | 2.32 | 190 | 224 |
| 11, bold, 0.80 | 10 | 2.11 | 175 | 204 |
| 11, plain | 10 | 1.35 | 168 | 244 |
| 12, plain | 11 | 1.55 | 177 | 244 |
| 12, bold | 12 | 2.94 | 214 | 244 |
| 13, plain | 12 | 1.63 | 174 | 244 |

- The word SENSITIVITY is about as wide in ours at size 11 bold as in the game's (about 87 pixels each, the game's read off the picture), so 11 bold is the right size. The missing pixel of height is the game's softer edge: its text is blurred, ours is sharp.
- Because ours is sharp, the same white looks brighter. **The closest three: NameSize 11, NameBold true, NameWhite 0.88, 0.88, 0.88** (`names-white.jpg`: 0.955, 0.88, 0.80 from left to right). That choice is by eye: 0.80 matches the stroke and mean numbers better, but looks greyer than the game's names.
- `names-size-bold.jpg`: 11 bold, 11 plain, 12 plain / 12 plain, 12 bold, 13 plain. The fourth was meant in full white, but the bridge can't write a whole colour as text; `NameWhite.r`, `.g`, `.b` one by one works.
- This doesn't hold the release: the names read as the game's at a normal look.

## To know

- **First frame of the page after the restart:** the very first picture after the tab opens is the game's own page, X and Y as 4.8 with none of our rows, so no CM beside it. The next picture has everything (`restart-frames.jpg`, first and second). Reopening the menu on CONTROLS did not show it. T-2842 asks for "the first steady frame", so I count it as passed.
- Not tried: T-2844's case, a number begun in those first draws and given up as the row turns to cm.
- `--slot 1` was empty, so the first load attempt went into a new game; back to the title, then slot 5. Three `Failed to unload "event:/player/actions/..."` lines in the log come from around that way back to the title (the game's sound, not the plugin).
- After the Full load the axe in the hand is redder than after a Quick load. The same is in this morning's pictures (gate541), so it is not from this change.

## Where the sensitivity was read

- **denis's own (the real registry, from the app's Terminal panel): X 0.0783984363, Y 0.0845706165, smoothing 0, before the first start and after the last close, the same bytes.** A game started by Steam uses that; none was started here.
- The app's copy, which these exe starts use: X 0.0721, Y 0.0658. Changed by the test, written back, read again.
- Config at the start and at the end: `SeparateMouseXY`, `SensitivityUnit`, `MouseDpi` all missing.

## The PC afterwards

v0.24.540's released DLLs (equal to its SHA256SUMS), the updater and denis's config are byte-equal to the start (122 files), saves 0 of 48 changed, window 2560x1664 (read through WMI). Game closed by its own exit, Steam runs and was not restarted, locks free, `game-copy.py off` run. No crash, no Firewall question seen, nothing sent. Pictures and logs: `C:/ForestCopies/t145`; my copy of the config there is deleted.
