# Sitting 32 and the rest of sitting 14 for v0.24.553: tester-2 (a fresh one), 2027-01-01

Dev build of 4daa7612a (calls itself v0.24.552), test copy 2, slot 5 (the list looked at before the one load of this build: ANONYMOUS), `alone`, the round's local site, sends off.
One `play-hands.py`, the game started three times more inside it (`r.restart_game(between)`). Pieces in `tools/` (behind sitting 18's `head.py` and `wl.py`; names stay from piece to piece), everything printed in `output.txt`.
No error or exception of the plugin in any piece of the first start; in the third start's log only SteamAPI's line of a copy.

| Task | Result | Seen |
|---|---|---|
| T-1066 | PASS, closed | Real mouse. On foot with Colliders on, left and right button: nothing hidden, no filter line in the log. FILTER's EDIT, TAB, a lab box aimed at: left button, 1 HIDDEN and the cave's rock is aimed at; right button, it is back; one log line each (`filter.jpg`). The window open over the freecam, both buttons at two places: nothing. Noclip: hides and brings back the same way. Settings > KEYS, FLY: Hide shape LEFT MOUSE, Undo hide RIGHT MOUSE, Next shape behind MIDDLE MOUSE, Filter panel TAB. The freecam in a run that forbids it can't be reached (T-1066.md) |
| T-1601 | PASS, closed | Auto-hide bar clicked off: bar and key row still up at 9.1 s of a 10.8 s run; clicked on: up at 3.6 s, gone at 9.2 s, log `the bar away (auto-hide)` (`bar.jpg`). The rest was seen 2026-12-23 |
| T-0750 | PASS, closed | The local site itself: a made-up runner registered there, its speedrun.com link written into that site's database as MadeUpRunner. No account: Name typed, no website row. Account, not linked: typed, `Runs on the website OPEN`. Linked: 47 s later, the page left open, grey SPEEDRUN.COM + MadeUpRunner, one log line; a click and a letter change nothing; a run finished then carries the name; 1366x768 and 1024x768 whole. Unlinked: the typed name is back. After a restart the name is there at once (`general.jpg`). OPEN was not clicked: it opens the PC's own browser |
| T-0954 | PASS, closed | GENERAL in the run file, linked and not, with and without an account (`general.jpg`, right), and in the practice file linked; ticks clicked on and off. Log lines read for Problem reports and Test versions; the printed list was cut before the other three. The notice RUN PAGE NOT OPENED and its key: GENERAL opens, Runs lit, out 3 s later (`lit-row.jpg`; the notice was called over the bridge). Both first-start boxes: round 44. The run file's page was seen with a practice file of another version beside it, which is not loaded, not with that file away |
| T-1053 | PASS, closed | FreshSlate 0 and the practice file of v0.24.538 beside this run file: PRACTICE FILE NOT LOADED and NEW LOOK, one under the other, both whole (`notices.jpg`); NEW LOOK read at 0.9 and 9.0 s, gone at 11.3 s. Window key Shift + \: the title's line whole at 1920x1080 and 1024x768 (`title-line.jpg`), and the two keys open the window |
| T-0593 | can't be played here, open | A window of 3840x2160 asked for: the game's window and its picture stay 2560x1664, the screen's size. Needs another screen, or the coordinator settles it |
| T-2285 | not played, open | The files of v0.24.538 were in copy 2 and the game at the slot list (ANONYMOUS) when my context was full; answered `no`, nothing loaded |

**For the next one, T-2285's old run:** in one `play-hands.py`: `tools/g1.py` swaps in copy 3's two files and loads the save; film one throw there (`29_used_heard.molotov` in `side_by_side.film`), WATCH it there too for the "before";
then a second restart with this build's files back, and WATCH. `tools/f1.py` shows the swap back. Put this build's run file back too: the script's clean-up does not.

**For who links a name next:** set `[upload]._keptFailed true` over the bridge before the token, else the made-up runner is written into the PC's shared runner.txt. The module is `upload`; the `token set` in the first try of piece c1 is a wrong module's name, not a token.
The backslash of this keyboard is scan code 56, not 2b.

## The PC afterwards

The game closed by the script, 21:45 to about 22:25. Saves against `C:\ForestCopies\keep-mn-start`: 48 of 48 files the same. runner.txt: the same file, the live site's line only. Window 2560x1664; the game's options not touched.
Steam running, not restarted. Copy 2 holds both Dev files of 4daa7612a (put back by hand, checksums compared), website token empty. `game-copy.py off` run.
The script's PROBLEM lines: the known 1920x1080 one, my `no` at the slot list, and three things to put back in a world that was no longer loaded.
