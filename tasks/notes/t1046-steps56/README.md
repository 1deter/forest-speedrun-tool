# T-1046 steps 5 and 6, and the item juggle (T-1047) - v0.24.486 Dev build, 2026-12-21

PC: EXPO off, 2560x1664 borderless. Slot 1 (Creative / Peaceful), uploads off, never saved. Surface state captured at
(428, 78.48, -4) with axe + lighter held; `psj-kept` = the same file with `streaming = kept` in its header.
Tools: `../t1046-tools/kept.py`, `juggle.py` (both use `quick.py`).

## Step 5 - is the streaming unload needed: no object was deleted, nothing went missing
| Restore | command time | done line |
|---|---|---|
| kept x3 | 0.23, 0.17, 0.14 s | identifiers 237 -> 237, **deleted 0**, not found 0, problems 0, "every world pickup matches the capture" |
| unloaded x2 | 0.55, 0.58 s | the same numbers |

- So keeping it saves ~0.4 s per restart. Scene searches: kept 3 then 0, 0 (the cache works from the second restore on);
  unloaded 4, 4 each time. Frame lists: `kept-surface.txt`. See *Frames* at the end.
- None of the 236 `UniqueIdentifier` objects listed on the surface is in `MainSceneGreebles` / `MainSceneWorldStorySpots`.
- Things taken from a streamed scene since the capture come back with `kept`: a rope and Cassette 5 of
  `WorldStorySpots` collected (rope count 0 -> 1), `restore psj-kept`: both active again, rope count 0
  (`kept-after-streamed-pickups.txt`).
- Restored from inside Cave 6 (both scenes unloaded there, 16 cave scenes loaded): kept works, 0.63 s, deleted 0, the two
  scenes loaded again by the game.
- **Not tested:** opened suitcases / broken crates of `MainSceneGreebles`, and a `kept` restore on another save slot.

## Step 6 - CoopTreeId count: equal
8628 on the surface (both streamed scenes loaded), 8628 in Cave 6 (both unloaded). Active-only and inactive-too agree.

## Note 9, the "really delayed item juggle": reproduced (`juggle.txt`, `juggle-x2-end.txt/.jpg`)
Start state holds axe 80 + lighter 48. Times are from the end of the last command; hands read every ~0.1 s.

| Case | What the hands do |
|---|---|
| stick out, restart | empty, both back at +1.25 s |
| **stick out, restart, again 1.0 s later** | axe + lighter shown, **axe gone at +1.23, lighter gone at +1.72: hands stay EMPTY** |
| **stick out, restart, again 0.3 s later** | empty, both at +0.20, axe gone +1.10, back +1.20, **lighter gone at +1.64 for good** |
| **stick out, 4 restarts 0.4 s apart** | both at +0.10, axe gone +1.20, **both gone at +1.74** |
| stick out, restart, again 1.5 s later | empty, both back at +1.28 (clean) |
| **restart, then the runner pulls the stick out 0.3 s later** | stick, **swapped for axe + lighter at +0.96** |
| **restart 0.1 s after pulling the stick out** | **stick + lighter for 3.09 s**, then axe + lighter; the done line said "hands kept as captured" |
| mid swing, restart | empty, both back at +1.13 |

The end state of the 1.0 s case was run twice, empty both times (second time 4 s after, axe and lighter still in the bag).
Log in those cases: "Inventory full message hidden: item 80 - the game's re-equip after a restore fell back to adding it".
**Reading (not proved from IL):** the first restart's delayed re-equip is still pending when the second one runs, so two
of them work on the same hands. It needs hands that differ from the capture at the first restart; the baseline's
"twice" case held the same items, which is why it was clean.
Check for the T-1047 build: every bold row above must end with axe + lighter (or the runner's own stick) and no change after.

**The book, one restart is enough** (lead: tasks/notes/triage-2026-12-21.md, the author's own log):

| Case | What the hands do |
|---|---|
| **book open 1.5 s, restart** | lighter only, both at +1.32, **lighter gone at +1.81: axe only** |
| **book opened 0.2 s before, restart** | axe only, **swapped for the lighter only at +1.27: axe gone** (seen on the screenshot too) |
| **book open, restart, again 1.0 s later** | axe only, **lighter only from +1.32** |

One run each; every case was started from a clean restart 3 s before.

## Frames, kept against unloaded (`frames-kept-vs-unloaded.txt`, 3 pairs taken in turn, 6 s each)
| | frames >= 25 ms | total of the frames >= 10 ms |
|---|---|---|
| kept | 7, 7, 7 | 1008, 1152, 1055 ms |
| unloaded | 11, 11, 11 | 1211, 1067, 1118 ms |

Keeping the scenes removes 4 hitches and the ~0.4 s before the load, but not the total hitch time (within the run-to-run
spread), and its first two frames are bigger (193-250 ms each, unloaded 146-224). The 116-208 ms frames that come later
are in both, so they are not the streaming.
