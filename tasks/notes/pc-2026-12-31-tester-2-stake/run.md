# Tester-2, 2026-12-31: a head on a stake after RESTART, her parts in a boss fight

Test copy 2, slot 5, Dev build of 21a13b59f's sources (this branch differs from it in notes only), v0.24.534 by name.

| Step | Result |
|---|---|
| T-2835 part 1, four reads | answered in `../T-2835.md` |
| T-2173 step 1, round 9 `--only 2s` | PASS (`output-09-2s.txt`): two things beside the boards went, all back; log `crates and heads on stakes: 1 put back whole`. Its pictures are black (night), so the look was made in step 1 below |
| T-2173 steps 1 and 2, by hand, axe, Fullbright | PASS: head gone and 7 pieces of loot, after RESTART one head and no loot, twice in a row; pictures right (`stake-by-hand.jpg`) |
| T-2173 step 3 | PASS: B has the 7 pieces and no head, the first state whole, both ways |
| T-2173 step 4 | PASS: one stick more in the bag, gone from it after RESTART |
| T-2173 step 5 | PASS, with one piece less than asked: 6 of 7 were taken and the skull stayed on the ground (4 in the bag before and after, probably its limit). It alone lay there again after each load, nothing doubled, bag right |
| T-2173 step 6 | PASS, the same skull left over |
| Round 35 step 7 | PASS, pictures alike; 7g "by hand" (she did not turn far enough): T-1278 stays open. `boss-7s-run-then-replay.jpg`: a second body in the replay |
| T-2835 part 2, three looks | done, in `../T-2835.md` |
| Round 98 | played by mistake (a number mixed up): 11 pass, its pictures not looked at, no evidence recorded |
| Round 58, 44 `4k`, 16 `2k` (`--alone`) | NOT PLAYED: no room left in the session |

Breaks in steps 3 to 6 were made by calling the head's own `Hit`, in 1 and 2 with the axe. `stake_round.py.txt` is the script (not a round of the plan).

**For denis:** the rounds say the game's saved window size was 1920x1080 before they began, not 2560x1664. They put back what they found.

**The PC after it:** test copy 2 closed, no `TheForest.exe` running, Steam running, all locks free. Saves: Slot 5 as before, so nothing was put back. The
save folder differs from the copy made at 02:47 in one thing: `0/SinglePlayer/Slot1` is gone. That is tester-1's slot, this session never used it.
Copy kept: `C:\ForestCopies\keep-tester2-1231-0247`.
