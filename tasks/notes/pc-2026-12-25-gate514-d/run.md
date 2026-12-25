# The gate of v0.24.514 on the PC, 25 December 2026, fourth session (tester-1)

Candidate 8505cd896, Dev build of that commit in the game copy (same sha1 as the build), both files, slot 5 (folder 0), 1920x1080.
Three cannibals at 4 to 6 m (`e2e-g-camp`), four bone pieces, god mode off unless said. "40 x4" = `CurrentArmorHP` of the four pieces.

## `T-2513.md`, session 00

**Step 1, ESC (real key) while WATCH loads, in the first-move wait: PASS, 8 of 8** (before the fix 4 of 8 lost armour). Before and 4 s after: 40 x4, health 100, no blood, no infection,
the wait shows, time scale 0. Seven were cancelled while the start loaded, one before anything loaded.
**Step 2, ESC in the first second of the replay: PASS, 7 of 7** (before 1 of 7 lost some). One more ESC landed in the loading: the same.

**Step 3: PASS.**
- RESTART from the wait: 5 of 5, 40 x4 in every frame read, 100 health.
- RESTART after about 1.5 s of play among them: **7 of 7 keep 40 x4**. The last tester, same script, before the fix: 6 of 7 lost some, worst 0, 0, 12, 40.
- Once with a Full load: 40 x4.
- F7 (real key) 5 times in the wait: 40 x4. Pause menu opened and closed in the wait (real ESC): 40 x4, waits again with the world standing.
- No start state, and Keep loaded: the pieces as they were at the press, 3 rounds each, 5, 3 and 3 presses, the pause menu once each:
  40 x4 stays, 0, 0, 0, 12 stays, all 0 stays; without a start state health 40 stays 40. (Keep loaded gives health back, 4 to 100, but not a piece lost in play: it loads nothing.)

**Step 4, damage comes back: PASS after every way out.** "Hurt" = pieces or health down by a cannibal, seconds from the first reading. Then `Stats.Hit` of 9 by a call: health down each time (100 to 91 where not said).
The log's last `Deaths:` line is `damage back on` each time.

| way out | hurt by a cannibal |
|---|---|
| ESC while WATCH loads, Space | 1.7 and 0.8 s; in two more tries they stood or ran off, the call hurts (one of these two without the call) |
| ESC in the replay, Space | 0.6 and 1.0 s; once they stood, the call hurts |
| RESTART, Space | 5.5 s; at once in another try, on to 0 health |
| RESTART of a start zone spot | already 4, 40, 40, 40 at the first reading |
| in play (start zone spot), ESC while WATCH loads | 0.4 s |
| in play (start zone spot), ESC in the replay | 3.1 s, health 80 to 35 by the call and a cannibal |
| start that can't be read, RESTART, Space | 1.0 s |
| start that can't be read, WATCH, in play, ESC | 0.5 s |
| start that can't be read, WATCH, RESTART, Space | 0.5 s |
| a loaded savestate (`restore`) | 1.6 s |
| title out of the first-move wait, slot 5 loaded | no cannibal there; the call: 100 to 91 |

Seen with it: WATCH out of a run of a first-move spot ends that run and leaves him in the first-move wait, unharmed until the first move (as the last tester told).

**Step 5: PASS, 3 of 3.** Captured at 40.0: 40.0 in each of 60 frames after the RESTART, 40.0 in the wait and after Space; the call then takes 9.

**Step 6, under water: PASS.** Captured diving, no air left to speak of: health 100 through the wait, 20 to 24 s after Space he drowns (100 to 88). RESTART out of the drowning: 100, waiting. Not compared with v0.24.513. On fire and starving: no such spot at hand, not played.
**Step 7: PASS.** The call hurts before noclip, not in it, and again after it; not in a replay watched to its end (10.03 s), and again after ESC (82 before WATCH and after it).
