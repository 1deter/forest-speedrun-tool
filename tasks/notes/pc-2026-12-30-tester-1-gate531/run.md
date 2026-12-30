# The gate of v0.24.531, session 1. "tester-1", 2026-12-30, from 13:46 UTC

Dev build of c4a7134a8 (it calls itself v0.24.530), main install, no other game open, Steam closed, test settings in first, slot 1 of saves folder 0
(a copy of its slot 5), ANONYMOUS seen before the load. Everything built anew, things put on and taken with the game's own keys.

## T-2802, racks: PASS, all eight steps

| Step | Result |
|---|---|
| 3 | gun in the state, spear in its place, Quick load: the gun alone; two RESTARTs one after the other: still one |
| 6 | 2 rocks and 1 in the basket: the same after two Quick loads, `_nextItemIndex` 2, `ammoCount` 1 each time (did not grow). A third put on, all three taken (bag 6 to 9). One taken, the rest thrown from the seat with the real keys, Quick load: all three back. Empty state, 2 put on: none after; one can be put on again |
| 1 | axe, bow, gun: 1 each, `_storedItemGO` is it, after 3 Quick loads, 3 RESTARTs, 2 WATCHes (in the replay too) and real ESC. Take gives each. No blink in frames 50 ms apart over two Quick loads (the call RESTART uses; not filmed through RESTART itself) |
| 2 | empty state, spear and bow hung after it: none; a gun can be hung again |
| 4 | bomb and dynamite: steps 1 and 2 right. Ground weapon holder with an axe: 1 after three Quick loads, can be taken. The wall one was not built |
| 5 | meds against soda, both ways; bone armour against lizard skin, both ways; both empty: only the state's is there, soda can be taken |
| 7 | 13 racks, three Quick loads: `RackCopies.Before` 0.047 to 0.068 ms, `After` 0.004 to 0.026 ms; `Tick` was not measured. Measured as the calls' own time, not against the older build. `MultiThrowerItemHolder` is not under `still searched for` |
| 8 | Full load and the slot: weapons and explosives as before (thrower, food and armour were empty in those) |

## Loads

Start, first load, Quick loads, a Full load, the slot: no exception. Quick loads in place 164 to 185 ms before the first Full load, 213 to 262 ms after it (also without the extra racks, 216 to 218). See the second finding.

## T-2261, a taken plant: steps 1, 2, 3, 5 PASS, step 4 open

Own run, marigold taken with the game's own prompt, WATCH from 179 m. `marigold-berry-replay.jpg`: row 1 stands 4 m and 1 m off with its leaf, then gone near and at 4 m, no leaf; row 2 first two: back on the bar plant and one leaf again, forward gone.
After real ESC his own marigold has leaf, key, and can be taken (`marigold-own-after-esc.jpg`).
**Step 4:** after the take a mouth picture still stands over the berries' bush (last picture). The bush holds three pickups and the one taken by handle was listed at another bush, so whether that picture belongs to taken berries is not known.

`Replay world: the run changed 728 pickup(s), 0 bush(es), 0 tree(s); 0 found here now (0 pickup(s) by their scene object), 0 trunk(s) fall. Not here yet: pickup 226 at (130.6, -122.0, -155.6), pickup 226 at (130.6, -122.0, -155.6), pickup 226 at (130.6, -122.0, -155.6), pickup 226 at (130.6, -122.0, -155.6), pickup 226 at (130.6, -122.0, -155.6), pickup 226 at (130.6, -122.0, -155.6), pickup 226 at (130.6, -122.0, -155.6), pickup 226 at (130.6, -122.0, -155.6) and 720 more`

## Found

1. **A warning after every Quick load, RESTART and WATCH:** `Rack copies: 17 place(s) on weapon racks not hung anew within 10 s of the load; left as they are.` The 17 are not racks but the door weights in the caves (`TriggerDoorWeight`, 16 rocks by the ledge room, 1 skull by the endgame door), which are WeaponRackSlots too. Each still had one thing. New in this build.
2. **After a Full load one pickup is counted as taken again and again:** item 226 (PhotoCache2) at (130.6, -122.0, -155.6), a cave. `PickupKeeper: 2443 ... 4104 ... 15065 pickup(s) taken since the capture stay away`; the first such line comes after the first Full load. My 22 s run holds 728 of them, so the Replay world line says 728 where 2 were taken. Whether the older build does it too, and whether it is what makes the Quick loads slower, was not looked into.

```
     41 Rack copies: 17 place(s) on weapon racks not hung anew within 10 s of the load; left as they are.
     11 Rack copies: 4 thing(s) the state doesn't hold, or holds once, taken off racks after the load.
Wake notes: 44 kind(s) of the game's scripts are noted as they wake, by 45 hook(s) in 32 ms; still searched for: DoorWeightOpener, WallDefensiveGate, WallDoor, SuitCase, BreakCrate, BreakStoneSimple, BreakWood, CutStalactite, CutPlant, glassShatterEvents, PlayerPickupTimmyAction, activateTimmyPickup, MaterialSlideShow, secondArtifactController, hangingRopeTrigger, FireDamage, Craft_Structure, TripWireTrigger, RainCollector, rockThrowerAnimEvents, activateSledPush, activateHangGlider, PlayerHangGliderAction, playerZipLineAction, PlayerGirlPickupAction, PlayerGoodbyeTimmyAction, CamController, lb_BirdController, gooseController.
```

## Left

T-2261 step 4 with one bush of known berries; the wall weapon holder; `RackCopies.Tick`; all of session 2.

## The PC put back

Settings, plugins, updater equal to the files found (117, 4, 1), v0.24.530's released files in; my Slot1 removed, the saves as before; window size 2560x1664 before and after ("the author's window size is 2560x1664, as it was"); Steam started again.
