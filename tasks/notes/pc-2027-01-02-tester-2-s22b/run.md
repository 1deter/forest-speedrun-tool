# What was left of sitting 21, and sitting 22: tester-2 (a fresh one), 2027-01-02

Dev build of 625ba28b3 (v0.24.555; only notes, decisions.md and the task file differ from 34572c577), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`. One start, 05:54 to 06:35.
Pieces in `tools/` (`do.sh <piece>`), everything printed in `output.txt`. No error or exception of the plugin.

| Task | Result | Seen |
|---|---|---|
| T-1255 | PASS: no harm | The copy's top object and the animal under it hold a Transform and an Animator, nothing else; no script or collider was listed (`a3`; the bones were not opened one by one). God mode off, health set to 30, the own body put into the moving copy 18 times over 12 s, 1.1 to 1.9 m from its middle (the shark is 8.6 times size): health only rose, 30.3 to 36.5. A real one took 30 to 0.1 in 3 s (sitting 21). **Put there by `tp`, not swum:** W moved neither body nor camera in FREE CAM. The log also says the plugin lets no damage through in a replay |
| T-1258 | geese PASS | `geese.jpg`, run left, replay right: the same goose, place, turn and size at three moments. 11 geese at the lake, 9 or 10 copies. One far off is in the run's pictures and not in the replay's; one stood at 42 m just before, past the 40 m limit, so probably that one (not matched by place: `b8` was meant to, but the geese were gone by then) |
| T-1598 | **not played** | A run from a new game is refused while the practice file is there ("no official run"): it needs `play-hands.py --run-file`, a start of its own |
| T-2331 | **not played** | No room; the coordinator's way to show the blur (10 fps, the camera's own values) is untried |
| T-2270 | PASS, closed | Two tortoises lit in a run, health raised so that they live: flames in the replay at the same place on the shell, there after a paused jump, none before, none left after ESC (`fire.jpg`, `fire2.jpg`). The flames' shape differs from picture to picture |
| T-2311 | animal PASS; **a creepy's body FAIL once of two**, stays open | Below |
| T-2296, 5 | PASS | `food1.jpg`: cooked brown at the capture's side of RESTART and after eating, burnt black before and after the fire was broken. Ages 30.7 then 33.1 s, 103.3 then 105.8 s. Eaten (fullness 0.40 to 1.00, gone from the fire), RESTART: back, cooked, 33.1 s. `_cookedFood` 2 all along |
| T-2296, 9 | finished food PASS; **raw food FAIL** | Below |

## T-2311: when the flames end

Particles on the flame, one tortoise lit at about 3 s and again 5 s later (`d12`): full until 12.87 in the run and 12.71 in the replay, the last ones at 14.40 and 14.02, none at the next readings (14.88 and 14.29). By equal counts the replay is about 0.2 s ahead: inside 0.3.
It thins out as in the run. The second lighting changes nothing in the game itself: out 15 s after the first. Read the particles, not the object: the empty object stands 3 s longer in the run.
Sizes: cannibal 1.1, creepy 1.45, run and replay (`d13`, `d14`); the cannibal's body the same.

**The fault:** a male creepy lit, then killed about 3 s later (`armsy.jpg`, `d14`, `d15`). In the run its body burns on, at 17.0 s too. In the replay its four flames go out at the death (there at 14.9 and 15.0, none from 15.5), played through as well as after a paused jump.
A second one the same way (`d16`) kept its four flames on the body to the last reading. What differed: the first had seven flames in the run, three of them doubled at one place; the second four.
Both runs are kept in `C:\ForestCopies\s22-armsy-run`. A female creepy showed no flame by that name in run or replay: not looked into.

## T-2296 step 9: the rack

A fish hung raw (3 s), captured. The game's clock run ten times as fast until it was done (822 s old), RESTART: its age is 6.8 s, its state still **Cooked**, 3 s later and after a second RESTART too (`c8`; the same in `c5`).
With the rack cleared away before RESTART it comes back raw (`c7`). So the game's load sets the age of the piece that hangs there and not its look, as docs/savestates.md says is not checked. Practice only, and only for who waits 500 s.
Captured finished (822 s): RESTART twice, still finished, at its place (`c12`, `rack.jpg`).

To play it again: a drying rack, a raw piece on it, take a start state, wait 8 to 9 minutes, RESTART: the piece is dried already.

## For who plays next

- Eating at a fire: `hold Take 1.5` from 2.6 m; `press Take` and the real E did nothing.
- Geese: right after a load of the save 11 of them are on the lake. Set `gooseController.debugGeese true` and `.debugOnWaterTime 200` on both and they stay. Later in a session they are away. Its undos find the controllers gone after the load: not a fault.
- Animals: `spawnanimal deer` on the command line brings one, about 50 m off. Set `animalHealth.Health 500` or a tortoise dies of the fire.
- In a start state's `prepare`, a rack left to dry at 10 or 20 times the speed was gone at the end, three times; in a spot already armed it stayed. Not looked into.

## The PC afterwards

The script ended with code 1: the known 1920x1080 line and the eight goose undos.
Saves `back` from `C:\ForestCopies\keep-tester2-0102-s22b`: 0 of 48 files had changed. Window 2560x1664, read after the game closed. Both Dev files left in copy 2 (1befc104e967, 3cb014e9d18d).
Steam running, not restarted. `game-copy.py off` run. No game option changed.
