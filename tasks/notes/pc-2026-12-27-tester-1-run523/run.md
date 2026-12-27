# v0.24.523 tagged and played, then what was left. "tester-1", 2026-12-27 from 21:07 UTC

## v0.24.523: tag and smoke T-2139: PASS

Tagged at 5e05ce84e (its build and bot runs green). Release run 52171932917 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2139 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed | **PASS** 2/2, first try |
| Update from v0.24.522, denis's own settings, started through Steam (title only, no save loaded) | **PASS**: offered at the title at the first look, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.523)" |
| Release files, test settings, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 0.806 s (a shorter spot than in earlier smokes) |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke523-watch.jpg`) |
| Exceptions in the four logs | **PASS**: 0 |

- The restarted game stood at Unity's own start window until Play! was pressed, as at every start on this PC.
- What `e2e.py --release` wrote on the released tasks was taken out again.
- The Dev start's slot list was not looked at before the save was loaded: my picture showed the main menu. The game itself then named the folder: `TheForest/0/SinglePlayer/Slot5`. The save is unchanged.

## The live site before v0.24.524, signed out, viewing only

`live-site/`: the public list as text (`categories.txt`, ETag aa5dda6f457614370cb4077877123cf0) and JSON, the RUNS page as text and picture, both category pages as pictures. Two categories are public: "Test: new game (e2e)" (version 2, record 18:49.050, 44 runners, latest run 2 Dec) and "testing category - super cool category" (version 4, no runs).

## I-1609, typing after a real click: the letters appear

The released build, in the world, overlay open with F2, 1920x1080 windowed, real mouse and keys (`typed-in-both.jpg`).
- Spot search: clicked, the text mark stands in it; T, E typed: "te", the list narrows ("No spot matches.").
- Key remap filter (SETTINGS, KEY REMAPS, +): J, U typed without a click: "ju", the list is JUMP alone. Emptied, the filter line clicked, typed again: the same. ESC leaves it.
- The log has nothing at the letters; at ESC `PauseEntry: Esc left the text box` and `Game controls: adding cancelled.`
- Not tried: at the title, and with the window at another size or mode.
