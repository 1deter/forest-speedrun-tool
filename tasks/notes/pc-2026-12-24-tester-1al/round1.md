# Test plan for 1.0, round 1: PARTLY PLAYED, no task closed. "tester-1", 2026-12-24, 20:18 to 20:28 UTC

Dev build of v0.24.510, run file alone, exe start, window 1920x1080, real mouse and keys, local site. Stopped at the 250k context cap.
**No evidence was recorded on any task:** the round asks for window, fullscreen and 1024x768, and only the window was played.

## Seen in the window

| Step | Task | Seen | Still missing |
|---|---|---|---|
| 1 | T-0594 T-0694 T-0696 T-1012 | arrows move the list without a click, ENTER opens, ESC back, mouse opens another; after picking a spawn with ENTER: ESC, Down, Down, ENTER opened ZZ Alpha with no click; rows keep their left edge (`list-arrows-enter.jpg`) | fullscreen, 1024x768; T-0694: abort then newrun; T-0594: own rank in the list, F2 on the last page |
| 1 | T-0593 | tabs, ticks, arrows looked clean in the window | crops against the mock, 1440 and 4K |
| 2 | T-0605 | the map names the row under the MOUSE | **fault 1** |
| 2 | T-1013 T-1015 | picked row bold, caret there in one shot and gone in another, a click outside on the left closes the list, title beside RULES, PLAY bottom right | fullscreen, 1024x768; no side by side with the mock |
| 3 | T-0867 | CHECK NOW whole above BACK at 1920x1080, takes a click | 1366x768 |
| 3 | T-0738 | speedrun.com-linked category: one board for every difficulty, with its SRC rows (as decided); category without a source: the board follows the difficulty (`board-difficulty.jpg`) | fullscreen, 1024x768 |
| 3 | T-2193 | 1 to 5 except OPEN ON SPEEDRUN.COM (not clicked) and the own row stuck at an edge; 6: page kept, WATCH's message gone | **fault 3** on 6; 7 (values after a restart), 8 (no QA tab seen in this menu), 9. Step 10: no exception in the whole log, no line naming the three classes |
| 3 | T-1394 | the PBs stand still (8 equal grabs); ADD KEY ends with its page and still adds K on it (`add-key.jpg`; Edit HUD shows no Profile > RENAME here, so K was pressed on the list page) | **fault 2**; the ONLINE list's 0:60.00 needs the practice file |
| 4 | T-0740 T-1052 | reason in the warning box, in the code box and on the finish panel; box edges whole; clicks inside do nothing, the first click outside only closes it (`rules-warning-run.jpg`) | the flag was the TEST BRIDGE's, not another mod's |
| 4 | T-1016 | ten clicks and RULES with the axe in hand: no swing, no menu (`no-swing.jpg`) | the death: the run file opens the command line only over a pause ("WINDOW NOT OPENED, pause first"), so T-1016.md 1 and 3 need the practice file; the hand-back line was not looked for |
| 5 | T-2194 | not played | all of it |

## Faults (in the inbox, cause not traced)

1. **The spawn map does not follow the arrow keys.** With the arrows the lit row is GEESE LAKE, the map still names FILM CREW CAMP (the row under the pointer); with the pointer off the list it names nothing (`fault-map-arrows.jpg`, third picture).
2. **The own best in the Runs tab is one run behind.** Runs of 8.725, 1.582, 5.252 s in ZZ Alpha. After the first: PB "NO RUN YET". After the second (finish panel: new personal best): list and page still 0:08.725, also after leaving and opening the page again, for over half a minute. After the third: 0:01.582 (`fault-pb-after-run2.jpg`, `-run3.jpg`).
   The board's DELTA column stayed empty the whole time. The runs were NOT VALID (bridge) and sending was off; whether DELTA should fill then is not checked.
3. **"Back to Best: the category changed." stays** at the top right of the page through closing and opening F2 and through three runs.

Small: after leaving ADD KEY by a click on the title, the Inputs page says "Use the Mouse buttons tick." when it is opened again.
Not explained: `RefreshAutomatically = false`, written with the game closed, read `true` once the game was up. Not repeated; set it over the bridge, or look at it once more.

## My error
At 20:09:35 my game started although tester-2 held `alone`: the lock refused and my command went on. Closed at 20:10:12; tester-2 lost nothing. Start only through a command that stops on the refusal (`lk.sh`).

## Set up again (about 3 minutes)
Scratchpad `...\s\854835235888\scratchpad`: `t/tools`, `bak` (the start), `restore.py [go]`, `setreal.ps1`, `getreal.ps1`, `ldata` (the site's data with the categories in it).
`lsite.py <checkout> 5085`, `cats.py` (Any%, ZZ Alpha, ZZ Bravo, ZZ Spot), `proxy.py 5086 5085` (the boards with tool runs, splits and SRC rows), `tc.sh http://127.0.0.1:5086`, take the game lock, `dep.sh tag510 run`. The ZZ categories start at control and end on the first input: a run takes 15 s.
Real input needs `alone` and game-2 free. `rel.py <tag> k:.. c:x,y w:.. g:name`, `cr.py` for crops. ZZ Spot has a made-up start hash: enough for T-2194 step 6, it cannot be played.

## Next
Round 1 again from the table's last column: fullscreen and 1024x768 in one pass, T-2194, then a short session with the practice file for T-1016 and T-1394. Rounds 2 to 4 not begun.

## End
v0.24.510's release files, config, patcher, and saves equal to the start; registry 2560x1664; Steam running; game, site and proxy closed; all locks free; `runner.txt` holds the live site's line only. Three held problem reports and the three test runs removed (copies in the scratchpad's `mine`). Nothing was sent.
