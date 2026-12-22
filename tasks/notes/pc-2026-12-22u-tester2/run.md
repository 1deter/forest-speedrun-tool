# PC tester-2, 2026-12-22 06:25 UTC on: T-1152's probe, PRs 124, 127, 119

Game copy 2, Slot 4, bridge and a probe DLL only. Follows `pc-2026-12-22t-tester2`. No plugin code changed.

## T-1152: hide and freeze live enemies (PR 119 at 140ec7af, probe RD104 `Hf`)
Off 10 s, on, compared at once / 2 s / 10 s later. L1 cave with its own 11 (4 big, 7 babies), and the surface with 5 (plus the cave's 7 babies far away).
**The one that works: B-ALL** = on every entry of activeCannibals and activeBabies: `RestartOnEnable = false` on each PlayMakerFSM, every non-kinematic Rigidbody kinematic, then off: Renderers, Animator, PlayMakerFSMs, Colliders, AudioSources (none found) and **every other MonoBehaviour**; back on in reverse.
| | A: SetActive(false) | A with RestartOnEnable false | B-ALL |
|---|---|---|---|
| lists while off / after | keep all / same objects | same | same |
| place | same | same | same in the cave; surface: 3 of 12 shifted by up to 0.27 m |
| Animator | restarts at time 0, often in another state | same | carries on, state and time |
| FSMs | restart from their first state | keep the state | keep the state |
| 10 s after | cave creepy fights again within 2 s; surface: crouched ones **stand up and stay up** | the cave creepy **hangs** in `resetAnimator`, did not move for 10 s | crouched ones stay crouched, creepy walks / attacks |
| new enemies in the 10 s | none | none | none |
| exceptions | none | none | none |
- `RestartOnEnable` is true on all of the game's enemy FSMs (28 of 28), so B without it restarts them too.
- Harm (cave creepy, player 1.2 m in front of it, god mode off): B-ALL 8 s: health 100 to 100; 6 s after it was back on: 0. It notices the player again.
- Restarts after it: RESPAWN 11, STAY DEAD 11 (cave), twice. Surface after a B with fewer scripts off: RESPAWN 5 back, STAY DEAD none.
- **What the game switches back on by itself while off:** with only the movers off (mutantAI, mutantAI_net, Seeker, mutantAnimatorControl, mutantBabyAnimatorControl, creepyAnimatorControl) `mutantMeshSwitcher` turns the bodies' SkinnedMeshRenderers on at once on the surface: they are visible. With every script off none of that. In the cave the brain FSM of the 3 far sleepers (115 m) comes back on after 0.1-4.4 s even in B-ALL: hold it off each frame, or leave those out.
- Without the kinematic step 7 of 11 slid up to 3.4 m while off. Coroutines go on in a switched-off script: with only the movers off the creepy was once carried 2.1 m level, and on the surface far ones dropped 3 to 8 m. So note each place and put it back every frame or at the end.
- NOT CHECKED: sound while off (the enemies have no AudioSource, theirs are FMOD events; not listened to), a live hit by the player on a hidden one, the boss, two players.
- Seen beside it, not caused by it: `activeSkinnyCannibals` and `activeInstantSpawnedCannibals` grow with restarts (3 to 20 / 0 to 20) with the same number of enemies.
- Pictures: `freeze-surface.jpg` (top A, bottom B-ALL: off, 2 s, 10 s after), `freeze-cave-harm.jpg` (off, 8 s, 6 s after on).

## PR 124 at 09d54478 (T-0974, main v0.24.488 in it)
- **WATCH at the title: PASS** twice, a fresh launch each time (`title-watch-surface.jpg`, `title-watch-cave.jpg`): the TIMES row picked, then the method ENTER calls. Surface (t16 surf, 29.2 s) and L1 cave (t17 cave, 7.1 s). The game loads (about 13 s), the replay plays in the real world with its enemies.
- **Its end: PASS**: stopped in the middle (surface), stopped at the last frame (cave): at the spot's start, timer 0.00 and Armed, cave state right. Surface: a jump works and leaving the start box starts a run.
- **Refusals at the title: PASS** (`title-refused.jpg`): the replay action shows REPLAY NOT STARTED, load a game first; the recordings list's Watch gives the status line "Load a game first." (read from the module, its list row was not on a screenshot). No camera in either.
- **GAP, T-1100's**: the cave's live creepy hit the hidden runner during the replay (god mode off): it ended at the start with health almost gone and "LOW HEALTH". PR 127 is meant to stop that; the two together are not tested.
- The runner is a wire capsule here: this branch hasn't PR 117's figure.
- NOT CHECKED: a real click or ENTER key, a run spot, a spot with no start state.
