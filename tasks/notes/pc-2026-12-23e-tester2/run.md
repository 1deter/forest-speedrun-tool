# PC tester-2, 2026-12-23: 4e8df1e25 (Dev, meant as v0.24.496), T-1210 steps 20, 19, 18

Copy 2 (`C:\ForestCopies\2`), slot 5, 1920x1080, beside tester-1's game. New recordings (`kr`, `kf`, `kg`), items put in with the game's own keys. Each watched with everything still there; `kr` and `kf` again after loading the save from before the run. The build calls itself v0.24.495. Stopped at the context cap; T-1586 is not started. The task file is not touched: evidence is still to be recorded from here.

## Verdict
| Step | Result |
|---|---|
| 20 (a) old gate (T-1585) | PASS, both ways: shut at the start and open at WATCH (`kf`), open at the start and shut at WATCH (`kg`, `gate.jpg`): every log moves with the leaf; 11 of 11 and 7 of 7 parts found; ESC leaves the live gate's angle as it was. NOT TESTED: a two-leaf gate, a second gate right beside |
| 20 (b) stick in the old blueprint | PASS after loading the save (`stick.jpg`): ghost before, brown with a shadow from its moment on, blueprint empty (0) after ESC. **Small fault:** watched with the stick still in the live blueprint, it is there from before its moment (17.1 s, the run shows a ghost). NOT TESTED: a blueprint the run placed itself; the jump back was made, but looked at only at the gate |
| 19 bow (T-1584) | PASS, front and back (`rack.jpg`), before and after loading the save. No dark dot seen beside the flintlock in that view |
| 19 food holder | PASS (`food.jpg`): one bottle there from before, one put on, the first taken off; same places and moments, also after loading the save |
| 19 drying rack | PASS (`armour-and-drying.jpg`, right half): one fish, both watches |
| **19 armour mannequin** | **FAIL**: nothing of it is recorded (below) |
| 18 garden (T-1583) | PASS: two seeds, both plants there once grown, absent before, both watches (`garden.jpg`). The seed piles themselves are too small and dark to compare |

Not tried: taking the items after ESC (the rack's stored objects and the plants are the same ones as before WATCH), the string of the bow close up, raw meat (the rack took a fish).

## The armour fault
Bone armour on head and right arm: the live rack holds item 204 in slots 2 and 4, but the run file has no `hung|MultiItemRack` line. With the pieces still there they stand on the mannequin from the start of the replay.

Cause, read live and from IL: `_slots[]._items[]._renderers` is a `MultiItemRack/RendererInfo[]`, a plain class with `_renderer` (Renderer) and `_mat` (Material), not a Renderer. `PartTable.AsObject` gives null for it, so the path `_slots/_items/_renderers` finds nothing. The food holder works because its items are copies under `_slotTr`. Likely fix, not built or tried: `_slots/_items/_renderers/_renderer`. `UpdateRenderers` switches the renderer's own GameObject on and sets `_mat`.

## Also seen
Two buildings of the save are not drawn in some replays though they stand in the world: the food holder in `kr` watched from 29 m away (drawn in `kf`, watched from about 13 m), and the mannequin in `kr` after loading the save (24 m away; drawn from the same place before the load). It fits the known gap "things far from where the watcher stands"; not looked into. So the armour after loading the save could not be judged from there: stand near it before WATCH (`wkt.py` does).

The log's only two exceptions are my own bridge calls (`AddItem 50`, an item id that does not exist).

## How to go on with T-1586
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\657592995374\scratchpad\t\tools` and `..\..\t44\tools` (with `t44\rprobe`), aimed at copy 2. Copy them, replace `657592995374` and `hopeful-mahavira-dd73ce`.
- `hopeful-mahavira-dd73ce` has `.forest-root` on copy 2, slot 5: run `game-copy.py off` there first (or work there). `bold-burnell-c0a24f` is off.
- Order: lock, deploy, copy the new DLLs to `t\dll\dev` and `t\dll\new`, `setup.sh`, `zzspots.py`, `testcfg.py`, `cfg.py set Site.SpeedrunKey=`, `rm.sh prac`, `place.py`, `load.py 5`, then `ldr.py 721` in t44. Slot 5 still holds the save with the racks.
- A food holder takes items from behind: stand at (629.6, -711), yaw 180, and at x 630.9 for a second place.
- `all-blueprints.py` has not been run.

## End
Game closed, lock free; config, plugins and patchers of copy 2 as at my start. Uploads off, dead site address, speedrun.com key empty. Tokens never printed.
