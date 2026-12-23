# PC tester "tester-1", part 72, 2026-12-23: v0.24.496 released and smoked; 77fd012bc: smoke, the recording, a first WATCH

Main install, 1920x1080, started from `TheForest.exe`. Stopped at the context cap. The task file holds only the smoke's own notes (`e2e.py --release`); the rest is still to be recorded from here.

## v0.24.496
Tag on a473334ca (main's build green), pre-release, both DLLs and `SHA256SUMS.txt`; sums match.

## T-1604: PASS
| Step | Result |
|---|---|
| 1 Dev build of the tag | PASS: `e2e.py --smoke` 2/2; `runmode` 1/1 with the run file alone (local site) |
| 2 Update from v0.24.495 | PASS: UPDATE, DOWNLOADED, installed at the next start, hashes equal the release, no error line of the plugin's. RESTART TO INSTALL not pressed. The Updates tab was not looked at after the install; the title and F2 say v0.24.496 |
| 3 Release files | PASS: a timed spot (3.552 s), WATCH, ESC: health 100, stamina 89, view as before; the older run (4.098 s) plays to its end. Items after ESC: only the stick in the hand was seen |
| 4 Death and restart | PASS on the **Dev** build's run file, by `PlayerStats.Hit`: the time stands at 7.97 s, F7 (real key) starts the next |
| 5 Live site | home, one board, PRACTICE, a spot page with its route. A single run's page not opened |

## 77fd012bc (Dev, calls itself v0.24.496)
- **e2e smoke: PASS** 2/2.
- **The recording** `rr`, 42.275 s on `zz flat`, made by `rr.py` in this folder. It has: a fire blueprint placed (GATHER LEAVES slides in), a stick into the old log holder, a log into an old table blueprint, 3 sticks and another item at once, CAN'T CARRY ANY MORE ARROWS, the bag opened and closed with that line up, the tutorial line with its key, bone armour on the mannequin's head and right arm, the arm's taken off again.
  Not in it: a line crossed off. It is 42 s, not 90, and not from a new save.

### Watched once in first person, everything still standing
| Step | Result |
|---|---|
| T-1603 step 2 | PASS in first person (`lines.jpg`, run above replay, 18 moments): same lines, order, place, size, colour, icons, the key in its gap. NOT TESTED: free cam; third person was seen in one small picture only |
| T-1603 step 3 | in part: one line caught sliding in at 2.8 s, about as live; jumps back to 6.9 and 11.9 s show that moment's lines. NOT TESTED: playing at 1x and slowly, 0 |
| T-1603 step 4 | PASS: no lines while the bag is open, back when it closes |
| T-1603 step 5 | with the bar up (0.3 and 2.8 s) bar and lines lie over each other and both are hard to read: the lines are drawn through the bar, it does not cover them. A look for the designer |
| T-1603 step 6 | in part: own lines back after ESC (pictures). NOT TESTED: the rest |
| T-1603 step 8 | no `the game has no '<kind>' here`, no `Tutorials` line in this log |
| T-1601 | only seen by the way: the bar went by itself (log `the bar away (auto-hide)`). NOT TESTED as such |
| T-1210 step 21 (b) | PASS (`blueprint-and-armour.jpg`): stick and log are ghosts before their moment and there from it on, though both still stand in the live blueprints; the stick a ghost again after a jump back; the live stick brown after ESC. The log's look before its moment is half behind leaves. NOT TESTED: from over 60 m, close up |
| **T-1210 step 21 (a), armour** | **FAIL**, below |

### The mannequin wears everything in the replay
`blueprint-and-armour.jpg`, lower half. In the run it is bare at 29.6 s, has a skull and a bone arm at 32.2 s, the skull alone at 34.1 s. The replay shows at all three moments a whole creepy suit over body and both arms, and a head piece.
ESC puts the live mannequin right (slot 4 = item 204, the others 0; seen).
In the run file, part `wp|3|hung|MultiItemRack|_slots/_slotTr&_slots/_items/_renderers/_renderer`: already its first state (`wk|3|31.448`) lists bone, lizard, leaf and creepy pieces for the same places at once. So my reading, not proved in code: the recorder takes every renderer the path names, also those whose object is switched off (`UpdateRenderers` switches the renderer's own GameObject). Asking for `activeInHierarchy` and `enabled` is the likely fix. The new recording is then needed again, as the file itself is wrong.
Food holder not looked at.

## Not started
T-1601 steps 1 to 9, T-1603 steps 7, 9, 10 and what is NOT TESTED above, T-1606, T-1602 (both), T-0922, the design answers, T-1605.

## How to go on
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\325043434338\scratchpad\t\tools` and `..\..\t44\tools`; copy `t` and `t44`, replace that id and `laughing-dijkstra-e673b7`. `..\..\keep`: both recordings (`rr2.json` and `20261223_170854_42.275` is the good one; `rr1` / `42.313` has no armour), the live pictures, the log. Build `tools/BridgeMcp` first.
- **The game started from its exe did not reach Steam** (`SteamAPI_Init() failed`), so it reads the slots in `TheForest\0\SinglePlayer`, where there is no Slot 1: copy `t44\keep\slot1-1ca` there as `Slot1` and take it out at the end.
- Order: `testcfg.py`, `cfg.py set Site.SpeedrunKey= Display.BorderlessWindowed=false`, **`zzspots.py` before the start** (a spot file added while the game runs is not read), `deploy.ps1 <worktree>`, `stlaunch.sh`, `load.py 1`, then in `t44\tools` `up.py` (n.txt = 722), `rr.py`, `rw.py rr w`. `fresh.sh` = title, slot 1, probe again. `gs.py <name>` = a picture of the window without the bridge.
- `rr.py` places the table before the run; it is not in the save.

## End
Game closed, locks free, local site stopped. v0.24.496 (its release files) on the main install, v0.24.495 as `.bak`; started once to the title, no error line of the plugin's. Config, log, saves and runner.txt equal my starting copy; the 94 registry values as before, nothing imported. No picture or replay of denis' touched. Sends were off, speedrun.com key empty, tokens never printed.
