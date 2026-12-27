# Rounds of the test plan, tester-2, 2026-12-27, ninth session

Dev build of f190d01a0 (reads v0.24.520), game copy 2, slot 5, no other game running. Every `look` picture was looked at.

- **1 `--alone`, the run file alone: all right** (55 read, 13 pictures). T-1013, T-2503 confirmed. The caret blinks at three sizes; at 1024x768 both pictures caught it lit. T-1016 stays open for 4dc, by hand.
- **19 `--alone`, 1: all right** with the mended step (6 read, 1 picture). T-0803, T-0809 confirmed. T-0523 confirmed too, its Settings > KEYS rows read in round 20's picture. T-0810: the game's own needs circle and to-do list stay in the zone editor, the overlay's pieces go, as its text says; has evidence.
- **18 `--alone`, 10: all right**, T-1001 confirmed. The sheet's crop missed REPLAY's preview (it stands further left), mended; judged from the full pictures.
- **20 `--alone`:** 13 read right, 3 pictures right; **1kd FAIL**, a script fault: Windows' SendInput never repeats a held key, a keyboard does. `sendinput.py typed` sends the repeats now.
- **21 `--alone`:** 3 read right; **4kd FAIL**, a script fault: the replay lasts 1.3 s and had paused itself at its end before P was pressed. It runs at a tenth of the speed now. Round 20's 1mc had the same hole (it passed, but proved nothing), mended too.
- **37, 2, alone on the PC, two limits missed:**
  - 2b FAIL: WATCH's longest frame 550 ms with buildings off, 424 ms with them on (535 and 486 before, with another game running). So the other game was not the cause, nor are the buildings: over 300 with them off too. T-1588 stays open.
  - 2c FAIL: the unlit stick under the burning one again (I-1606), nothing else.
  - 2d: the fire has its flames and its glow in the replay this time, right after a paused jump (I-1564 not seen here).
- **38, 2b: all right**, 2ba by hand. **38, 2l:** the FAIL of 2la is only the glint of the flare gun's pickup (`BillBoardFlareGunSheen`), which comes and goes; the gun itself is there. The script leaves glints out now; run over this play's own lists it finds nothing. Pictures right. T-2293, T-2294 confirmed; T-1624, T-1891 need 1t.
- **20 `--alone`, 1k and 1m again with the mended steps: all right** (1kd: 7 letters, then 0). T-1441 stays open for 1kj, by hand.
- **21 `--alone` again, 4kd FAIL, real this time:** `rebind replay pause p` and ENTER binds the PAUSE key instead of P (the log: `REPLAY PAUSE  SPACE > PAUSE`): the line offers free keys only, P is not free, ENTER takes the first name that begins with it. Filed. The step is right as it is.
- **23 `--alone`: all right**; 4ke by hand, so T-2199 stays open. Seen: the page's bright words shine faintly through the typed line's panel, filed.
- **24 `--alone`: all right**; 2e, 1ma by hand, so T-1143, T-0974, T-0978 stay open.
- **26 `--alone`: all right** (2 read, 1 picture). T-0903 confirmed.
- **28 `--alone`, 1m: proves nothing yet, probably a script fault, not mended.** The record has 47 changes of the item cards, but in every one of the 18 pictures, run and replay, the arrow stands on the empty mat: no item lit, no card, nothing on the mat. Run and replay are the same, but the cards were never on screen. The step must take its picture while the pointer is on the item. T-1281 stays open.

Stopped here on the coordinator's word, the PC goes to the release test.

## What is left
1. `28 --alone` once its pointer stays on the items.
2. `--alone`, one at a time: 32, 36, 37, 41, 45, 46, 47, 48, 49, 50, then 22 last (the registry copy first).
3. `21 --alone` once `rebind ... p` takes P (I-1607).
4. By hand: 4dc of 1, 1kj and 2kf of 20, 4ke of 21, 4ke of 23, 2e and 1ma of 24, 2ba of 38, 1me of 28.
