# Results (forest-tester, 2026-12-13, run 18): T-0652 PASS, T-0651 PASS (legacy case synthesised), T-0639 PARTIAL

Set-up as run 17: backup-run18 (config, saves, sks.reg), local site = origin/main e2b7dd30 (v0.24.465) Release at 127.0.0.1:5097, scratch data, admin local-admin,
category src-any (src = xk9jypgd/21g92n6q; v2 = difficulty normal, creative off, one difficulty), fresh cfg (TestBridge, local Url, sends on), run file alone
(Practice dll removed; the overlay re-downloaded it once mid-run, removed again). Steam launches; one Steam restart after two 90 s launch failures.
Nothing went to forest.deter.cloud. Site logs: %LOCALAPPDATA%\ForestOverlay\backup-run18-site*.log (not in repo). Note: the game reads the category list at launch only.

## T-0639 - PARTIAL
- Rows arrive: site board.txt?speedrun=1 lists 36 `src|` lines (poll against the real speedrun.com worked from this PC).
- Needs the whole-category board: with difficulty = any the picker defaults to NORMAL and has no "all" entry (Peaceful/Hard/Creative only), so no SRC rows
  (shot run18-board-nodiff... = run18-dd, run18-board: "NO RUNS YET"). A one-difficulty category (v2) shows the whole board.
- PASS: grey SRC tag after each name, long names fit, TIME not overlapped (run18-board2). Picked SRC row: `#1 SXCZURASS 2026-11-01`, `5:05.466 FINAL TIME ONLY`,
  no splits / COMPARE / WATCH, OPEN ON SPEEDRUN.COM at the foot. Click log: "Runs tab: speedrun.com run opened - https://www.speedrun.com/the_forest/runs/znlno33y."
- NOT SHOWN: BEST WITH THE TOOL / SHOW TOOL RUN / SHOW RANKED RUN and a matched tool row's SPEEDRUN.COM link: need a finished official tool run of a runner linked to
  a speedrun.com account (the test bridge makes every attempt red, and no linked account). Also not looked at: RECENT / MY RUNS and a several-difficulty category
  (seen only as empty), the old Panels layout.

## T-0652 - PASS
- Register: attempt start via `newrun src-any Normal` -> "Upload: registered on http://127.0.0.1:5097 as 'deter' (r-530b7e3df2b44b5d)".
- The button's code path called over the bridge (`SignInOnSite`, same method the Settings > Network button calls; not clicked): status "Opened in your browser. The link works once,
  for 2 minutes."; log "Upload: website sign-in opened in the browser." (the code is never logged). The author's default browser opened <site>/signin#code: site log GET /signin 200 (no code in the
  path), POST /api/signin 200, GET /api/me 200.
- curl with a second code (token read from the local cfg for a local site only): POST /api/signin 200, Set-Cookie forest_runner; max-age=2592000; path=/; samesite=lax; httponly.
  /api/me -> {"runner":"r-530b7e3df2b44b5d","name":"deter",...}. Code reuse -> 400.
- Own unfinished attempt a-468e37c475706889: GET /api/attempts/<id> 200 with the cookie, 404 without. /log 404 both (no log posted yet - not a fault).
- POST /api/signout 200 -> /api/me runner null; the attempt 404 with the old cookie.

## T-0651 - PASS (the legacy case was made by setting the flag, not by a real pre-T-0478 install)
- Registered install (token set), then game closed, cfg: RunnerIdMoved = false, SendRuns = false, SendRunAttempts = false; site stopped; game launched via Steam.
- With the site down: _moved = False, HoldsLegacyId = True, SiteRunnerId() = r-cb7b813a60a989f3 (the old id, not the random r-530b...), `uploads` = runs off, attempts off;
  log "Upload: runner id not moved yet: Cannot connect to destination host; retry in 30 s." (the rekey is tried with both sends off).
- Site started: one request in the whole log, POST /api/runner/rekey 200; plugin log "Upload: the website moved this install's runs to its random runner id r-530b7e3df2b44b5d
  (no longer Steam-based)."; then _moved = True, SiteRunnerId() = r-530b7e3df2b44b5d. No other request reached the site (sends off).
- Not shown: the DB row view of the restamp (no sqlite tool); a genuine old-token install.

## Put back
Game closed; BepInEx/config restored (diff -rq empty); saves identical; sks.reg imported; local site stopped; temp worktree and data removed; Dev build of e2b7dd30
(run file + practice file) deployed; lock released below.
