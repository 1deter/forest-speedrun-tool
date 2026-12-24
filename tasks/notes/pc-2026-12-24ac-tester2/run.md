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
