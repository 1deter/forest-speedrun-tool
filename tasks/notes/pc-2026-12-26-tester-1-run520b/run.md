# The gate of v0.24.520, session 1 (T-2129), the rest: items 2 to 5 and T-2608 step 2. Commit 12971d4e4. "tester-1", 2026-12-26 from 06:26 UTC

Dev build of 12971d4e4 (calls itself v0.24.519), both files, main install, uploads off, sends off, `RecordActors` on, all runs recorded anew.
Slot 1 of saves folder 0, a copy of slot 5: tester-2's copy of the game plays slot 5, and two rounds on one slot stop each other (`Slot5.e2e-backup exists`).

## Item 2, first part: round 38 `--only 2b 3` (T-2606.md 1): PASS, first try

- 2bb [0, 0], 3a [0, 0, 0, 0]. Both failed twice on v0.24.519's rounds.
- **The run had the sticks**: `run-base.txt` holds 2 x `StickPickUp` under `Sapling5_Cut(Clone)`, the replay's list the same two at the same places; `base-one-less` too.
- By hand: no `..._PickUp(Clone)` and no `..._Dynamic(Clone)` root in any of the run's lists, so nothing was excused there.
- Raft: what the run has and the replay not is the 5 pieces of foam (T-2608) and, after the hit, the repair cross. No `StickHeld` is missing.
- Pictures looked at: the base and the raft as in the run. The run's three to four figures on the far shore are not in the replay, as noted at v0.24.519's gate.
- 2ba and 3d are left by hand by the script (the hit changes nothing it can read), as before.

## Item 3, T-2606.md 2, the sticks after a RESTART: FAIL, not every time

`tools/91_gate520.py`, steps `still` and `sticks` (copy it into `tests/rounds/`). The sapling at (447, 112) is felled by the game's own `CutDown`, not by swings of an axe; then the start is captured beside it, 60 m off for 80 s, back, RESTART. All saplings' sticks round there are counted too (some lie there from before).

| Play | The two sticks after RESTART | The log's line |
|---|---|---|
| 1 | **there** (at 3 s) | 10 lie for a minute, 10 put back |
| 2, stepped up to them after the capture | **not there** (at 3 s) | 6, 6 put back |
| 3, stepped up to them after the capture | **not there**, three RESTARTs, 9 looks at 3, 5 and 7 s | 7, 7 put back; then 0 |
| 4, not stepped up | **there**, three RESTARTs, 9 looks | 12, 4 put back; then 0 |

- Before the RESTART they were gone in all four, the game's own doing.
- **In play 4 other sticks stay away**: those at (450.21, 107.16), (443.20, 98.93), (449.14, 91.91) and (449.90, 91.27) were there at the capture and are not in the list after the RESTART. All within 25 m, in plays 2 and 3 they were there again. So it is not only about stepping up: each time some come back and some don't.
- One that is missing after the first RESTART stays missing after the next two.
- **A guess, not proved:** `DestroyMePrefix` lets the game destroy the stick when it is not `activeInHierarchy`. From 60 m off the cut sapling's near view may be switched off when the timer comes, so it depends on which comes first.
- Nothing doubled was seen: never more than two at the sapling.

**On v0.24.519** (its tag's Dev build, step `still`, one play): not there either, nothing put back, no such line. **So not new: v0.24.520 brings back some, v0.24.519 none.**

The first play's script wanted "2 of them put back" word for word; the number counts every sapling's sticks, so that line's FAIL there was the script's.

## Item 5, T-2600.md

**Step 1, `30 --only 3`: the pictures DIFFER** (`round30-bush.jpg`). In the run the bush lies lower and nearer; both replay pictures show it bent less, alike with each other. Warnings 0, visitor 1.

**Step 3, measured on a run of the same kind** (step `measured`): the script puts the runner 2.5 m from the bush's middle, and its trigger reaches 4 m (radius 1.33, scale 3). So he stands in it before he walks, and the strength is that of the script's leap:

| | intialTouchForce | timer | Player_Direction |
|---|---|---|---|
| the run, before the walk and at the end | 3.620 (about 29 m/s) | 2.23, 3.16 | (0.6, -0.17, -0.79) |
| the replay after a jump, twice | 1.5 | 2.57 | (0.6, -0.03, -0.8) |
| the replay played from 0.5 s, no further jump | 0.264 | 2.59 | (0.6, -0.03, -0.8) |

The side is the same. 1.5 is the 12 m/s which T-2600.md names as its known limit for leaps. No walking player comes in like that, so **round 30's step 3 can't show this fix; its script should walk in from over 5 m**. Not played on v0.24.519.
Seen besides: played through the leap, the replay's bush gets less (0.264) than after a jump (1.5).

**Step 2, walked, no `tp` before the bush** (step `bushes`, `bushes-by-walking.jpg`): **PASS for what was played.** Lean = strength x stiffness x the sway by its time (the model of `BushWalkTests.cs`), so the degrees are worked out, the strength and the timer are read.

| | The run: degrees, strength, timer | The replay |
|---|---|---|
| 1 m into the edge, jump to 1.5 s before | 2.3, 0.127, 0.18 | 1.9, 0.093, 0.22 |
| the same, paused before he comes to it, 5 times | the same | 1.1 to 1.6, 0.065 to 0.093, 0.16 to 0.17 |
| the same, paused jump to just after he came in, 3 s, played on | the same | 1.6, 0.093, 0.17 |
| in, stop 1 s, 1 m on inside | 1.9, 0.071, 0.35 | 2.0, 0.078, 0.32 |
| through, turned, back in, stand 8 s | 21.9, 0.769, 0.74 | 16.6, 0.558, 0.56 |

- The same side in all. The strength is up to half less in the replay (0.065 for 0.127), at 1 degree of difference; by eye the pictures are alike. The last one is 5 degrees (a quarter) off, more than the 12 % of the model.
- My own limit for a pass was 4 degrees or a quarter of the lean; T-2600.md names none.
- He turned round with a `tp` on the spot in the last one. Stopping 1 m short: the bush leans 0.4 degrees in the run, too little to compare, no replay looked at. **Not played:** the thicket, walking on out of it, the paused jump from over 30 m away.
- Log: 0 `bushes stay upright`, 0 `not as expected`.

## Exceptions

One, I-0667's known one (`Dictionary<Mesh, Vector3[]>.ContainsKey`, null key), in round 38 at 06:32:42. None names a class of this batch.

## NOT PLAYED

1. **Round 38 `--only 2l`** (item 2, second part), so the rack's `FlareGunEmpty` is not looked at.
2. **T-2607.md 5, the cost at a break.** Ready but never run: step `breaks` of `tools/91_gate520.py` (a cabin, a foundation, a filled rack, the log lines against 0.5 ms). Hold `alone` by hand for it and for `2l`: `loop.py lock take alone --by tester-1 --wait 3600`.
3. **T-2608.md 2, the cost by the base**: `tools/90_cost_raft_base.py` with `COST_PLOTS=<full path of tools/cost-plots.json>`, `90 --alone --only cost`, two starts.

Why: the session reached the context limit of the project (250k). Copy the two scripts into `tests/rounds/`; `tools/hand.py <report folder>` compares the pickup lines of the lists (its pattern has `FlareGun`).
Set up: `restore519.py`, `t/tools/tc.sh` as in pc-2026-12-26-tester-1-run520/run.md. Own slot: copy `Slot5` to `Slot1`, `--slot 1`, remove it after. Holding the `game` lock by hand makes a second `play-round.py --wait` join instead of wait: start one at a time.

## The PC afterwards

v0.24.519's released files, denis's own config and patchers byte-equal to the start; my `Slot1` removed after a compare, slot 5 as it was; `runner.txt` lists the live site's line only; window size 2560x1664, BorderlessWindowed true; Steam runs; my game is closed, `game` lock free (`alone` is tester-2's). Nothing was sent.
