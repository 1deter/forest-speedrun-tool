# The second gate of v0.24.524, commit b33f44746 (T-2140.md, "The second gate"). "tester-1", 2026-12-27, 22:30 to 22:56 UTC

Dev build of b33f44746 (calls itself v0.24.523), main install, `alone`, slot 5 of saves folder 0, Steam closed, test settings in first.
The slot list was opened by real clicks before the first load: ANONYMOUS, slot 5 alone. Pictures and `tools/` beside this file.

**A and B, which decide, passed. C and D passed. E: 343 ms, with a memory clean-up in it.**

| Step | State |
|---|---|
| A, crate by the axe, three times | **PASS**: 1 hit each time, 4 flares and 2 pieces, after each Quick load one crate, whole, same place, no flares or pieces |
| A, cave panel by the axe | **PASS**, twice: one hit broke 6 of 36 (the cave at -1297, -181, 1225), all 36 back in their places |
| A, pickup by a real E | **PASS**: a rope of Cave 7, held 0, 1, after the Quick load 0, both ropes on the ground |
| A, the log | **PASS**: `Destroying GameObjects immediately` 0 times in all three logs of the evening |
| B, step 6 | **PASS**: A whole, B broken, A whole. The flares are not there in B (I-1611, known) |
| B, step 8's frame | **PASS**: 13 ms in the first break; in the second and third no frame of 6 ms or more was named (v0.24.523: 7 to 11) |
| C, birds and geese | **PASS** by eye, see below |
| D, round 37 step 2, twice in one start | **PASS**: 2c [0, 0] both times. 2b: [317, 210], then [219, 206], see below |
| D, a night run | **PASS** |
| E, round 36 `5m`, a new start | 5ma pass, 0.13 ms a frame; **5mb 343 ms**, limit 300; does not hold the release |

## C

Round 39 step 2 made copies of birds and of 8 geese, but no bird can be made out in its pictures of the run, so it proves nothing by eye. So `tests/rounds/98_birds_seen.py`
(new, in this branch) looks for the nearest bird or goose and looks at it: birds on the ground at 640, -660 (`night-and-birds.jpg`), geese in flight (`geese.jpg`).
Each bird stands in the replay as in the run, and the nearest goose in all three pairs.

- **The geese farther off are missing in the replay** (the run's pictures have 3 to 5 more). Likely its reach, not proved: it takes an animal
  from 40 m on inwards and lets it go at 50 (`AnimalIn`, `AnimalOut`, not changed here). By the bridge's lists the next goose was about 42 m off as the first place was taken; for the second and third
  picture I calculate about 56 and 50 m from its speed (14 m a second, away from him). As he arrived there it was about 34 and 26 m off, so it may have been taken for a moment. v0.24.523 was not compared.
- **"N as large as M" does not hold: 14 copies for 19 actors, 9 for 10, 11 for 16.** By the code (`ActorCast`) that is as meant: a kind gets as many copies as were there at once, and
  one that can't be made is named with `Not shown`. No line had it. The list's words want mending.

## D

- 2b's 317 ms in the first play, buildings off: `LoadNow 310 (memory clean-up)`, 2 clean-ups in the frame. Searches of files ran on the PC in that play. The second play had 219 and 206.
- The Church could not be put up in the first play's run; the fire, the tower and the shelter were.
- The night run (`98`, step 2), watched by day and then by night: the night's sounds on and the day's off in the replay, after it as before it; the moon's direction and the light by eye too. In the
  first writing its own limit for the clock (3) was too small, FAIL 2g with 3.9: the game's clock runs twice as fast at night (2.6 in 10 s against 1.3 by day, measured). The limit is 6 now, not played again.

## E

`replay-start-line.txt`, whole. HUD cards 145 with the memory clean-up in it (33 and 34 without one), "before the click" 28, "not timed" 32 (it was 177 and 168): so in this frame the part not
known before was a clean-up. One play. A file search of mine ran on the PC during it.

## Seen beside it

- A bottle of a cave (`BoozeSmir(Clone)`, one of the game's scattered pool objects) taken by a real E did not come back with the Quick load ("pickups put back 0"), the count held did (2, 3, 2). By docs/savestates.md such
  pool objects are left out. Not compared with v0.24.523.
- One `GameObjects can not be made active when they are being destroyed` in the log of the rounds: the game's own by docs/game-notes.md.
- denis watched for a moment and asked about the player at a rock: my test place on a slope beside that bottle, no key held.

## The PC afterwards

v0.24.523's released files and updater, denis's config, spots and saves byte-equal to the start; `runner.txt` lists the live site's line only; window 2560x1664 (read through WMI), BorderlessWindowed true;
game closed, Steam runs, locks free, my copy of the config deleted. Nothing was sent to speedrun.com or the live site.
