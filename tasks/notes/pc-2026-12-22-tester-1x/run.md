# PC tester "tester-1", part 40, 2026-12-22

Goes on from `pc-2026-12-22-tester-1w/run.md`. Main install, Slot 1, 1920x1080 window. Stopped at the 250k context cap.

Build: **a88d7165**, Dev, worktree `tester1-111`, no local change.

## PR 142

| Step | Result |
|---|---|
| 12, molotov | PASS, FIRST PERSON: strike, flame, end at the same time as the run (`shots/hm_cmp.jpg`, hm = live, wm = WATCH). Script `LightableItemController` |
| 12, flare | PASS, FIRST PERSON: strike, burn; its end was hidden live by another game's window. It lights with the RIGHT MOUSE BUTTON (`AltFire`, `flareHeldAnimSetup.Update`), not with the light key |
| 12, burning axe | PASS, FIRST PERSON: lights, burns through two swings, burns out (`shots/hw_cmp.jpg`). Script `BurnableCloth`; fuel cut by hand to 1.5 s |
| 12, torch | NOT checked: `Inventory.Equip 75` (FireStick) throws KeyNotFoundException. `BurnableItem` not seen |
| 12, burning weapon in the watcher's own hand | NOT checked. Fire in THIRD PERSON: NOT checked |
| 13, logs | PASS, THIRD PERSON: 1, 2, 1, 0 logs on the shoulder as in the run (`shots/hg_cmp.jpg`). The logs were lifted and dropped by command (`Logs.Lift`, `Logs.PutDown`), not from the ground |
| 8, clicks and swim | NOT started |
| 2, a runner walking through a cave in THIRD PERSON | NOT started |

No `Held lights:` warning, no plugin error.

## Found: a cave run is drawn without its cave
Spot with no start state, cave run, watcher on the surface. WATCH by a click in Practice > TIMES: the replay plays under the open sky, with no cave walls (`shots/cu_all.jpg`), one try. Log: `playing in the world as it is - the spot has no start state`, `IsInCaves` False.
The same picture by command: from the surface `restart` the cave spot, WATCH 0.8 s later. `IsInCaves` True, still no walls 7.5 s on (`shots/c_all.jpg`, row B; it also came in `hw_cmp.jpg`). With 5 s between them the cave is there (row C), one try.
Not checked: v0.24.490 (so not known to be new), a spot with a start state, how long the wait must be. No inbox entry found for it.

## Not started
PR 150 at 02ef90de (the coordinator's six points, in place of the quick load errors and the page turn).

## Handover, in this order
1. Step 8's clicks and swim; a runner walking and turning in a cave, THIRD PERSON. WATCH it only after 5 s in the cave.
2. The cave finding on v0.24.490, and with a start state.
3. PR 150, its own build on main.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\638948470459\scratchpad\t` (new ones in `tools/`), starting copy beside it in `bak`. Change the session number in the files that have it.
- denis's config has `Display.BorderlessWindowed` on: the game then opens at 2560x1664 and the size is shared. Set it to false in the test config before the launch.
- The light key is Q; 1.5 s holds work (the game asks for more than 0.5 s).
- `ToggleReplayCamera` plays the BEST run, not the newest: move older runs of the spot away and `Reload`.
- `call` / `get #handle` needs the component first: `BurnableCloth._fuel`.
- Window grabs show whatever lies on top: the other games open at the same place. Check a dark frame with a bridge shot.

## End
Game closed; config, plugins (the v0.24.490 files) and patchers equal to the starting copy taken after denis's session, save slots equal to the backup, `game` free, `alone` never taken. Sends off, site address dead, speedrun.com key emptied during the test; `runner.txt` unchanged. denis's queued problem report is back in `problems/pending`. `LogOutput.log` is this session's; the log of denis's session is kept in `...\638948470459\scratchpad\afternoon`.
