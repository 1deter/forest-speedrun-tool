# Results (forest-tester, 2026-12-13, run 19): v0.24.466 post-release smoke (T-0737) + T-0701/02/03/04/05/10/11/22

Set-up: backup-run19 in %LOCALAPPDATA%\ForestOverlay (whole BepInEx/config, saves, sks.reg, both DLLs, e2e reports). [Site] Url = http://127.0.0.1:1 (dead port),
SendRuns false; nothing went to forest.deter.cloud. Dev build from a temp worktree of tag v0.24.466 (ed1330b9). e2e must run from that worktree (it checks the csproj
version; from this branch it fails "v0.24.465 expected"). Steam: after every game close the next launch fails (90 s) until Steam is restarted (-shutdown, start);
so each e2e run needs a Steam restart and a closed game first.

## Smoke
- `e2e --smoke` on the tag's Dev build: 2/2 (launch, restart). Report tests/e2e/reports/20261213-172219.smoke.md (copy in backup-run19).
- Full `e2e`: 6/7 (launch, restart, timed, restores, tabs, inventory_fps pass). runmode FAIL "no Run mode: attempt started": log "'e2e run (Normal)' loads as practice -
  no official run while the practice pack is loaded" + "categories not fetched from 127.0.0.1:1" - the same two causes as on main (run 13-15). Report 20261213-172424.md.

## Release build (runners' DLLs)
Both DLLs downloaded from the release asset URL (HTTP 200; update_game said already up to date, so manual copy), launched via Steam (Play! pressed by the tool).
Log: "ForestOverlay v0.24.466 loading", "Modules: 28 registered", "Practice pack: loaded (ForestOverlay.Practice.dll v0.24.466, 10 modules)", "Profile: Practice, 28 modules built,
0 skipped", "Update check: up to date (v0.24.466)". 3 warnings, no errors: HarmonyX isBatchMode, FirstPersonCharacter retry, categories fetch (dead port). The menu opening
not seen (no bridge, no screenshot); F1 was sent, nothing in the log. Log alone.

## Per task (Dev build of the tag, real input by sendinput; shots in tasks/notes/shots/run19-*.png)
- T-0701 PASS: pause > Options Display and Gameplay: crisp chevrons, no outline, WINDOW MODE and LANGUAGE dropdowns, ON/OFF rows without a chevron, tint swatch visible
  (run19-options, run19-gameplay).
- T-0702 PASS: idle in the world, 3 Perf (30 s) lines: overlay +1.7 / +2.0 / +2.4 KB/s (was ~+165 KB/s). MeasureModules off, so no 'most:' breakdown.
- T-0703 PASS (half): website spot 'andromeda bridge': website line says "sending to the website is off (switch it on in the Runs tab)"; Delete greyed + "only its owner can
  remove it" (run19-share). The upload-answer text was not triggered.
- T-0704 PASS (partly): Runs tab has no 'Run mode: off' line; Deaths note "the game's own death", no "game's own load". The results option's wording not looked at.
- T-0705 PASS: Updates tab "up to date (v0.24.466)", no greyed Download.
- T-0710 PASS: tint swatches big, white / grey; list cubes blue / purple / green readable (run19-tintlist).
- T-0711 PASS: no 0.00 over LANGUAGE in Options (run19-gameplay).
- T-0722 PASS: list cubes readable, one hover box on the first row, open header pair like the closed row (run19-tintlist).
- T-0737: evidence recorded; `set --status confirmed` refused (needs built + precheck: docs lines + a verify step); left for the lead.

## Task file
This branch's tasks.jsonl conflicts with origin/main, so tasks.py ran in the tag worktree: tasks/notes/run19-tasks.patch (git diff of tasks/tasks.jsonl + docs/tasks.md on
origin/main ed1330b9): evidence for the 9 tasks, T-0701/02/03/04/05/10/11/22 set confirmed. Apply on main with `git apply`.

## Put back
Game closed; BepInEx/config restored (diff -rq empty); saves identical; sks.reg imported; temp worktree removed; Dev build of v0.24.466 (both files) deployed; lock released.
