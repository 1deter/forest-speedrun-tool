# T-1226's last look, T-1214's six looks, the oar fault: tester-2 (a fresh one), 2027-01-02

Dev build of 7cbe77bab (6de3ffa4d, the coming v0.24.556, with the notes of 33d7d12ac; the title still says v0.24.555), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`. One start, 06:42 to about 07:20.
Pieces in `tools/` (`do.sh <piece>`, the first time with sitting 20's `head.py`), what they printed in `output.txt`.

## T-2887 and T-1226 step 7: PASS, both closed

- **The cause is right.** The run's file (`tools/unpack.sh`) holds two `deer_silka` starts at 2.324 s, one at (485, 36.6, 398.8), the very place of sitting 21's call. The jump was to 9.1 s.
- From 9.1 to 24 s of the replay, own enemies on: no sound started (`a3`).
- From 0.5 to 4.7 s: each of the two calls once. After a jump to 5.0: none. Jumped back to 1.0: each once more. Over the end: the deer and the boar of 28.675 once each (`a4`).
- Clean start: no error of the plugin; the only error line is the copy's known SteamAPI one.

## T-1214, the six looks: 1, 2, 3, 5 PASS, 4 FAIL, 6 not played; stays open

| Look | Result | Seen |
|---|---|---|
| 1 sled pushed | PASS | 22.5 m. `sled-push.jpg`: run, replay first person, replay third person at four moments, the sled before him in each. After ESC the own sled at the same place to the centimetre, then pushed 12.5 m more (`b4`, `b5`) |
| 2 glider in the air | PASS | `39-3f-third-flies-1` of sitting 21 still there: `glider-third.jpg`, he hangs in the frame |
| 3 raft from before the run | PASS | rowed 41 m in the run, WATCH while he stood on it: one raft in every picture (`raft-before-run.jpg`); after ESC raft and watcher where they were, rowed 32 m more (`c4`, `c5`) |
| 4 Quick load while rowing | **FAIL** | below |
| 5 raft and sled by one load | PASS by place | raft 46 m and sled 20 m away, both back where they stood, 193 ms (189 to 194 ms at a spot without them). The log does not say "2 put back": that line comes only when the keeper had to move something, and here the load itself had put them back (`c1`, `c2`) |
| 6 large raft, two oars | not played | how to build a `RaftEx` with two oars was not worked out |

**Why the sled "did not move by a call" before:** round 39's plot (618, -711) heading north is blocked. At (654, -711) heading **east** (90 in `Stand`) it goes 15 m in 2.5 s with `axis Vertical`. The real W did not reach the game.
Letting go: `press Take` did nothing; `call static:TheForest.Utils.LocalPlayer SpecialActions.SendMessage exitPushSled` does it. So "let-go" and "behind" in the picture are still held.

### The fault: a load while he holds the oar, or sits

| He | Load | What happens |
|---|---|---|
| rows | RESTART of a spot whose state has no such raft | `restart-rowing.jpg`: "START STATE NOT RESTORED teleported only, its player could not be matched"; he stays at the oar, not teleported either |
| rows | Quick load of a state that holds the raft | the raft goes back, he stays at the oar, about 400 m from the spot |
| let go of the oar first | both | right |
| sits in a chair the state holds | Quick load | he stays in the chair and cannot walk |
| sits in a chair the state has not | RESTART | right (the load deletes the chair) |

Each once. Practice file only. `RaftPush.offRaft` by the bridge, then RESTART in the next line: right, 194 ms (`f1`).
While he holds the oar `RaftPush.Update` puts him at the oar every frame; `PlayerSitAction.lockPlayerToBench` does the same in a chair. `UpFromBench` moves him to where he stood before sitting, so it belongs before the load places him.
Not settled: whether the weapon comes back to the hand after `offRaft` (he had walked into the water when it was read).

## T-2331: the blur is at work by its values; nothing judged by eye

With MOTION BLUR High in memory (`static:TheForestQualitySettings UserSettings.MotionBlur`) and 10 frames a second: `SkipMotionBlur` False, `motionBlur.enabled` True, `shutterAngle` 270, `m_MotionBlur.active` True. With None: enabled and active False (`d1`).
The turn's pictures were taken but not looked at, and no live animal was near to put before the camera (`d2`). Left: steps 3 and 4 of T-2331.md. Both values put back and read: None, -1.

## Not played

T-1598 with the run file alone, sitting 23: the oar readings came first, then the context was used up.

## The PC afterwards

The script ended with code 1: the known 1920x1080 line. Log: three lines "GameObjects can not be made active when they are being destroyed", a Unity message, not looked into; one `disableSled` line is a call of mine.
Saves `back` from `C:\ForestCopies\keep-tester2-0102-s24`: 0 of 48 files had changed. Window 2560x1664, read after the game closed. Both Dev files left in copy 2 (44314d71fcb2 run file, 42b85e76bd4d practice file).
Steam running, not restarted. `game-copy.py off` run.
