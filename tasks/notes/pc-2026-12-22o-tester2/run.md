# PC tester-2, 2026-12-22 04:55-05:05 UTC: T-1000, T-1004, T-0974

Game copy 2, Slot 4, PR 120's Dev build (0.24.487), bridge and a probe DLL only. Follows `pc-2026-12-22n-tester2`. No plugin code changed.

## T-1000: an empty menu after Edit HUD: cause found; whether it is the author's "blurred screen" is not proved
- **Steps:** new launch, load a save, `/`, pick EDIT HUD (the main menu not opened yet), Esc out of Edit HUD. A black screen with only
  FOREST OVERLAY and EDIT HUD: no tabs, no BACK (`t1000-empty-menu.jpg`, top right). Esc closes it and the game runs on, but **every later F2 shows
  the same empty screen until the game is restarted** (bottom right). At the title the same, and there it was reached with `BeginHudEdit` alone.
- **Cause:** `_tabLabels` and `_tabRaw` must have the same length. `DrawTabStrip` (`MainWindowModule.cs:611`) adds to `_tabLabels` only. On Esc,
  `DrawContents` runs `ReleaseFocusIfAsked` -> `StopEditing` and goes on to the old tab strip in that same call. Then `DrawMenuContents`
  (`MainWindowModule.Menu.cs:377-378`) finds 7 labels and reads `_tabRaw[0]`: `ArgumentOutOfRangeException` on every draw. Read live: `_tabLabels` 7, `_tabRaw` 0.
  `_tabLabels.Clear` over the bridge mended it at once. v0.24.482 (the author's version) has the same lines.
- **Fix idea:** fill both lists in one place (or give each path its own), and return from `DrawContents` once Edit HUD was left in that call.
- **Second, small:** after `/` the first Esc in Edit HUD does nothing to see: it lets go of the search box, which still holds the keyboard
  (`focus released (control 1, name 'fo-search')`). The second Esc leaves Edit HUD.
- **Ruled out in game** (view, time, window, pause list, blur read at each step; end picture looked at): F2 > Edit HUD > Esc > Esc; pause menu > OVERLAY > Edit HUD > Esc > Esc; the
  same left with F2; F2 > Edit HUD > F2. All end in the game with no blur, or in the pause menu with its list.
- The picture is black, not blurred. No EscTrace line comes in these steps (it logs only while a mode such as a replay is on).
- NOT CHECKED: a real Esc, `/` or Enter key and a real click (tester-1); Edit HUD during a replay left with Esc; the author's 2560x1440; the Panels and Search looks.
  The search row was stood in for by setting `Editing` on and `_search` off, the two things its action does.

## T-1004: every drawing read; two of the mock's names are swapped
All `DrawingPickUp` in the game, with cave scenes 15, 16, 19 and 25 loaded by number: each `_id` N shows material `TimmyPaper_N`. IL agrees: the held
drawing is `TimmyDrawingsMats[_id]` (`DrawingsInventoryItemView.RefreshMaterial`). Pictures: `t1004-drawings.jpg` (number = id).

| id | Picture | Where | `BookWords` now |
|---|---|---|---|
| 1 | a cannibal holding a head | Cave 1, entrance room | Cannibal: right |
| 2 | a wooden door with crosses in a cave | Cave 1, big room | Plane taking off: **wrong** |
| 3 | dad and Timmy, a plane above | Cave 1, big room | Cave barricade: **wrong** |
| 5 | the red man holding Timmy's hand | Cave 2, giant lake | Red man: right |
| 6 | the sinkhole among trees | Cave 5, room 1 | Sinkhole: right |
| 8 | a diver with fish | Cave_HC_Props, entrance hall | Rebreather: right |
| 9 | a red corridor with a dark door at its end | Cave_HC_Props, end hall | Vault door: fits, or "Red corridor" |
| 10 | dad holding an axe, Timmy beside | surface (-825, 110, 882) | Timmy and dad: fits |

- The list of eight ids (1 2 3 5 6 8 9 10) is right: 0, 4 and 7 have no pickup in the world (0 is only a prefab). 9 is in the main scene and again in its cave scene: one id.
- **For the build:** swap the names of 2 and 3, `DrawingsNamed = true`, the test in `BookWordsTests.cs:14`, and game-notes *The to-do wording and Timmy's drawings*
  ("not proven uniform" is now proven for the pickups).
- NOT CHECKED: the 100% tab with the names on (needs the build); the pictures on the book's own pages.

## T-0974: cause, and a way that works today
- **Seen:** WATCH at the title plays at once: grey emptiness, the ghost and its line, the title's menu on top (`t0974-title.jpg`, left).
- **Cause:** `StartReplayCamera` asks only for `Player.Found` and `Camera.main`, and the title scene has both (the player found is `FakeCave`, the camera `BG Cam`). Nothing asks
  `PlayerRef.AtTitleScreen`. PR 118 does not change it: `RequestReplay` (`PracticeRunModule.ReplayWorld.cs:57`) answers "at the title screen" and starts the camera in the world as it is.
- **What has to load first:** the game world, through the spot's start state. The plugin can already do that from the title: `restart <spot>` there went
  `RestoreWithLoad` -> `TitleLoad.Start` and was in game in 11.7 s, at the spot, slot set to none, timer armed. WATCH after it played in the real world (middle, right).
- **For the build** (on PR 118): with a start state, take the restore path at the title too instead of "world as it is"; nobody has a place to go back to, so the end needs a rule. With none, refuse with
  "load a game first" (decisions.md *Replay world restore*). A new-game run loads a new game.
- Check when building: `CanRestoreFor` passes at the title for the same reason, and `HerePlace` would keep the title's `FakeCave` place.
- NOT CHECKED: WATCH itself doing the load (not built); a real click; an online run whose spot is not on this PC; a new-game run; a start state in a cave or the lab.

## Next, in this order (none of it started)
1. PR 117's new head if it has come. 2. Enemies in replays: steps 3 (pale, painted, leader), 5 (the body at death), the rest of 6 (worms, instant-spawned cannibals, animals).
3. Regular / skinny cannibals (22l, step 8): fresh Slot 4, `List activeCannibals`, `capture`, `restore`, list again. 4. T-1055 live (candidates in 22n).
- From IL, for step 5: `EnemyHealth.Die` calls `clsragdollify.metgoragdoll` in one branch and sets the animator's `deathBool` with a later `goRagdollSafety` in another. Which kill takes which was not read.
- From IL, for step 3: `mutantTypeSetup.setPale` / `setPaleLeader` / `setLeader(painted)` / `setFireman(painted)` are coroutines that set the animator's `paleBool`, `leaderBool`, `firemanBool`, `skinnyBool`, `mutantType`.

## Tools and state
- `C:\ForestCopies\t12\tools` (a copy of t10's, aimed at this checkout: change line 3 of `mcp.py`), probe `t12\rprobe\R.cs`, last number 46.
  New: `fresh.py <probe n> 4` (close, launch, load the slot, probe: about 30 s), `slot.py` now waits for the end of the load, `v.py <out.jpg> <steps,..>` (walks menus and reads the state),
  `RD<n>Dr All <file>` (drawings), `RD<n>Dr Load <scene number>`.
- `press Esc` over the bridge is the game's own read of Esc, not the window's key event.
- The probe's `Rep Watch` throws at the title after the replay has started: the probe's fault, not the plugin's.
- Left: game closed, copy unbound, lock game-2 free, PR 120's Dev build in the copy, spots and start states as found. Saves backup: `C:\ForestCopies\saves-backup-t12-start`.
- No e2e this time: no new PR build came.
- The start read too much: 250k of context was reached after three items. Do not print whole source files or the long bridge help.
