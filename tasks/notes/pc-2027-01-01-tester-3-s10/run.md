# Sitting 10 in game, ONLINE on the local site: tester-2 (a fresh one), 2027-01-01

Dev build of d7f1ee4d1 (calls itself v0.24.549), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, a start of its own on round 17's local site (`ROUND = 17` in `scripts/play-hands.py`, not committed). Sends went to 127.0.0.1 only. All printed: `output.txt`; pieces `tools/t0.py` to `t16.py`; pictures `boxes.jpg`, `times.jpg`. No exception; the only warnings are the 503s asked for.

| Task | Result | Seen |
|---|---|---|
| T-1101 | PASS, one word of the row aside | DELETE ONLINE clicked: "Take it off the website?", "The spot and all its runs there. The local spot stays." The box's BACK: still online. Again, the box's DELETE: gone from ONLINE, still LOCAL. The box itself does not name the spot; its name stands on the dimmed page behind |
| T-2195 step 7 | PASS | F6 is taken: `bind` answers "F6 has Save spot here". On F1: `COMMAND NOT RUN, removespot runs from the command line only`, the copy still there |
| T-2195 step 8 | PASS | The list never read and the site answering 503: "Could not read the website (answer 503)". Played by setting the plugin's list back to unread, not by a start without network. With a list read before, the old list stays and nothing says that the site is down |
| T-2195 step 10 | PASS in part | DOWNLOAD by the mouse: the copy is there, no box, no line under it. On the site ticked: sent, no box, the tick stays. Unticked: the box, BACK keeps it, DELETE: "Off the website, 1 run.", the spot still LOCAL. REMOVE is not on the page (`PracticeMock.ShowOnlineExtras` is false); `removespot`, ENTER twice, removes it |
| T-2197 step 7 | PASS for the list | Two spots named Twin are offered with their ids. Deleting one of them: NOT SEEN (my line gave the id without the name and was refused) |
| T-2197 step 8 | PASS | On F1: `COMMAND NOT RUN, deletespot runs from the command line only`, the spot still there |
| T-2197 step 9 | PASS in part | By the mouse: DUPLICATE picks the copy; SAVE HERE without a start saves at once; over a start with times it asks ("3 times leave the comparisons."), BACK closes it; CLEAR TIMES asks, then the page is empty; DELETE asks, BACK keeps it, DELETE removes it. Name typed, DUPLICATE on ONLINE, and the yes of SAVE HERE's box: NOT PLAYED |
| T-2197 steps 4 and 10 | NOT PLAYED | Round 17's site has no category, so there is no full run spot and no copy of one |
| T-0922 | PASS | Three rides of one spot: 2.309, 2.301, 2.306. At 1 decimal all read 0:02.3, differences 0.0, grey, no sign; at 3 they differ, +0.005 red, -0.008 green. ONLINE: the own spot reads 0:01.3 in the list and in TOP TIMES, 0:01.338 in both at 3 |

## Seen beside it, for a decision or a task

- **A millisecond between the HUD and the page.** The same run at 3 decimals: the timer's panel says END +0.004 and CAVE 2 ENTRANCE +0.003, the Practice page +0.005 and +0.004. The page's are the difference of the times shown (2.306 - 2.301); why the panel's are not was not looked into. Seen in one run.
- **A downloaded copy on LOCAL.** With the copy picked, LOCAL's visible rows don't have it and the right side stays empty (its foot still says F7 RESTART). The list was not scrolled to its end. T-2195 step 2 says the copy is in LOCAL.

## Left of sitting 10

T-2197 4 and 10 (a site with a category), 7's deletion, 9's Name, ONLINE DUPLICATE and SAVE; T-2195 8 on a real start without network, if that is wanted.

## The PC afterwards

Two starts, 15:26 to 15:33 and 15:35 to 15:48, both closed by the script. Steam running, not restarted. The saves against `C:\ForestCopies\keep-tester2-0101-s12`: no kept file differs or is missing. Window 2560x1664, as it was. The game's options were not touched. Copy 2 holds both Dev files of d7f1ee4d1, its overlay folder put back by the rounds. `game-copy.py off` run. Both starts ended with exit code 1: the known 1920x1080 line.
