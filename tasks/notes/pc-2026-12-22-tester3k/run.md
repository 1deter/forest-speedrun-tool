# PC tester-3, twelfth start, 2026-12-22 from 19:07 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build of **df88c7e2** (PR 142's head at the time). Continues `pc-2026-12-22-tester3j` (cbca2835f). Input through the bridge, 60 fps cap. Stopped at the session's context cap.

## PR 142 at df88c7e2
| Step | Result |
|---|---|
| 16, PLAYER by the wheel (`wheel.jpg`) | PASS. First person; one notch out: 2.0 m, then 2.30, 2.65, 3.04; back in stops at 2.0, the next notch is first person, one more does nothing. FREE CAM starts at the same camera, going back keeps the distance, the next WATCH opens in first person. Through `OrbitView.Wheel`, not a real wheel; flicker at the border not measured frame by frame |
| 17, the runner's look (`skin.jpg`: left an older run, right a new one) | **FAIL on the skin's colour**, the rest PASS. Mesh and materials the same at 9 run times (jacket, camo trousers, hat, hair, 3 lizard pieces on and broken off, mud, full suit), then blood, wounds 0.5 / 0.8 and cold skin at the right times |
| 18, screen (`effects.jpg`, `lake.jpg`) | PASS, watched right after a fresh load. 143 readings: 138 within 0.06 (blood, frost) and 6 degrees (lean), the other 5 on a sudden jump. Grey 16.63 to 18.64 s live, 16.67 to 18.67 replay; water 1.18 to 6.27 live, 1.22 to 6.31 replay. No black frame in the pictures. Frost was forced to 0.3 / 0.7 by the probe |
| 19, leaving and other views | PASS. Third person and FREE CAM clear. 0.05 s after ESC in a hit, blast, frost, grey and the lake: own values. Swimming works after. Fog read 0 / 0.02 all the time, so it shows nothing. Not shown: own blood or frost coming back; own grey was gone after ESC, health had risen from 10.7 to 13 |
| 20, hitch and size | PASS as far as measured: no frame over 24 ms in about 7 s of recording with a piece added, three outfits and mud. Not measured during hit, blast, frost, dive. `la` to `ls` 2.0 KB in a 25 s run, `sx` 3.2 KB in a 31 s run |
| 22, upgrades (`upgrades.jpg`: live, replay at 3.2 and 5.2 s with a bare axe; at 5.2 s with another axe, a bare run, an older run) | PASS. The run's pieces only, same places, the added feather from 4.17 s on; own axe unchanged after ESC; log "14 pieces on 1 weapon parts". Pieces put on by `SpawnMirrored`, not by crafting. In third person the body hides the axe in the picture; present by the numbers |
| 21, 23 | **not run** |

**The skin.** Head, arms and hands of the copy are at 0.406 where the run has 0.67 (cold skin 0.3 / 0.3 / 0.4 for 0.6 / 0.6 / 0.7). A run without `ls|` lines shows 0.6707. `BodyLookCopy.Skinned` writes `_Color` with `SetVector` into a block that already holds a colour set with `SetColor` (the game's `CoopPlayerVariation.UpdateSkinColor`): the slot stays a colour, so the value is converted from gamma to linear again. In game: a block with 0.671, `SetVector` 0.67, reads 0.406; a new empty block reads 0.67. Likely fix, not tried: `SetColor` with the gamma value. `FigureLook.Tint` uses the same call; not measured.

## The finish hitch and dropped recordings (read of the earlier logs)
| | collection at the finish | none |
|---|---|---|
| a88d7165 | 7: 2 with "Practice recordings: dropped", 5 without | 2: 1 with, 1 without |
| 9b5b2790 | 6, all with | 3, all with |

The collections do not follow that line.

## Not done, in this order
1. Step 21: `Pv Lit` lists the lights near the camera. Step 23: a run with a timed bomb (29) and the lighter lit; `Pv Parts true 29`, twice at the same time and paused.
2. WATCH in the first-move wait: `ww.py 10`; keep a run of `x1 meadow` as `x3\runs\ww.run` first (`u0.run` is one, 4 s).
3. The lit lighter after a Full load: `full.py` with the `Lt` probe (`pc-2026-12-22-tester3f/run.md`, 5).
4. The cape lamp and the pickup counts (`pc-2026-12-22-tester3i/run.md`).

## State and how to go on
Copy 3's game closed (tester-1's runs on), lock game-3 free, the copy's config and `my-segments.txt` put back, no token or speedrun.com key line in the config, `runner.txt` unchanged (15:27 UTC), shared window size 1920x1080 as found. The save slot was not saved to. This checkout (`focused-faraday-a5dcf0`) no longer aimed at the copy; df88c7e2 is still on it.
1. `game-copy.py use C:\ForestCopies\3 --slot 5`, lock game-3; no deploy needed.
2. `x3\keep\x7-segments.txt` (x6 plus `x7 lake`, a dive spot) over the copy's `segments\my-segments.txt`.
3. In `C:\ForestCopies\x3\tools`: replace `focused-faraday-a5dcf0` with your worktree's name, 534 with 535 in `*.py`, `x3\out\n.txt` too, then `up.py`.
4. `swap.py -` closes copy 3's own game (`bye.ps1` is refused here: scripts are disabled); `swap.py <commit>` also puts a kept build in.
5. New runs in `x3\runs`: s17, s18, s18b, u0, u1, u2. New `Pv` calls: `Col`, `Mpb2`, `Lakes`, `Wound`, `Bloody`, `Cold`, `Box`; `Stick <id> <n> <from 0..1>` now places along the weapon (42 feather, 37 glass, 60 tooth). `Cache` throws, not needed.
