# T-2281 in game: tester-2, 2027-01-01

Dev build of b38c3c9bd (the coming v0.24.550, calls itself v0.24.549), both files in test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site. One start of the game. All printed: `output.txt`; pieces: `tools/` (`tools/do.sh <piece>`).

The cave at (-553, -2.6, 844), captured anew with this build (`e2e-t2280-cave`): s0 = the skinny one, asleep, 8 degrees, its family not of the ceiling; a1 = awake, 252 degrees; s2 = asleep, 110 degrees, of the ceiling family, moved to the floor by script before the capture. a1 and s2 are the two members of the ceiling family. Before each load each was sent a noise and 3 s later turned to 60 degrees (250 in the last four RESTARTs). Degrees below: off the captured turn.

| Step | Result | Seen |
|---|---|---|
| 1 (decides) | **FAIL for the sleepers' turn** | Ten RESTARTs, in the wait; in 8 of them one sleeper faces elsewhere. a1: 0.2 m, 0 to 2 degrees, 10 of 10. s2: 0.0 m, 0 to 1 degree in 8 of the 9 read, 70 in one (in the second RESTART it was over 90 m off before the load and my list missed it). s0: 0.2 m, but 83, 77, 0, 140, 30, 116 and, turned to 250, 0, 69, 0, 119 degrees off. See A |
| 2 (decides) | PASS | a1 runs off within 1 s of the first move, up to 34 m; no reading shows it put back on its place. The sleepers sleep on. Jumps printed (3 to 10 m in 0.24 to 0.45 s) are its running |
| 3 (decides), Full load | PASS, once | s2 110 degrees off until 0.91 s, 0 from 1.07 s; s0 143 off until 0.75 s, 0 from 0.91 s; a1 0 from the first reading (0.28 s). Places within 0.2 m |
| 3 (decides), Quick load | **FAIL in 2 of 4** | q0 and quick1: all three right. quick0: s0 88 at 0.57 s, 122 at the end. quick2: s2 36 at 0.37 s, 69 at the end. Places right, a1 right until 1 s, then it walks |
| 4 | PASS, twice | `e2e-t2281-awake`, three awake ones: in the wait 0.1 m, 0 to 1 degree. Afterwards they stand, turn, run and fight (`seen.jpg`, top right) |
| 4, sleepers alone | PASS with ONE sleeper | `e2e-t2281-sleep`: five RESTARTs after a noise and a turn and one without: 261.8 as captured in each, 0.2 m; sleeps standing, as on the picture of the capture (`pose.jpg`: captured, Quick load, wait, 3 s after the move). Three were meant; two would not stay asleep while they were brought there |
| 5 | PASS for the place | `e2e-t2281-hang`, two of the ceiling family 22 m over the floor: after a noise that brought them down, back up within 0.0 m after a Quick load and a RESTART. Their turn about the upright axis is not the captured one (63 to 157 off), which the change leaves out on purpose; how they look up there was not looked at |
| 6 | written down | `2 of 2 laid down as captured` in every cave load with both sleepers, not the expected `1 of 2`; also where s0 or s2 ended up turned wrong |

## A. The sleeper that turns on after it was laid down

It is right, or nearly, for a moment, then turns on and comes to rest elsewhere, already `sleeping`. One RESTART, degrees off: 0.14 s 156, 0.31 s 45, 0.48 s 86, 0.64 s 110, 0.81 s 125, 0.98 s 134, 1.15 s 139, in the wait 140. Another: 110, 36, 71, 93, 105, 113, 116. The steps get smaller each time, as if something eases it towards an aim. Guess, not looked up: a turning begun while it was awake goes on after the one time it is laid down (the log: `1 time(s) at most`).

- Not only of the ceiling family, and not only that one: s0 is of the other family, and s2 did it once in a Quick load and once in a RESTART.
- On 7a777417e the skinny sleeper was right 6 of 6 (`../pc-2027-01-01-tester-2-2280/run.md`, B), turned to 250, captured at 5. Turned to 250 here too it was wrong in 2 of 4 (`tools/10.py`), so the way of turning is not the difference. Whether the build is, or only what it was doing at that moment, can't be told: the old build was not played again.
- On the surface not seen: one sleeper, 5 of 5.

## B. One more thing: a dead one doesn't come back

After the first of those Quick loads the ceiling family's spawner held 1 instead of 2 (`amount_pale` 1), and three Quick loads in a row, and a fourth, brought 2 of 3: `1 spawned anew ... 2 of 3 placed ... 1 not spawned, members spawned in 3.00 s`. A Full load brought all three. Most likely s2 had died (it had been up to 131 m up) and the game lowers the spawner's number with each death; neither was looked at. Not known whether it is old.

Also in the log between the RESTARTs: `mutant_male/2/p 131.5 m up at most, 1375 time(s), 1.2 to 20.0 s after`: the game lifts the sleeper of the ceiling family and the plugin sets it back, for 20 s. In the 10 s read after a move it was at 0.0 m in every reading.

## The clean start, loads, log

- One start, slot 5 loaded, no `[Error]` line of the plugin in the whole game. Once the game's own `NullReferenceException` in `getAnimatorParams.spawnDummy` (a dead body's dummy).
- Quick loads and RESTARTs, the log's `done in`: in the cave 173 to 183 ms, on the surface 200 to 214 ms, one of all 289 ms. The build before: 174 to 222.

## T-1603, step 9 (sitting 9's rest), partly

Two runs of 60 s on the same flat place, the allocation tracker on before both, the run file unpacked with `tools/RunUnpack`:

| | with the lines (GATHER STICKS, THIRSTY, HUNGRY) | the game's grid of lines switched off after 0.3 s |
|---|---|---|
| The file, packed / unpacked | 13,618 / 336,732 bytes | 15,094 / 347,211 bytes |
| Its `u*` records (the lines and icons) | 27, 790 bytes | 27, 790 bytes |
| `Run memory`, all | 96 KB/s, 5.6 MB | 108 KB/s, 6.3 MB |
| of it `item cards` | not named, in `17 small` | not named, in `17 small` |

- Lines that only stand there are written once: 790 bytes, 0.2 % of the file. The two files differ by more than that through other things.
- NOT a run without lines: they were up in its first 0.3 s, so the same records are in both. Lines that change (a number going up, things picked up) were not played.
- The share is in memory asked for, the only figure the log gives by part. The share of the frame's time, and the comparison with the last build: not played.
- T-2310 step 3, an attempt's timeline on the local site: NOT PLAYED. It needs a start with `--run-file` and an official run with something crafted in it.

## The PC afterwards

Game closed by the script, Steam running, not restarted. Save folder: 0 of 48 files changed (`C:\ForestCopies\keep-tester2-0101-2281`, kept). Window size read afterwards: 2560x1664; the round's `PROBLEM` line about 1920x1080 is the known one. The game's options not touched. Sends off, key and tokens empty. `game-copy.py off` run. Copy 2 holds both Dev files of b38c3c9bd.
