# Sessions AC (the rest) and AA. "tester-2", 2026-12-31, 14:15 to 14:26 UTC

Dev build of 192ca4f02 (it calls itself v0.24.540), test copy 2, slot 5, reports, uploads and sends off, speedrun.com key and site token empty. Six starts of the game in five commands, no crash; the slot list said ANONYMOUS each time. The first command deployed the build, the other four ran it with `--no-deploy`. Whole output: `output-*.txt`.

| Command | Result | What was seen |
|---|---|---|
| `45 --only 6` | PASS, 6 of 6 | 118 settings listed; 18 of 18 took another value and kept it over a new start; REPLAY's Camera PLAYER to FREE CAM; `set no blood` found and answered |
| `45 --alone --only 6k` | NOT READ, script fault | stopped in its set-up, before any click, see below |
| `48 --only 3l` | PASS, 4 of 4 | the long split name ends in dots on the timer (twice) and the finish screen, times in their column; Attempts 2 (1 finished) (`long-name.jpg`) |
| `19 --only 1h 3` | PASS, 33 of 33, 10 pictures | the timer gone in the zone editor and the freecam, back after each (`hud-in-modes.jpg`); key rows one line at 1920x1080 and 1440x1080, the zone editor's two at 1024x768 (`key-rows.jpg`); titles 20 px at both larger sizes. One thing at 1024x768, below |
| `19 --alone --only 1` | PASS, 6 of 6, 1 picture | real mouse and keys: grid 0, 15, 30, 15 degrees; corners 1, 2, 1; E up 7.2 m, Q down 7.2 m; ESC leaves the editor, the game's menu stays closed |

## Script fault

- `45` step 6k: "practicerun _extraCfg.Value could not be read, so it is not changed". It was read: the bridge answered `""`, which is the default of RunLineExtras (MORE LINES, none ticked). `Round.set` in `scripts/play-round.py:179` takes an empty value for one that could not be read. Not mended, not tried again (I-1306).

## Seen beside it

- 1024x768, zone editor: the upper of the two key rows lies over the game's own "HUNGRY. FIND SOMETHING TO EAT", and GRID touches the needs circle. Known, a question for denis: I-1533.
- "The saved window size was 1920x1080" came in every round and makes each exit with 1: known, not touched.

## The tasks

- **Closed: T-0902, T-0923.** 2560x1664 was not played today; it is in the picture of 23 December (`../pc-2026-12-23-tester-1cf/2-key-rows-2560_1664.jpg`): one row each, REMOVE and W A S D a full gap apart. The size through a pause is in the same notes; the finish screen's keys at three sizes in `../pc-2026-12-23-tester-1ch`. Edit HUD's row was not pictured at 1024x768.
- **Open: T-0783.** Right: zone editor, freecam, a paused replay beside their mocks. No note found for: PAINT's cross (pt, pf), F5 hiding a mode's pieces, the KEY HINTS ticks for the zone editor and freecam (Replay's was seen on 23 December).
- **Open: T-0810.** Right: the timer gone and back in both modes. No note found for its line "opening F2 during freecam shows the HUD again", nor for a placed value that was on the screen before the mode.
- **Open: T-0956.** Only RUN LINES' own rows, by 6k.

The script says "closes T-0783, T-0810" by its pictures alone; the lines above are what the tasks ask for beyond them.

## The PC afterwards

Game closed, Steam runs and was not restarted, locks free, window 2560x1664, saves 0 of 48 changed, the nested `TheForest\TheForest` not touched, `game-copy.py off` run here. The Dev build of 192ca4f02 stays in copy 2. The saves' backup: `C:\ForestCopies\keep-tester2-1231-acaa`.
