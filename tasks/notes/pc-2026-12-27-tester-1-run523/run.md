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
- At the title, the tag's Dev build, 2560x1664 borderless: spot search clicked, N and M typed (the round's letters): "nm". The key remap filter was not tried there.
- So in round 45 step 3k only the round is wrong: it opens the fields over the bridge, not by a click.

## I-1610, WINDOW MODE and then 1920x1080: the picture is not stretched, the press itself makes the window large again

The tag's Dev build, at the title, exe start, real mouse. Client from GetClientRect, window from GetWindowRect. Scripts: `tools/s1.py` to `s4.py` with `size.py`.

| Moment | Screen.width x height | Client | Window |
|---|---|---|---|
| start, BORDERLESS | 2560 x 1664 | 2560 x 1664 | 2560 x 1664 at 0,0 |
| WINDOWED picked in the list | 2560 x 1664 | 2560 x 1664 | 2566 x 1704 at 0,0 |
| 1920x1080 set over the bridge (`SetResolution`), as the round does | 1920 x 1080 | 1920 x 1080 | 1926 x 1120 at 317,272 |
| 2 s later, and with the pointer on FIELD OF VIEW's bar | the same | the same | the same |
| button down on that bar, after 0.03 s | | **2560 x 1664** | |
| button let go | 2560 x 1664 | 2560 x 1664 | 2566 x 1704 at 0,0 |

- **Gap between the lit row and the pointer, before any press: none.** The middle of what lit up against the pointer's y, six rows: 278.5 / 277, 330.5 / 330, 382.5 / 382, 487.5 / 487, 539.5 / 539, 591.5 / 592. Unity's own pointer position fits the client position too.
- After the press the pointer stands on another place of the now larger page: pressed at 560,433 of 1920x1080, then at 877,705 of 2560x1664. The RESOLUTION row said 2560x1664 all the time (`window-after-the-press.jpg`).
- First press: the field of view stayed 95. Second: it went to 83, log `OptionMenus: Fov -> 83 (pressed on the overlay's track)`.
- **1920x1080 picked in the RESOLUTION list instead: right.** The window stays 1920 x 1080 through two presses, and the press sets the field of view (78).
- Likely, not proved in the code: a change on the page makes the game apply its own RESOLUTION again, which `SetResolution` over the bridge does not change. Then a runner who uses the list does not meet it, and the round should pick the size in the list. Whether it needs the change from BORDERLESS first was not tried.
- One thing seen once, not looked into: a press at the bar's right end (660,433) did nothing, and the number beside FIELD OF VIEW was not drawn until the next drag.

## Not played

Sessions 2 and 3 of `T-2131.md`; loose sticks, birds and animals after a Quick load (`T-2616.md` step 7). This session reached its context limit; nothing of them was started.

## The PC afterwards

v0.24.523's released files and updater; denis's own config, spots and saves byte-equal to the start; field of view 95 again; `runner.txt` lists the live site's line only. Saved window size read after the last game closed: 2560x1664, not full screen, BorderlessWindowed true. Game closed, Steam runs, locks free. My copy of the config is deleted. Nothing was sent from the test starts.
