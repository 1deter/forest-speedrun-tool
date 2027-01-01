# The second mends of T-2284 and T-2285 in game, on the coming v0.24.551: tester-2 (a fresh one), 2027-01-01

Dev build of fe845f6b4 (calls itself v0.24.550), both files in test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site, sends off. Game started 17:16. All printed: `output.txt`; pieces: `tools/` (`do.sh <piece>`, they borrow the last plays' helpers).

Stopped at 17:39.

**All deciding steps PASS: M1, M2, M3, N1, N2; M4, M5 and N3 pass too.** One reading of N2 is not what the sheet asks for, see there.

## T-2284, a lone cave cannibal

Captured anew: a pair, not skinny, and 2 m beside a skinny one alone in its family, all asleep. Killed with `HitReal`.

| Step | Result | Seen |
|---|---|---|
| M1 (decides) | **PASS** | Three on their places, the lone one skinny (health 35, the pair 70). Its spawner `mutantCaveSpawner (again)`: skinny 1, pale 0, one member, on. Only the pair's spawner has a `SpawnMutantGlobalDataBinding`, still 9. Log: `2 of 2 cave families found (1 made again ...)`, `3 of 3 placed`; no `of another kind`, no `extra despawned` |
| M2 (decides) | **PASS** | Two more loads: the same three bodies (same handles), `2 of 2 cave families found`, nothing made or spawned anew, no number given back |
| M3 (decides) | **PASS** | The made one's cannibal killed, 8 s: its spawner goes, no exception or error of the game's in the log. Load: as M1. Then all three dead (two bodies lay at -30): three live ones, two not skinny and one skinny, `2 made again`, `2 dead body(ies) despawned`, no body below 0. One more load: nothing changes |
| M4 | PASS | All dead, RESTART with a wait: 0.5 s and 2 s into the wait three, all live, right kinds, no fourth; the same 3 s after the move |
| M5 | PASS | All woken by a noise, the skinny one hit, loaded about 3.5 s later: three on their places 5 s and 11 s after, right kinds |

In M5 the list still gave the hit one at 35 health 8 m off just before the load (the hit itself had read -4964); the log says its family's last member had died. Why it reads 35: not looked up.
Seen beside it: a made spawner that is copied again is called `... (again) (again)`; only a name.

## T-2285, a molotov's burning pieces

New recordings, the bottle lit with the lighter held. The bottle breaks at about 10.5 s of the run.

| Step | Result | Seen |
|---|---|---|
| N1 (decides) | **PASS** | Played: each flame's own time goes up by 3 in a second (1.61 at 11.06 s, 9.78 at 13.79 s). Particles 42, 59, 32, 32, 32, 17, 1, 0 at 11.1 to 15.8 s; the run 44, 59, 32, 32, 32, 21, 6, 0 at 11.1 to 15.5 s |
| N2 (decides) | **PASS by what is seen**, the number differs | Paused, 12.0 to 16.5, 15.0 to 18.5, 13.4 to 18.9 s: no small flame in the picture, back to 12.0, 12.5 and 13.4 s: full (32) (`n4.jpg`, `n5.jpg`). `particleCount` of the small ones does not read 0 but what it was before the jump (32, 6), because their renderers are off by then and a hidden system is not simulated (`if (l.Seen)` in PropReplica). Inside the time they are shown (12.0 to 15.0 s) it is right: 6. The big flame: 0 at 18.5 and 18.9 s, 20 again at 13.4 s |
| N3 | **PASS** | A bomb by hand, blast at about 7.5 s. Paused, 7.92 to 15.9 and 8.5 to 16.5 s: nothing of it left; back into it: the same systems and counts as jumped to from before (Flare 1, both Cores 1, SubSmoke01 12, Dust02 60). Half speed: blast and small flames slow by half, held: they stand. At 9.5 s the replay has 12 of SubSmoke01, the run read 5 (readings not at the same instant) |

No warning or error in any replay's log.

## The clean start and a Quick load

PASS. No plugin error at the start (the one of Steam's, `SteamAPI_Init() failed`, is known for copies). Quick loads 153 to 167 ms by the log: 155 without a kill, 156 to 161 with one.

## The left-over steps

| Step | Result | Seen |
|---|---|---|
| T-2284, 5 | PASS | After a kill and a load by `tp` 208 m off in the cave for 20 s (nobody left at the old place), and back: three, two not skinny and one skinny, each spawner with its own number, no family twice. Two hang at the ceiling, newly spawned |
| T-2284, 6 | PASS | A state saved after the kill and load: Quick load and Full load, three each, right kinds. Full load of the first state: three, no `(again)` left |
| T-2284, 7 | PASS | Out of the cave by `tp`, 15 s: 13 bodies on the surface in several groups, no error of the game's |
| T-2284, 4 | the waking by a noise in the wait: NOT PLAYED | |
| T-2285, 4 | PASS, nothing small to compare | The multi-thrower's molotov (bomb and rock shot too): the run recorded 7 things, among them four pieces of this bottle, all copied. Its small flames are off in the replay (none of them in the list 0.5 and 2 s after it lands) and none was found in the run 2 s and more after the landing. Nearer to the landing the run was not read. The big fire burns in the replay; the bomb and the rock are copied, no warning |
| T-2285, 5 | bomb PASS (N3), **the rest NOT PLAYED** | an arrow, a dropped log, a flare, a run from before this version |
| T-2285, 6 | NOT PLAYED | frame time at the break |
| Sitting 11 | NOT PLAYED | as `pc-2027-01-01-tester-2-s11/run.md` left it |

Quick loads after several Full loads in the same game: 209 to 212 ms, with and without a kill alike.

For the next piece: the replay pieces switch `NoEnemies` on (`x.calm`), so a cave looks empty after them until it is set false and the state loaded in full (pieces c8, c9).

## The PC afterwards

Game closed by the script, Steam running, not restarted. Saves against `C:\ForestCopies\keep-tester2-0101-551c` (kept): 0 of 48 files had changed. Window size 2560x1664, as it was; the game's options not touched. Sends off, key and token empty. Copy 2 holds both Dev files of fe845f6b4; no recording or state of mine is left. `game-copy.py off` run. The hands' exit code 1 is the known 1920x1080 line and an object that was already gone when it was to be removed.
