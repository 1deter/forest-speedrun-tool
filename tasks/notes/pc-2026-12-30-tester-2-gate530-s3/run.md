# Session 3 of v0.24.530's gate (T-2160.md). "tester-2", 2026-12-30, from 08:52 UTC

Dev build of f88a84e95 (calls itself v0.24.529), test copy 2, save slot 5, Steam closed, tester-1 in the main install at the same time. Before the loads from 09:03 on: the game's own
path read at the title, saves folder 0, `SteamAPI_Init() failed` (`tools/guard.py`). Round 55's first play loaded slot 5 with the same path in its log, without my having looked before.

## 1. Round 55

- First play, steps 1 2 4 5 6 7: 16 pass, 2 FAIL (5a, 5e: `SITE ONE, SITE TWO` where `HERE ONE` was wanted).
- **The round's own fault:** the step picked the spot here in the list; the timer shows the spot last STARTED (`PracticeModule.Select` sets the pick alone), and that was the round's `e2e-r55-mine`
  with the website's split names. 5b was no proof either. Mended: the step starts the spot (`restart`) and waits for its first move.
- Step 5 again: 4 pass, 5a `HERE ONE, END`, 5b `SITE ONE, SITE TWO, END`, 5e `HERE ONE, END`, the start not written again.
- By eye: `not-here` (the website's two splits and END, the clock under them, the replay in the spot's world), `other-version` (the same two splits, no times of one's own), `silent` (the notice), `from-title`: right.
- Not played here: step 3 (session 1), step 8 (session 2, real ESC).

## 2. The book (T-2258 with T-2257's step 3), one new run of 96 s

Replay: `Replay book: copy made, 1035 renderer(s), 522 text(s), 58 change(s) recorded, 157 part(s) placed, 96 lit, 23 coloured.` WATCH paused at the same moments.

| What | Result |
|---|---|
| Index, cursor resting on STATS, FURNITURE, FOOD AND WATER, then away (`index-live-replay.jpg`) | PASS: outline and tint as live, nothing white all over |
| The furniture page, cursor on WOOD BENCH, TABLE, SMALL BED, CHAIR (`plans-live-replay.jpg`) | **FAIL, a blemish: the outline is faint lilac live, light blue in the replay.** The tint inside is as live, no white |
| Jumps on the bar back and forth, a picture 0.15 s after each | PASS: FURNITURE, bench, chair and the shut book each right at once |
| Stats with its numbers, to-do list, notes, crafting, map in the hand; just after a turn and a second later (`pages-live-replay.jpg`) | PASS but for the two lines below |

**The plans' outline, cause read live:** the game's block of a plan (`CreateGui._myMatPropertyBlock`) holds TWO colours, `_Color` and `_OutlineColor`, both (0.1, 0.1, 0.2, 0.1) as the bridge rounds them
(under the cursor, WOOD BENCH; `_hoveredColor` 0.401, 0.345, 0.431, 0.098). `Game/BookWatch` writes `_Color` alone, so the copy draws the outline in the material's own colour: by the code and the picture,
the copy's block was not read. The links' block was not asked for `_OutlineColor`. Before the mend the plan was tinted all over, so it is better than v0.24.529's.

Seen beside it, not compared with an older build:
- Crafting page: the game's key pictures (`Tab`, two small ones) are there live, missing in the replay.
- `_cave3.SetDone` over the bridge showed `EXPLORE WET CAVE` with `+1 143` live and no line through the entry, and neither in the replay. So a tick made in the run is NOT proved here; the ticks that were there are as live.

Not done: links lit and off at 1x by eye, the copy's own block values, an older run.

## Left, for a fresh tester (this session's context cap was reached here)

1. T-2800 steps 1, 2; T-2801 steps 3, 4, 6; T-2649 steps 3, 4, 6, then 5: nothing of them was played, so no `trees:`, `second stump(s)` or `Lake bounds:` line exists from this session.
2. The three points under *Not done* above.
3. T-2651's showcase leftovers.

How to go on: `tools/hands.py` starts the copy with the saves check of `tools/guard.py` and takes python and bridge lines from `box/` (`tools/do.sh`); all of it lies ready in C:/ForestCopies/t2-530.
`tools/trees.txt` holds the tree helpers (written, NOT run): `probe`, `quick`, `full`, `look`, `tl` for the log lines.
