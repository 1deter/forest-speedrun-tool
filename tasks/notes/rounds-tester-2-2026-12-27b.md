# Rounds of the test plan, tester-2, 2026-12-27, tenth session

Dev build of 44d8cb1aa (v0.24.522's code, reads v0.24.521), game copy 2, slot 5, no other game running.

- **A fault of mine first: the main install was used by mistake.** `game-copy.py use` was refused (the last tester's checkout still held the copy) and my command went on to `play-round.py 28` all the same, which then took the main install: it put the Dev build there and ran that game at its title screen for about four minutes. No save was loaded, the bridge being off there, and the log shows nothing sent. Put back: both files and the patcher are byte-equal to tester-1's copy of the released v0.24.521 (SHA-256 compared); `play-round.py` had put the config back itself; the one problem report this start left waiting to be sent (Steam not found, as the exe was started directly) and its line in the ledger are taken out. A check in the script could stop this: see the end.
- **28 `--alone`, 1m: all right** (5 read, all 18 pictures looked at): over nothing an arrow and no card; stick, rock, cloth, booze and dried meat lit with their cards, cloth and booze on the mat with REMOVE / REMOVE ALL, the cog; the arrow, card and words stand at the same place in the run and in the replay. 1mh by hand (a stash or tray, an upgraded weapon's card), so T-1281 stays open.
- **21 `--alone`: all right** (4 read), `rebind ... p` takes P now (I-1607). T-1026 closes once 4ke is done by hand.
- **32 `--alone`, 2a FAIL**, played once: WATCH's longest frame, eight times: 318, 303, 201, 197, 203, 199, 200, 201 ms, wanted under 300. Only the first two are over; the game's log told nothing in either moment, so no cause is known. T-2154 stays open.
- **36 `--alone`:** 5ma right: beside 20 buildings the recorder costs 0.08 ms a frame. **5mb FAIL**, played once: WATCH's longest frame beside them 421 ms, wanted under 300. One WATCH, the first of its start, so it may be the same slow first WATCH as in 32; not proved. T-1551 stays open.
- **37 `--alone`:** 3a, 3c right: 0.086 ms more a frame beside 26 buildings, no frame of 20 ms or more. **4a NOT READ, a script fault:** step 4 takes its start state at (650, -693), where step 3's buildings had come to stand, and he was pushed off. `base` takes that state before it builds now; **the mended step has not been played.** T-1890 stays open.

Stopped here: tester-1 took the PC for v0.24.522's release at 18:59:49, between two rounds. 41, 45 and 46 were refused by its lock and did not start.

## What is left
1. `37 --alone --only 3 4` (the mended step 4 needs step 3 before it).
2. The second play of the two misses: `32 --alone`, `36 --alone`.
3. `--alone`, one at a time: 41, 45, 46, 47, 48, 49, 50, then 22 last (the registry copy first).
4. By hand: 4dc of 1, 1kj and 2kf of 20, 4ke of 21, 4ke of 23, 2e and 1ma of 24, 1mh of 28, 2b of 32, 3b of 37, 2ba of 38.

For the scripts: `play-round.py --by tester-2` could refuse to run when this checkout has no `.forest-root`, as a tester-2 never plays in the main install.
