# PC tester "tester-1", part 56, 2026-12-23: 79304915 (Dev), the replay bug hunt

Main install, Slot 1, through Steam, 1920x1080. Goes on from part 55 (`pc-2026-12-23-tester-1bm`). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here.

| Task | Result |
|---|---|
| T-1362, savestate right after a replay | PASS |
| T-1361, online run that arrives late | PASS |
| T-1364, body and hands at 0.000 | PASS |
| T-1369, the pickup that starts a run | PASS |
| T-1363, health while waiting for the first move | PASS; co-op NOT tested |
| T-1365, inventory and book in a replay | PASS |
| T-1360, `Failed()` in a replay | PASS for view, body, time; enemies NOT checked (NoEnemies was on) |
| T-1366, T-1367, T-1368, the real deadfall | NOT TESTED |
| **New: the icons at a drying rack are missing in a replay** | **FAIL**, below |

## What was seen
- T-1362: replay ended and `capture` in the next frames (bridge): `error: your items are still coming back from the replay, try again`, twice; 1 s later it saved. A capture already running when Esc came: it finished and the own items came back too. The refusal is short: a capture sent right after a real Esc (about 0.3 s) was already allowed. F6 saves a spot without a start state, so it is not refused.
  - Still lost, on this build: 2 carried logs, and a bomb's `ActiveBonus` (I-0616). The log fix (`PlayerKeep.cs`, `PutDown`) came after 79304915, so retest it on the next build.
- T-1361 (`online-late.jpg`): the local stand-in site held the file back 9 s. Overlay closed, run started: still Running at 11 s, camera off. Log: `Site run 901: not played, the overlay was closed or a run began while it was fetched.` The page then says "Fetched. Click WATCH."; WATCH played after 0.2 s with no second download.
- T-1364 (`at-zero.jpg`): bar dragged to the start with the mouse, first and third person. Top four: a zone-start run of this build, with a log on the shoulder. Bottom four: a run of 2026-12-22 (spear), which starts on the first input.
- T-1369 (`item-start-live.jpg`, `item-start-replay.jpg`): spot `zzit` starts on `item 123 >= +1`, five meats on a rack. Replay: 4 at 0.000, 4 at 6.35 s, 3 at 6.9 s (second one taken at about 6.4 s), 4 again after a seek to 0, all 5 after Esc. Bushes and the far chopped tree not tried.
- T-1363: 40.0088 with target 90 before; 56.4 at the end of a 33 s replay; 40.0088 at once after Esc and 3 s later, time scale 0, still waiting; the first move started the run.
- T-1365, T-1360 (`menus-and-failed.jpg`): bag at 3.36 s, book at 7.05 s, both closed at 9.9 s. `Failed()` at 10.81 s: `Replay camera: off - the module failed`, time scale 1, live view, he could walk.
- No exception in the log of the second launch (all but T-1361 and T-1362).

## New: drying rack icons (`zzit`, run `..._21.216`)
Live, the meat, the arrow, the count and the key (E or V) stand at the rack the whole run; the replay shows none of them, and the unpacked file has no prompt line (only one `qs`). The HUD has them in `HudGui.DryingRackWidget` (`ItemListWidget`), and `UiWatch.cs` does not name that field. That this is the cause is read from the code, not proved. By the same reading `RackWidgets`, `GardenWidgets`, `StewWidget`, `FireWidget` and the `Multi*Widget`s may be missing too: not tried.

## Next, in order
1. T-1366: E at a rack has no visible ring, so use C on a blueprint (it has a hold bar). Hold C before its key comes up, finish, restart the game, WATCH.
2. T-1367, T-1368, then a deadfall sprung by walking into it.
3. T-1360 with live enemies; the logs after a replay on the next build.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\468227180332\scratchpad\t\tools` (copy the folder; replace that id and `serene-ardinghelli-c19f3c`; build `scripts/build-mcp.py`). `..\dll\new` = this build. `..\aside` = the spots and runs.
- Start: `reset.sh`, `testcfg.py http://127.0.0.1:5084`, `setup.sh`, `spots.sh`, `stub2.py` (file delay in `delay.txt`), `go.sh ../dll/new`. `go79.sh` turns the game's console on, whose panels cover the shots.
- denis's config has god mode on, and the overlay puts it back each frame: use `setting game.godmode off`, not `Cheats.GodMode`.
- A log given with `AddItem` stays on the shoulder until a relaunch and hides what is in the hand.
- Keys here: Tab (0F) bag, F (21) book. V in a replay is PLAYER / FREE CAM; third person is the mouse wheel.
- `capture <name>` never overwrites: a second one is `<name>-2`.
- `alias.py` failed (RunUnpack was built, but `dotnet run --no-build` ended with an error, not looked into).

## End
Game closed, lock free, stand-in site stopped. Config, plugins (v0.24.492), patchers, log and saves equal my starting copy. Real registry: 2560x1664, only Unity's session times differ; nothing imported. Sends were off, speedrun.com key empty, no POST reached the local site.
