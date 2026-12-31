# T-2840 in the game, on 015ff4bc2. "tester-1", 2026-12-31, from 10:01 UTC

Dev build of 015ff4bc2 (it still calls itself v0.24.537), main install, exe start, slot list ANONYMOUS seen before the load (slot 5 of folder 0), reports, uploads and sends off, `RecordActors` on.
`output.txt` = what the pieces printed (n7's first try and long lines cut), `tools/` = the pieces (after p0 and q1 of gate537). Kills by fire, as in gate538: a body each time.

| Step | State |
|---|---|
| 1, killed before | **PASS** (`step1.jpg`). Spot without a start state, a run with no kill. The club where it fell: free camera from near and from 7 m, no club, no shadow of it. The same club moved to 4.5 m in front of the start: not there from the runner's eyes or the free camera. Log: `nor 1 bodies and pieces of the dead, nor 1 club(s) and teeth they dropped` |
| 2, after it | **PASS** (`step2.jpg`). Left by the real ESC key: the club at the same place (0.00 m), prompt there. E takes it into the hand, taken at the place I had moved it to. The first E said "can't carry any more": the bag had a club already (one at most); with that one out it worked |
| 3, first run, club not touched | **PASS** (`step3-first.jpg`). The club is there from the free camera at 2.0 and 6.0 s of the run |
| 3, the same by a Full load from the title screen | **PASS** (`step3-first.jpg`). Replay on 11.6 s after WATCH; the club there (a new object, `re-made`), and there after leaving |
| 3, a run that takes it | **PASS** (`step3-taken.jpg`), on a second start state, not the first (see below). Run and replay agree: club and E prompt at 2.8 s, gone at 5.3 s, there again after going back to 2.8 s |
| 4, dying as it begins | **PASS**, played once (`step4.jpg`). WATCH asked 1.2 s, on 1.4 s after the fall, the club still in the air (1.4 m up). No club in 7 pictures from about 2 to 17 s, camera on it; the club lies there after leaving. The run is 10.8 s long: the last three pictures are its held last moment |
| 5, a look | see below |

## Step 5: the new roots of the scene

| Killed | Lay there about 4 s after the body came |
|---|---|
| skinny male (`amount_male_skinny`) | `Club_Dynamic(Clone)`, `mutant_male_Dummy(Clone)`. No stick of its own seen |
| fire carrier (`amount_fireman`) | `Club_Dynamic(Clone)`, `TeethPickup_Dynamic(Clone)`, the body. No torch seen |
| female | the body, `TeethPickup_Dynamic(Clone)` x3; a second one: the body alone |
| skinny female | the body, `TeethPickup_Dynamic(Clone)` x2 |
| bird (`lb_blueBird`, by its `die`) | `lb_blueBird_RAGDOLL(Clone)`, `Feather_High` x3 |

- New names against the two left out: only the feathers and the bird's body. A `Feather_High(Clone)` moved in front of the camera looked drawn in the replay (one picture, not certain). The bird's body was not looked at in a replay.
- Whether the skinny one and the fire carrier I called carried a stick or a torch at all I did not see.
- **Teeth are not proved in a picture.** They vanish by themselves: none was left at the next look, some seconds later. The log's number counts clubs and teeth together, and at each WATCH only clubs were there.
- With 4 clubs about, the log said 3: the fourth was the last start state's own, which stays, as the task says.

## I-1701, the hanging cannibal: the spawn explains it

Two males called by `run_report.spawn`, root height every 0.2 s (output n13). Both are held where they were called, 1 m over the player's own height, for the first 0.4 to 0.6 s I read, then fall and stand on the ground (92.83) by 0.9 and 1.1 s.
Here that was 3.2 m over the ground, because the player was put 2.2 m up just before; with the player on the ground it is 1 m. How long they had been there before my first read is not known. No run and replay were compared.

## Seen besides

- **A quick RESTART after a Full load of the same start state takes the start's own club away** (`removed 1 item(s) made since the capture (Club x1)`), 2 of 2, and it stays away at the next RESTART. Known: T-0450. So the second run of step 3 needed a new start state in that world.
- The log has no exception and no error of the plugin's own; Unity's lines are the known two, and `Failed to unload "event:..." ERR_STUDIO_NOT_LOADED` as the game went to the title screen.

## The PC afterwards

v0.24.537's two DLLs installed (sums equal), patchers and denis's config (117 files) as at my start, saves 0 of 48 changed, window size 2560x1664. Game closed by its own exit, Steam runs and was not restarted, locks free, `game-copy.py off` run. The hold of jovial-shaw-50e7e6 not touched. No crash. Nothing sent to speedrun.com or the live site.
One slip: my first start script still named the folder of the session before, so three copies landed in `C:/ForestCopies/t133/start`; checked equal to mine and removed, the rest there is as it was, but its `out/build.log` and `out/mcp.log` are now my build's.
Pictures, log and pieces: `C:/ForestCopies/t134`; my copy of the config there is deleted.
