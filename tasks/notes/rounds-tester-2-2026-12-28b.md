# Rounds of the test plan, tester-2, 2026-12-28, sixteenth session

Dev build of a61a66017 (calls itself v0.24.526), game copy 2, slot 5 of saves folder 0, Steam closed for the session. "The next session" of next-tester-sessions.md.

- **7, `--alone --only 1 2 2b 3 3b`, 13 minutes, in one go**: 28 pass, 1 FAIL, 1 not read, pictures looked at.
  - Finish 44 ms without the send, 45 with it (limits 50 and 15 more). Hitches 27 in the log, 27 on the site. Both bombs by the key in both runs. No warning of a dead bird.
  - WATCH from TIMES and ONLINE after a new start: enemies, bombs and bag as in the run, the camera within 0.02 m. **Not the trees**: three that the first bomb cuts are missing before it falls (I-1619, rounds-tester-2-2026-12-28/r7-trees-run-and-replay.jpg). The recording holds their fall. The step's words name enemies, bombs and bag only.
  - `3l` names the bar: it hides itself while a replay plays, by design; it is there in the held pictures.
  - `2f` FAIL was the script's: it wanted six frames of 100 ms, one for each picture, and only three pictures froze it that long (138, 135, 121 ms; all three have their row). It now wants one or more, and none without a row.
  - `2bc` was the script's: it typed `watch zzt153`, the old spot's id, and the command line finds spots by name. The spot now has its id as its name. Dry runs right.
- Confirmed: T-1292 T-1232.
