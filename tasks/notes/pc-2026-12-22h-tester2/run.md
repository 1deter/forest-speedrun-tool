# PC tester-2, 2026-12-22 02:13 UTC on

Game copy 2 (C:\ForestCopies\2), slot 4, Dev builds, 1920x1080. Before this: `../pc-2026-12-22g-tester2/run.md` on claude/project-thread-pzrck7.
No real input. Driven over the bridge with `--call` / its in.txt.

## PR 114, T-1068 (6ec7d105, main 7dd035f8 inside)

| Step | Result |
|---|---|
| Lab from outside, freecam | PASS: `SetHidden true` -> "hidden 18", all 18 meshes ShadowsOnly, slabs gone (`lab-boxes.jpg`, before / after, two poses): mean picture change 137.0 and 49.5, noise 0.2 / 0.7 |
| `false` | PASS: each mesh's own mode back (12 caves + crawlspace TwoSided, the other five lab ones On); picture as before (0.14 and 1.2) |
| Cave 6 from outside, freecam | PASS: "hidden 12", Cave 5's too (its renderer still enabled); change 64.9, back 0.2 (`cave6-boxes.jpg`) |
| Light inside Cave 6, player's view | No change: 0.44 against noise 0.43. Copy's own shadow setting only; higher shadow quality NOT CHECKED (game Options) |
| Streaming | PASS: cave -> surface -> cave: 12, 0, 12 again. The throttle looks every 2 s, so boxes can show up to 2 s after a cave loads (from code) |
| Kept over a game restart | PASS: "hidden 0 (0 in all)" at start, "hidden 12" once the save was in |
| One shape: a HellCorridor box | PASS: 63 drawn -> 62, only that key gone; rock 35 and the other 12 lab boxes stay |
| The rock hidden shape by shape (35 keys) | PASS: 63 -> 28, rock 0, lab 13: the lab part alone (`labskip-shapes.jpg`: all / one box hidden / rock hidden / rock and black boxes hidden) |
| Name and path fragments | As before: `Collision` leaves 13, `Cave_Final_Collision/` leaves 27 of 62 here, path + one shape 26 |
| The key in the config over a restart | PASS: read back whole (`ExcludeNames = =Sections/...@-473.4 -425.1 1082.1`) |
| Typing the fragment in the Developer tab's field | NOT CHECKED (needs a click): the text was set and `ApplyFilters` / `FiltersChanged` called; `AddToExclude` beside `Collision` adds it |
| In a run that locks freecam | NOT CHECKED (no run mode on the copy) |

- Two lab boxes share one key (`Collision@-473.0 -430.4 1085.5`): the game has that box twice, same place and size. One key hides both.
- The keys came from `DebugDrawBehaviour.ShapeKeyOf` on the drawn list, so key and filter agree.
- e2e without runmode: PASS, 6 of 6 (launch, restart, timed, restores, tabs, inventory).
- Nothing outside the PR's own steps failed. The number T-1068 is used twice: here and by PR 106 (fl7u0t). One of them needs a new number before both merge.
