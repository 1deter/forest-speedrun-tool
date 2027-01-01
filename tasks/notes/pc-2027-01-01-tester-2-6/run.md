# Sitting 6: the runner's screen and bag. tester-2, 2027-01-01

Dev build of bc94d85bc (version 546's code; it calls itself v0.24.545), test copy 2, slot 5 (list looked at twice: ANONYMOUS), `alone` held, address a local site. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>`.

## Result

| Task | Result | Seen |
|---|---|---|
| T-1282 | PASS | One run of 47 s (`e2e-6-long`): a fire's prompt up for 7 s with two holds, two timed bombs, the bag open 4 s. The file ends in `.run.fpk`; the log counts 2 explosions, 7 thrown things. WATCH: prompt at all five moments, its ring at the long hold (`prompt.jpg`), the bag as in the run (`bag.jpg`), no warning. The hold itself was 1.5 s: no prompt of a 6 s hold was played |
| T-1185, the shake | PASS | The camera's turn read about every 0.07 s. Near bomb: run 20.1 to 21.1 s, up to 28 degrees between two readings; replay in first person 20.1 to 21.1 s, up to 18. Far bomb: run 33.2 to 34.1 s, up to 10; replay 33.1 to 34.1 s, up to 8. The peaks differ with where the readings fall. FREE CAM: no jump at either |
| T-2253 5 | PASS | The lock's picture over the bar of a built door, 2 m away, bag opened and shut: it is there in the first pictures after the bag, 0.1 s apart, and in the run's own first picture (`lock.jpg`). 6 and 7 not played (by chance; optional) |
| T-1344 1, 3, 4, 5, 7 | PASS | `MainCam.fieldOfView` in the run: 95, the open book 70, bow drawn 95, camcorder held and up 95, bag 95: **bow and camcorder don't zoom in this game**. Replay the same at each. Own setting 75: 75 everywhere, the book 70 and as large as in the run (`view.jpg`, left the run, right at 75). Third person: 95 all the time. ESC with the book open: camera and setting 75 as before. A run mostly in the book (`e2e-6-book`), watched at 75: walking 75, book 70 |
| T-1344 2, 6 | PASS | The book's page lies as in the run; the log never says `the game set the field of view after the replay did` |
| T-1344 8 | FAIL (I-1727) | Own setting 75, 0.1x, the book opening: 75, 76, 82, 88, 94, 95, 95, 87, 80, 75, 72, 71. It widens to the run's 95 first, then narrows. The note wants it only to narrow. The same when stepped by 0.06 s |
| T-1344 9 | NOT PLAYED | No run from before 22 December in copy 2 |
| T-1670 | PASS | By the real mouse: Esc, OPTIONS, FIELD OF VIEW dragged from 95 to 67 in 7 s, GRAPHICS, BACK, Esc. New start of the game, WATCH as the first thing: list, DISPLAY, the slider at 87, 82, 77 and 67 with the hand on it, GRAPHICS, the world again (`pause.jpg`). Third person and FREE CAM: no menu, no blur. ESC with the menu up: nothing left, the own Esc menu and OPTIONS open and blur. Nine own values read before and after: the same |
| T-1670 9, log | DONE | `Replay cards: card 90 with 16 piece(s), by Camera_HUD; card 91 with 51 piece(s), by Camera; 108 item picture(s), 455 state(s) in 553 change(s).` `Replay pause menu: ready, 2 blur(s).` Nothing "not in the game", no error. Longest frame at the WATCH's start, later in the same game: 158 ms (the first one after the start was not timed). Paused on GRAPHICS for 3 s: no long frame |

## New

- I-1727: the view widens before it narrows (above).
- I-1728: the words at places in the world ("Bomb went off", "Trees cut") lie over the runner's open bag, across the mat and his cursor (`bag.jpg`).
- I-1729, **cause not settled**: flames in the replay where the run's picture has none (`flames.jpg`, left the run, right the replay; rows 1, 3, 5 with the watcher's own fire there, 2, 4, 6 without). At the fire of `e2e-6-long` in all five pictures, three of them before it was lit; at a built fire before it was lit; once at a door with no fire near, not again in six tries.
  My scripts leave doubt: the first fire was put up outside the game's building, the character had been set on fire in between (`Stats.Burn`, standing in a fire), and the run's own picture at 5.3 s has flames too. Play it clean: a new start, a built fire, nobody burnt.

## The scripts

- Pieces 5 and 7 looked for the lock on a door without one; the lock is on the side of the bar (`WallDoorBuilt/Lock`), by the prompt's trigger. Piece 13 looked for the game's own OPTIONS in our frame, where it is not: 15 clicks the place read from the picture.
- **The dragged FIELD OF VIEW was kept by the game's BACK as denis's own (67).** Piece 18 put it back to 95 on the page and by BACK; the stored value was read twice: 95.
- By the game's own calls, not by hand: the bag, the book, putting things in the hand, lighting the built fire. The bombs were thrown, the bow drawn and the camcorder raised by the game's own input.

## Left of sitting 6

T-1344 9 (an old run), a clean play of I-1729, T-2253 6 and 7. Next: sitting 7.

## The PC afterwards

Game closed by the script, Steam running, not restarted. Saves compared with `C:\ForestCopies\keep-tester2-0101-6` (kept): nothing had changed. Window size read: 2560x1664; field of view 95. Copy 2 holds both Dev files of this commit.
The round ends with three `PROBLEM` lines, none of the plugin's: a fire piece 15 had already destroyed, notes written while it ran, and the known one about 1920x1080.
