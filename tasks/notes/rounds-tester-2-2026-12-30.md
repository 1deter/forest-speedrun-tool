# Rounds of the test plan, tester-2, 2026-12-28 and 30, seventeenth session

Dev build of 412d7091d (calls itself v0.24.526), game copy 2, slot 5 of saves folder 0. The session stood still from 28 to 30 December (usage limit). The rest of "The next session" of next-tester-sessions.md. The saves folder was read by the script before each load, not looked at by eye in the slot list.

- **52, `--only 1 1p 5`: 5 of 5 right** (28 December). 206 patched methods with the run file alone, 315 with both.
- **47, `--only i` and `--alone --only 3p`: right**, pictures looked at.
- **48, `--only t`: `tc` FAIL, the script's.** The input overlay was off, and off it never asks the game for the key names, so they could not come back; the picture showed no keys either. The step turns it on first now. Played again: right, the names stand under the keys.
- **7, `--alone --only 4` (the allocation tracker counting): 4 right, `4b` FAIL, 53 ms** (limit 50). The overlay's own steps at that finish add up to 13.7 ms by the log (save 5.3, results 3.2); what the rest of the frame is, is not known, and how much of it is the tracker's counting is not known either. With 28 December that is a second play over the limit by a few ms (60 then, tracker off). T-1234 stays open. T-1237 and T-1238 were confirmed already on 28 December; their lines were seen again, now read by the script: save 417 KB, the run 470 KB/s.
- Round 22 has two new steps for T-1443: `10k` (`bind f8 save`, F8 pressed for real) and `14` (the run file alone).
- Confirmed: T-0471 T-1416 T-1404 T-1401.
