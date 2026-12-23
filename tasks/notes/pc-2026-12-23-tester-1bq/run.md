# PC tester "tester-1", part 59, 2026-12-23: e394938e (Dev), the overlay and menus

Main install, Slot 1, through Steam, 1920x1080, practice file on. Goes on from part 58 (`pc-2026-12-23-tester-1bp`, on claude/project-thread-rdwiy7). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here.

| Task | Result |
|---|---|
| T-1400 | step 3 PASS (`abc` red, Enter puts 0.5 back). NOT TESTED: a fresh config without DELETE / OPEN, the Deleted line (local site) |
| T-1401 | PASS: SURE? once a default key is gone, the second click restores; F5 refused in plain words. The Action names hint never showed: at the title the names are already there, so it had nothing to say |
| T-1402 | PASS at 1366x768 and 1024x768, every row but the last FLY rows at 1024 |
| T-1403 | PASS: switched 0.37 s after the slider move, both profiles kept 0.69. Control 1.4 s after: the old one has the move (0.23), the new one 0.69 |
| T-1404 | CANCEL PASS at the title. "Load a game first." not seen: the title already has the item list. CANCEL in a game not looked at |
| T-1405 | PASS, all three (own colour: complete groups 4/4 and 8/8, and the +1 of the pick-up notice) |
| T-1406 | PASS: `paint` has no hold row, `missing` finds nothing, Settings > KEYS lists both |
| T-1407 | NOT TESTED (local site) |
| T-1408 | NOT STARTED |
| T-1409 | PASS: SPLIT, SPLIT, SPLIT UNDONE in the Clock look, none in the panel look |
| T-1410 | step 3 PASS; step 2: a timed spot without a checkpoint state says "no checkpoint state yet, tick Checkpoint states in EDIT". NOT TESTED: "Checkpoint N: why" (a state that fails to load), an empty LOCAL |
| T-1411 | PASS: no spot, no runs, Esc (no notice), a load during a replay: REPLAY ENDED "the game loaded something" |
| T-1412 | NOT STARTED |
| T-1413 | PASS: 22 live enemies hidden, 23 switched back on after Esc, no error line. One dying during it was not made |
| T-1414 | PASS: nothing with the key held in a replay; the same key shows the Missing panel in the game |
| T-1415 | PASS: clicks at the middle and on SINGLE PLAYER do nothing while flying, SINGLE PLAYER opens after |
| T-1416 | half: a replay with cannibals plays. The run file alone NOT TESTED |
| T-1417 | NOT STARTED |
| PR 166 | the free timer's key PASS (start, split, undo). The rest NOT STARTED |
| T-1386 | `389bec86` PASS. The other three NOT STARTED |
| T-1387, T-1382 | NOT STARTED |

## Fault seen beside: Esc does not leave the search
Open the search with `/`, type a word, Esc: the box lets go of the keyboard. Every Esc after it does nothing, and typing does nothing. 4 of 4 rounds (3 at the title, 1 in a game), 3 presses each. The bar says "Esc back".
- Read over the bridge after each press: `_search` True, `_boxFocused` False, `PanelOpen` True.
- Log: `UiMode: focus released (control 65, name 'fo-search')` once, nothing for the later presses.
- F2 closes it; after a click in the window Esc works again.
- Not known whether v0.24.492 does it too: not tried there. In this file only 0d5859ea and 389bec86 came after it. A likely place: the search view's own Esc is read in `DrawSearch` and gets no key event once nothing has the focus (`MainWindowModule.Modes.cs`). Not proved.

## Small, seen beside
- Inputs, ADD KEY then F5: the button's own tip lies over the refusal until the mouse moves away.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\705183875518\scratchpad\t\tools` (copy the folder with `..\dll`, `..\keep`, `..\gw`; replace that id and `stoic-herschel-d0b619`; build `scripts/build-mcp.py`). `..\..\bak` = the v0.24.492 starting copy.
- New here: `d.py` (`tab`, `CR` = the Edit HUD panel as a picture, `cc` = click at a place of that picture, `wheel`), `w.py` (`openrun` = pick a run until WATCH shows, then `watch_go`), `prof.py` (T-1403).
- `reset.sh`, `setup.sh`, `spots.sh`, then `rm.sh prac` (title, 25 s), `load.py 1`. The runs of zzt119w come from `../keep/zzt119w`; for zzfl the same files with the id replaced (`spots.sh` looks for them before they are there).
- Rows keep their selection when the page opens again, so a second click takes it off. An unfinished attempt adds a TODAY row and moves the others down.
- Keys set for the test through Settings > KEYS: Missing K, checkpoint N, replay J, timer O / U / Y / T / H. They went with the config.
- `realreg.ps1` as a file is refused here (scripts are off); its lines run in the PowerShell tool.

## End
Game closed, lock free. Config, plugins (v0.24.492), patchers, log, saves and runner.txt equal my starting copy. Real registry: 2560x1664, only Unity's session times differ; nothing imported. Sends were off and the site address dead the whole time; speedrun.com key empty.
