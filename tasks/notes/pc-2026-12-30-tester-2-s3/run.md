# Round 44 `--only 2`; session 2 not started. "tester-2", 2026-12-30, 20:34 to 20:36 UTC

Dev build of 7c6bd48d2 (it calls itself v0.24.530), test copy 2, slot 5. One start of the game, to the title only: no save was loaded, so no slot list was looked at. The game's own path named saves folder 0. Lines: `round44-output.txt`.

| Step | Result | What was seen |
|---|---|---|
| 2, 1920x1080 | PASS | practice file's GENERAL: two columns with the upright line between, nothing to scroll (`general-two-and-one-column.jpg`) |
| 2, 1440x1080 and 1024x768 | PASS | one column, scrolls to its end, even gaps, nothing cut |
| 2, rows | PASS | nothing sent yet: no OPEN and no DELETE row, no Refresh row; HOLD BACK RUNS 82.7 px under RUNS with the note between |

11 pass, 8 pictures, all looked at. Closed: T-0960. "PROBLEM the saved window size was 1920x1080" is the known reading from inside the app: `window-size.py show` said 2560x1664 before.

## Not played

Rounds 35, 9, 10, 19 (session 2) and `21 --alone --only 4k`. Tester-1's gate held `alone` from 20:36 to about 21:14 UTC; when it was free this session was past its context cap.

## For the next one

- **Steam.** Tester-1 closed it at about 20:34:40, as this game was starting, so this start does not show what a copy does with Steam running. The copy has a `steam_appid.txt`, so with Steam running it may read the account's saves (not tried); then play-round.py stops by itself at the title, before a load.
- Tester-1's word, not checked here: with Steam closed, a start of the main install through explorer.exe listed an account's saves although the game's path named folder 0; the direct exe start listed ANONYMOUS. So look at the list, the path alone is not enough.
- **`tools/hands.py`, written for session 2 and never run.** From the checkout's root `python <folder>/hands.py`: one start with the locks, guard and clean-up of round 35. It pictures the slot list and loads nothing until `box/slots-ok-1` exists. Then each `bash x.sh N < file.py` plays Python in the game: `step("35_fights", "1")`, `step("09_put_back", "2")`, `step("10_enemies_deaths", "4e")`, `step("19_in_the_world", "6")`, `b("bridge line", ...)`, `pic("name")`; `end` closes. Copy the folder out of the repo first, it writes beside itself.
- The boss (35): `call EndgameEntrance/LoadEndgame SceneLoadTrigger.SetCanLoad true`, `.ForceLoad`, 8 s, `tp -398 -348 432 180` (she appears), `tp -398 -350 404 180` (the cutscene, 65 s). From pc-2026-12-22l-tester2.

## The PC at the end

Game closed, all locks free, `game-copy.py off`, Steam running (started by tester-1). Nothing went to the live site or speedrun.com.
