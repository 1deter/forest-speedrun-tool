# Version 545: a run by real keys with the Release file (T-0644), sitting 5a. tester-2, 2027-01-01

Code of e58bc3e38 (v0.24.545), test copy 2, slot 5 (list looked at: ANONYMOUS). Site token and speedrun.com key empty, address a local site.
Two starts: the Release run file alone, no bridge (`release.log`), then both Dev files with the save loaded (`hands.log`, `output.txt`). Pieces: `tools/`.

| Task | Result | Seen |
|---|---|---|
| T-0644 | PASS, left open | Creative new game, Camping Site, all by SendInput keys and mouse (`scripts/sendinput.py`), the category ends at a leaf shelter. The site judged it green: "2 checkpoints, each matching the log". `marks.txt` 200: `built-fire 1 120776`, `built-leaf-shelter 1 170709` = the final time on the screen, 2:50.709 (`finish.jpg`). The run's own file: `marks\|120776:1:built-fire\|170709:1:built-leaf-shelter` |
| T-1589 | Cross PASS, raft PASS, wall NOT SHOWN | A cross hit three times by the axe: replay = run, 0 meshes differ, no heap (`axe-hits.jpg`). The raft after a hit: 0 differ. The wall did not change in the run: 3 strokes, then 14 at 1.6 m |
| T-2152 | Foundation PASS, dock REPAIR PASS but its LEAN DIFFERS, cabin NOT PLAYED, raft's repair NOT SHOWN | 26 looks through each repair: no mesh missing, for the foundation and the dock. See the fault below. The cabin stayed a blueprint (`Build ... nothing left to finish`) |
| T-1214 | PASS for the step and the Quick load | One raft, under the runner while he rowed 49 m, 0 meshes differ at four moments (`raft.jpg`). Quick load (bridge `capture` / `restore`) after rowing 49 m: one raft, back at 690.7, 41.8, -310.3, log `rafts and sleds: 1 put back` (no sled) |
| T-2254 | Blueprint PASS, log holder NOT SHOWN | 1080 and 1440 lines: the count and the keys near by, and the key at 5 m, as large and in the same place in the replay as in the run (`cards.jpg`). Log: 0 `not found` |

## The fault: a hit dock's posts lean more in the replay than in the run

Two films of two (step 2; piece 8 with three hits). Lists of what is drawn, 1, 3 and 8 s after the hits, the same each time, so it is no late frame:
three posts (step 2) or two to three (piece 8) of four are turned more in the replay: about 8 degrees where the run has about 2.5; one post is the same in both.
Whole and repaired they agree. `dock-lean.jpg` (top run, middle replay, bottom the difference; whole, hurt, repaired): the posts' tops differ only when hurt. Small by eye.
A GUESS, not looked up: the posts have a scale of 0.27 / 1 / 1, and a turn under an uneven scale is not one turn and one scale; then the lists' degrees say too much, but the picture differs all the same.

## Left

- T-0644: nothing to play. `tasks.py` refuses `confirmed` from tester-2.
- T-1589: the wall. Its health was not read; whether the strokes reached it is open. `tools/10.py` tries four distances and reads it: NEVER PLAYED to its end.
- T-2152: the cabin (finish it by hand, or a call for it); the raft's repair: one hit took 300 to 299, `RespawnBuilding` left 299.
- T-2254: the log holder's card. The step looks for the component `LogHolder`; `type LogHolder 60` found none with a holder built. `tools/12.py` asks for `MultiHolder` / `ItemHolder`: NEVER PLAYED to its end.

## Not as planned

- `release-hand.py` worked at its first run. Changed: the end is `built-leaf-shelter`, `creative = yes`. `tools/h.py` is the picture and the keys without a bridge.
- Keys on this PC: Tab = bag, F = book (B and I do nothing), E holds to fill a blueprint. In the bag and the book the pointer moves only by relative mouse moves (1.35 picture pixels for 1).
- My piece 9 stood the runner inside the holder with a steep look: he was thrown down and kept sliding, so pieces 10 and 12 stopped at the ground check. My fault, not the plugin's as far as I saw.
