# Official co-op runs, the retest (T-2806, PR 225), 2026-12-31, tester 1

Dev build of 3ec6f5460 (shows v0.24.533), the run file alone, in `C:\ForestCopies\2` (host) and `3` (teammate), 01:17 to 01:48
UTC, one start of each game for the whole session. Steps: tasks/notes/T-2806.md *Retest*. **Every step that decides (R1 to R6)
passed; faults A, B and C of the first try are gone. By what was seen PR 225 can be merged.** Steps 10 and 11 were not played.
No Windows question. Whole output: `out/`. Pictures: [crops.jpg](crops.jpg).

| Step | Result | Seen |
|---|---|---|
| R1 (A) | PASS | `joined 'Co-op try' ... through the lobby` in the lobby, no `waits for the load`. START GAME at least 197 s after both stood there; control 277.2 s (host) and 244.5 s (teammate) after their start lines, both attempts started ([r1-control](out/r1-control.txt)). Ten more joins: the same |
| R2 (B) | PASS, `next` stops (below) | `the pause menu opened for the exit from a co-op game`, no `Coroutine couldn't be started`; HOST GAME, new lobby, the teammate joined by itself, another team word (b8b8..., then 0b45...), both runs started ([r2-next](out/r2-next.txt), [r2-rejoin](out/r2-rejoin.txt), [r2-start](out/r2-start.txt)) |
| R3 menu open | PASS | real F7, HOST GAME after 8 s ([r3-menu](out/r3-menu.txt)) |
| R3 after OPTIONS | PASS | `switched on: Panel - Main`, 8 s ([r3-options](out/r3-options.txt)). The menu was closed on its OPTIONS page by the bridge (`MenuClose.TogglePause`): Esc there is BACK |
| R3 end cutscene | PASS | both finished with their 2/2 time (28.276 / 27.095), F7 in the cutscene, HOST GAME after 8 s ([r3-cutscene](out/r3-cutscene.txt)). No lobby was made after this one |
| R3b from the title | PASS | real click, HOST GAME in view, lobby and join right ([r3b-title](out/r3b-title.txt)) |
| R3b in a run | PASS | F2, the page; the button reads RESTART RUN there; HOST GAME after 8 s ([r3b-game](out/r3b-game.txt)) |
| R3b Esc at 1 s and 2 s | PASS | nothing left for Esc to close, no `closed before` line ([esc1](out/r3b-esc1.txt), [esc2](out/r3b-esc2.txt)) |
| R3b Esc at 0.66 s (added) | PASS | `closed before the title came - its exit is pressed again`, HOST GAME after 8 s ([esc065](out/r3b-esc065.txt)) |
| Steam after each R3b | PASS | `LobbyCreated k_EResultOK`, the teammate joined; after 0.66 s, 1 s and 2 s the next run started on both too |
| R4 | PASS | single player category's F7 in a hosted co-op game: its own new game, control after 19.6 s, attempt started ([r4](out/r4.txt)) |
| R5 (C) | PASS | real F7, no category picked, lobby and run: `the host starts the next run`; the teammate's control line says `hidden` ([lobby](out/r5-lobby2.txt), [run](out/r5-run2.txt)) |
| R6 | PASS | `leave the lobby first`; after START GAME no attempt on either side ([r6](out/r6.txt)). The game's HOST GAME was opened by its title buttons' calls |
| 8 BACK | PASS | teammate: `the lobby was left before the game started`, then joined again; BACK to the title: no notice, F7 there brings HOST GAME ([s8](out/s8.txt)) |
| 12, the end | PASS | `finished 'Solo try' in 13.12 s`, results panel ([s12](out/s12.txt)). The first try there had no first input (the script's fault), so its clock stood at 0 |
| 10 practice file, 11 CONTINUE | **not played** | session at its size limit. 11 writes a co-op save |

## To know

- **After the host's exit the teammate stays in the dead world, HOST NOT RESPONDING.** Watched for about 2 min 40 s, then left by
  hand. **The game's own EXIT TO MAIN MENU, clicked with the mouse, does the same** (46 s watched, [ctl-exit](out/ctl-exit.txt)), so
  this is not the tool's. The game's `BoltRuntimeSettings` `connectionTimeout` reads 500000; that this is the wait in ms is a reading.
  Not known: whether two PCs with two Steam accounts do the same (here both games share one account and Steam ends the session with
  P2P error 4). T-2806.md R2 expects "the teammate to the title": here that takes the teammate's own EXIT, 3 s.
- **`run_pair.py next` stops** at `the second game is back at the title: not in 60 s` for that reason. It needs the teammate's exit
  first: `tools/leave.py` + `tools/lob.py` do it.
- **When Esc matters:** the menu opens about 0.4 s after the click and the player is gone at about 1 s; only between them can Esc
  close it.
- A bridge `call ... StartNewGame F7` is not the F7 key: it passes over the teammate check and says "pick a category"
  ([r5-run](out/r5-run.txt)). Use a real key (`sendinput.py`) or `StartNewGameKey`.
- With the bridge on, HOST asks THIS RUN WILL NOT BE VALID first, so every HOST click here was two clicks. Two stops in
  r3b-title and r3b-game are that question, not the plugin.
- In the logs, not looked into: `disableCoopAnimalsController.disableAnimals` NullReference (also in the control exit),
  `CoopTreeId.State_Pristine` on the teammate as in the first try, one `FMODStudioEventTracker.StopAllInstances` after OPTIONS.

## Left behind

Both games closed, Steam running (never restarted), locks free, `game-copy.py off`, window size back at 2560x1664. Saves: 0 of 48 files
had changed; the nested folder untouched. Settings, category lists and plugin files of both copies byte-equal to the start. Logs,
pictures and scripts: `C:\ForestCopies\t2806r`. New runs and reports of the test categories stay in the two copies.
