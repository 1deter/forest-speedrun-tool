# Version 545, sitting 3a's rest and a part of 3b. tester-2, 2027-01-01

Dev build of 619f3f0cb (calls itself v0.24.544), test copy 2, slot 5 (list looked at each time: ANONYMOUS), `alone` held, site token and speedrun.com key empty.
Two sittings: the run file alone at the title on round 1's local site (one start anew in it), then both files with the save loaded. All printed: `output.txt`; pieces: `tools/`.
"The line" is the typed command line. Real keys and mouse, unless a step says otherwise.

| Task | Result | Seen |
|---|---|---|
| T-1441 | 1 and 3 PASS: with the earlier part, all four | **1.** F9 on the row, the game started anew: the row still says F9 with its mark, F9 opens the line, `/` does not. The mark: `/` opens, F9 does not. **3.** Layout of the game's window set to English (UK) and back: AltGr with E, 4, A types `é€á`, the line stays open, nothing run |
| T-1442 | 2 and 3 PASS: with the earlier part, all four | **2.** In a run X: COMMAND NOT RUN, pause first; over the pause menu Settings. **3.** `bind Y noclip` written with the game closed. Run file alone: Y in the run gives the same "pause first", over the pause menu COMMAND NOT RUN, `No command "noclip"`; the line still in the file. Both files: Y NOCLIP ON, Y again OFF |
| T-1068 | 1 and 3 PASS, 2 left out | **1.** Any%, BRAVO, COMPARE, PLAY, first move: `THE NEXT RUN RACES BRAVO.`, VS BRAVO on the timer and the board page over the pause menu inside their frames, 1920x1080 and 1024x768. **3.** A reason of 123 letters, whole, two lines at 1080, three at 1024x768, inside the page, nothing over it. **2** opens the PC's browser at speedrun.com: not done |
| T-1016 | PASS, two things not as the page has them (below) | Axe in the hand, RESTART death with the line open: pointer at its corner, seen, free. A left click held 1.5 s outside the line closes it, and in three pictures during it no swing. The last death with the line open the whole way: pointer at its corner through the dead cam and at the title; line closed, the pointer moves, a click opens SINGLE PLAYER |
| T-1710 | E and F PASS, the zip NOT played | Frames of 7 ms and more. E, an attempt open, 40 s twice: 1 (14 ms), 0. F, both files, 20 s after a restart of a spot, twice: 0, 1 (12 ms). No series. The newest log in `logs/` opens while the game runs |
| T-2210 | both files PASS, the run file in part | Both files: row and tip whole at 1024x768 and 2560x1440. Run file: no `is dropped` line in the log of the second start. NOT looked at: Settings > GENERAL with the run file alone |
| T-0644, T-2328 | NOT played | |

Pictures: `keys.jpg` (T-1441, T-1442), `runs.jpg` (T-1068), `deaths.jpg` (T-1016), `row.jpg` (T-2210, cut to the row).

## Not as the page has it

- **T-1068 3:** a run driven by the bridge is NOT VALID (`Test bridge on`), so neither its finish nor its page offers SEND. I finished one (cave entry, 1:20.089) and then sent a made-up run by `srcbox cat1test/val1test`, its category set to zz-any over the bridge, to `fake-src.py`. The question at the start was asked again by setting `_startAsked` false, with the network-at-start setting on for that moment, not by a new start.
- **T-1016, the axe:** after the RESTART load his hand is empty (the save has no axe in it), so a swing after the load could not show there. The held click is what tests it.
- **T-1016, the last death:** I did not play two deaths in a row. `set player PlayerStats.DeadTimes 1` makes the next death the last one, so the line can stay open the whole way.
- **T-1016, the log line** `Cursor: the mouse is the game menu's again.` did not come. By the code it is written only when the game's own lock was still on at the title. The mouse was right without it.
- **T-2210:** the row is in Settings > GENERAL, band PERFORMANCE, not on the Developer tab.
- The run file has no `tp`: `set player Transform.position x,y,z`, and the real mouse to turn him (`face` in `tools/11.py`).

## Seen beside it

In a run the board page names all three of BRAVO's splits END; before the run SPLIT 1 to 3. The made-up board gives three splits to a category with one end, so it may be the test data. Not looked into.
The live code box lies over the tabs' row at both sizes while the window is open in a run.

## Left

T-1068 2; T-0644; T-2328; T-1710's problem report zip; T-2210: GENERAL with the run file alone.

## The PC afterwards

Both games closed by the script, no crash. Steam runs, not restarted. Window 2560x1664 (read after `back`). Saves 0 of 48 changed; backup `C:\ForestCopies\keep-tester2-0101-545c` kept. `game-copy.py off` run here.
Copy 2 holds both files of 619f3f0cb. The key, the sending, the sites, `commands.txt` and the sent list are as they were; the spot `t545c-steady` stays in copy 2.
Both hands ended with code 1 for the known line about the saved window size (1920x1080).
