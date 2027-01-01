# Version 544, first of two last sittings. "tester-2", 2026-12-31 into 2027-01-01: own-things-in-replays.md, parts B, C and A

Dev build of 519d3cd1a (it calls itself v0.24.543), test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, `play-hands.py`. One start, no crash.
Reports, uploads and sends off, website a local one, site token empty. All printed: `output.txt`; the pieces: `tools/` (`pre.py` goes before each).
Suitcases were opened with the game's own `Open_Perform`; ESC is the plugin's own way out of a replay, not the key. He was moved by `tp`.

## B. T-2274

Step 1's log line, word for word: `[Info   :ForestOverlay] Pool fades: hooked, a mark on each pool.` No `Pool fades: not found`.

| Step | Result | Seen |
|---|---|---|
| 2 (decides) | PASS | Zone at (955, -607), its floor is under water, so the pictures are blurred. Six Quick loads, about 10 s apart (not 6): 8 of 8 each time, all shut, solid in the pictures. `Cut` 88, 129, 170, 211, 252, 293, 334: 41 more with each (`quick-loads-zone.jpg`) |
| 3 (decides) | PASS | Two Quick loads 1 s apart: 8 of 8. One more: 8 of 8. About 0.5 s after a new capture: 8 of 8 |
| 4 (decides) | PASS | Pink one opened, the chocolate bar taken out of it: shut after each of two Quick loads, the batteries in it. Opened again after the second: cloth, batteries and a second thing, a roll of tape this time (the game picks it by chance at the opening). State taken with it open: open after both Quick loads, 8 of 8 (`opened-then-quick-load.jpg`) |
| 5 (decides) | PASS | Same build, mend on and off (`PoolFade._off`) by turns, 6 loads each. `done in`: on 182 to 187 ms, off 182 to 183. Longest frame: on 154 to 159 ms, off 155 to 156. Frames of 10 ms and more together: on 268 to 304 ms, off 299 to 309. The differences are within a few ms |
| 8 | PASS | Zone at (1048, 522), watched from 330 m off: jumped away and back within a second, three times: 8 there each time. Left from there: the 8 at the watcher's place there. ESC with the watcher beside them: 8 |
| 10 (decides, T-2275) | PASS | Own open spotted suitcase at A (1042, 523). B = the zone of step 2, over 1 km off, with two spotted ones. The run watched past the opening, ESC: B 8 of 8, all shut, at once and some seconds later. A third zone (728, 607), three spotted ones: 8, shut. The clothing suitcase at (428, 793): shut. Back at A: open (`own-open-suitcase-replay-end.jpg`) |
| 10, a Quick load in place of ESC | PASS | B = (728, 607): 8, all shut, as captured; the zone of step 2 all shut; A open |
| 6, 7, 9 | not played | do not decide |

No `putting the moving parts back failed` in the log.
Step 10's run did not end beside the suitcase: the script's runs end at its flat place. ESC came with the camera at the suitcase, 1 s after the opening, so what the step asks at the moment of leaving was there. A replay left running to its own end was not played.

## C

1 and 2 = B 8 and 10: PASS. 3 (the pushed suitcase) not played, does not decide.

## Clean start, Full load, times

- Start, load of slot 5, one Full load of a state (9.4 s, a second one earlier in the sitting): he stands at the state's place. No error, no exception, no warning of the plugin's own up to then; each later piece read the same: none. The start's log has the game's `SteamAPI_Init() failed` (a copy started from its exe), one `FirstPersonCharacter not found yet - will keep retrying` and HarmonyX's `isBatchMode` line.
- Quick loads: `done in` 166 to 187 ms, 0.60 to 0.86 s from the call to the answer.

## A. T-2273, Cave 2

| Step | Result | Seen |
|---|---|---|
| 1 (decides) | PASS | Own axe burning, PLAYER and FREE CAM as dark as with empty hands (mean difference 0.3 of 255 or less, a gear icon among it). FREE CAM 2.5 m behind his place: no flame, the rock not lit (`axe-in-replay.jpg`) |
| 2 (decides) | PASS | First picture after ESC: flame and light there, brightness 81 against 100 before, 95 a second later; the second time 99 against 100. In the swing's picture the axe is out of view and the light is weaker; after it both are back |
| 3 (decides) | PASS | Fuel set to 10 s, burnt out during the replay: pictures about 1 s apart all dark, after ESC no flame, no light of it, no loose flame object. Lit again, WATCH: dark as in 1. A flare shorter than a second would not have been seen |
| 4 (decides) | PASS | A run with a burning axe, own axe burning: zoomed out and from 5 m behind, the runner's burns and lights the cave, one flame |
| 5 | PASS | Burning stick, and the burning tennis ball: both dark in PLAYER, FREE CAM and from behind, both back after ESC. **The note's guess is wrong for the stick:** it has `BurnableCloth`, like the axe. The tennis ball is the only held thing with `BurnableItem`. Neither had a `weaponFireParticleController` in the scene |
| 6 (decides) | PASS | Own timed bomb: ring and pale shaft before (`bomb-and-others.jpg`), none in PLAYER and FREE CAM, nor turned by 20 and by -20 degrees nor tilted down; each the same as with empty hands. After ESC the ring is there where he aims; the shaft is hard to see behind the bomb in that picture |
| 7 | part | Molotov: ring and shaft before, none in the replay, back after ESC. Spear in the hand: no mark before or in it; drawn back to throw was not played |
| 8 | READ | `Replay start:` in the cave, longest frame: empty hands 93, 96, 102, 107, 119 ms (mean 103); axe, stick or ball 103, 113, 113, 117, 117, 122, 126, 132 (mean 118); bomb 95, 104. So perhaps some 15 ms longer with a fire, one long frame as without; not played by turns, and other things changed between (what was drawn first). No `Held lights: not found` line |

## By the way

- The tennis ball's flame goes out at about 30 of its 60 s while the game still calls it burning. The same with no replay: the game's own.
- FREE CAM entered a second time without PLAYER between stands inside the runner's head here (his hair fills the picture). The script's way of switching; not looked into, not filed.
- The mat takes axe and cloth once a start. `BurnableCloth.EnableBurnableCloth` on the held one puts a new cloth on, then the lighter works as ever (`relight` in `tools/pre.py`).
- `tools/pre.py`: a zone's handle can be unknown after many listings; list again.

## Left

T-2274.md 6, 7, 9; C 3; A 7 with a spear drawn back. None decides.

## The PC afterwards

Game closed by the script, all locks free, `game-copy.py off` run here, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed (backup `C:\ForestCopies\keep-tester2-1231-544a`, kept). Copy 2 holds the Dev build of 519d3cd1a.
`play-hands.py` ended with its known PROBLEM line, the window size 1920x1080.
