# The last four items of v0.24.529's gate. "tester-1", 2026-12-30, from 07:42 UTC

Dev build of 531bb2809 (calls itself v0.24.528), main install, Steam closed, test settings in first, ANONYMOUS seen by real clicks before the first load, slot 1 of saves folder 0 (a copy of its slot 5).

| Step | Result | What was seen |
|---|---|---|
| T-2256 8 | PASS on the new build | The kept v0.24.528 run (76 s): 25 moments of book and pages, no exception. Not watched beside the old build; its book shows several tabs raised all the time |
| T-2256 7 | PASS | A real Esc ends the replay (no own menu during one); then own Esc menu, 4 pages, COLOR GRADING's list, a dragged slider, own book and a tab |
| T-2256 2, tabs at 1x | PASS | `tabs-live-and-replay.jpg`, 0.1 s apart; my live clock is fitted by 0.4 s |
| T-2325 1 | PASS | 10 starts filmed (`body` 5, `bag` 5), never the runner from outside; about 20 pictures/s, a gap of about 0.2 s at the load. Body 0.84 to 1.59 m off each time; put right before drawing 0.00 m |
| Costs | means PASS, a worst value over 0.5 ms | below |
| The link's blemish on the old run | there too | v0.24.528's run on the new build: FURNITURE white all over (`link-old-run.jpg`). Not watched on the old build |

## Costs in ms, windows of 4 s from zero

| Part | v0.24.528 mean, worst | 531bb2809 mean | worst per window |
|---|---|---|---|
| Recorder, standing | 0.022, 0.22 | 0.024; second run 0.036 | 0.28, 0.21; second run 3.32 (one call, first window after the profiler went on, cause not looked at) |
| Recorder, book open | 0.052 to 0.057, 0.50 to 0.64 | 0.054 to 0.062; second run 0.065 to 0.070 | 0.54, 0.76, 0.63, 0.57; 0.93, 0.68, 0.76 |
| Recorder, options | 0.024 to 0.028, 0.34 | 0.025 to 0.031 | 0.18 to 0.29 |
| Replay, camera part | 0.60 to 0.61, 0.83 | 0.31 to 0.53 | 0.44 to 0.95, once 1.01 |
| Replay, drawing, bar hidden | - | 0.02 to 0.08 | 0.08 to 0.43 |
| Replay, drawing, bar held up | 0.22, 0.47 (bar up: my guess) | 0.22 to 0.30 | 0.49 to 0.58 |

Run file 66.8 KB for 121 s (v0.24.528: 38.5 KB for 115 s). Not compared: the log's `Perf` line for `practicerun` (T-2325 5).

## The felled trees (for a later fix), names only

Trees: A a big maple (`MappleTreeBig`, local scale 7.12), half cut; B a thin pine (`PineTreeThin`, local scale 0.45), whole.

**a) `MassDestructionSaveManager.Update`** switches itself off and then goes once through `CutDownTreeIds`, looked up by absolute value among the active `CoopTreeId`s:
- Skipped: an id with no such tree; a positive id whose tree has no `LOD_Trees`. **Not looked at:** whether `LOD_Trees` is enabled, whether `CurrentView` is null, whether a stump is there.
- Negative id: its `LOD_Base` component is destroyed (on a server also `CoopTreeId.Goto_Removed`); no view, no stump.
- Destroys `CurrentLodTransform`'s object, if there is one. **Never `CurrentView`.**
- Stump: only when the manager's own `StumpPrefab` is set and the tree's **`localScale.x` is not below 1**. It takes `LOD_Trees.StumpPrefab`, else the manager's, at the tree's place and turn, scale of `High` if `MatchTreeScale`, and hangs it under the `CoopTreeId`'s transform (the tree).
- Then `TreeHealth.OnTreeCutDown` is raised and `LOD_Trees` switched off, stump or not.

**b, c, d) Live**

| Moment | A | B |
|---|---|---|
| before (A half cut, B whole) | `LOD_Trees` off, `CurrentView` = `Mapple3Big_Cut(Clone)`, `CurrentLodTransform` null, LOD -1, no children; 1 standing, 1 stump beside it (not a child) | on, `CurrentView` and `CurrentLodTransform` = the same `PineTreeThin_Mid(Clone)`, LOD 1, no children |
| felled state Quick loaded, 2 s after | all the same, plus the child `MappleTreeBig_StumpLod(Clone)`; 1 standing, 2 stumps | off, `CurrentView` destroyed, `CurrentLodTransform` null, no children, no stump |
| Quick loaded again | a second such child; 1 standing, 3 stumps | the same |
| felled state FULL loaded | off, view null, 1 child stump; none standing | off, view null, **no children, no stump** |
| then Quick loaded over the felled trees, 1st and 2nd time | 2, then 3 child stumps, all in one place, active | none |

So: the half cut tree stays because its model is only in `CurrentView`; the pine has no stump because its scale is 0.45 (lossyScale the same), in both kinds of load; every Quick load adds one more stump to a big felled tree.
Stump children: local scale 0.84, lossy 6, local position 0.

## The book's links in a replay (`links-live-and-replay.jpg`: live, replay, live, replay)

**What differs is a property block, nothing else found.** Read live (own book, cursor by the script) and from `ForestOverlay_BookCopy`, WATCH paused at the same page.

| | FURNITURE on the index | WOOD BENCH on its page |
|---|---|---|
| Path below the book | `IndexGroup/Index/6 ChooseSectionUtility` | `Pages/6 0 Build_Furniture1/GuiBuildWorkBench` |
| Script | `SelectPageNumber` | `CreateGui`, no `SelectPageNumber` |
| Mesh, order, materials | `default`, 0, one | `Plane`, 0, one |
| Local position; scale | (-0.01, 0.04, 0.04); 0.0215, 0.0008, 0.0002 | (-0.01, 0.05, 0.04); reads as 0 at two places |
| Material, instance id | `SelectBookPage`, 42260 | `Build`, 51898 |
| Shader, queue | `Lux/Standard Specular Outline`, 3000 | the same |
| Main texture | `bookSelectOutlineThin` | `bookSelectOutline` |
| Material's `_Color` | (0.890, 0.890, 0.890, **1.000**) | (0.431, 0.405, 0.179, **0.672**) |
| Colour live under the cursor | `MyMatPropertyBlock` set, its `_Color` vector (0.8, 0.8, 0.8, **0.2**); `SwitchColor` (0.890, 0.890, 0.890, 0.200) | `_myMatPropertyBlock` set (its content not read); `_hoveredColor` (0.401, 0.345, 0.431, **0.098**) |
| Cursor away | renderer off, `MyMatPropertyBlock` null before the first hover, `SwitchColor` alpha 0 | renderer off, `_hasMouseOver` false |
| In the replay's copy | mesh, place, order, material, id, colour all as live | the same |

- `SelectPageNumber`'s Material fields: `HighlightMaterial` null, `MyMat` `SelectBookPage` 42260, the same with the cursor away. `TargetRenderer` is the link itself.
- Under the link: `6 ChooseSectionUtility (1)`, text, `MonserratMedFontMat` 54960, `_Color` white. Above: `Index`, mesh `Survival_Book`, `survivalbook_Intro2_tut` 62142, `_Color` 0.61. Bench: two texts of the same font material; above, `survivalbook_6_0_Furniture1` 37222, `_Color` 0.61. All the same in the copy. `_TintColor` on none.
- So the replay draws the outline material with its own alpha (1.0 and 0.672), the game with the block's (0.2, and I take it 0.098). That the copy's renderers carry no block was not read, there is no direct question for it in Unity 5.6; it follows from the picture.
- v0.24.528's run gives the same white link on the new build.

**Not done:** the run file's `m|` lines (packed in the overlay's own format, not unpacked here); how many loaded materials share the name (the bridge can't call `FindObjectsOfTypeAll`). Live and copy wear the same instance id, so a namesake is not the cause at these two.

## Left

1. The two lines above. 2. T-2325 step 5's `Perf` line. 3. The recorder's worst time with the book open, and the one 3.3 ms call: cause unknown. 4. The old run beside the old build.

## The PC afterwards

Game closed by its own exit. Config (117 files), plugins and updater equal to my copy of the start, v0.24.528's released files in; saves equal (48 files), my slot 1 taken out; `runner.txt` lists the live site's line only; window size back:

    window size: the author's window size is 2560x1664, as it was
    window size: now 2560x1664; kept: none

Locks free (`game-copy.py off`), Steam started through explorer.exe and running. Nothing went to speedrun.com or the live site. No error of the overlay in the log (SteamAPI, Steam closed).
