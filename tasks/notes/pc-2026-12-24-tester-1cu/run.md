# PC tester "tester-1", 2026-12-24 from 01:52 UTC: v0.24.501, T-1772.md item 3, then T-1710.md part 2

Main install, frozen 93f7075f4, Dev build (calls itself v0.24.500), exe start, Steam closed, build id 12345678, 1920x1080. Sends off, key and token empty in
the test config. Follows `pc-2026-12-24-tester-1ct`. Cave 5 door on foot, switch 20 on, 30 off, `SpikeMs 20`.

## T-1713
| Step | Result |
|---|---|
| 2, nothing left behind | **PASS**, 3 entries. A clean-up by hand 10 s after the door frees 0 textures, meshes, materials, clips, objects; native memory 0 to 1.9 MB, private MB 0 to 2.4 |
| 2, can the measurement see a leak? | Yes: with the clean-up skipped (switch 30 on) the same one by hand frees 138 textures, 171 meshes, 77 materials, 17 clips, 666 objects, 13.3 MB |
| 1, one frame an entry | **FAIL in 5 of 11 entries**: two frames of about 368 ms, 2 frames apart, no `merged` line. The other 6 have one (366 to 447 ms) with `merged into the one running`. v0.24.500: two frames in 3 of 4. No `one more` line in either |
| 3, exits, a Quick load | **PASS**: private MB after three exits 2698, 2706, 2697; a savestate restored in place from the cave door: no exception, 2689 before and 2679 after |

- Two frames, the entry whose log I read: the game's first clean-up (`GreebleZonesManager.DelayedCleanUp`) was over when `SceneUnloadInCave.DelayedCleanUp` asked for the
  second, so nothing was running to merge into. Both are the game's own.

## ArgumentOutOfRangeException at the door: the game's own, in both versions
At the first entry after the game's start and load, not at the later ones: v0.24.501 2 of 2 starts, v0.24.500 1 of 1, the same stack. `unity.log` has the same line from
v0.24.486 on 2026-12-21 23:29:25. The plugin's logs keep only the first line of a stack; this whole one is from a log hook of mine (`exc.sh`, `Mem1.cs.txt`):

```
ArgumentOutOfRangeException: Argument is out of range.
Parameter name: index
System.Collections.Generic.List`1[UnityEngine.GameObject].get_Item (Int32 index)
mutantController+<updateCaveSpawns>c__Iterator4.MoveNext ()
UnityEngine.SetupCoroutine.InvokeMoveNext (IEnumerator enumerator, IntPtr returnValueAddress)
```

No method of the overlay is in it. Not checked: the game without the overlay.
