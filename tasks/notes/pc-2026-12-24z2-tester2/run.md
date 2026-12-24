# PC test, tester 2 (copy 2, fourth session), Dev build of 238d8071e (reads v0.24.506; released as v0.24.507), 2026-12-24 from 17:06 UTC

Slot 5, the slot list says ANONYMOUS, build id 12345678. Sending off, key and token empty. Scripts in `tools/` (they need the earlier session's helpers).

## T-1588.md 40, what is really taken off: PASS (`zz40.py`, `zzback.py`, `zzfar.py`)
- **Log holder with 5 logs** (`ItemHolder.Items` set, then its `OnDeserialized`; `forceRemoveItem` takes one). A log taken off 0.05 s before the
  runner was put 125 m away is gone in the replay from far (0.1 and 1.2 s later) and from near again, forward and jumped to backwards.
  One taken off while the runner stood 125 m away still hangs there in the replay from far, and is gone once the runner is back, as in the run.
- **Log cabin**, two of its four parts by `Collapse`, the same way: no part comes back, from near or far, forward and back.
  About 0.1 s after the jump to 125 m the replay still draws the flying logs (12, then 28) and the run does not; 1.2 s later they are alike.
- The rest of the lists' differences near by are stones, sticks, snow and birds of the world, not the buildings.

### The far mesh seen by the last session: comes again, hardly visible
The game's own cut-off: the holder's `LOD_GroupToggle` has two levels, 10 and 70 m; past the second (read at 72 m and further) it draws neither.
The replay goes on drawing the far mesh `LogHolder_LOD2`. The logs themselves are drawn by both, so in the run they hang there without a frame.
`pics/holder-60-72-80-90m.jpg` (run left, replay right, enlarged 2.5 times): from 72 m a few thin posts more in the replay. Alike at 50 and 60 m.
At 90 m the picture shows a second small building the same way (bottom right).

## T-1588.md 41, basic wall (`zz41.py`, `zz41b.py`)
| Building | Script | Far look |
|---|---|---|
| Basic wall (`WallEx`) | `WallChunkLods` on its child `lods`; no `LOD_GroupToggle`, no `LOD_SimpleToggle` | two more `WallChunk(Clone)` objects stand there all the time, switched off as whole objects; at 60 m and further the logs are `default_LOD1` |

**A holder on a raft broken while the raft stays: PASS** (`zzraft.py`, `zzraft2.py`). A food holder built on a raft that lies on land (it became a child
of `RaftBuilt(Clone)`), its `BuildingHealth.Collapse` in a run: 24 flying pieces compared at 0.12 to 5 s, 0 wrong, furthest 0.10 m; the raft stays in both.
No "goes without" line and no exception in the log. The mannequin did not attach to the raft (it stood beside it), so it was not tried.
Seen: the brown dust of the break (`DustBurstLitBrighter`, `Woodbits`, plain in the run's pictures for 5 s) is not in the replay.

## T-1588.md 42 by an axe: PASS (`zzaxe4.py`)
One swing of the plane axe (`press Fire1`) at the front part of a log cabin, its `_hp` set to 1 before: 16 flying pieces about 0.1 s after the break, 12 at
1.5 s, 0 wrong, furthest 0.14 m, no white box in the lists or the pictures. The boxes behind the logs (`Cube`, 4 on a side, 2 on the front):
`Renderer.enabled` False before the break; at it and 1 s later not read, they are destroyed with the part. None is in the run's list of what flies.
Recorder 0.200 ms a reading, worst 0.380 ms.

## T-1588.md 43, the others that break: PASS (`zz43.py`, `zzbomb1.py`, `zzbomb2.py`)
Broken by their own `Collapse` with the runner beside them, samples at about 0.1, 1.5, 3.3 and 5.9 s:

| Building | Flying pieces compared | Wrong | Furthest |
|---|---|---|---|
| Basic wall (`WallEx`) | 14 | 0 | 0.18 m |
| Leaf hut | 31 | 4 in the first sample only: they fly fast there and are more than 1 m off | 0.96 m |
| Deadfall trap | 19 | 0 | 0.33 m |
| Tree house | 176 | 0 | 0.24 m |
| Raft (small) | 42 | 0 | 0.04 m |

No mesh is missing that the run draws. Dust, wood chips and loose leaves of a break are particles and are not in the replay (seen in the pictures).
A large raft standing whole beside it: 14 of its rope meshes are turned by about 10 degrees against the run and 1 to 2 % off in size (skewed objects); not seen in a picture.

**Broken by a bomb with the runner 40 m away: PASS.** The timed bomb thrown at the medium log cabin (its `_hp` lowered first: one bomb takes 90 to 600 of 1000).
Seen from 40 m throughout: 90 flying pieces compared, 0 wrong, furthest 0.34 m. In a second run the runner was put 5 m from it 1.7 s after the break: 59 pieces,
0 wrong, furthest 0.22 m; the logs lie in the same places and go at the same time (`pics/bomb-then-near.jpg`, run left).

## Handover (stopped at the context cap, about 17:32 UTC)
- **Not begun:** T-2310-in-game.md 2 (a cannibal's and a baby's name), 4, 5; T-2153.md 3's rest and 8.
- **State:** my game closed, `game-2` free, no local site started, `runner.txt` not touched, nothing sent. Config and `segments/e2e.txt` put back, my 16 runs
  removed from copy 2, Slot 5 equal to `saves-backup-t75-start`. `Slot1.e2e-backup` in folder 0 is not mine (tester 1 was working).
- **To go on:** in this checkout (`keen-lichterman-bbcb45`) `game-copy.py off`, in the new one `use C:\ForestCopies\2 --slot 5`; build the bridge
  (`dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli`); put the checkout's name in `C:\ForestCopies\t73\tools\g.py` and `ins.py`; take the lock; `rel.py`, `sl.py`.
  `zrun.sh <out name> <script>` keeps the output in `C:\ForestCopies\t75\out`. Keep each script under a minute: load the save in a call of its own.
- For T-2310: `o_en.py`'s `enemy()` puts a cannibal in (`spawnMutants.amount_male`; a baby is `amount_baby`), `o_hit.py` lets it hit. The local site's tools and data:
  `C:\ForestCopies\t73\site\t\tools\lsite.py`, `ldata`. Wall and cabin: `zz43.py`'s `put` with `WallEx` and `LogCabin`.
- Lists of what is drawn name a holder of logs `ItemHolder`, not `LogHolder`; `press Fire1` needs 10 frames to swing.
