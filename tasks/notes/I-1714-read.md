# I-1714: suitcases gone at every second Quick load - what the PC has to read (about 20 minutes)

Not a test, nothing is mended yet. The cause can't be told from what is in the repo: the bodies of `GreebleZone.Spawn` and
`SpawnIndex` were never read, and nobody has read the zone's marks on a turn when the suitcases are gone.

**Known** (IL in t1046-baseline/T-1046-il.txt on claude/project-thread-pgyn3s, session AO's readings): each Quick load unloads the scene
`MainSceneGreebles` and loads it again, so the zone object is a new one each time, and takes its marks from
`GreebleZonesManager._greebleZonesData`. As it unloads, the game writes 255 (taken) for each place with nothing standing in it.
On a "gone" turn the zone says it shows, has 8 places, all null, and the suitcases lie switched off in the pool.
**Not known:** whether the marks are 255 on that turn (then who wrote them), or right (then why nothing is put up).

A Dev build of 543's code (e5aa225cf), copy 2, a throwaway save, sends off, saves backed up. No replay in any of it.

## A. IL, no game needed

`dotnet run --project tools/ILScan -- body "<name>" --asm "<...>\TheForest_Data\Managed\Assembly-CSharp.dll"` for each of:
`GreebleZone::Spawn` (gives `SpawnIndex` too), `GreebleZone::ScheduledSpawn`, `GreebleZone::MainThreadRefresh`, `GreebleZone::ThreadedRefresh`,
`GreebleZone::OnDisable`, `GreebleZone::OnDestroy`, `GreebleZone::get_Data`, `GreebleZone::set_Data`, `GreebleZone::get_InstanceData`,
`CustomActiveValueGreeble` (the suitcase's class comes with it), `GreeblePlugin::Instantiate`, `GreeblePlugin::Destroy`;
and `type GreebleZone`, `type GZData`.
**The repo is public: no listing goes into it.** Write what each does in words, with the names of the members and the order of the calls, as far-things.md does.
Most wanted: every way out of `SpawnIndex` before something is put up, who reads and writes `_instancesState`, `Destroyed`, `Spawned` and `scheduledSpawnIndex`,
and what a suitcase writes to its zone's marks as it is switched on and off.

## B. The marks through five Quick loads

Stand by the suitcases of session AO (zone at (955, -607), 8 places), wait 3 s, take one state, then Quick load it 5 times, 8 s apart.
Find the zone anew each time (its handle dies with the scene). Its number in the manager's list: `Data.GZMid`, read once at the start; it stays the same.

Read just before each load, and 0.5, 1, 3 and 8 s after it:

1. The manager's `_greebleZonesData[number]`: the 8 bytes of `_instancesState`, and `_seed`. This one also **while the scene is away** (as soon after the press as the bridge answers).
2. The zone's `Data`: the same two. Is it the same object as in 1?
3. The zone: `currentlyVisible`, `scheduledSpawnIndex`, `Instances` (which are null), and for each place `InstanceData[i].Destroyed` and `Spawned`.
4. A neighbour that is **not** a suitcase zone (plain plants, in view at the same spot), and a flare crate's zone if one is near: 1 and 3 in short. Do they take turns too?

What it tells: bytes 255 = somebody marks them, and the reading in which they first turn says who; bytes 252 or 253 with `Destroyed` False = `SpawnIndex` gives up, see A;
bytes 252 or 253 with `Destroyed` True = the zone's own list is stale.

## C. Two controls (B's reading 1 and 3 at 3 s are enough)

1. **Without a load of ours:** into a cave and out again on foot or by the game's own way, back to the same place, three times. Gone every second time too = the game's own doing, the plugin only shows it more often.
2. **How long the scene is away:** two Quick loads 1 s apart, then two 20 s apart. Does the turn go by the count of loads or by the time between them?

If there is time: B's five loads once with the last released build (542), only there / gone.

Write the readings as a table with the time after the load, into the session's run.md.
