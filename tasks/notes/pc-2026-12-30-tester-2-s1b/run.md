# Session 1 of the 1.0 plan, by hand, second part: round 25 steps 3 to 5, round 26. "tester-2", 2026-12-30, from 13:18 UTC

Dev build of afffe411e (plugin code = 47d68c1c3, v0.24.530), test copy 2, slot 5, 1920x1080, Steam closed, no other game. Saves folder 0 and
`SteamAPI_Init() failed` read before the load. Real clicks and keys unless "bridge" is said.

| Round, step | Result | What was seen |
|---|---|---|
| 25, 3 Go while a replay loads | PASS (`go-load.jpg`) | WATCH by a click of a Full load start, Go (bridge) three times: "Still busy."; the typed `goto`: "NOT MOVED a load or a restore is running"; the replay plays, ESC: same place, same bag |
| 25, 3 with a keycard | PASS | cave run whose start holds a keycard (1 there, 0 of his own), Go while LOADING THE CAVE stands: no replay, surface, own axe, 0 keycards; three more tries just after the walls came: the same |
| 25, 3 the script's own lines | PASS, all | Go with and without a start, a broken start file, a restart that restores |
| 25, 4 near cannibals | PASS (`fail-cannibals.jpg`) | `Failed` twice: own view, body, time 1, walks 3.1 m; the cannibals stand where they were and run on. Sound not listened to |
| 25, 5 berry bush | PASS (`bush-keys.jpg`) | in the replay E, SPACE, TAB, F do nothing; after ESC each works. This game's keys: TAB inventory, F book |
| 25, 5 no harm | PASS (`hit-after-esc.jpg`) | god mode off, cannibals: 100 all through the replay, hit after ESC; noclip the same |

Seen, no fault: the window has no GO button and no Map page any more, so "Still busy." has no place to stand; a player's way is the typed `goto`.
