# Game-tester hand-over (2026-12-13, third session, at the context cap)

All results: tasks/notes/pr-checks-run23..33.md on branch claude/project-thread-5f7umk
(each run's verdicts, shots tasks/notes/shots/runNN-*, draft evidence lines; all reported to the coordinator).

Done: T-0744 / PR 33 (run 23, PASS, merged in v0.24.468); T-0741 Release run (24); T-0747 v0.24.468 smoke (26);
PR 30 screens (25, 28); PR 34 runs 27, 28, 30, 32 + forest-ux on shots (ux-run25-28.md); PR 38 (31, PASS);
PR 27 (29, 33 PASS incl. the per-speedrun.com-split board rule).

## Queued, in this order
1. PR 34 third recheck at head b258eea8 (or newer): each coloured timer delta now on a small dark pad (~5:1 red over white).
   Measure the running timer's red over a sunlit patch at 1080 and 1366 (run 32: 3.1-3.2:1 / 2.6:1), shots of the
   transparent and compact looks over sunlight. Fresh profile first: remove [Splits] from the cfg AND config/ForestOverlay/hud/.
2. PR 41 (T-0748, Settings pages, contains PR 36): its body's "For the in-game tester" list, at 1080p, 1680x1050 and
   1024x768, run file alone and with the practice file.
3. PR 39 (T-0743 Edit HUD live preview + Values persistence + T-0746 raw-key Inputs page): beside
   docs/mocks/T-0712-edithud.html - the list, picking timer / finish screen with live redraw and SAMPLE, reordering lines
   under the clock, dashed frame resizing from edges and corners, values dragged out, profile row; the set survives a
   restart and unticking under the clock hides a value; the Inputs page against docs/mocks (keyboard block, M1/M3/M2
   stack, ADD KEY, DEFAULT KEYS, REMOVE), first-run default keys (Left Ctrl as crouch), old input layouts carried over.

## How (what worked)
- One forest-tester per job, ~75-80 call budget, "notes by call 85"; the PR 27 recheck hit 100 turns - split big jobs.
- Backups in %LOCALAPPDATA%\ForestOverlay\backup-runN (not Documents). Never print the token: no cat / sed / grep of
  [Site]; change [Site] Url with a one-line Python replace.
- The bridge screenshot folder is under BepInEx/config and is WIPED by the config restore: copy shots out at once.
- e2e --evidence writes into the checkout's tasks/tasks.jsonl: run it from the temp worktree, and
  `git checkout -- tasks/tasks.jsonl docs/tasks.md` here if it leaked.
- Test runs with an attempt page: point [Site] Url at a local site copy (dotnet run --no-build --project site/ForestSite
  --urls http://localhost:508x, FOREST_DATA a scratch folder), never 127.0.0.1:1 when F4 is pressed (the author's
  browser opened the dead URL). Shoot attempt pages in the app's built-in browser (no Chrome / Playwright on this PC).
- Run mode on the run file: a category with clock = control, end = event first-input; bridge `press Jump` ends it.
- Lean timer defaults need [Splits] removed from the cfg AND config/ForestOverlay/hud/.
- A restart / checkpoint restore holds the clock until the first input (expected, confirmed.md:552).
