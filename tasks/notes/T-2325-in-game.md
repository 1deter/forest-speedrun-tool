# T-2325 in game: the first picture of a replay

Found in the showcase's rehearsal on v0.24.528 (parts `body` and `bag`): one picture right at the start
shows the runner's body from behind.

**The cause, from the code, not seen in game before this fix.** The view camera hangs on the runner's body.
After a start's load the game eases that body to its new place over about 0.06 s of game time, in a
`LateUpdate` of its own. If that comes after ours, the view is carried along for that picture. In the
showcase's spots the runner ends 12 m in front of the start, so the view is carried back, behind the
replay's figure. The order of the two `LateUpdate`s has not been read in the game.

**The fix.** The body is put at the runner at once as the camera goes on, and the camera's place is written
once more just before a camera draws.

1. **The two parts again** (gate): `python scripts/replay-showcase.py --by <tester> --alone --only body bag`,
   pictures of the start as close together as the rehearsal's (a film is better). No picture shows the runner
   from outside before the part turns the view out itself.
2. **The log's lines** (gate), one pair for each replay: `Replay camera: on - ... the runner's body was X m from
   the runner.` X above 1 at least once proves the cause: the body really was on its way. `Replay camera: off - ...
   view put right before drawing by Y m at most.` Any Y passes, write both down: a Y near 0 says the first half
   of the fix is enough, a large Y says the second half was needed. Y is metres only: a view
   that was only turned reads 0, so the pictures decide.
3. **WATCH from far off**: walk or go at least 50 m from the spot's start, WATCH its run. The first picture is
   through the runner's eyes. ESC: the runner stands where they were, the view in their head.
4. **The other flown views**: in a replay the third person view turns and zooms, FREE CAM flies, both without
   shaking; outside a replay the freecam and the zone editor fly as before.
5. **Cost** (gate): a replay of `body` played through, the `Perf` line's `practicerun` no higher than on v0.24.528.
