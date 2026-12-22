# PC tester-2, 2026-12-22 07:00 UTC on: PR 119's rest at 140ec7af, then T-1055, T-1017

Game copy 2, Slot 4, bridge and a probe DLL only. Follows `pc-2026-12-22v-tester2`. No plugin code changed. Main 71b43c07 is in the head tested.

## PR 119
- **Animals in a run: PASS.** Log "Replay actors: reading animals:True". A run beside seven spawned kinds (deer, rabbit, boar, raccoon, squirrel, lizard, tortoise) and five enemies: 12 actors, 2956 keys, 204 KB for 23 s. Crocodile and turtle not run.
- **WATCH shows them in place and moving: PASS** (`animals-live-replay.jpg`: left the live run, right WATCH). Median 0.0 to 2.2 cm off the live animal, 0 components left on all 12 copies. A killed animal goes from the replay at its time; no body lies there after it (the live run has a ragdoll).
- **FINDING, small: an animal the runner is not looking at slides in its idle pose.** The game switches the Animator off for an animal out of view (`animalAI`: not visible, outside 90 degrees, over 10 m). The recording then has `xk|<id>|<t>|0|-` and the copy falls back to its default state: the rabbit ran at over 3 m/s for 8 s and its copy stood in another state than the live one for 40 % of the frames. Seen only from a camera that looks where the runner did not (CHASE turned, FREE, TOP).
- **The 25-30 ms lateness was the logger: settled.** It searched all objects each frame and held the game at about 5 fps (median frame 181 ms). With a cheap logger (median frame 4 ms) the recorded keys and the copy are 0 to 4 ms behind = one frame at most, as guessed (the plugin reads in its own tick, the logger in LateUpdate).
- A live enemy off screen has frozen bones (the game culls them), so a hand bone compares only while it is on screen.
- **A kill in a run: recorded right, its picture NOT CHECKED.** Two enemies killed (`Kill` sets `attackerType` 4 first; without it the game ignores a hit on a regular cannibal). The .run has hp -4800 and `dead` at 4.62 s and `gone` at 6.59 s (armsy); hp -30 and `dead` at 8.80 s and `gone` at 12.91 s (leader). WATCH: both copies hidden after that, same state 99 %, the key row said "ENEMY KILLED ..." at the right times. In the run and in WATCH the camera faced away (`kill-live-replay.jpg`, left live, right WATCH), so the fall itself was not seen. After a cannibal's death the last lines read hp 70 / 200 again: the game resets it on despawn.
- NOT CHECKED: the boss fight, the skinny test, crocodile and turtle, a real key or click.

## T-1055: nothing played yet
The probe has the measuring ready, NOT compiled: `RD<n>So Names` (every PlayerSfx event path, to `out\sfxnames.txt`), `RD<n>So All <field or event:/path,...>` (plays each as the plan says, `FMOD_StudioSystem.PlayOneShot(path, position, null)`, and writes length, 3D, loudness over time and pitch to `out\sounds.txt`). It gives numbers, not an ear's opinion.
Candidates: PencilTickEvent, TaskCompletedEvent, TwinkleEvent, UpgradeSuccessEvent, FindBodyTwinkleEvent, CoinEvent, PageTurnEvent, `event:/ui/ingame/ui_complete`.

## The rabbit's Animator (read live): DONE
Prefab `rabbitGo`, animator at `rabbit_ANIM_base` (the root's child), controller `rabbitController`, 1 layer, floats Direction / Speed / idleType, bools trapped / test, speed 1.81 on this one, root motion on, cull CullUpdateTransforms. World scale 6.99 and 7.41 on two reads (random per animal), offset from the root (0.27, 0.00, 0.42) at that moment.

## T-1017, read only so far
- `globalgamemanagers` (Unity 5.6.5p4): the player settings have `displayResolutionDialog` = 1 (Enabled), at 0x1130. The file has no type tree: the field was found by its place in 5.6's order (three -1 activity indicators, the background behaviour 0, then this), so it is an inference.
- The exe holds the switches `-screen-width`, `-screen-height`, `-screen-fullscreen`, `-popupwindow` and `-show-screen-selector`. NOT CHECKED: whether any of them skips the window.

## Unfinished queue, in this order
Tester-1 held `alone` since 07:09 UTC for the release's frame time check: start the game only after it is free.
1. **PR 119** at 140ec7af (its Dev build is in the copy; `setup.py on` first, game closed):
   - the kill seen: `killface.py <n>` (new, not run: as `killrun.py`, facing the enemies), then `anwatch.py <n> <run> <out> <times>` with shots at the same run times; does the copy fall, lie and go as the live one?
   - the boss: `s-20a000000001` "t20 boss" is in `keep\my-segments.t19.txt` (start box (-398, -347, 432), end box (-398, -346, 446), no start state). `SceneLoadTrigger.SetCanLoad true` + `ForceLoad` on `EndgameEntrance/LoadEndgame`, `tp -398 -348 432 180` (she appears), `tp -398 -350 404 180` (65 s cutscene). In the fight: `tp` into the start box until armed, `RD<n>Tr Rec`, `bx.py <dist> <n>` to her, 15 s, `RD<n>Bx Hurt 1000`, `tp` to the end box. WATCH it with spot `none`. The logger has no boss line: compare by picture and the .run's `boss:` lines (scale 1.25, speed 1.2, `gone` at her death, babies).
   - the skinny test after a full load and with cannibals the game spawned itself: load the slot, a surface camp, `RD<n>Kd Roster 75` (writes `out\roster.txt`), `capture`, restart / full load, roster again; compare type, scale, storeSkinny and `activeSkinnyCannibals`.
2. T-1055: above. T-1048's rest: at the finish of a new best, the .run file's own time against the log's finish line, then WATCH and the compare ghost on the new best. (Seen here: each of three finishes had its .run in the folder 1.5 s later at most.)
3. T-1017: start the copy's exe with the switches at the size it has now (they may be stored in the shared registry: read the Screenmanager values first), and see whether "TheForest Configuration" comes. Never change game files.

## Tools and state
- `C:\ForestCopies\t20\tools` (from t19; `mcp.py`'s `W` line names the checkout, `push.sh` the branch and folder), probe `t20\rprobe\R.cs` = `probe-R.cs.txt`, last number built 122; the source has the sound class since and is NOT compiled (`Probe.csproj` now references Assembly-CSharp-firstpass).
- New: `setup.py on|off` (spots, start states, `RecordActors`), `anrun.py <n>` (a run with animals and enemies), `anwatch.py`, `killrun.py`, `late.py` (where a copy's lateness sits), `waitalone.py`. The logger keeps its object lists for a second: never search all objects each frame, that alone made 5 fps.
- `prep.py` no longer switches enemies off. With `NoEnemies` true a start state brings none back.
- Left: game closed, copy unbound, lock game-2 free, PR 119's Dev build in the copy, spots and start states out, `RecordActors` false. My runs of `s-16a000000001` are still in the copy's `runs`. Saves backup: `C:\ForestCopies\saves-backup-t16-start`.
