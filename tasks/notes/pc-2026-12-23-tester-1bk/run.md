# PC tester "tester-1", part 53, 2026-12-23: b943a754 (Dev), T-1520

Main install, Slot 1, through Steam, 1920x1080. Goes on from part 52 (`pc-2026-12-23-tester-1bj`). Stopped at the 250k context cap (277k at the end).

| Item | Result |
|---|---|
| Live read of the three missing icons | done, `live-icons.md` |
| T-1520, count over a three-kind blueprint, seen paused at the same run time | PASS: no log (red), log in the hand, one in, back after turning away and after V held (the ring is part full in both) |
| Turned away; third person | PASS: no count, no icons |
| Trap to reset: its picture, 0/1, arrow, key E | PASS |
| **The trap's skull picture** | **FAIL**: up live at 78.8, 81.4 and 84.1 s, in none of the replay's pictures. What draws it was not read; it looks like the shelter's disk (a billboard in the building), which is a guess |
| After ESC | nothing of `ForestOverlay_Card` left (one `find`, 5 m) |

Pictures: `blueprint-trap.jpg` (pairs, live then replay with a `w` before the name), `close.jpg` (four larger pairs; `w3p` = third person, `wbk` = 19.66 s sought backwards).
Runs here: `..._85.317` (all of the above), `..._28.249` (two blueprints; not watched).
Log of the 85 s run: `the run recorded 394 state(s) of 36 piece(s), 710 change(s)`; WATCH: `card 7 with 17 piece(s)`, `card 8 with 6`, `card 9 with 12`. No error or exception line in the log.

## Seen, not judged
- `close.jpg`, first pair: in the bag the red sticks above the mat are plain in the run and bright yellow in the replay, at the same time (58.42 s), cursor at the same place. Seen once, paused after a seek.
- The second hut and log holder in the replay pictures are live ones from the later run that I had not cleared (destroying `Craft_Structure` removes only its Trigger).

## Not done, in this order
1. T-1520: two blueprints in reach. In the live pictures of the 28 s run only the hut's count came up, and none from half way to the holder on. My replay of it is no evidence: WATCH took the 85 s run three times, also after its file was moved out and the practice module reloaded; why was not looked into. Also: the bag opened AT a blueprint (12.71 s of the 28 s run; in the 85 s run the hold had removed the blueprint before), placing with a turn, playing at 0.25x, FREE CAM, the watcher's own count after a replay, frame time with RecordActors on / off, size of the `u*` lines.
2. PR 142 steps 27 and 28; T-1193 (the book, and a run with a dive and the book); T-1418. NOT STARTED.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\247135583275\scratchpad\t\tools` (copy, replace that id and `compassionate-galileo-136841`; build `scripts/build-mcp.py`). Setup as in part 52's How; the spot file `zz-b1.txt` is made by the `sed` in that note.
- New: `lib.py` (loads the probe, `dump`), `dif.py a b`, `rn1.py` to `rn3.py` (the runs, times in the .json), `wa.py` (replay beside them). Probe source `probe-R.cs.txt`: rename class RDa, build as RProbe<n>.
- After `restart zzb1` the world stands still until a move: `axis Vertical 1 0.2` first, or nothing gets placed.
- Bag = Tab (scan 0F). Remove a blueprint = hold V. The 0.3 s hold plus the screenshot was long enough to remove it.
- Before closing: `RES(2560,1664)`. The game writes its window size on closing. I forgot it once, so the size read 1920x1080; put right by starting the game again and setting it there.

## End
Game closed, lock free. Config, plugins, patcher and log equal my starting copy (v0.24.492). Real registry: window size 2560x1664, only Unity's session times differ. Sends were off, site address dead, speedrun.com key empty.
