# PR 93 round 3, PC in-game check (2026-12-20, PC tester thread rebg99)

Build: PR 93 head f6d8ef42 (code = bafc70be; plugin v0.24.482 base), Dev build
deployed with scripts/deploy.ps1. Screen 2560x1664 (not 1080p). EXPO off (PC
BIOS reset 2026-12-16). Shots in the game's bridge folder (names below).

## Results

| Task | Result | Proof |
|---|---|---|
| T-0986 | PASS: real F7 from the Practice tab and from Views closes the window to the game, restart runs | log "Restart 's-86c32cc8b5e3': the overlay closed to the game." x2 |
| T-0984 | PASS: no Refresh lists row on Settings > General; the ONLINE list filled by itself | screenshot |
| T-1009 | PASS: Paint > Marks shows "No dots" with a 0-dot spot present | screenshot |
| T-1005 | PASS: Ctrl+A selects all in Practice "Find or create" and the remap filter; caret blinks | zooms |
| T-1006 | PASS: remap picker scrolls by wheel, bar at right | zooms |
| T-1007 | PASS on its contract (Move left/right/forward/back, TAKE / USE, "interact" finds it, "chapter" / "menu" match nothing). Finding: most rows still read as game names (FIRE1, ALTFIRE, MOUSE_X +, JOY X +, RESTKEY, CHECKARMS, BIRDONHAND) | zooms |
| T-1025 | PASS: "PRESS A KEY, MOUSE BUTTON OR WHEEL -> JUMP" | screenshot |
| T-1008 | PASS: J remapped to Jump, holding J lights SPACE on the input overlay | t1008-held.png |
| T-0998 | PASS: game Options > Gameplay > Language: typed FRA, Ctrl+A selected, Backspace cleared, Esc kept English. Minor: a click on the value "English" / its chevron did not open the list; a click further left on the row did | zooms |
| T-0989 | PASS: empty LOCAL page, no stray divider, the search reads as a field | t0989-empty-local.png |
| T-0985 | PASS (look): BY MAKS beside the title on its baseline | t0985-by.png |
| T-0988 | PASS: Practice, Views and Runs vertical dividers 1 px (#252525 / #222), rules 1 px | t0988-*.png, measured |
| T-0990 | PASS: box has a plain ENTER cap; RUN and back to PRACTICE both relaunched with BepInEx (log "Update: relaunch route - the script runs hidden through wscript"); no console: the one masked window during the relaunch came with the Steam taskbar icon (Steam's launch popup). Tool row rules: 1 px #252525 above and below, visible like every other rule (measured at 2560x1664; not run at 1080p, the rule is 1 px at any size) | t0990-updates-closed.png |
| T-1012 | PASS: category rows start at the FULL GAME band's left padding | zoom |
| T-1013 | PASS: spawn picker labels bold like the rows, caret blinks, hover row padded, a click outside on the left closes | zooms |
| T-1015 | PASS: RULES beside the title in its font, ENTER PLAY bottom right opposite ESC BACK | screenshot |
| T-0983 | Partial: no gold UPDATE / replay cap seen; a downloaded online spot shows F7 RESTART. Self-update on a changed online copy not exercised (needs a changed upload) | screenshot |
| T-1026 | PASS (previous round) |  |

## Faults found

1. **Blank pause menu after F7 closes the overlay (T-0986 regression).** Repro
   on a fresh launch, Slot 1: Esc shows the pause menu fine; Esc back; F2,
   pick a spot, F7 (restart runs, window closes); Esc: the screen blurs but the
   pause menu is empty (no CONTINUE / OPTIONS...). Stays empty on every Esc
   until the game restarts. `HudGui/PauseMenu/Panel - Main` is inactive while
   paused. Likely: the overlay opened over the pause view slides Panel - Main
   out; `CloseAllToGame()` + `MenuClose.IfOpen()` toggles the pause off without
   the path that turns Panel - Main back on (PauseMenuEntry sets it active on
   its own close). Shot: pr93-blank-pause-after-f7.png.
2. **God mode search lands on KEYS (title and in game).** Not a PR 93 change:
   PR 93 is based on v0.24.482, before main's T-0958 (search opens a declared
   setting's page with the row lit). But a merge of PR 93 with main
   (`git merge-tree origin/main HEAD`) puts T-0958's `go(); return;` before PR
   93's `DropSearchFocus()` in `MainWindowModule.Act`, so a setting row would
   keep the search box's keyboard again (I-0322 back for those rows). Also a
   conflict in docs/log-lines.md. Fix at the merge: drop focus before that
   return.
3. Minor: End in a text field kept the Ctrl+A selection shown (Practice field).

## e2e
See the e2e smoke line appended below.

e2e --smoke on the PR 93 build: PASS, 2/2 journeys (load + savestate, spot restart F7 in place); slot, cfg and git unchanged (report in ../pr93h tests/e2e/reports/20261220-011937.smoke.md).
