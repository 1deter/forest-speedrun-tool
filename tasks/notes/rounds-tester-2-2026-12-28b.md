# Rounds of the test plan, tester-2, 2026-12-28, sixteenth session

Dev build of a61a66017 (calls itself v0.24.526), game copy 2, slot 5 of saves folder 0, Steam closed for the session. "The next session" of next-tester-sessions.md.

- **7, `--alone --only 1 2 2b 3 3b`, 13 minutes, in one go**: 28 pass, 1 FAIL, 1 not read, pictures looked at.
  - Finish 44 ms without the send, 45 with it (limits 50 and 15 more). Hitches 27 in the log, 27 on the site. Both bombs by the key in both runs. No warning of a dead bird.
  - WATCH from TIMES and ONLINE after a new start: enemies, bombs and bag as in the run, the camera within 0.02 m. **Not the trees**: three that the first bomb cuts are missing before it falls (I-1619, rounds-tester-2-2026-12-28/r7-trees-run-and-replay.jpg). The recording holds their fall. The step's words name enemies, bombs and bag only.
  - `3l` names the bar: it hides itself while a replay plays, by design; it is there in the held pictures.
  - `2f` FAIL was the script's: it wanted six frames of 100 ms, one for each picture, and only three pictures froze it that long (138, 135, 121 ms; all three have their row). It now wants one or more, and none without a row.
  - `2bc` was the script's: it typed `watch zzt153`, the old spot's id, and the command line finds spots by name. The spot now has its id as its name. Dry runs right.
- **7, `--alone --only 1 2 2b`, once more: `1b` FAIL, 60 ms** (limit 50; 46, 55, 45, 44, 60 in five plays). The overlay's own steps in that frame add up to 13 ms by the log; what the rest is, is not known. With the send 33 ms. T-1234 stays open, and T-1237, T-1238 with it. 2f and 2bc right after the change to the script.
  - By eye on the round's local site while it stood: the spot's page has the path, the bar, the split and the board's row (T-1230). A practice run has no page of its own.
  - `2be` FAIL: the two old text runs stayed text through 20 s of pause. The spot still waited for the first move, which counts as playing (I-1620). **7, `--alone --only 2b`, with a move before the pause: right.**
- **45, `--alone --only 2k`: right**, the bar's drag and the clicks on its track now played by the script (`sendinput.py drag`).
- **50, `--alone --only 3m`: right**, new: the real mouse moved in the inventory (130 frames a second) and in the book (295).
- **17, `--alone --only 6`: right**, new: Find and On the site by real clicks and keys. Its first play was not: with Find still being typed in when the page was changed over the bridge, the first click on On the site did nothing but end the typing, and the old word was back in the field. Not shown to happen by hand, so not filed.
- Steam was started again by the other tester at 04:31:56; the later rounds still read saves folder 0 (the script checks it before each load).
- Confirmed, 8: T-1292 T-1232 T-1230 T-1231 T-1006 T-0517 T-0833 T-0728. Filed: I-1619 (trees missing in replays), I-1620.

## Next (this session stopped at its size cap)
1. `52 --only 1 1p 5` (T-0471 T-1416).
2. `47 --only i`, `47 --alone --only 3p`, `48 --only t` (T-1404, T-1401).
3. Last, after the registry copy: `22 --alone`, with `bind f8 save` and the run file (T-1443). The registry copy was not made yet.
4. T-1234: someone has to say whether 60 ms in one of five finishes is a fault or the limit is too tight.

Nothing was sent to speedrun.com or the live site. The saved window size read 1920x1080 in every round, as before.
