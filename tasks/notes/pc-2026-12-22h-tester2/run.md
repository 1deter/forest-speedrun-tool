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

## PRs 103 + 108: NOT STARTED in game
Read only. Local merge of mdd9px (34949a80, holds 103's kur7wd) with main 7dd035f8 conflicts in docs/log-lines.md, docs/tasks.md, tasks/tasks.jsonl
only. Taking the branch's side makes the commit hook refuse (log-lines stale): run `python scripts/log-catalogue.py`, add it, then commit.
Undone here, nothing left behind.
- Copy can check: T-1052 (PLAY box, dotless spot in PAINT, Red / Blue key), T-1053 (`[General] FreshSlate` = 0, then launch), T-1050's tinted row by
  screenshot, T-1023 / T-1044 smoke (splits panel, Edit HUD Timer page, Settings GENERAL / DEATHS, Practice), T-0874 (`e2e.py --by tester-2 timed` 5 times).
- tester-1: 1024x768 and the resolution change (T-1049), Enter / scroll in KEY REMAPS (T-1050), the run file alone with a real new-game run (T-0721).
- T-0721's half with the practice file (both ways in refused) is made for a practice deploy, but `runmode` is left out on the copy by the coordinator's rule.

## Replay research: read, nothing tried live
The author's answers: decisions.md *Replay world restore* and *Timed spot sounds* on claude/project-thread-dcydgl.
| Task | Known from code / IL / game-notes | Try live |
|---|---|---|
| T-0979 figure | `Game/ArmsReplica` already copies `player_BASE` and poses it from the recording; game-notes *A copy of the player's body*: the first-person body is the full body, **headless**; 13-17 ms once, 0.19 ms a frame | the copy seen from outside in freecam; where a head can come from; a recording without the animation track |
| T-0980 buildings | `Prefabs.Instance.Constructions._blueprints` (List of `BuildingBlueprint`: `_type`, `_ghostPrefab`, `_builtPrefab`); the replay's `b|` line holds the kind, place and rotation | copy `_builtPrefab` under an **inactive** holder, strip all but transforms / renderers / mesh filters (as ArmsReplica does), then show it; walls, floors and roofs drawn by architects have no fixed mesh |
| T-1055 sounds | `LocalPlayer.Sfx` (`PlayerSfx`): `PlayTaskCompleted()`, `PlayTaskAvailable()` (pencil tick), `PlayTwinkle()`, `PlayUpgradeSuccess(GameObject)`; all go through `PlayEvent(path, GameObject)` | that each plays (EventInstance state; a tester cannot hear it), also at timeScale 0 |
| T-0974 / T-0975 world | not looked into beyond the decision (reload the spot's start, hidden player rides along) | all of it |

## Left, in order
1. PRs 103 + 108 (above) + e2e. 2. The replay research table. STOP SOON was not met.

## Tools
`tools/`: copy to the scratchpad; the checkout's folder name is inside `f.sh`. New: `cb.py <pfx> <pose|->` (PR 114's switch: 4 shots, every mesh's
mode, picture change), `shp.py off|box|rock <shot>` (filter by shape keys, counts). `m.py` reads bridge lines from stdin. Slot 4 loads in the lab's red
corridor with `endgame_streaming` coming in after `EndgameLoader.EnsureLoaded`; `go s-82bcc808d1c3` then stands at the Labskip spot.
God mode: `set static:Cheats GodMode true`. Draw distance / size: set the module's `_radius`, `_limitSize`, then `ApplyFilters` (`_draw`'s own are overwritten).

## State left
- Stopped at the 250k context cap. Game 2 closed, lock `game-2` free, `game-copy.py off` run in nervous-bhaskara-0c87ca. The copy holds PR 114's Dev build.
- All 43 save files equal their hashes from the start. Config put back; my Labskip runs folder and test shots removed.
- Backups made here: C:\ForestCopies\saves-backup-t6-start, C:\ForestCopies\t2\config-before-t6.
