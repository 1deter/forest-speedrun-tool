# Rounds of the test plan, tester-2, 2026-12-25, fourth session

Dev build of 2a8ca4223 (reads v0.24.514), game copy 2, slot 5, none with `--alone`. Every picture of a `look` line was looked at.

## Set A
- **22, 11 and 13: all right.** 11c was a script fault: the game writes `listitems` on one line, 230 items; now counted by items.
- **23, 2:** 2a, 2b right (`Could not read the website (answer 503)`). 2c not read, script fault: the tool asks again after 45 s only when the words are typed, the script left the line untouched. Mended, see below for the replay. For a decision: a runner who leaves the line open after a failed read never sees it fill by itself.
- **41, 1b 3 3b 4 5:** all right but 5l. The new crops show LANGUAGE and the tint rows. Confirmed T-0998, T-1018.
  - **5l, the tool (I-1550), now seen twice, both times by this step:** after ESC > OPTIONS and F2, everything closed, Edit HUD opened: the game's DISPLAY page in the game's own look lies under it.
  - T-0997, T-1042 stay open: GHOST OPACITY dragged by hand (3bg) was not played. T-0699 stays open: a real click and Esc on the list were not played.
- **44, 2 and 4:** all right but 2s, a script fault: HOLD BACK RUNS is the row right under RUNS (hold.png), 82.7 px down because RUNS carries a note line (`Website: off`) there. Mended, replayed below. 4b, 4c right: `20 PROBLEM REPORTS WAITING`, yellow edge, F2 SETTINGS; the held row lit with SEND / DELETE.
- **45, 2 4 5 6:** the pages are right beside their mocks at both sizes. 4d and 5m not read, script fault: + Item has no items at the title before a save was loaded. Mended (a save is loaded first), replayed below. Confirmed T-1025, T-0958.
  - **2d, the tool: the list of KEY REMAPS still shows raw names**, FIRE1, ALTFIRE, MOUSE_X +, MOUSE_X -, MOUSE_Y +, MOUSE_Y - (45-remaps-names.jpg). T-1007 asks for plain names, so it stays open.
- **46, 1 and 1b:** all 25 read lines and 10 pictures right: tab, KEYS rows and Edit HUD rows of each feature go and come back; the boxes go at once; WATCH has its bar and both views with Views off. The tasks need the steps with `--alone` or others.
- **23, 2 again: all right.** The website back and the words typed again: `Yacht to the camp, BY TESTER`.
- **47, t i 1:** all right but 1h. Title: its menu goes while Edit HUD shows and comes back; + Item lists 230 items with CANCEL. `ib` not read as expected (the list is there at the title already), so T-1404 stays open. 1n by eye on Speed: the p is whole, the ESC cap has four lines (no title with g or y seen).
  - **1h, script fault, not mended:** S, M, L of the row Text size at 1366x768 (10 px) are taken for key hints. They are choices. `fine=("too small a key hint: S", ... "M", "L")` in that call, or leave them out in `page_measure.small`; then `47 --only 1` closes its tasks if the pictures stay as these.
- **48, t 2:** every read line right but `tb`, not read as expected (names are there at the title already), so T-1401 stays open. Confirmed T-0845.
  - T-0836 stays open, script fault, not mended: Delta is not ticked in the pictures of 2s, so its numbers are not shown. Tick Delta before the samples.
  - T-0849 stays open. **For a decision or a fix:** Edit HUD > Timer, Decimals 3: the clock has three, the sample's deltas and split times two (48-timer-decimals.jpg). The task asks for one Decimals.
- **49, 1 and 4: nothing seen**, both stopped.
  - 1a: `TextProbe Save` gave -1 in play with a new install's look (no text frame was taken; the 6 s wait is right before it). The session before got a frame there only because a picked spot's timer was drawn. Perhaps the title line alone does not go through the probe. Not settled.
  - 4a: `_markCount` is 0 in the paused replay, though the spot has checkpoints. LineMarks are made from `_timer.ReferenceAttempt` in `UpdateLines`; whether that runs, or has a reference, in a replay was not looked at.
- **50, 1:** all right but 1g: 29 px between ALL and MISSING, 26 +-2 wanted. In the pictures the letters stand 32 px apart, in the mock 30; ALL is 36 px wide against 41, MISSING 86 against 91; MISSING begins 2 px left of the mock's. Same doubt as in the session before (narrower letters). T-0752, T-0892, T-0899, T-0934, T-1004, T-0910 wait for a decision on that measure; bands over continued groups and Timmy's names are right.
