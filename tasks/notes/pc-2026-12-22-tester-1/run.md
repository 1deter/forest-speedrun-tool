# PC tester "tester-1", part 17, 2026-12-22

Tools and method: tasks/notes/pc-2026-12-22f (claude/project-thread-2jnc9e) plus `tools/` here.

## Low spear on 88a778ee (+ main c5e0959d)
Three bombs with a Quick load after 0.3 / 1 / 2 s: 0.5 s after the restart layer 2 is still at 0.34 / 0.20 / 0.17 and the spear sits a
little low; 3 s and 5 s later weight 0 and the spear is where it was. Never gone. (low-spear-old.txt)

## PR 107 at 717fc900 (main 7dd035f8 in it)
| Step | Result |
|---|---|
| T-1063 bomb, Quick load: spear 0.2 / 0.7 / 1.5 / 3 s, plane axe and stick 0.2 / 1.5 s | PASS: layer 2 at 0 within 0.14 s, item where it was, second restart the same, swing plays and comes back |
| teleport and kept restart, spear, 0.2 / 1.5 s | PASS, 0 within 0.14 s |
| blast 7.5 m up, restart after 0.1 / 0.4 s | PASS |
| step 9 zipline (captured hanging), blast 0.1 / 0.2 s before | PASS, same pose, place and ride as a restart with no blast |
| step 9 keycard door cutscene on the yacht, blast 0.1 / 0.2 s before | PASS, cutscene and pose as with no blast |
| step 9 cliff climb | not done (zipline stands for it) |
| step 6, no restart | PASS: landing 1.5 s, knockback 3.5 s, as in the game |
| hard landing 0.3 s; pause-menu knockback + Quick load | PASS, speed 0 on the spot |
| T-1067 1 (Quick load x2, R turns, E places), 2 (wall), 4, 5 | PASS, icons on at 0.2 s |
| T-1067 3 Full load | PASS (8 of 8, wall and shelter, screenshots); my first FAIL was wrong, see below |
| e2e launch, restart, restores | PASS 3 of 3 |

### Correction: the Full load "fault" of T-1067
I first read the blueprint 1 s after the load had ended. It comes back about 4 s after it (fast-LeafShelter.txt), and my script then started the
next load: the first load's last step ran during the second and wrote "not pulled out: no player"; the second load pulls it out itself.
Read 5.5 s after the load: there every time. Started over the bridge (`restart` = BridgeRestart) with the blueprint in the hands, straight after
another Full load, and with it put away before. `full-load/full-717fc900*`; without PR 107 (main 7dd035f8 + PR 105) the same 3 of 3 (`full-main+105*`):
nothing for 0.5 s, `Create` not null, CreateMode False, `_currentBlueprint` and `_currentGhost` null until then.

## PR 105 at d7b3b148 + main 7dd035f8 (T-0451): started only
Merged locally in `.claude/worktrees/tester1-105` (fd675e45, never pushed; conflicts only in docs/log-lines.md and docs/tasks.md, branch's side).
| Step | Result |
|---|---|
| 5 noclip on with the real NUM - key | PASS: title NOCLIP, key row with SCROLL SPEED 12 (noclip.jpg) |
| 5 real mouse look | PASS: 240 px right = 30 deg (the game's own look: 26.9), 160 px up = 20 deg, even steps, camera equals noclip's own yaw and pitch; not doubled |
| 5 W A S D Q E, SHIFT, CTRL (real keys, 0.5 s) | PASS: about 6 m each, 21.5 m with SHIFT, 1.5 m with CTRL |
| 5 wheel | PASS in noclip: 12 -> 32 -> 12, held items unchanged; freecam NOT CHECKED |
| 13 a Quick load in flight | noclip ends ("off (a load or a restore began)") |
| all else: 1-4, the rest of 5 (no jump on leaving), 6-12, 13's rest, 14-17, fullbright shots 20 / 60 / 100, e2e with runmode | NOT DONE |

## Handover, 2026-12-22 (stopped at the 250k context cap)
Left, in the coordinator's order:
1. PR 105, the rows above. Read T-0451's `qa` line. `nc.py` has the helpers (`si("key",0,"4A",0.05)` = NUM -, ESC = 01), `nc2.py` how to press.
2. PR 106 at 1c00213f (T-1068, `.claude/worktrees/tester1-106`, main already in): everything that needs a real click (`sendinput.py click`): 2 Inputs page (refusals, a key
   already added, zero keys), 3 KEY REMAPS, 4 website row and held reports, 5 delete-spot box and the strip's restart, 6 EDIT boxes, 7 clear times, 8 ONLINE, 9 Views,
   10 Runs tab with the run file alone, and all of it at 1024x768. Throwaway spots for deletes; delete nothing on the live site. Release needs it.
3. PR 115 (T-1073): wait for the coordinator's new head; keep good screenshots of the deltas.
4. PR 101 at 1d9f3dfb: T-1038 with a real Esc (FOV field, pause menu and title), T-1042's tint cubes at the title and at night, e2e runmode.
5. PR 112: a plain `game launch` of the install while the copy runs. 6. T-1036.

Tools: `swap.sh <worktree>` closes, deploys, launches and loads Slot 1 (change the paths in the scripts to your scratchpad: `back.py` B, `m.py` W). Copy config and
plugins to `bak` first, then `testcfg.py` and `cfg.py set Site.SpeedrunKey=`. Spots are gone with the config: `base.py calib` first.

State: game closed, `game` lock free, config and plugin folders equal to the starting copies, Slots equal to C:\ForestCopies\saves-backup-2026-12-22c,
`runner.txt` (absent at the start) removed. Sends were off and the speedrun.com key empty all the time; nothing was submitted.
Two problem reports of my own session were held and removed with the config.
