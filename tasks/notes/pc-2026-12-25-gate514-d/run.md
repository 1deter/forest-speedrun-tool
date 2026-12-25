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

## `T-2116.md`

**Item 7, labels beside the input overlay: PASS** (`e2e-g-mk`, free cam, paused, 1920x1080, `item7-label.jpg`). "Pause menu opened / closed" stands at its mark; the overlay moved over it
(its place set in the settings, by a call): the label is gone, the yellow marker stays; the overlay moved to the left: the label is back. Splits card, bar and overlay stand in place.
After ESC the overlay is gone and he plays on; no label was near him in play, so "as before" there is not proved. The overlay's place is back as it was.

**Item 8, `open views ...`: PASS with both files.** World, run lines and replay each offered and opened (`item8-views.jpg`). With the run file alone: NOT PLAYED.
**Item 8, key caps: PASS where looked at.** Measured from what was drawn at 1024x768: ESC by BACK 11.5 px, ENTER on Updates 11.5. At 1920x1080: ESC 14.9, ENTER 13.5 (not compared with v0.24.513).
Told only: the command line's own hint words (ENTER, SHIFT + ENTER) are 10.7 px at 1024x768; they are words, not caps in a box.
NOT PLAYED: the feature box, the Runs page and the sure-boxes at 1024x768.

## Not played: the session's size limit

1. **The run file alone: a hit in an official run hurts, also right after RESTART of a run spot.** The one part of session 00 that is open.
2. Item 9, the run spot the site does not have: `play-round.py 3 --only 4` has it (`zz-none`); the line with the site closed is not in that round.
3. Settings > KEYS at its end in a RELEASE build at 1920x1080 (has `Undo split` its TIMER title?).
4. Item 8's rest: `open views` with the run file alone, the caps named above.
5. `T-2513.md` "To read along": the trees after step 2 of T-2510, the noose trap.

## The log

One exception in the whole session's log that is not a bridge call, logged by the game's own Unity handler: `ArgumentOutOfRangeException ... List<GameObject>.get_Item`. None names a class of the release list. Not looked into.

## The PC after it

Game closed, saved window size 2560x1664, Steam running, copy and lock free. Slot 5, and the copy's spots, savestates and runs, are the same as before the session.
The copy holds this candidate's Dev build. All test spots are in `C:\ForestCopies\gate514-spots`, new: `e2e-g-cns` (no start state), `-ckl` (Keep loaded), `-cfl` (Full load), `-czo` (start zone),
`-cbad`, all at the three cannibals; `-h40` (40 health), `-uw` (under water), `-mk` (a run with marks). Backup of the start: `C:\ForestCopies\t84`.
