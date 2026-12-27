# Rounds of the test plan, tester-2, 2026-12-27, eleventh session

Dev build of b1d6689c3 (v0.24.523's code, calls itself v0.24.522), game copy 2, slot 5, no other game running, all `--alone`. Set-up: the last tester's checkout freed first, then `game-copy.py use` answered `test copy 2`.

- **37, 3 4: all right**, second play. The recorder costs 0.028 and 0.047 ms a frame beside the base, no frame of 20 ms or more. Ten fires and six shelters met: worst reading 0.311 ms unlit, 0.332 lit. The first play did not read step 4, a script fault: `buildings.clean` looked at the ground before it had put the old world back, and step 3's building stood there. Mended. T-1890 stays open: 32 asks for a comparison with 624ae72d1.
- **41: right but the title's sliders right after step 2.** Each window mode holds over a restart, the pause menu's sliders and typed numbers, ESC, the freecam over the title's Options. T-1038, T-1650 confirmed.
  - **2k right after step 2: 4 FAIL, 1 not read; 2k alone: all right.** After BORDERLESS to WINDOWED and 1920x1080 a press lands on a row higher up. Not measured why (I-1610). 2kf's picture of the first play shows RESOLUTION lit while the mouse was on FIELD OF VIEW.
- **45: first play 3 FAIL, 1 not read; second play of 2j 3k 4k: 2 FAIL.** T-1008 confirmed.
  - 2jb was the script: Space is lit in a notch's own frame only and was read too seldom. The wheel turns every 0.01 s now: right.
  - 4kd was the script: the 100% list fits its page at 1024x768, nothing to scroll. The step says so now.
  - **3ke, 3kf FAIL twice: N and M typed into the search over the spots and into KEY REMAPS' filter do not come into the field.** The round opens both without a click, so it may be the round; not settled (I-1609).
- **46: 1ka not read**, a script fault: the line calls the keys `freecam` and `noclip`, without "Toggle". Mended, **the mended step has not been played**: tester-1 took the PC for v0.24.523's release at 21:12:14, before it started.

The saved window size read 2560x1664 windowed before and after (through WMI). No round said it could not be kept.

## What is left
1. `46 --alone`, the mended step.
2. `--alone`, one at a time: 47, 48, 49 (needs a 2560x1440 window), 50, then 22 last (the registry copy first; not made yet).
3. I-1609: click the two fields, then type. I-1610: 41 with `--only 2 2k`, the window's client size read before the first press.
4. By hand, as in the last notes, and: 2h of 41 (Alt+Tab, minimise, Alt+Enter in borderless), 3b of 37 (a raft and a houseboat on water).
