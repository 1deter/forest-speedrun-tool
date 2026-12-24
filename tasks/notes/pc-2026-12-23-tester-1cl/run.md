# PC tester "tester-1", part 80, 2026-12-23: eaf59f390, the steps that decide the release

Main install, 1920x1080, Dev build of eaf59f390 (calls itself v0.24.498), started from its exe, sends off but for one run to a local site. Follows `pc-2026-12-23-tester-1ck`. Stopped at the context cap. The task file holds none of this yet.

**Verdict: the coordinator's steps 1 to 4 pass. Nothing found that stands against the release. The window sizes, T-1617.md steps 1 to 4 and 6 to 9 and SEND's colour are NOT TESTED.**

| Step | Result |
|---|---|
| T-1617.md step 5 | **PASS**: same rectangles on v0.24.498 and here, layout made at 1920x1080: timer 1390, 60, 483 x 160; input overlay 410, 790, 349 x 231; Speed 905, 300; Position 1200, 700. Read over the bridge (`pl.py`), not compared pixel by pixel. Position's width was 151, then 159: its text differed |
| e2e smoke | **PASS** 2/2. A first try failed by my fault: the test save was in the wrong folder (below) |
| New run, `br.py`: a log wall, a cross, a table's blueprint left in the hands; the wall hit three times | recorded: 14 buildings, 372 meshes; no error line of the plugin's |
| Its WATCH, buildings still standing, and again after a new start without them (`bw.py`) | **PASS** (`run-and-replay.jpg`): 10 moments forward, then back, lists of all drawn within 16 m against the run's. No building part missing, doubled or moved. What differs: loose sticks and stones, one bird, and in the first WATCH a bush the wall had removed from the live world |
| 0.000, bar, PLAYER, FREE CAM (`bz.py`, real keys) | **PASS** (`bar.jpg`): stands at 0 for 1.5 s; SPACE: plays; the bar is gone after about 3 s and back with SPACE; same buildings in both views. The camera was not flown about |
| ESC | the world is there. Over the real buildings lies the comparison run's faint copy: that code was not changed since v0.24.498 |
| Older run (42.275 s, `bo.py`) | **PASS**: rope trap, log holder, table blueprint; 6 moments, 3 again backwards: the same lists, nothing drawn twice |
| Local site built from here | **PASS**: the run went up by itself at the finish (217 KB as 19 KB); the spot's page opens, plays 1 s a second to 28.300, no error in the browser's console; 2D and 3D show the wall and the cross as boxes. A practice run has no page of its own, only the spot's |
| Recorder's cost | one reading: 0.156 ms on average, worst 0.481 ms, 0 of 800 over 0.5 ms, tester-2's game beside it. Wanted is about 0.2 or less |

## For denis to know
His layout was made at 2560x1440 and he plays at 2560x1664, another shape. There T-1619 moves his timer panel about 40 px to the left (left edge 1732 to 1697 of 2215 layout pixels): it was pushed against the screen's edge, now it keeps nearly the gap he gave it. The input overlay moves 1 to 2 px. At 2560x1440 nothing moves.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\659789936367\scratchpad`: `t`, `t44`, `restore.py`, `lay` (config and profile with the 1920x1080 layout). Copy, replace that id and `sad-colden-a01f7b`, take your own `bak` first.
- **Started from the exe the game reads `...\TheForest\0\SinglePlayer`, not the account's folder.** The borrowed save (`t44\keep\slot1-1ca`) goes in `0\SinglePlayer\Slot1`. I first copied it over denis' own Slot1; no game had been able to read it there, and it was put back from my copy (compared: equal).
- Order: `tc.sh`, `lay`'s two files, `python ..\..\t44\tools\spots0.py`, DLLs, `fl.sh`, `load.py 1`, `RES(1920,1080)`.
- `lsite.py <checkout> 8791` = the local site; `play_site.py` = its page in a headless Edge (the app's own browser pane stands still while hidden).
- Left, in order: T-1617.md 1, 3, 4 at 1920x1080; 2, 6, 7, 8 by size; 9; T-1613.md step 1, SEND.

## End
Game closed, lock free, local site stopped. v0.24.498's release files, config, patchers and runner.txt equal my start copy; the account's saves too; not started again after that. Window 2560x1664. Nothing imported; of 97 registry values two differ, the game's own session timers. The borrowed save is out. Key and token were empty in the test config; the local site gave a token of its own, gone with the config; none printed. Tester-2's game was never touched.
