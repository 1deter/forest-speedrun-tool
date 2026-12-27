# Rounds of the test plan, tester-2, 2026-12-27, thirteenth session

Dev build of 62069f42d (v0.24.524's code, calls itself v0.24.523), game copy 2, slot 5. Deployed once with round 44, then `--no-deploy`: only round scripts changed since. Session 1 of next-tester-sessions.md. tester-1 took the PC at 23:25:20, before round 16 began.

- **44, whole: right**, 29 lines pass, 20 pictures looked at. The title's words behind the box ONLINE are not shaded: that box's mock has no shade.
- **41, steps 1 1b 3 3b 5: right**, 39 pass. **5k: right.** New steps with the real mouse: **3m** (the ghost's opacity) and **1m** (a list and a two-choice row clicked, ESC on a list), both right. 3m stopped once, a script fault of mine (it looked for the row's name, which is the game's own text); mended, then right.
- **15, steps 1 3 4 5: right**, 28 pass.
- One finding, in the list of ideas: a list on the game's Options opened by a click ends in the middle of a row (shots/2026-12-27-options-list-cuts-row.jpg).
- **Not played: 16 steps 1 2, and the new mouse steps 15 `1m` and 16 `2m`.** 1m and 2m have never run: a stop there may be the script's.

Confirmed, 19: T-0786 T-0812 T-0906 T-0904 T-0911 T-0865 T-1343 T-1400 T-0780 T-0801 T-0879 T-0998 T-0744 T-0588 T-0699 T-0997 T-1042 T-0927 T-0942, and T-1049: 20.

Left open although the script says "closes":
- T-0954: the run file's GENERAL and a linked speedrun.com account were not seen.
- T-0782: a new zone offering a box only, a list that opened upward and shrinks while typing.
- T-0985: the BY line under a title needs an online spot (round 17).
- T-0960 T-0963 T-0964: only checked for whether this session's list names them; it does not. Their pictures 2b to 2r were right.
- T-0307: the import view is gone from Practice, to be closed as gone.

## Next
1. `python scripts/play-round.py 16 --only 1 2` (T-0762 T-0896), `15 --alone --only 1m` (T-0936 T-1410 T-0884 T-0898 T-0821), `16 --alone --only 2m` (T-0828 T-0925).
2. Session 2 of next-tester-sessions.md.

At the end: no game running. **The saved window size reads 1920x1080 windowed, not 2560x1664**, and **Steam is not running**; both seen at 23:26, after tester-1 took the PC, so neither was touched. No round reported that the size could not be kept; it was not read before round 44, so when it changed is not known. Site token and speedrun.com key in the copy's config: empty.
