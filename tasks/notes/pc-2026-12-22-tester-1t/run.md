# PC tester "tester-1", part 36, 2026-12-22

Goes on from `pc-2026-12-22-tester-1s/run.md` (branch claude/project-thread-ebctdx, 8016b5055). Main install, Slot 1, 1920x1080 window. Stopped at the 250k context cap.

## PR 139 at 9c8ca2da, Dev build, god mode on

| Check | Result |
|---|---|
| Multi-thrower's bomb and dynamite | **FAIL.** Recorded (2 thrown, 708 keys, 2 blasts), WATCH shows neither: "'MultiThrowerProjectile' is not shown, the game has no 'MultiThrowerProjectile' here ... made 0 and 0 copies" |
| Dynamite by hand | PASS. Thrown 4.62 s, blew 7.61 s; the replay shows the flight, blast and smoke at the same place and times as the live grabs (`shots/dycmp.jpg`, left live). Compared by eye |
| Cave panels | PASS. Control, the real bomb: 36 panels to 0. The same run with its recorded breaks (`w` lines) taken out: 36 before, during and after the replayed blast. The run as recorded: 36, 0 from the blast on, 36 after ESC. Player on the same spot |
| Speed | 0.1x: rate 0.101. 2x: 2.03. 1x: 1.002. Read from the replay's clock; the blast's look at 0.1x and 2x was not compared |
| Sounds, 31 s with 10 to 18 cannibals near | PASS on numbers: 881 recorded, 53 kinds. At 30.96 s of 31.07 the replay had played 871; the probe saw 906 starts (it also counts the world's own), 0 unreadable. An axe on a tree, cannibals' steps, voices and hits and the bag's opening are in it. Not compared kind by kind, not heard by a person |
| After ESC | 0 loops left, no bomb, blast or sound object at the scene's root (3 replays) |
| Size | The sound lines are 36 KB of that run's 639 KB |

- **The multi-thrower fault, as I read the code:** `src/Game/PropWatch.cs:170-172` names a bomb after the nearest object with a Rigidbody. For the thrower that is the shell `MultiThrowerProjectile(Clone)`; the bomb is below it as `MTP_BombTimed(Clone)/Bomb_Timed` or `MTP_Dynamite(Clone)/Dynamite`, and `PropReplica` knows the `MTP_*` prefabs. A copy may also need its lit child switched on (`enableGoReceiver` does it in the game); not tested. The shot: a real `MultiThrowerBuilt`, ammo slot filled over the bridge, the game's own `throwRocks`.
- **Sounds with no end line:** in the 31 s run `player_onfire` (two events, from 4.2 s), `burn_flesh` and `mutant_death_fire` (21.6 s) have none, and 4 loops were still on near the end of the replay. Whether they really ran that long live is open. The deer sound had none here either, but it started in the last frame, so its case from part 35 stays open.
- The one error line, `SuspendTriggers ... IndexOutOfRangeException`, came from my own test setting a speed that does not exist. No finding.
- NOT covered: the book's sounds and that run's bomb. The first Tab did not open the bag (a cannibal was hitting), the second did, and it stayed open to the end.

NOT done on this commit: WATCH with an empty bag, WATCH of an old run, frame cost of recording bombs (1 and 5 lit) and sounds.

## PR 142 at 9b7766f5, PR 139 at 03e19408, timed checks
Not started. Nothing here says anything about them.

## Handover, in this order
1. PR 139: the three checks not done, the book's sounds (away from cannibals), and the multi-thrower again once it is fixed (`mt2.py`).
2. PR 142 at 9b7766f5, steps 1 to 15 in its body. `tester1-109` is that commit, built Dev. Step 8 needs a new run.
3. PR 139 at 03e19408 (T-1192 with its two ILScan look-ups first, T-1193, T-1194), steps in `tasks/notes` on claude/project-thread-vl2mf7; a glance at the first person arms and the ghost.
4. The timed checks and leftovers: part 35's handover, items 3 and 4.

- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\079715029379\scratchpad\t` (all earlier ones; this part's are in `tools/` here too). Change the session number in `back.py` and `e2e.sh`. `nc.py` / `m.py` use `tester1-110`, now at 9c8ca2da: change `W` for another build.
- Dynamite is lit by holding Q for about 2 s, then wait 1.4 s before the click.
- `select` does not move the timer: `restart <spot>` first, or WATCH plays the spot before. `asspot.py` gives a run its own spot, so only that run can be played.
- Kept spots: `keep/zz-pan.txt` with `zzpan.fosave`. Runs: `runs/dyn.run`, `pan.run`, `pannw.run`, `snd.run`.

## End
Game closed. The install has v0.24.490's own two files (hashes match SHA256SUMS.txt); config and saves equal to the copies from my start (checked). Effects volume was 0 at the end and I did not change it. Sends were off, no upload or submission. `game` free, `alone` never taken.
- `%APPDATA%\ForestOverlay\runner.txt` (14:02:16, about when my game started) is still there: it names only the dead test address, and the other two testers' games were running and share it. Delete it once no tester's game runs.
