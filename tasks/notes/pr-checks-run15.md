# Results (forest-tester, 2026-12-13, run 15): T-0722 run-14 fixes; live-task set-up (not finished)

## T-0722 (claude/project-thread-uvmgpz 1be40b28, fix 13015e20, Dev; pause Options > Gameplay)

Set-up as run 13 (backup-run15, 6 queued files aside, Url dead port, uploads off, game lock).
- e2e full: 6/7, the same as main (report 20261213-150446 in the branch checkout; runmode needs a
  new-game category, as on main). No new failure.
- PASS no jump: closed pair x 1407-1513, y 228-263; open header pair x 1408-1509, y 232-269 (within
  4 px across, about 5 px lower) (run15-closed, run15-list).
- PASS no band: above the open box the row stays at the game's unlit 11 then the yellow outline;
  below the same.
- PASS hover one grey box (56) x 1330-1585, chevron area included (run15-hover).
- PASS look: list and header cubes are the game's flat tilted shape, like the row.
- For the author's eye: the cubes are now full strength. The open header's Tint 1 cube is white (255)
  where the closed row's is light grey (180), so it brightens on opening; list cubes peak blue
  (0,55,255), purple (99,0,255), green (22,255,0) - clearly readable, but bright saturated squares,
  close to the "loud solid blocks" the author disliked.

## Live tasks T-0292 / T-0453 / T-0639 / T-0651 / T-0652: not done (context cap)

Method found to work without touching the author's token: back up the whole BepInEx/config, delete
`com.deter.forestoverlay.cfg` and `ForestOverlay/`, write a fresh cfg with `[Diagnostics] TestBridge
= true` and `[Site] Url = http://127.0.0.1:5097, SendRuns = true, AskedToSend = true,
SendRunAttempts = true`, so the install registers its own runner on a local site (main's site,
Release, scratch FOREST_DATA, FOREST_ADMIN_TOKEN=local-admin). Run file alone for official runs.
For T-0639 a category `src = xk9jypgd/21g92n6q` (speedrun.com Any% No Explosive Glitch, Normal; The
Forest is game w6j5341j) gets speedrun.com rows on the site's poll a minute after start. Gotcha: on a
fresh config the `newrun` with no name failed `no category ''` 35 s after launch - set the pick
after the categories are fetched (log `Run mode: 1 category from the site.`), or `newrun e2e-any`.
T-0651 needs a token from before T-0478: on a fresh install only by registering, then setting the
test install's own `RunnerIdMoved = false`.

Put back: game closed, BepInEx/config restored (diff empty), saves identical, registry unchanged
but for Unity's session values, local site stopped, temp worktree removed, Dev build of origin/main
deployed, game lock free.
