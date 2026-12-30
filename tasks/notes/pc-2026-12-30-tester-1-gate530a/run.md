# The gate of v0.24.530, session 1. "tester-1", 2026-12-30, from 08:53 UTC

Dev build of f88a84e95 (it calls itself v0.24.529), main install, Steam closed, test settings in first, slot 1 of saves folder 0 (a copy of its slot 5), ANONYMOUS seen
(the menu's buttons pressed over the bridge, `alone` not held). Tester-2's copy ran at the same time, so no time here is a clean one.

## Step 1, start and loads: PASS

No new error: `SteamAPI_Init() failed` (Steam closed) and the known `FirstPersonCharacter not found yet`. Quick load `in place`: 165, 169, 169, 165, 167 ms, after a Full load 190, 164, 160. WATCH and ESC some ten times.

    NatureKeeper: 24 second stump(s) taken away from trees felled before.
    TreeViews: 2 destroyed model(s) taken out of the trees' pool, 0 tree(s) stood with no model, 0 have one now (0.4 ms).

The 24 are the save's own felled trees, in every Quick load.

## Step 2, felled trees (T-2801 1, 2, 5): PASS

A = maple at (620.8, 94.3, -712.2), B = thin pine at (613.9, 98.3, -722.6).
- 1: N, then F by Quick load: A down, `CurrentView` null, one child `MappleTreeBig_StumpLod(Clone)`, no model near.
- 2: F three times more: one stump each time, 25 second stumps taken away each time. By eye one stump.
- 5: F loaded 0.3 and 1.2 s after the last hit, the trunk standing loose and leaning: gone, one stump, no log 1.5 and 8 s later (`falling-trunk.jpg`).
- 2.5 s after the hit the trunk had come down and its 3 logs lay there: they stay when F was captured with such logs lying, and go when it was captured without (F0). Loose logs are not saved (docs/game-notes.md).
- B has no stump after a load: the game's own.

    trees: 2 regrown (not cut at capture), 1 half-chopped as captured (0 waiting for their view)
    trees: 1 half-cut or falling one(s) taken away (felled at capture), 1 destroyed model(s) taken out of their pool
    NatureKeeper: 25 second stump(s) taken away from trees felled before.
    TreeViews: 1 destroyed model(s) taken out of the trees' pool, 0 tree(s) stood with no model, 0 have one now (0.2 ms).

## Step 3, the lake (T-2649 1, 2, and I-1283's place): PASS

"Lake 2" (`lossyScale` 22.98, 20.93, 20.97), surface at 59.17.
- RESTART and WATCH five times, the eye above, just under the surface and below: the surface as in the run each time (`lake-five-watches.jpg`). In the last four the game still waited for the first move, so nobody swam before them;
  three more with a real swim before each RESTART: the same. Zoomed out, FREE CAM and four jumps on the bar too.
- Ten real swims, five left by `tp`, five by RESTART, then seen from the shore: the lake there ten times (`lake-ten-swims.jpg`). The fault came and was mended in 4 of them:

    Lake bounds: default Instance put back, the game had left it 52 outside its own place, where it is not drawn.

- I-1283's place (671.9, 62.2, 402.8), run and replay: water in all four pairs, zoomed out and FREE CAM (`geese-place.jpg`).

## Step 4, a slow website (round 55, `--only 3`): PASS on its first try, no fault of the round

- 3a: replay after 12.8 s, the notice not shown, 1 start fetched, 1 loaded. 3b: the page's last words `Fetching the spot's start...`.

## Step 5, a game closed at the finish (T-2670 2): PASS

The game's own exit 0.4 s after the finish: `uploads/pending` held the run (163,077 bytes), the local site had been sent nothing. Next start: sent, the queue empty, one run on the site.

    Upload: 20261230_091742_000_e2e-t108-close.foseg sent packed, 159 KB as 12 KB.
    Upload: 20261230_091742_000_e2e-t108-close.foseg -> 1 new, 0 already on the site.
    Upload: 20261230_091742_000_e2e-t108-close.foseg: begun in frame 1, the longest step 12.8 ms (frame 1, before the send), 0 memory clean-up(s) in its steps.

# Session 2 (no other game open)

The rounds print "v0.24.529": the frozen join is not bumped yet, the files played are f88a84e95's.

## Step 1, T-2670 step 1 (round 7 --alone --only 2): PASS, 8 of 8

- `Finish frame: 29.9 ms (frame 75166: scripts 1.2, physics 23.8, drawing 5.1, waiting 0.0; ours 24.5: update 23.1, drawing 1.4 with the finish card 0.7)`; before it 288 frames, 3.5 ms each, the longest 9.3 ms.
- Longest frame from the finish to 4 s after the send, no memory clean-up in it: 30 ms (want under 50).
- `Upload: ... begun in frame 75461, the longest step 7.6 ms (frame 75461, read), 0 memory clean-up(s) in its steps.`
- `Upload: ... sent packed, 2674 KB as 185 KB.` 144 hitches in the log and on the site.

## Step 3's second half, round 55 --alone (step 8, a real ESC): PASS

Real ESC while the start loads: the replay is off, he stands 0.0 m from where he was.

## Not measured

T-2257 steps 1 and 2 (the recorder's worst frame with the book open, a page turn, the first opening after a load), T-2801 step 7 (RESTART's cost on both builds), and a timed spot with real W and R. This session was past its context cap.

## Step 2, round 96 --alone: PASS, 17 of 17, and the 4 pictures looked at

No tree with no model after any load or replay; the fault came up in both loads and was mended (`2 destroyed model(s)`, `1 destroyed model(s)`). 1d, 1j, 1p, 1s: the same trees stand in the run, the replay and the world.

## The PC put back

Settings, plugins and updater equal to the files found (117, 4 and 1 files, none left over); v0.24.529's released files in; my Slot1 removed, the 48 save files as before; runner file: the live site only; window size read back as 2560x1664.
