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
