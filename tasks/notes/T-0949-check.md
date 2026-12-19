# T-0949 (PR 84) in-game check, 2026-12-19 (forest-tester, PC) - FAIL

T-0949 lives on PR 84's branch only; this is its evidence until that thread records it.

PARTIAL v0.24.481+PR84 Dev, bridge 2026-12-19, newgame planecrashPos14 via BridgeRestart, a shot every second (t0949-b00..b18 in the game's bridge folder): the cover is NOT one continuous loading screen - b00-b02 the held loading screen, b03-b07 (~5 s) pure black (mean brightness 0.0), b08-b11 the loading screen fades back in, b12 control (log: control after 13.7 s). Held frame: THE FOREST logo with only the F filled yellow (the reveal sweep sits at the same spot in every frame, so it reads as frozen), LOADING, a HINT line; no progress bar or spinner. PR 82's mouse fix holds: axis 'Mouse X' 0.5 for 12 s through the cover, yaw at control 290.18 (site value); 1.5 s of axis after control -> yaw 120.42.

e2e on that build: 5/7 (runmode: practice file loaded, known; restores: no bush at (428,78,-4), T-0555).
