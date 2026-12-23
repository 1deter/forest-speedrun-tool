# PC tester-3, eighteenth start, 2026-12-23 from 00:39 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build 589203dd, 60 fps cap, bridge only (no real keys or clicks), other testers' games on the PC. Continues `pc-2026-12-23-tester3p` (77de15a24). Wrapped up on denis's word (usage limit); all four items of the list were done. One try each unless said.

## 1. PR 145 step 12: PASS
A 70.2 s run at x1 meadow: axe, lit lighter, clothes changed, heavy rain, one timed bomb thrown, a fight, the bag. Watched whole at 1x to its last frame (`s12.py`), then sought to the ten live stops (`s12s.py`): hands, bomb, bag with its hover card, enemies' places and poses, damage look and clothes match. The set of clothing parts is the same at every stop; wetness / blood values were read at other times in the two and not compared.
Sounds: 71 of 72 kinds, 1586 of 1625 starts; bomb tick, explosion, rain once each. Not replayed: `snapshot:/Inventory` (the mix while the bag is open). Finish: recording, save and results 6.7 ms.
Not covered: a picture of the blast (below the hillcrest, 46 m off), a second bomb, a door, rain in the pictures (hard to see live too).

## 2. T-1193 step 2, the book: READ
`book_info.txt` (objects), `book_f.txt` (a line per frame: opened and closed), `book_g.txt` (closed by the bag). Scripts `book.py`, `book2.py`, probe class `Book`.
- `book_ANIM_base2` under the player's right hand (`rightHandHeld`) has the controller and its own Animator, one layer. `book_geo2` below it is both `survivalBookAnimated` and `LocalPlayer.AnimatedBook`: 4031 vertices, bones `base_jnt`, `leftPage_jnt`, `rightPage_jnt`, two Lights below it.
- `survivalBookReal` = root `SurvivalBook`: 1035 renderers (106 on active objects), 522 TextMeshes (19), no Animator.
- Opening, from the view turning to Book: book shown at 0.33 s with own state `toBookIdle` (-1012480871, 1.05 s) at 0.45; real book in the same frame as the animated one goes, 0.95 s. Left page 219 to 360 degrees, right 9 to 0.
- Closing: animated on and real off at once, own state `bookIdleToIdle` (1350408723, 1.25 s) from 0; view World at 0.63 s; off at 1.0 s (0.79 of the clip). Left page 360 to 221, right 0 to 9.
- The own animator keeps step with the player's layer 1 (same normalised time closing, one frame behind opening).
- Bag opened out of the book: animated on for 0.16 s, seen by no camera, then off.
- Not read: page materials, the lights per phase.

## 3. Lit lighter after a surface Full load (T-1271 d): FAIL, cause read
Spot x1 sleep, `ltr.py 1` (world waits) and `ltr0.py 0` (option off); samples in `lt1.txt`, `lt0.txt`.
- Option on: the axe is in the hand through the wait, the lighter is not seen. 0.22 s into the run it is up and burning.
- Option off: both are in the hands in the wait.
- The lighter is held and burning all the time (renderers 2/2, flame on), but the left arm is below the picture: 16 ms after "held at capture, equipped again" time scale goes to 0 with the player animator's layer `leftArm` in its raising state (425455377) at 0.61, and there it stays. With the option off it was in view by +0.56 s.
- Ideas, not tried: stop the world only once `leftArm` has left that state, or run the animator on by that much first.

## 4. The watcher's own fire sounds (T-1296): PASS for burning axe and lit molotov
From FMOD's list of playing instances, not by ear. Spot t2 meadow (no start state), run `fire2b.run` with a burning axe. `own2.py full|early|71|43`, `own2_*.txt`.

| Case | Result |
|---|---|
| Own burning axe, WATCH | Own `weapon_fire` paused at once, only the runner's plays |
| ESC | The own one plays again at once, one instance |
| Put away after it | Silent |
| WATCH while the axe is being lit | It catches fire 0.9 s into the replay, two loops for 0.08 s, then one. After ESC the own one is back |
| Replay paused and gone on with (in that case) | The runner's stops and starts again, the own one stays silent |
| Lit molotov | `molotov_held` and `molotov_light` paused, back after ESC, silent when put away |

In the case of the axe catching fire during the replay its `fire_built_start` (the whoosh) plays on in the replay for 2.4 s; in the plain case it was cut 0.4 s in. A small thing, not judged by ear.
Not tested: a burning flare (`press Fire1` did not light it), the chainsaw, a torch that burns out during the replay.

## State and how to go on
Game closed, lock game-3 free, `game-copy.py off` done, config and `my-segments.txt` put back, my `0\SinglePlayer\Slot5` taken away. No token or speedrun.com key in the config, no uploads. `runner.txt` not touched. The shared window size is 1920x1080, NOT put back to denis's 2560x1664: tester-2's game was still running. The last tester to close does that.
1. As in `pc-2026-12-23-tester3p/run.md`, with worktree name `competent-yalow-c27617` and probe number 546 to 547 in `x3\tools\*.py`, and `x3\out\n.txt`.
2. Runs are now saved packed (`.run.fpk`); `recx.py` takes both.
3. A spot's start state resets the bag: add items after the `restart`, not before.
4. In the first-move wait time stands still: start the clock (`axis Vertical 1 0.2`) before testing anything animated.
