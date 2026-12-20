# PC in-game findings, 2026-12-20 night (thread dwgu55)

Build: PR 93 Dev build f6d8ef42 (banner v0.24.482), 2560x1664 borderless.
PC EXPO is off since 2026-12-16: do not compare these timings with older ones.
Driven over the bridge only (no screen clicks after 01:35 UTC, the author's ask);
two clicks on the Practice tab's RESTART were made before that.

## T-0987 - the blueprint stays out after loading another spot: reproduced, cause found

Steps: restart `andromeda bridge` (s-f2b06927450b; its start state pulls out a
Swap_Floor blueprint: log "blueprint Swap_Floor pulled out"), open F2 >
Practice > ONLINE > Labskip Jumping Section > RESTART (s-82bcc808d1c3).
Twice out of twice the floor ghost is still in the hands at labskip, with the
place (E) / rotate (R) icons: `labskip-ghost-1.png`, `labskip-ghost-2.png`.

State at that moment (bridge): `Create.CreateMode = False`,
`Create._currentGhost = Ghost_SwapFloor(Clone)`. The same pair is already
there at andromeda after F2 opens (CreateMode false, ghost set), so opening
the overlay / pause puts CreateMode down without destroying the ghost.

Cause: `Game/BuildMode.PutAway` returns early when `CreateMode` is false
(`if (!(bool)_mode.GetValue(create)) return "";`), so the restore
(`SavestateModule` line ~944) never calls `Create.CancelPlace`. The bridge's
`restart` (no F2 open in between) put it away; the menu path does not.

Fix to build: PutAway also acts when `_currentGhost` is non-null (or
`_currentBlueprint`), calling CancelPlace; a test on the guard in Data if it
moves there.

Side finding (seen once, not reproduced in 2 more tries): the first menu
RESTART of labskip after andromeda unloaded `endgame_streaming` during the
restore ("streaming force-unloaded", "areas after the restore: endgame no")
and never loaded it back: the player fell through the void (y -495 -> -740).
The later tries logged "endgame: loaded at capture, not by the load - loading
it" and were fine. Log lines 672-705 of that session are in this note's
evidence (`labskip-void-log.txt`).

## T-1020 - hitch on meds / equipping / closing the inventory: measured, the game's, cause found

Measured with `FrameTimer.SpikeMs = 8` and `Spikes()` around each step
(bridge, one command a frame):

| Step | Frame |
|---|---|
| open the inventory | no frame over 8 ms |
| close the inventory | 217-231 ms, every time (10 of 10) |
| `Inventory.Equip(80)` outside the inventory | 10 ms |
| `HideAllEquiped` | none over 8 ms |

So equipping or using meds hitches because it is done in the inventory and
the inventory then closes. Bisecting `PlayerInventory.Close` (IL) step by
step: ApplyMaxFrameRate, HudGui.CheckHudState, VirtualCursor, the close
sound, the tag, `_inventoryGO.SetActive(false)` all cost nothing; setting
`LocalPlayer.MainCam.enabled = true` alone costs 217-220 ms, and a Close
with the camera already enabled costs 11 ms.

With every image effect on MainCamNew off it is still 218 ms. With
`MainTerrain.drawTreesAndFoliage = false` the re-enable costs nothing, and
turning foliage back on with the camera already on costs 214 ms: Unity
rebuilds the terrain's detail (grass) patches for a camera that was
disabled (the stack sampler shows DetailDatabase::GenerateMesh /
DetailRenderer::GrabCachedPatch). Detail distance here is 250.

Not ours: the game disables MainCam while the inventory is open
(PlayerInventory.Open) and re-enables it on Close.

State-neutral fix idea (to build, rule 7 proved above): keep MainCam enabled
while the inventory is open and stop it drawing instead (cullingMask 0 or
the camera's render skipped), restored on Close - nothing in the game's
state changes, only which camera draws. Needs a check that the inventory
scene (InventoryCam) still draws on top and that the cost while open stays
low.

Script used (bridge `run`):
`press Inventory`, `wait 1.5`, `call static:ForestOverlay.Game.FrameTimer Spikes`,
`set #<MainCamNew> Camera.enabled true`, `wait 0.5`, `call ... Spikes`.

`scripts/sample-stacks.py` read the game folder from a G: path only; it now
takes `FOREST_ROOT` (this branch).
