# PC tester "tester-1", part 55, 2026-12-23: 79304915 (Dev)

Main install, Slot 1, through Steam, 1920x1080. Goes on from part 54 (`pc-2026-12-23-tester-1bl`). Stopped at the 250k context cap.

| Item | Result |
|---|---|
| T-1520: log holder (add and take side), repair ring, shelter picture, trap skull | PASS |
| **T-1520: the white house over the run's own hut** | **FAIL**: live, missing in the replay |
| T-1193, book in the hand from the first frame | PASS, both old runs |
| T-1522, dynamite red, rest of the inventory | PASS |
| PR 145 step 14, freezes | too few to tell the builds apart: 1 in 232 s, v0.24.492 2 in 234 s |
| Frame time, RecordActors on / off | 2.54 / 2.50 ms |
| PR 145 step 16, kinds of sounds | no kind of the player's, the weapons' or the hits' missing; the log line and WATCH's sound NOT DONE |
| The replay hunt, T-1360 to T-1369 | NOT STARTED |

## T-1520 (`icons-live-over-replay.jpg`: live above, replay below; run `..._51.917`, times in `na.json`)
- The run held the first repair of its launch; the game was then restarted and the run watched before any repair. The ring is there. Its yellow state was not caught live.
- Skull: `Replay prompts: recording the picture 'BillBoardDangerZone' (BillBoardDangerZone), which has no key.` There with the trap set and sprung.
- Pickup (a rock, 4.6 m away, run `..._28.640`): arrow and E once. The near picture was not seen, live or replayed.
- Third person: none of the icons. After ESC no `ForestOverlay_PromptPicture` or `_Card`. No exception, no `not found`.
- House: `house-live-left-replay-right.jpg`, 20.77 s of `..._28.640`. The left house in both is the watcher's own far shelter. Likely the hut's child `LastBuiltLocation` (GUITexture + OverlayIcon), beside `HomeIconTrigger` (HomeIcon): from the component list and game-notes 5186, NOT proved live. It is no UIWidget and no billboard in the probe's lists.
- Not done: FREE CAM (my call used a wrong name), RecordActors off, size of the `qm` lines, SleepDelayIcon, other holders, rain / night, a building that stood before the start.

## Seen, not judged
- The replay's deadfall stays up after it was sprung in the run (20.7 s of `..._22.127`; 37.9 s of `..._51.917` in a clean world). Sprung with `trapTrigger.SprungTrap` over the bridge, so try a real one (T-1213).
- Under water (old run 30.561, 16.4 to 16.8 s) live has plants and bubbles, the paused replay neither.

## Old runs
- Book: `book.jpg` (L live, R replay). In the hand in all 14 frames compared of 22.118 and in the 26.4 s / 5.2 s closings of 30.561. The grabs' labels are 0.07 s off the run's clock, which explains the small shift. Paused after seeks, not at 1x.
- Dynamite: `dynamite.jpg` at 58.42 s, compared with my own open bag. `4 material name(s) of the run belong to several in the game (Flare, Skull, TreeSap, BoneArmor); the inventory's own is taken`; `copy made in 34 ms, 425 of 425`. Not done: hover, mat, spoilt meat.

## Freezes (`ab2.py`: same place, turns and swings by the clock, 4 cannibals spawned before each run, tracker off)
| Run | New: ms a frame, heap MB, GC | v0.24.492 |
|---|---|---|
| 1st, 37 / 39 s | 2.99, 351.5 to 385.9, 0 | 2.98, 353.7 to 390.6, 0 |
| 2nd, 64 s | 3.33, 332.6 to 349.2, 0 | 2.91, 408.5 to 345.5, 1 (113 ms) |
| 3rd, 65 s | 3.34, 367.6 to 392.5, 0 | 3.05, 366.2 to 394.3, 0 |
| 4th, 65 s | 3.37, 418.9 to 364.1, 1 (123 ms) | 3.31, 424.7 to 375.9, 1 (122 ms) |

- The cannibals near and the sounds differed (new 7 and 8 near, 828 to 1625 sounds; old 4 and 5, 572 to 1235), so the frame times are not a fair pair. A collection comes when the heap reaches about 425 MB, whichever build.
- To decide it: the allocation tracker (KB/s in the `Run memory` line), which I did not switch on.
- RecordActors: each in a fresh launch, standing still, no enemies, 5 windows of 7 s: on 2.538 to 2.554, off 2.487 to 2.508. After four fights in one launch: new 3.35, v0.24.492 3.13, not a fair pair either.
- Kinds: 41 in 5 runs against 37 in 5. Only in the old one: `mutant_sleeping`, `suitcase_drag`. Only in the new: four death / call sounds of cannibals, `mutant_threaten_player`, `pickup_stones`.

## Next, in order
1. The hunt: T-1362, T-1361 (needs a local site with a run on it), T-1364, T-1369, then T-1360, T-1363, T-1365 to T-1368.
2. The tracker's KB/s on both builds; step 16's log line and WATCH; the not-done parts above.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\809180339884\scratchpad\t\tools` (copy the folder; replace that id and `cool-golick-acf042`; build `scripts/build-mcp.py` and `tools/RunUnpack`). Probe: `..\..\probe\out\RProbe2.dll`.
- `go79.sh <dll folder> [false]`: window size back, close, DLLs in, RecordActors, launch, Slot 1. `..\dll\new` = this build, `..\dll\old` = v0.24.492 built Dev from `git archive`.
- Enemies: `Cheats.DebugConsole` true at the title BEFORE loading makes the game's console; then `call <DebugConsole> DebugConsole._spawnmutant male`.
- `wn.py <json> <tag>`: seeks to the live shots' times and pairs them. A run of another spot needs a segment file with its id. Clear buildings after `restart`, not from the finish: the listing has a range.
- For T-1362, `en1.py esc` (part 54) already does the capture right after ESC.

## End
Game closed, lock free. Config, plugins, patchers, log and saves equal my starting copy (v0.24.492). Real registry: 2560x1664, only Unity's session times differ. Sends were off, site address dead, speedrun.com key empty.
