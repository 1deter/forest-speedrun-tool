# PC tester-3, tenth start, 2026-12-22 from 18:32 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build of **a88d7165**, unchanged. Continues `pc-2026-12-22-tester3h` (b4c782281). Input through the bridge, god mode on, 60 fps cap. Stopped at the session's context cap.

## 1. PR 142 at a88d7165
| Step | Result |
|---|---|
| 7, website Follow in a cave | PASS for angle and zoom, by real clicks on a local site: camera offset (0, 8.18, -8.78) at 6 run times while playing and after a scrub; after a drag and the wheel (4.653, 3.786, -4.377) at 5 times. **Not shown: walls.** This PC's local site has no world data |
| 10, pause, jumps, ESC (`s10.jpg`) | PASS. Burning torch, once from the recorded sounds, once the copy's own loop. The fire loop stops at the pause; 8 to 10 jumps while paused start nothing; jumps while playing start no strike; gone within 0.3 s of ESC. From FMOD's lists, not by ear; pause and jumps set on the replay's clock, not with SPACE or the mouse |
| 14, an older run (`s14.jpg`) | PASS. Run of 20 Dec, 6.1 s: lighter lit while in the hand, gone while away; nothing else burning, also with the watcher holding a burning axe |
| 15, size and cost (`s15.jpg`) | PASS. 60 s with 7 things in the hand: `hp\|` 2012 bytes, `hs\|` 593. No frame over 24 ms as an item came to the hand. One 37 ms frame falls on my own probe's call (35 ms without a run). Some items had been in the hand earlier in the session |

Beside 10: one-shots of enemies (screams, hits, steps) stay in FMOD's list as playing, without end, after a replay. After live play among cannibals the list looks the same. Whether they can be heard was not settled: my channel count read 0 for all of them, also among live cannibals, so it says nothing.

## 2. The fall while a spot waits for the first input: REPRODUCED (`fw.jpg`, `fw_a.txt`)
Spot `x1 meadow`, flat, start = first input. Seconds after the restart:
| Time | Read |
|---|---|
| 0.70, the hold begins | isKinematic True, useGravity True, Grounded True, y 95.0500 |
| 0.75, one frame later | Grounded, prevGrounded False; jumpTimerStarted, jumping, Locked True; CanJump False |
| 0.93 | jumpBool True: the jump animation, the hand rises |
| 2.17 | time scale 1 to 0, jumpingTimer stands at 1.468, the picture freezes with a hand in it; the same at 5 s |
| W pressed | kinematic False, jumpingTimer 0; jumpTimerStarted, jumping, jumpBool still True |
| + 0.05 | Grounded True |
| + 0.07 | sounds `foot_jump_default` and `player_vox/player_land`, the flags clear; the camera dips and is back about 0.95 s after W |

y is 95.0500 all the time: the body does not fall, only the game's state does.

## 3. The body's reach (`reach.txt`)
Capsule radius 0.66; standing height 4.7, center 0; crouched 3.0, center (0, -0.85, 0). Joints standing, crouched and sprinting in the file. The head is `char_Head`; no `headJnt` was found under the animator. The sprint window also holds a stop (speed 0 to 13.1).

## 4. The replayed night is darker: CAUSE FOUND for the moon (`n3.jpg`)
`dusk2.run` paused at 27.02 s.
- The moon turned to live's direction while drawn: grass 13.5 to 21.0 (0 to 255), back to 13.6 when let go. Trees 12.6 to 13.4, sky unchanged.
- **Why it stands flat:** the game turns the sun from `DelayedTimeOfDay`, which takes the lighting override (153.456), but the moon from `TimeOfDay` itself (`TheForestAtmosphere`, IL_114f to IL_118a), which the replay holds at 87.5. Live at the same light `TimeOfDay` is 153.456 and the moon's angle 63 degrees instead of 357.
- For a fix: the moon has to be turned by the replay after the game has done it. Raising `TimeOfDay` would make night fall for the watcher, which the hold at 87.5 seems to be there to avoid (my reading, not checked).
- Exposure: setting `GammaWorldAndDay` to 2.5 changed nothing in the picture, so the preference is not read at once. The day / night difference of 2.3 against 2.5 is still unproved in pictures.
- The leader's cape lamp was **not** looked at.

## Not done, in this order
1. The cape lamp: live at night `call static:RD524Nt Dark leaderCape`, picture before and after; does the replay's enemy have the lamp (`Nt Dump` lists lights)?
2. The finish hitch: not started. `call static:RD524Gc On <file>`, `Note <text>` at the restart, `Off`; runs finishing at about 22, 31, 40 s; then 9b5b2790 alone. `set static:RD524Gc Thr 24` lowers the frame limit. Hint: no collection came in a 60 s run here while the heap grew from 300 to 308 MB.
3. The lit lighter after a Full load (`Lt` probe, `full.py`), then WATCH in the first-move wait 10 times.
4. The pickup read (coordinator, 18:43): a pickup with `_forceAutoEquip` or an item with `_maxAmount` below 0; `tasks/notes/pc-2026-12-22-il/item-amounts.md` on `claude/project-thread-lpk09g`. `pick.py` and the probe `Iv` do the reading. Hairspray (291) goes straight to the bag: AmountOf 1, `_amount` 1, right slot -1 in one frame.

## State and how to go on
Game and local site closed, lock game-3 free, the copy's config and `my-segments.txt` put back, Token empty, `runner.txt` unchanged (15:27 UTC). This checkout (`keen-jepsen-513862`) no longer aimed at the copy. The save slot was not saved to.
**Shared window size:** it read 2560x1664 before I started the game (not from this copy). My window writes it too; I set it to 1920x1080 at the end.
1. `game-copy.py use C:\ForestCopies\3 --slot 5`, lock game-3; no deploy needed.
2. `x3\keep\x5-segments.txt` over the copy's `segments\my-segments.txt`.
3. In `C:\ForestCopies\x3\tools`: replace `keen-jepsen-513862` with your worktree's name, 524 with 525 in `*.py` and `out\n.txt`, then `up.py` (about 40 s).
4. `restart` a spot before WATCH: it refuses while a run goes.
New probes in `probes.cs.txt` (Al, Ins, Fw, Re, Iv, Mn), scripts beside this file.
