# The game test for v0.24.538 on f192ffb6c. "tester-1", 2026-12-31, from 09:21 UTC

Dev build of f192ffb6c (it still calls itself v0.24.537), main install, exe start, slot list ANONYMOUS seen before the load (slot 5 of folder 0), reports, uploads and sends off, `RecordActors` on.
**Not finished:** the session came to its context cap after step 3. T-2839 steps 4 and 5, the Full load and the Quick loads were not played.

| Step | State |
|---|---|
| 1, killed before WATCH (no start state) | **PASS**. A burnt cannibal, an arm and a leg cut off it, a tortoise: seen before, not in the replay from the runner's eyes or the free camera, no shadow of them; there again after it (`step1-body.jpg`, `step1-tortoise.jpg`: before, in, after). Log: `nor 3 bodies and pieces of the dead`, 4 with a leg more |
| The cut arm | **A root of its own**: `Arm(Clone)`, new as `DamageCorpse.CutDown` runs. The body's `Arm_Left_Dynamic` (its `MyCut`) becomes a root too, switched off. A leg does the same |
| 2, after it | **PASS** (`step2.jpg`). Body and pieces at the same place (0.00 to 0.01 m), E prompts there; the cannibal was cut further, the tortoise taken apart with E. Left by the real ESC key and, in another WATCH, by RESTART: both end the replay, the bodies still lie there |
| 3, dying as it begins, start state | **PASS**, 3 of 3 (`step3-start-state.jpg` has two of them). WATCH 4.1 to 4.8 s after the light; its body came within 2 s of replay, no body and no flames in any picture from 0.5 to 15 s, nor from above the place at the end. Body gone after leaving, as the start state does |
| 3, dying as it begins, no start state | **PASS**, 2 of 2 with the camera on it (`step3-dying.jpg`). In flames in the last picture before WATCH, replay on 2.1 s after the fall; in the first replay picture (3.7 s after the fall) the old one is still there and has no body yet, and neither it nor flames are drawn; the same from then on as the body comes. It became a body as always |
| 4, the run's own bodies | **not played** |
| 5, ten bodies | **not played as written**. With 6 and 7 about, the 30 s lines read 283 to 310 fps, those before 307 to 336; bridge work and pictures are in all of them |
| Clean start, first load | **PASS**: no exception and no error of the plugin's in the whole log (its warnings: `isBatchMode`, `FirstPersonCharacter not found yet`, `SteamAPI_Init() failed` from an exe start) |
| RESTART | one on a spot without a start state (out of a replay): **PASS**. The start-state spot restarted for its run |
| Full load, Quick loads | **not played** (`L.py` of `../pc-2026-12-31-tester-1-gate537/tools` does both in one piece) |

## Seen besides: the clubs of the watcher's dead cannibals ARE in the replay (`clubs.jpg`)

`Club_Dynamic(Clone)`, roots of their own, lie in the replay where the cannibals dropped them, also the club of one that dies as the replay begins.
T-2839 says things a **player** drops are not covered; it does not name what a cannibal drops. Whether that holds the release is not mine to say. A loose `TurtleShell(Clone)` (the bag was full) is in the picture too: an item.

## What limits this

- Step 3 without a start state: WATCH came about 2 s after the fall, not 1 s. The leave times were 16 s, not 3 and 10 (pictures are slow); one earlier try was left at 9.7 s, two at about 15 s, each with a body afterwards. In those three the camera did not look at the dying one in the first seconds, so they prove only the body.
- The kill was fire (`douseMult 2`, `Health` 3 to 14, `Burn`): a body after about 9 s, every time (9 of 9). `kill` and the rest are in `tools/`: p0, q1 of gate537 and dead_p1 (= p1 of run537) first, then k0, k7 to k9, l1, l2, m0 and after.
- A live animal moved by its root leaves its body behind: look for it where it stood (`k9.py`).
- Slot 5 was loaded, not written: the save folder is unchanged.

## The PC afterwards

v0.24.537's two release DLLs are installed (byte-equal). The updater patcher is the one that was there at my start, which is not the release's; the tool renews it at its next start.
denis's config (117 files) and saves (0 of 48 changed) are as at the start, window size 2560x1664, game closed by its own exit, Steam runs and was not restarted, all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone. The hold of jovial-shaw-50e7e6 was not touched.
Nothing sent to speedrun.com or the live site. No crash. Pictures and log: `C:/ForestCopies/t132`; my copy of the config there is deleted.
