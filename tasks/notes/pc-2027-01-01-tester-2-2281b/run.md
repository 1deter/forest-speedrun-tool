# T-2281, second mend, in game: tester-2, 2027-01-01

Dev build of fe823c38b (the coming v0.24.550, calls itself v0.24.549), both files in test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site. One start. All printed: `output.txt`; pieces: `tools/` (they borrow the last play's helpers).

`e2e-t2280-cave` was gone and was captured anew, same cave: s1 = asleep, 110 degrees, moved to the floor by script; s0 = asleep, 2 degrees, captured 3.5 m over the floor and laid on it by the plugin at each load (its log says so; that is the 3.5 m in the output); a2 = awake, 191 degrees. Before each load: a noise, 3 s, then those that were awake turned to 60 or 250 degrees. Degrees below: off the captured turn.

| Step | Result | Seen |
|---|---|---|
| S1 (decides) | **PASS, 6 of 6** | both sleepers 0 degrees in the wait, 1 s, 3.5 s and 6 s after the move, asleep; turned to 60 three times, to 250 three times |
| S2 (decides) | **PASS, 4 of 4** | both 0 to 1 degree at each reading from 0.6 s (in one load 1.2 s, the first reading) to 9 s. Four more loads without a death, and a Full load, the same |
| S3 (decides) | **PASS, twice** | the noise 4 to 5 s after the load: both up at the next reading (1 to 2 s on), then turning and walking off (s0 0, 5, 40, 68, 139, 154 degrees); none back to its captured turn at once |
| S4 (decides) | **PASS** | one of the family of two killed (`HitReal 5000` twice): `amount_pale` 2, dead 1, after the Quick load 2, all three there and right; the log: `1 given back the number(s) the dead had taken off`. Again without killing: nothing given back, three. Twice more a number was given back without a kill of mine (RESTART 2, Quick load 3): before another load the spawner was read at 1, so now and then one dies by itself after the noise. All three came back each time |
| beside S4 | **FAULT, 2 of 2** | see A |
| S5 | read | `2 turned back to it (until 4.5 s after)` nearly always, 3.5 to 4.5: something still turns them as the line is written |
| S6 | PASS | `done in` 166 to 183 ms in the cave, 187 and 191 on the surface; 29 loads in place |
| S7 | NOT PLAYED | no surface cannibal would sleep by `switchToSleep` in three tries (they went `runToCave`). Instead two RESTARTs with three awake ones: in the wait 0 to 2 degrees, 0.1 to 0.2 m |
| S8 | read, once | 0 to 1 degree at 19.7, 24.2, 27.8 and 32.2 s |
| Clean start | PASS | no `[Error]` line in the whole log |

## A. The only one of its family killed: two of three are missing after a Quick load

The third one here is the only member of its own spawner (`mutantCaveSpawnerSkinny`, `amount_skinny_pale` 1), 2 m beside the family of two (`mutantCaveSpawner`, `amount_pale` 2). Kill it alone, wait 8 s, Quick load: **one** cannibal instead of three, and again one after the next Quick load. A Full load brings all three. Pieces 07, 08 and 12, 2 of 2; piece 14 (both kinds dead) ended the same way.

- Once it is dead its spawner is gone from the world (`type spawnMutants` lists one, before two). The log: `1 of 2 cave families found ... 1 of 1 placed ... 2 extra despawned`.
- The spawner of the two then reads skinny 1, pale 2, members 3: it was taken for the dead one's (both stand within `FindCaveSpawner`'s 2 m), was given that family's number, and the two it should have brought were sent off as extra.
- Old or new: NOT PLAYED on an older build. From the code, `FindCaveSpawner` and the respawn were there before; only the raised number is new. So probably old in the main, but that is a reading.

The lists right after a load with a death show one or two bodies more (`gone/extra` in the output); they don't move, and are gone from the next list: the old bodies, as they are put away.

## T-1603, step 9 (what was left)

Same flat place, allocation tracker on, one run each. The files unpacked with `tools/RunUnpack`.

| | lines that change (`e2e-t1603-change2`, 35.8 s) | no lines at all (`e2e-t1603-nolines`, 36.0 s) |
|---|---|---|
| Played | GATHER STICKS, THIRSTY and HUNGRY up; sticks taken and given by the bridge at 4, 8, 12, 16, 20 s | the game's grid of lines off in the wait, before the clock |
| On the screen | 19, 20, 17, 19, 20 of 34, and STICK COLLECTED | none |
| The file, packed / unpacked | 25,563 / 344,030 bytes | 28,301 / 402,047 bytes |
| Its `u*` records | 161, 4,027 bytes (1.2 %) | **0** |
| `Run memory` | 261 KB/s, 9.1 MB, `item cards` 0.1 MB | 194 KB/s, 6.8 MB, `item cards` not named (under the small ones) |

- **PASS:** the replay shows the numbers of the run: 20 at 10 s (with STICK COLLECTED), 17 at 14 s, 19 at 18 s, 20 at 23 s (`lines.jpg`: left the run with its last row the run without lines, right the replay). At 2 and 6 s the replay's own bar stood over the place: not read.
- **PASS:** no lines, no records; the replay shows none (the bar stood over the place there too, so the file is the proof).
- A first try (`e2e-t1603-change`) is no evidence: its bridge lines were refused and nothing changed.
- **The share of the frame's time: NOT READ.** The log has no time per part. The nearest: the whole overlay's tick was 0.08 to 0.09 ms on average in the 30 s reports, in the run with changing lines as in the one without (my own bridge lines in both). No comparison with the last build.

## The PC afterwards

Game closed by the script, Steam running, not restarted. Save folder kept in `C:\ForestCopies\keep-tester2-0101-2281b`; compared after the game closed: no file changed. Window size read afterwards: 2560x1664; the round's `PROBLEM` line about 1920x1080 is the known one. The game's options not touched. Sends off, key and tokens empty. `game-copy.py off` run. Copy 2 holds both Dev files of fe823c38b.
