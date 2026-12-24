# PC test, tester 2 (copy 2), Dev build of d9a90ab28 (reads v0.24.507, to be v0.24.509), 2026-12-24 from 19:10 UTC

Follows `pc-2026-12-24ab-tester2/run.md` (claude/project-thread-twjy0s, 5807c9b3d). Both files in, Slot 5, the slot list says ANONYMOUS, build id 12345678. Sending off.
List: `T-2105.md` at d9a90ab28. Scripts: `C:\ForestCopies\t80\tools`; the new one is in `tools/` here.

## Gate 8: PASS

The save has buildings (29 with health, 2 of them wall pieces). RECORD, a wall of two pieces placed and finished by the probe (not by hand).

- **Game started fresh, the wall at once after the load** (`zz8c.py fresh`): `Replay buildings: ready to read one in 4.0 ms.` stands before `Recording: started` and every `placed` line. Both pieces `placed` and `built`, each with its size by 5 logs.
- **The same some moments after the load** (`x_rec.py`, another fresh start): 3.8 ms, the line before the wall too.
- **Played back** (`zz8p.py`, the recording of the fresh start): no wall at 0.3 s, the finished wall at 3.4 s and at the end. (Corrected: the first version of these notes said so of the other recording, but `x_rec.py` plays the oldest recording of the list, an earlier tester's.)
- The line came once in each start of the game, not again in the second load of the same start. No `getting ready to read one failed`, no exception.
- **The made-up building:** nothing called `Ghost_Warm` in the world after the fresh load and the wall. After the title and a second load the buildings are the save's own, nothing new; the recording's unsaved wall is gone. Nothing odd in the pictures.

## Gate 7, the rest: PASS

A new spot run (`zz7r.py`, `e2e-blueprints-192034`): the runner stands 4 m before a lit camp fire, a rabbit and a lizard of the run recorded. `zz7s.py`: three live animals of the watcher's (rabbit, lizard, tortoise) held about 1.7 m before the camera, between it and the flames, the distance read before and after each picture.

- **Own world, before the replay:** they are drawn, big and dark, right around the flames.
- **Replay paused at 7.6 s:** none of them drawn. The picture is the same as the one with them put 6 m behind the camera: no outline, hole or dark patch, the flames and their glow whole.
- **Replay playing (10.2 s):** the same, two of them at 1.7 m (the rabbit had slipped to 4.6 m).
- **After it:** they are drawn again, the flames too. Log: 18 not drawn during the replay, 21 drawn again after it (three were added meanwhile or came near; not looked into), no exception.
- Smoke was not looked at: this fire shows none that can be made out.
- **Not a fault, but good to know:** in the replay of a run or RECORD that recorded no animals the watcher's own stay drawn, also right before the camera (seen in both). The code says so on purpose (`not touched (the run recorded none)`); a RECORD made with no animal near is such a one.

## T-2310, 2's rest and 4: PASS

Older runs of spot `zzn`, watched with ACTIONS on (`zz10.py`).

- **2, the cannibal and the baby:** the list under the splits says `Enemy killed cannibal`, `Enemy killed virginia` and `Enemy killed mutant baby ×3`, seen on the screen a moment after each kill; the bar's own text for the baby is `ENEMY KILLED MUTANT BABY ×3` (read, the bar had hidden itself in the picture). The others in these runs: `Hit by an enemy ×14`, `Built wall`, `Built log cabin`. No underscore, nothing that reads like code.
- **4, the game's own names:** the bag says `CRAFTED AXE`, as ours. **The book calls the leaf shelter `TEMPORARY SHELTER`** (page Shelters, the leaf roof, 14 sticks and leaves), ours says `Leaf shelter`. On the same page `LOG CABIN` as ours, and `HUNTING SHELTER`, `SMALL CABIN`. Seen in passing before: `ELECTRICAL TAPE` (ours Sticky tape), `WRISTWATCH` (Watch), `SNACK` (Chocolate bar). Which word to use is a design choice, not a fault.
  The hover on the axe was called, not made with a mouse (`zz11.py`); the page was switched on by hand (`zz12.py`).

## T-2153, 3's rest and 8: PASS

The old run `e2e-bush3` (31.982 s, two green bushes), each bush's own numbers every 0.05 s and pictures (`zzb1.py`, `zzb2.py`, `zzb3.py`).

- **3, the pace.** The runner is in the first bush from 4.5 to 12.6 s and in the second from 12.9 s, at every pace:

  | Pace | First bush bent, standing at its edge (9 to 12 s) | Second, standing in it (15 to 18 s) |
  |---|---|---|
  | plain | 0.79 | 1.31 to 1.47 |
  | half | 0.92 | 1.41 to 1.53 |
  | double | 0.58 to 0.60 | 1.19 to 1.44 |

  In the pictures the second looks the same at all three; the first differs a little, only when laid side by side.
- **3, paused while the runner walks inside a bush** (at 4.9, 5.3 and 13.4 s, 4 s each): the bush holds still (its bend moves by 0.03 at most, then not at all), it does not rest less bent, and the two pictures 4 s apart are the same but for a hair. Played on, it goes on from there without a snap. Nothing shakes on.
- **8.** ESC with the runner standing in the second bush, saved, quit, loaded: the same 4 green bushes within 60 m at the same places, both bushes of the run whole and upright in pictures from the same two spots. No exception.

## Handover (context cap, 19:35 UTC)

- **All of the list for this session is done:** gates 7 (rest) and 8 passed, so all eight gates of v0.24.509 have; T-2310 2 and 4, T-2153 3 and 8 passed. Left: smoke in gate 7 (nothing seen of it, not a fault).
- **State:** game closed, no local site was started, `game-2` free. Slot 5 equal to `saves-backup-t80-start`; the plugin config as before (`CompareTo` back to Best). Both files are still deployed (d9a90ab28).
  In copy 2 on purpose: the run `e2e-blueprints-192034` (a lit fire, a recorded rabbit and lizard; good for more of gate 7) and those of 18:58 to 19:05; `segments/e2e.txt` is now the one of 192034, so the older ones have lost their spot. My other runs, recordings and spot are deleted.
- `runner.txt`: not opened; no local site of mine, so no line of mine.
- Folder 0 has a `Slot1` again (written 19:08 local, not by me); left alone.
- **How:** as in the handover before. `ob.py`'s `Fp4 Animal` puts animals at height 0 after a second load in the same start of the game: set their place by hand (`zz7r.py`). `x_rec.py` plays the OLDEST recording: use `zz8p.py <index>`. A spot is picked with `go <id>`, after the open run was aborted; `select` did not take.
