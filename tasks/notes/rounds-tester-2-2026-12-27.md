# Rounds of the test plan, tester-2, 2026-12-27, ninth session

Dev build of f190d01a0 (reads v0.24.520), game copy 2, slot 5, no other game running. Every `look` picture was looked at.

- **1 `--alone`, the run file alone: all right** (55 read, 13 pictures). T-1013, T-2503 confirmed. The caret blinks at three sizes; at 1024x768 both pictures caught it lit. T-1016 stays open for 4dc, by hand.
- **19 `--alone`, 1: all right** with the mended step (6 read, 1 picture). T-0803, T-0809 confirmed. T-0523 confirmed too, its Settings > KEYS rows read in round 20's picture. T-0810: the game's own needs circle and to-do list stay in the zone editor, the overlay's pieces go, as its text says; has evidence.
- **18 `--alone`, 10: all right**, T-1001 confirmed. The sheet's crop missed REPLAY's preview (it stands further left), mended; judged from the full pictures.
- **20 `--alone`:** 13 read right, 3 pictures right; **1kd FAIL**, a script fault: Windows' SendInput never repeats a held key, a keyboard does. `sendinput.py typed` sends the repeats now.
- **21 `--alone`:** 3 read right; **4kd FAIL**, a script fault: the replay lasts 1.3 s and had paused itself at its end before P was pressed. It runs at a tenth of the speed now. Round 20's 1mc had the same hole (it passed, but proved nothing), mended too.
