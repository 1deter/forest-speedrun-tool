# Rounds of the test plan, tester-2, 2026-12-28 and 30, seventeenth session

Dev build of 412d7091d (calls itself v0.24.526), game copy 2, slot 5 of saves folder 0. The session stood still from 28 to 30 December (usage limit). The rest of "The next session" of next-tester-sessions.md. The saves folder was read by the script before each load, not looked at by eye in the slot list.

- **52, `--only 1 1p 5`: 5 of 5 right** (28 December). 206 patched methods with the run file alone, 315 with both.
- **47, `--only i` and `--alone --only 3p`: right**, pictures looked at.
- **48, `--only t`: `tc` FAIL, the script's.** The input overlay was off, and off it never asks the game for the key names, so they could not come back; the picture showed no keys either. The step turns it on first now. Played again: right, the names stand under the keys.
- **7, `--alone --only 4` (the allocation tracker counting): 4 right, `4b` FAIL, 53 ms** (limit 50). The overlay's own steps at that finish add up to 13.7 ms by the log (save 5.3, results 3.2); what the rest of the frame is, is not known, and how much of it is the tracker's counting is not known either. With 28 December that is a second play over the limit by a few ms (60 then, tracker off). T-1234 stays open. T-1237 and T-1238 were confirmed already on 28 December; their lines were seen again, now read by the script: save 417 KB, the run 470 KB/s.
- Round 22 has two new steps for T-1443: `10k` (`bind f8 save`, F8 pressed for real) and `14` (the run file alone).
- Confirmed: T-0471 T-1416 T-1404 T-1401.
- **22, `--alone` (14, 10k, 9)**, after the registry copy `forest-registry-before.reg` in the user's folder (never imported). The game's settings were put back, no "NOT BACK YET".
  - `14` right: the run file offers 15 names, none of the game's, and has no `Game console:` line.
  - `9`: 197 lines of 155 commands: all answered, none threw, none refused by the typed line; 16 NOT DONE, each with a reason (round22-20261230-033653/commands.txt). `scioneyeadaption` and `allowasync` answer NOT DONE with "<on|off>" to both `on` and `off`; not looked into.
  - The four pairs of pictures: `lightingtimeofdayoverride night` clearly does what it says. For `terrainrender off`, `forcerain heavy` and `allowpostprocessing off` I can see no clear effect after 2 s; the place (he lay beside a log on bare ground by then) shows little of it. So "a DONE does what its name says" is not shown for these.
  - `10ka` FAIL and `10kc` not read, the script's: F8 sends a run from the Finish screen, and `bind f8 save` is refused with that reason. The step takes the first free key now. T-1443.md's words "`bind f8 save`" are out of date for the same reason.
  - `9j` FAIL: `heal` at the title said No command "heal". The line was opened in the same moment as the game's commands were read (the log: "Command line: opened.", then "156 commands offered"). Now a step of its own, `13t`, once they are read.
- **22, `--alone --only 10k 13t`, then `--only 8 10 11 13 15`: all right** on this build, pictures looked at. `save` on F1, pressed: COMMAND NOT RUN, save runs from the command line only.
- T-1443 stays open for one thing: whether a command that answers DONE does what its name says. `killlocalplayer` and `killmefast` were not played.

## Left
1. T-1234: 53 ms and 60 ms in two of the last plays; someone has to say whether that is a fault or the limit is too tight.
2. T-1443: the DONE commands looked at one by one, on open ground (`terrainrender off`, `forcerain heavy` with more than 2 s, `allowpostprocessing off`).
3. T-1424: an ear.
4. Sessions 3 and 4 of next-tester-sessions.md.

Nothing was sent to speedrun.com or the live site. The saved window size read 1920x1080 in the rounds that say it, as before.
