# T-1586's four kinds, T-1588 33 and 37.2, T-2890's crane, sitting 26: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`. Dev build of 803552a4a (the coming v0.24.559, calls itself v0.24.558). Pieces in `tools/` (`do.sh <piece>`), what they printed in `output.txt`.

| Step | Verdict | Seen |
|---|---|---|
| T-1586 hole in a floor | PASS | hole there from its moment. 1 thing differs: the dust cloud of the cut (`ShelterCollapseDust`), in the run only. `hole-sticks.jpg` |
| T-1586 bridge between two platforms | PASS | blueprint and finished: 0 differ. `bridge.jpg` |
| T-1586 big drying rack | PASS | blueprint and finished: 0 differ. Its blueprint hangs some 500 m from him in this game, so the bridge put it before him (`localPosition 0,1.6,-3`). Whether the book offers it at all was not read. `big-rack.jpg` |
| T-1586 sticks on a defensive wall | **FAIL for the blueprint**, PASS finished | placed and unfinished, its outline is not in the replay: 25 meshes missing. Finished: 0 differ. `hole-sticks.jpg`, third row |
| T-1588 33, a lit fire broken, the state loaded 6 s and 90 s later | PASS | gone, and back with logs, flames and light (0 differ at once after the 90 s load); two shelters beside it: 28 counts through the 6 s load, none short. 4 flame pieces differ once at 6 s: a burning cannibal's, not the fire's. `fire-load-90.jpg` |
| T-1588 33, trap set again, one repaired whole in a base | seen before | `pc-2026-12-31-tester-2-aj`, `-al` |
| T-1588 33, a whole load through the title | NOT PLAYED | |
| T-1588 11, the file's size | NOT PLAYED | needs the whole test of all blueprints (40 min). This base's file: 45 KB |
| 37 step 2 with the Church | PASS | LeafShelter, Tower, Church, lit fire, 2095 meshes: WATCH's longest frame **247 ms** (buildings off), **223 ms** (on), limit 300. Same start, without the Church: 239 and 244. 19 logs at the top of the 60 m tower lie 5 to 8 cm off, not visible |
| T-2890 10, crane ridden down, then RESTART | PASS | a real crane, E, up 9.6 m, S down 4 m, still held: RESTART puts him at the spot, free, walks 6.3 m, axe in the hand, the platform down again; E takes the crane again 4 times of 4. `crane-down-restart.jpg`, `crane-ride.jpg` |
| Sitting 26 | NOT PLAYABLE in copy 2 | no run file there from before 24 December. T-1551's bar and HUD over an icon on a new run: not played |

Now and then E let go of the crane again at once (2 of 4 with no load before, 1 of 4 after a RESTART): the scripted 3-frame press is the likely cause, not proved.

## The missing outline: readings asked for by the coordinator (`c1`, `c2`)

- While unfinished: the blueprint is `Ex_WallDefensiveChunkBuilt(Clone)/Ghost_Ex_WallDefensiveChunkReinforcement(Clone)` (under the wall, has `PrefabIdentifier`), its own renderer disabled.
- What is drawn hangs elsewhere: a scene ROOT `WallChunkGhost` at (657, 93.47, -712), only a Transform, no identifier. Under it 5 x `Ghost_ExLog_WallDefensiveReinforcement(Clone)`, each with 5 drawn children: 3 x `r` (mesh `default`, 199 vertices), 2 x `s` (`default`, 1481). Renderer on, material `GhostClear`, layer 1.
- `SceneWatch.Things.Count` 10 before, at the placing and 5 s later. Last two: `Ghost_LogHolder(Clone)` (16 Ones, `Ghost_LogHolder`, Whole True) and `Ex_WallDefensiveChunkBuilt(Clone)` (7 Ones before, 8 after, `Ex_WallDefensiveChunkBuilt`, Whole True). `WallChunkGhost` is none of them.
- Log: `Replay: WallDefensiveReinforcement placed at ...` and `built at ...`; `Replay buildings: the run recorded 11 building(s), 175 mesh(es), 192 change(s)`; `11 of the run's 11 building(s) with 175 mesh(es) made`. No `not shown, not in this game`.
- So the recorder never takes `WallChunkGhost`: the drawn part has a root of its own. The run's file (15 KB) has no line naming it or the reinforcement; it is in copy 2, spot `e2e-s32-outline5204`.
- Floor hole in the hands: `player/player_BASE/Build/BuildingPlacerMed/Ghost_Ex_FloorHoleCutter(Clone)`. Placed it cuts at once: no unfinished state. The bridge's placed blueprint: root `Ghost_Ex_Bridge(Clone)`, shown right in the replay.

**To play it again:** run, defensive wall, reinforcement blueprint on it, wait some seconds, finish it, end, WATCH.

## How each was built (for the scripts)

- Hole: stand 9.65 m before the floor's middle, Make FloorHole, `press Build`. Sticks: 4 m before the wall, Make, `press Build`, then BuildProbe Build.
- Bridge: on a platform's top, 50 down toward its edge, `press Fire1`; the same from the other's top; `press Build`; Build.
- Crane: `press Fire1` sets its foot, look up 40 for its top, `press Build`, Build. No cliff needed. E: 0.8 m from the rope, looking 30 down. The real E key did not reach it, `press Take` did.
- Church: its trigger lies 14 m from its place, finish it there. Round 37 step 2 still builds it with a reach of 10 and leaves it out.

## The PC

Game closed by the script, Steam running. Saves put back, 0 of 48 files had changed; kept in `C:\Users\user\Documents\Claude\saves-keep-2027-01-02-s32`. Both plugin files of this build are in copy 2. Window size by `window-size.py`: 2560x1664; `play-hands.py` said 1920x1080 was saved before it began, as in the two sittings before.
