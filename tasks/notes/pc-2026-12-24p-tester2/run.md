# PC tester-2, 2026-12-24 12:30 to 13:10 UTC: v0.24.505's last two gates on copy 2; ended at the context cap

54f640de1 (calls itself v0.24.504), Dev build, copy 2, folder 0 (`GetLocalSlotPath` says `.../TheForest/0/SinglePlayer`), slot 5. Files `C:\ForestCopies\t67`, scripts also in `tools/` here.

## Results

| Item | Result |
|---|---|
| T-2096 7, the official run | **PASS** |
| T-2096 8, the seams | **run recorded, nothing of the replay checked** |
| T-2310 names, 2, 4, 5; I-1197 questions; T-2153 3's rest, 8 | not begun |

**Item 7.** Run file alone, official new game on the local site, 48.403 s, clean: walk, jump, crouch, swing, lighter, a quick slot, crafted axe, pause 5.1 s, first death, cave.
Log: 53 action ends before the clock, 18 key changes, 2 quick slot changes, 6 things that happened, 5 us a frame, 0.60 ms at the most, no "not recorded" line.
Watched with the practice file: W, SPACE, CTRL, M1 light at their times; bar and list: `CRAFTED AXE`, pause opened, closed 5.1 s, death, each once; label `Crafted: Crafted axe`.
Site: events `Crafted: Crafted axe`, timeline `Items: +1 Rock, +1 Crafted axe`; `.run` has its `keys` line, 341 KB, sent as 20 KB.
My first try at this run was lost: I ran the script that closes the game (`fin.py`) for the one that ends the run (`fin2.py`).

**Found, not new** (`ReplayWorld.StartOf` is the same in v0.24.504): a death puts the runner in Cave 2 with no cave-enter event. The first cave event is then an exit, so the replay takes the run as begun in the cave
and shows all of it up to there in the cave state: no trees, black ground (log: `the run began in cave02`). I left the cave with a bridge call; a walked exit was not tried.

## Next: item 8

The spot `zzs`, its start state and its run (26.114 s) are kept in copy 2. Start at (590, 68.8, 946), 8 m from where the watcher stands for the door (598.94, 69.11, 940.89, facing 104).
Own fire at (580, 943.8) with a steak, own effigy at (572.2, 951.6), 2 pieces of meat (123) in the bag. The run crafts an axe, goes to (635.3, -681.4), 1,630 m off, stands 6 s in a bush and ends there. Pictures of the run: `t67\out\r0..r2.png`.
1. At the door: `tp 598.94 69.11 940.89 104`, `wait 6`, `axis Vertical 1 2.5`, `wait 2.7`, `press Take`, `wait .6`, WATCH. Then as T-2096.md says.
2. `s3r.py` has `state(n)` / `own(d)` (fire, steak, effigy) and `H` = `Hq5`, the old `Hq4` made for this place (`t67\hq5`, in `z.dll()`); `z.bag`, `z.snap`, `z.diff`, `z.save_lines`.
3. To know before judging the steak and the effigy: after a RESTART of `zzs` in the same world the steak was **not** set back (age 10, then 69 s: it went on from the capture) and the effigy, lit at the capture, reads `lit False` with its age from 2 s on.
   No replay was in it, so it is what the start state itself does there; not compared with v0.24.504, and not looked at whether its flame is seen.
4. The watcher owns a crafted axe; the run takes it out first (`RemoveItem 87`), else the mat finds no recipe.

## Set up again

As before (`pc-2026-12-24n-tester2/run.md`), from `t67`; only the checkout's name in `tools\*.py` changes. Local site: `cd t67\site\t\tools`, `python lsite.py <checkout> 5086` after building it there; `cfg.py Url`, sends on over the bridge.
A site run writes a line for its address into `%APPDATA%\ForestOverlay\runner.txt` (shared with the main install) and a token into the config: take both out after.
