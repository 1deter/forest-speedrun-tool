# Sitting 16: tester-2 (a fresh one), 2027-01-02

Dev build of v0.24.554 (main e71600251, two notes branches merged, no code), test copy 2, slot 5 (the list looked at before each start: ANONYMOUS), `alone`, sends to the round's own local site only.
Three starts: both files, the run file alone twice. Pieces in `tools/` (`HEAD=headr` for r*, v*, w*), everything printed in `output.txt`.

| Task | Result | Seen |
|---|---|---|
| T-1712, the game save | **PASS, closed** | Slot 5 saved on the surface five times by the game's own slot screen. The two long frames are the same with the switch off and on: 697 and 368, 698 and 367 ms off; 696 and 372, 697 and 368 on. Skipped clean-ups stay at 0 over the saves, no error, memory the same. The switch is off again |
| T-1603 step 9 | **PASS, closed** | Two lines up (`lines.jpg`), in one run, five windows of 4 s each, medians: 4.085 ms a frame; the card reader switched off 4.107; no lines at all 4.078. So the reader's share can't be told from the noise (0.03 ms). The two files' sizes were measured on 2027-01-01 (`pc-2027-01-01-tester-2-2281b/run.md`). Not against an older build |
| T-1424 | PASS for all but the ear; open | `watching the game's sounds`, no method left to reflection. A fight (round 35 step 1): 798 sounds of 58 kinds, 20 that run on; older notes have 96 of 25 at most. WATCH from 8 s to its end: 798 played, none failed; at all readings while it played as many running sounds on as the file says, none at the end. Left: whether it sounds the same |
| T-0593, the link's arrow | **PASS, closed** | `link-arrow.jpg`, "ALL 14 RUNS ON THE WEBSITE", 1920x1080, 2560x1440, 2560x1664, pixels enlarged: crisp, no seam, the same shape and weight |
| T-1358 | the ticks PASS; open | In an official run from a new game: a passenger walked up to (the manifest given by the bridge), seat 2A counted with its notice; Timmy's drawing 10 taken by the game's own `MainEffect` on the pickup (by E it was not reached, a rock in front), notice, both lit on the list (`list-ticks.jpg`). Code and checkpoints: nine checkpoints sent. **Left:** a split table with deltas, the local category has one split |
| T-0953 | the rows PASS; open, two questions | below |

## T-0953

One run, 546 s: on foot into Cave 5, the first death (woken in Cave 2), a second one. Its summary has 81 hitches.

| | the log's `Spikes`, ms | the summary's rows, ms |
|---|---|---|
| Cave 5 | 365, 99 | 365.3, 98.7 |
| first death | 42, 222, 222, 21 | 42.1, 221.5, 221.5, 21.3 |

Loads: `cave` 7.1 ms and `cave` 561.4 ms.

1. **No reload in a run.** The second death ended the attempt; the next one is a new run whose summary begins after its loading and holds no load at all. So the `restart` row of the contract can't come up in a run from a new game either. Is the step to go, or should the load be counted?
2. **Memory.** Overlay tick over two reports of 30 s each, standing: with the summary 0.10 and 0.11 ms, without 0.11 and 0.11: the same. But what the overlay asks for was 90.5 and 101.3 KB/s with it, 59.5 and 76.1 without, about 28 KB/s more at 255 frames a second. The contract says nothing per frame. One run each, so to be measured again with the allocation tracker. No frame over 10 ms in either.

## Not played

Sitting 17 whole (T-1223, T-2295, T-2153, T-1228): context full.

## For who plays next

- `tools/hands2.py` is `play-hands.py --run-file` with round 2's categories. Round 1's all end at a cave, and the run file alone doesn't take a category added later (`tools/r1.py`, 45 s for nothing).
- The run file alone knows no `tp` and no `teleport`: `set player Transform.position x,y,z`. It doesn't turn by a set value; the real mouse does (`face` in `tools/v7.py`).
- After the first death he hangs and takes no hit: the lighter, then the axe, whose cut did not come by `press Fire1`. `call player PlayerStats.Fell` is the game's own second death there.
- The save's own clean-up writes no line in the log, switch on or off: the page asked for one.

## The PC afterwards

All three starts ended by the scripts with exit code 1: the known 1920x1080 line. Copy 2 holds both Dev files (b30ee8156cf1, 499901da95c4). Saves put back from `C:\ForestCopies\keep-tester2-0102-s22`: none of 48 had changed.
Window 2560x1664, read again after the last game had closed. No game option touched. Website token empty. Steam running, not restarted. Locks free, `game-copy.py off` run.
