# Version 545, first part. tester-2, 2027-01-01: T-2855's readings, T-2854

Dev build of a87279862 (it calls itself v0.24.543; e592445f5 is an ancestor), test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, website address a local one, site token empty.
One start, 19 pieces (`tools/`, `pre.py` goes before each), no crash, no error or warning of the plugin's own in any piece that looked for one. All printed: `output.txt`.
ESC is the plugin's own way out of a replay, not the key. The run `e2e-t545-c` was made here: surface (650, 95, -693), `tp` into a cave at (1284, -70.6, 612.9), out again. So was the savestate `t545-away` (620, 95.05, -693), captured standing.

## T-2855: theory 1 holds. He falls while the ground is still open

Each try: on the surface at y 95.05, WATCH, the cave moment, the load, 3 s. Right = y 95.05 and `Grounded` True. Wrong = y 91.67 and `Grounded` False, no value between.

| Reading | Right | Wrong | y / Grounded, in order |
|---|---|---|---|
| 1, as found | 7 of 12 | **5 of 12** | 91.67 F, 95.05 T, 95.05 T; 91.67 F, 91.67 F, 95.05 T; 95.05 T, 95.05 T, 91.67 F; 95.05 T, 95.05 T, 91.67 F |
| **2, the call just before the load (decides)** | **6 of 6** | 0 | 95.05 T six times, each played right after a try without the call |
| 3, no replay, really standing in the cave | 4 of 4 | 0 | 95.05 T four times; with the call too: 2 of 2 right |

- **The fault is rarer here than in sitting 4b** (5 of 12, there 8 of 9), so 6 of 6 alone could be luck (about 1 in 25). The log settles it: every one of the 16 loads without the call ends with `fall ended (0.2 or 0.3 s in the air, 7 to 13 m/s)`, the right ones too. **None of the 8 loads with the call has a fall.**
- So he falls through the open ground every time, and it is chance whether he comes up again or stays hanging.
- **Reading 3: the same fall is there without a replay**, shorter: 0.2 s at 7 to 8 m/s, against 11 to 13 m/s (one of 0.2 s) over a replay. It never left him in the ground in 4 tries. Four are too few to say it cannot.
- The log line has no `player put back at the captured spot` in any try. `done in` 177 to 183 ms, right or wrong, `problems 0`.

**4, in a wrong state:** body and head `isTrigger` False, `isKinematic` False. The call then, 2 s later: still 91.67, `Grounded` False. He does not come up, so theory 2 (something stays open after the load) is not it. The call helps before the load, not after. (`under-ground-and-camp.jpg`, top: before and after the call.)

**5, in words:** the call acts at once, on the active terrain only, for the body (capsule) and the head (ball) alike, each only if that collider is switched on at that moment; one that is off is skipped. If the terrain or either collider is missing it does nothing and says nothing. Who calls it: the player going into a cave, coming out of one, and the cave triggers' own update.
For a mend: the colliders must be on when it is called.

## T-2854: steps 1 to 4 PASS

Places: the snow camp of `MainSceneWorldStorySpots` at (-15, 250, -1665): `Greeble_Meds` (5 things), `Greeble_Coins (1)` (5 of 8 places filled), `Greeble_Coins`; number 0 all. Taken with `press Take`.

| Step | Result | Seen |
|---|---|---|
| 1, far off (decides) | PASS | Two of five meds and one of the coins taken, 1.2 km away, marks 255 for the taken. In the replay's cave the three zones are gone. After ESC **another id** each, seed and marks as before; there again the three are still taken, all others stand |
| 2, beside it (decides) | PASS, twice | One more of each taken, WATCH at once from about 6 m off. After ESC the same things stand and the same are gone, his newest ones too (now marked 255). Once straight into the cave, once begun about half a second before it and played in, the zones in sight of him as the scene went |
| 3, taken just after ESC | PASS | A coin taken 1.8 to 2.8 s of game time after ESC (three presses, one of them took it): gone 5 s later, and gone after 40 s at 1.2 km and back, mark 255 |
| 4, no cave | PASS | Same ids, marks and things; only `0 of 1955 plant zone(s) put back as they were`, no `as they came in again` |

- **Had the new zone lost its marks? Yes, all of them.** Time was stopped on the frame after ESC, before the mend can act: new ids, seed -1, every mark 254, no thing there (read in step 2; in step 1 the seed -1 was read the same way, the marks were not, see below). Time on again: seed and marks back within 2 s. Without the mend the place would be dealt anew.
- **Which line:** `8 plant zone(s) put back as they came in again` in step 1, `3 ...` in steps 2 and 3. The first line then counts 0, 3, 9, 0: other zones.
- **Marks as soon as the scene has gone:** cannot be read from outside, the old zone answers `destroyed`. What was put back is right, newest takings included, so they were right as it went.

## Not certain, and tries that did not count

- Step 1's looks at 2, 10 and 30 s show id and seed but no marks: my reading took the number of places from the zone, which is 0 until it is filled. Read right after, still far off: alike. `Destroyed` cannot be read there for the same reason; at the camp what stands was read instead.
- Step 3's first try took nothing (he stood a little too far off); the second counts.
- No build without the mend was played.
- The flare case and the pilot's clothes were not taken, only meds and coins.

## Left

Nothing of the two lists. Not asked and not played: more loads from a real cave without a replay (4 so far).

`tasks.py` refused to confirm T-2854 (evidence `--by tester-2`), so it stays open with its evidence; T-2855 stays open for the mend.

## The PC afterwards

Game closed by the script, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed (backup `C:\ForestCopies\keep-tester2-0101-545`, kept), `game-copy.py off` run here, all locks free.
Copy 2 holds both files of a87279862. `play-hands.py` ended with code 1 for the known line about the saved window size (1920x1080), as in the sittings before.
The run, its spots and the savestates made here stay in copy 2. No picture of Settings > GENERAL was taken.
