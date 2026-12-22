# PC tester-3, third start, 2026-12-22 from 13:34 UTC

Game copy `C:\ForestCopies\3` (slot 5), bridge and probe only, website address dead. Continues `pc-2026-12-22-tester3a`.

## T-1179 at 15e582459, 60 fps cap unless said (option = `HoldFreezesWorld`)
| Step | Result |
|---|---|
| 1, 20 s wait | PASS for standing still: `x1 meadow` 1423 frames and `x1 family` (8 woken cannibals, 2 deer, a rabbit) 1414 frames at scale 0; no animator moved but in the first frame after the stop (a body's last step, 0.02 to 0.1 m; 2.4 m once). Deer 10 m away stood at the same 10 m after 20 s and ran when the run began |
| 1, attacks | **FAULT.** The world stops 1.5 s after the restore, and in those 1.5 s captured attackers hit: 100 to 40, 47, 45, 58 health in 4 of 5 restarts (god mode off, attackers 3 to 5 m away at the capture); none lost after the stop. With the option off the runner was dead after 5 s of the same wait. `att.jpg` |
| 1, sounds | No enemy running, attack or step sound left playing in the wait. Loops that go on for the 20 s: the sleepers' breathing, the combat music, wind, surf, a bird's wings. Heard by FMOD's list, not by ear |
| 2, lighter and axe | PASS: lit lighter and plane axe the same with the option on and off, both ways put back (`held.jpg`) |
| 2, screen | **FAULT, small.** After a RESTART pressed just after being hit, the hit's red blur stays over the whole wait (it fades with time, which stands); with the option off it is gone after 2.5 s. `hit.jpg`, seen in 1 of 2 with the option on and in 1 of the menu runs. Once the axe of the spot before was drawn through the wait too (`menu.jpg` me2; not seen again in 3 tries) |
| 3, first move | PASS. 60 and 240 fps, 2 of each, option on / off: clock 0.0000 in the frame the hold ends, counts from the next; player's first step in the next physics step both ways; after 1 s 6.06 / 6.16 m at 60, 6.06 to 6.16 / 6.06 to 6.16 m at 240 (one physics step apart); enemies' animations go on in the first frame after. A real keyboard not tried |
| 4 | PASS: pause menu and back, scale 0 still, all stand; RESTART in the wait, two RESTARTs 0.5 s apart, quick load in the wait: 5 of 5 cannibals each time, waits again, scale 1 after the move. `menu.jpg` |
| 5, rope | PASS: captured on the rope, restarted, on the rope at the same height through the wait, climbs after it to the same height with the option on and off (`rope.jpg`) |
| 5, Full load with lighter and axe | **FAULT.** After a Full load the captured lighter and axe are not in the hands for the whole wait (2 of 2, the inventory says equipped); they are there 3 s into the run. With the option off they are in the hands in the wait (1 of 1). `full2.jpg`, top on, bottom off. After a quick load they are right |
| 5, zipline, elevator, keypad door, cutscene | NOT STARTED |
| 6 | PASS: keycard and stick taken before the capture still gone after 30 s of waiting and 3 s into the run (cave quick load, `cave.jpg`); the same places after a cave Full load |
| 7 | Leaving to the title (scene load by the bridge from the open pause menu): scale 1, hold ended (Left). Death: a forced `KillPlayer` at scale 0 leaves a black screen with the wait line on, scale 0, until a move or RESTART; both bring scale 1 / a right restart. It bypasses the plugin's death hook and nothing can hit at scale 0, so probably not reachable; a death in the 1.5 s before the stop was not seen (lowest health 40) |
| 8, run file alone, run mode | NOT STARTED |
| 10 | Cave quick load: 7 babies, 15 shown, the same after 30 s. Cave Full load with babies: 7 babies, 11 shown, the same in the wait and 3 s after. Two quick RESTARTs: right. Plane wreck: 1 hull in the wait after a surface load and after a cave. Sleepers: stand with the option on and off (T-1254) |
| 9 | the option off: the world runs, as before |

Also: after a surface Full load the game's far spawns (8 cannibals, 480 to 690 m off) come 1 to 3 s into the run instead of in the wait (8 then 15 or 16; with the option off 15 already in the wait). Whether that costs a frame in the run was not measured.
The first frame after a screenshot carried a 46 ms step once; without a screenshot 16 to 21 ms both ways.
No ERROR line in the session's log.

## Stopped at the session's context cap. Not started
In the coordinator's order, all on **96cfaa75** (PR 141, holds PR 119's 15e58245; stay on it, name it):
1. The rest of T-1179 above (5: zipline, elevator, keypad door, cutscene; 8; a real keyboard's first press).
2. T-1178 (`x2\runs\boss.run`; whether it holds the 9 freezes was not checked).
3. The full e2e (`scripts/e2e.py`, slot 5, website dead: the run mode journey may need the live site; not checked).
4. PR 141, `tasks/notes/T-1210.md` there: *Part 0* and *Steps in game: clock, weather and wind*.
5. T-1254's live reads (note on `claude/project-thread-8ylfrp` d3d50587).

## State and how to go on
Game closed, lock game-3 free, the copy's config and spots put back, window size values 1920x1080. The copy holds the Dev build of 15e58245 (built from 53d75f3d, docs only above it). Saves not written; backup `C:\ForestCopies\saves-backup-x1-start`. The checkout `suspicious-chaplygin-5d51b9` is aimed at the copy: `python scripts/game-copy.py off` there before another checkout can `use` it.
Tools `C:\ForestCopies\x2\tools`, probe `x2\rprobe\R.cs` (last number 504), output `x2\out`. `start3.py` imports `scripts/` of `suspicious-chaplygin-5d51b9` (replace the name in `tools\*.py` when working elsewhere).
1. `git checkout --detach 96cfaa75`, `game-copy.py use C:\ForestCopies\3 --slot 5`, take the lock, `deploy.ps1`.
2. Copy `x2\keep\x2-segments.txt` over the copy's `segments\my-segments.txt`, `x2\keep\s-*.fosave` into `savestates\segments`.
3. `start3.py`, `small.py`, `regback.py`, `slot.py 5`, `ldr.py 505` (then replace RD504 in the scripts), `call static:RD502CapF On 60` is RD505CapF there, `setting features.Timing on`.
Spots filled now: `x1 family` (8 woken, attackers near), `x1 sleep` (lit lighter and axe; it has no sleepers), `x1 cave` (keycard taken), `x1 rope` (on the rope). `x1 meadow` has the 4 sleepers.
Probe parts new here: `Z On <file>` / `Now` / `Off` (the wait tallied, health, first frames; does not live through a Full load), `As List <tag>` (every sound playing). Scripts: `w20.py`, `w3.py` (first moves), `att.py`, `hp.py`, `held.py`, `menu.py`, `hit.py`, `rope2.py`, `cave6.py`, `full.py`, `sheet3.py`.
