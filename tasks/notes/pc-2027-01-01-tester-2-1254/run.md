# T-1254 in game, and a clean start: tester-2, 2027-01-01

Dev build of 508aa5d25 (the coming v0.24.548, calls itself v0.24.547), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site. One start of the game. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>` from `tools/`.

The family of the camp at (523, 56, 10), 5 cannibals put to sleep by `switchToSleep`, 12 s and more before the capture. Captured with this build, a pose for each (`sleepers = 7=41.6/0/...`, 5 of them). Draw 0 stands bent over, draw 1 lies curled up: the game's own two sleeping poses, so a sleeper who stands bent is no fault by itself. He stands at (545, 55, -13) and looks west.

## Result

| Step | Result | Seen |
|---|---|---|
| 1 (decides) | **FAIL on the first RESTART after the world was loaded, PASS on every later one** | below |
| 2 (decides) | PASS | From the worst case (the first RESTART): at the first move all five were put as captured, and lay or stood so at about 1, 5 and 10 s (`s2.jpg`: the wait, then those three); base turns 348.5, 41.6, 59.7, 13.2, 19.6 all along, FSM `sleeping`. In the other 10 runs the log said 5 of 5 each time; no pictures of those runs |
| 3 (decides) | PASS | A real swing of the plane axe: 130 to 30 health, he is up at once, and all five are awake within 8 s; he is hit back (`s3.jpg`). The first three swings did nothing: nothing was in his hand |
| 4 | PASS | Quick load and Full load from the bridge: all five as captured 1 s after the load is done and about 10 s later (`s4.jpg`). 5 of 5 laid down, 0.9 s and 1.0 s after |
| 5 | NOT PLAYED | No cave with sleepers was looked for |
| 6, a read | DIFFER | Root `eulerAngles.y` is 0 for every cannibal, asleep or awake; only `_BASE` turns. Three awake ones in the wait: root 0, base 69.99, 79.62, 200.58 (the first two a hair tilted); in the run root 0, base 36.84, 14.35, 12.95. So an awake one's turn sits on the base alone, and the root's that is restored says nothing. Their turn at the capture was not read |

## Step 1

| RESTART | `mutantVis.animEnabled` in the wait | Laid down by the log |
|---|---|---|
| The first since the save was loaded | **True for 1 of 5**, 5 s and more into the wait | 5 of 5, the last **1.8 s** after; members spawned in **0.22 s** |
| The next 4, each after the one before | 5 of 5 | 0.9 to 1.0 s; spawned in 0.04 to 0.06 s |
| From 800 m and from 1700 m away, twice within 0.5 s, plain | 5 of 5 each | 0.9 to 1.0 s; 0.04 to 0.09 s |
| The first after a **Full load** | **True for 1 of 5** | 5 of 5, the last **1.8 s** after; **0.21 s** |
| The next | 5 of 5 | 0.9 s; 0.04 s |

Two out of two after a load of the world, none of the other 9. In the failing wait the four have other turns (205, 212, 112, 217 instead of 41.6, 59.7, 13.2, 19.6) and some the other pose; they are asleep for the game and don't move, and **jump** to the captured pose and turn just after the first move. `s1cold.jpg`: the capture, the first RESTART, the first after the Full load, a later one. `s1warm.jpg`: the capture and three later ones; `s1warmz.jpg` nearer.

Likely why (from the numbers, not proved): bodies that are spawned for the first time in this world take longer, so their `mutantVis` second isn't over when the wait stops the world, and `SleepersDown` waits for `animEnabled`, which needs running time. Something for the builder: the world stops only once every sleeper was held, or a time limit has passed (`HoldWorldStill` asks `EnemyKeeper.MembersPlaced`).
Against the build before: there none was put down in the wait at all. That is from the task's notes, not played again here.

## The clean start

Started and slot 5 loaded by the script. Log of the whole game: no error, no exception of the game or the overlay; the warnings are HarmonyX's `isBatchMode`, `FirstPersonCharacter not found yet` and Steam's `SteamAPI_Init`.
Quick load 182 ms by the log with the five sleepers in it, the RESTARTs 177 to 248 ms (the notes of 546: 166 to 195, a few of 223 and 302): not longer. The Full load took 7.0 s with the wait. He stood at (545.01, 56.56, -13.07) after both.
