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
| 9 | the option off: the world runs, as before |
