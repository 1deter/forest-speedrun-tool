# PC tester part 16 ("tester-1"), 2026-12-22 01:44 - 02:15 UTC - handover

Stopped at the 250k context cap (T-0319). Game speed, not timing, was measured: the copy ran beside it for part of the time.

## Builds
- "Before": 88a778ee + main c5e0959d (`.claude/worktrees/pr107`).
- "Fix": fce4eed5 + main 7dd035f8, merged but not committed (`.claude/worktrees/tester1-6pv`; docs and tasks conflicts only).

## The stagger, "before" (timeline-old.txt, input-old.txt, animwatch-old.txt)
| Case | Left over after the restart |
|---|---|
| hard landing, restart 0.3 / 0.8 s | look speed 0.55, no jump, input clamp 0, arm layers down, `landHeavy` playing on until 1.5 s after the landing. Input 0.3 s after the restart: turned 4 deg, not 43; no jump; walked 1.04 m, not 1.88 (0.3 s case) |
| bomb, restart 0.3 s | look, walk and jump normal, spear in view; `isExplode` true to 2.2 s, damage FSM `gotHitFall` to 3.5 s |
| hit (`Stats.hitFromEnemy`), 0.2 s | damage FSM `gotHit` to 0.44 s, nothing else |

"A cannibal's hit" was the game's own hit call, not a live cannibal.

## The stagger, with the fix (timeline-new*.txt)
| T-1063 step | Result |
|---|---|
| 1 hard landing 0.3 / 0.8 / 1.2 s | PASS, normal at once |
| 2 bomb 0.2 / 0.7 / 1.5 / 3 s | **FAIL**: layer 2 stays at weight 1, the held spear is out of view until the next attack, further restarts included. The rest is normal. Also after a teleport and a kept restart. The user saw the same |
| 2 second bomb straight after | PASS 2 of 2 |
| 2 pause menu | PASS: go 2 of 2, kept 2 of 2, Quick load 2 of 2, speed 0 on the spot. The bridge's `tp` has no stagger reset: thrown 40 m, 2 of 2 |
| 3 hit, not blocked and blocked (axe), 0.1 / 0.3 s | PASS |
| 4 teleport and kept restart | landing PASS; bomb: the layer 2 fault |
| 5 captured during a landing / a knockback, 2 restarts each | PASS: walks, turns, jumps |
| 6 no restart | plays as in the game on the OLD build only; **not run on the fix**. A restart with no stagger names nothing: PASS |
| 7 heavy axe swing, 0.35 / 0.8 s | PASS, walk speed 1 -> 6.5 |
| 8 glider crash | **NOT DONE**: a forced crash (`disconnectFromGlider` set) gave no stagger, so it proved nothing. `gl.py` gets a glider into the hands and flies it |

`il/` and `animwatch-failed-bomb.txt` are for the build thread.

## T-1067 "before" (prompts-old.txt)
Leaf shelter, 88a778ee: before the capture both icons on. After 2 of 2 restarts `ShownPlace` true, `LockPlace` false, both icons off. The
cause fits. The five steps on the fix: not started.

## Plain `game launch`
It started the install from its exe and the bridge answered from the install, but the copy was NOT running then. To repeat beside the copy.

## Left, in order
1. The low spear on 88a778ee (asked by the user): one bomb restart showed it normal; repeat 5 times or so with screenshots.
2. The reworked fix: bomb cases (`l2.py`, `tl.py new bomb0.2 ...`, `st4.py`), steps 6 and 8, one quick pass of the rest, T-1067's five steps, e2e
   (`tools/e2eexe.py`). Tell the coordinator at once, a release waits.
3. Plain `game launch` beside the running copy.
4. PR 105 at d7b3b148 (claude/project-thread-otg3t6): the 17 steps of T-0451's qa line, the coordinator's watch list (mouse look in noclip; landing after
   ESC in a cave wall, a rock, under a one-sided roof; air under water with and without the rebreather; ESC during a save), fullbright 20 / 60 / 100 at night, in a cave
   and in the lab with committed screenshots, Go to while captured (row and Practice tab), e2e with runmode.
5. PR 106 (claude/project-thread-fl7u0t) at 1024x768. 6. T-1036. 7. PR 101, T-1038: a real Esc in the FOV field, pause menu and title; e2e runmode.

## How
`tools/`: `testcfg.py` (sends off, bridge on), `deploy.ps1 <worktree>` through the PowerShell tool, `m.py game {...}`, `load.py 1`, `tl.py` (needs a
file `BASE` with a spot id: `calib` = `mk("st-base",[],None)` at 428 78.48 -4, god mode on). The bridge's `restart` waits about 0.6 s, so `tl.py`
calls `BridgeRestart`. `back.py` needs a copy of config and plugins in `bak` first. It also deletes the shots: copy them out before it.

## State left
Game closed, game lock free, tester-2 untouched. Config and plugin folders equal to the starting copies, Slots 1 and 2 equal to
`C:\ForestCopies\saves-backup-2026-12-22c`. `runner.txt` (dead address only, from my launch) removed. Sends were off all the time. The screenshots were
deleted with the test config; what they showed is in the tables.
