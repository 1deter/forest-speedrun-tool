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
| T-1067 3 Full load | **FAIL in part**: see below |

Full load of a spot with a blueprint: the wall never came back (log "blueprint WallEx not pulled out: no player", every load), the leaf
shelter came back on one and was lost on the next ("already out", but no ghost). Whether main does the same: checked on the next build.
