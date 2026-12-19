# T-0949 (PR 84) in-game check round 3, 2026-12-19 (forest-tester, PC) - FAIL

Tested two heads, Dev v0.24.481, one session each, temp spot `run = any-percent`, `newgame = Normal planecrashPos14`, `BridgeRestart`. Shots t0949r3-* (head c475bbf7) and t0949r5-* (head 8a991281, round 5, the sweep) in the game's bridge folder; mean brightness 0-255 per frame.

## Head c475bbf7 (round 3): full yellow logo + pulsing LOADING seen, but still a black gap
- Start 1 (first after launch), 2, 3 (shots ~1.0-1.5 s apart): 00-01 full logo + LOADING (3.2); 02-03 pure black (0.0, max 0); 04 dim fade (0.4); 05 logo again (3.2); 06 game (49). Start 2 and 3 identical, start 4 (0.5 s waits) black 3-5 (0.0), 6-7 (1.9 / 3.2), game at 8. Black gap ~3 s every start. FAIL (not steady).
- Control 11.8 s (start 1), 13.0 s (others). 
- Esc once ~4.5 s in (SendInput, start 4): no pause, state waitForInput at the end, control 13.0 s (round 2: ~29 s). PASS.
- W held (key repeat): position under the cover unchanged until control (891.73,100.12,349.77), then walks from the first sample (886.32 ...). C, Shift, Space, Tab tapped separately (3x each): views Loading -> PlaneCrash -> WakingUp -> World, never Inventory, position unchanged before control. PASS.
- PR 82: Mouse X 0.5 for 12 s through the cover: yaw at control 290.18; 1.5 s after control -> 101.9 (look works). PASS.
- e2e (`--by pc-tester-juwces`, this head): 5/7, restores (bush, T-0555 known) and runmode (no attempt started: practice file loaded, known). Report tests/e2e/reports/20261219-173143.md (not committed).

## Head 8a991281 (round 5, logo sweep): FAIL, black gap remains
- Start 1 (first after relaunch, hashes 27b8e071.../32b8fb62..., banner v0.24.481 checked): 00 sweep at the F stem (0.8), 01 "FO" lit (1.4), 02-04 pure black (0.0, ~3-4 s at ~1.2 s per shot), 05 dim fade (0.8), 06 logo full (3.3), 07 game. Control 11.8 s.
- Start 2: 1.0/1.3/1.7 sweep, then 3-5 black (0.0), 6-8 fade/logo (1.0-3.3), game at 9. Control 13.0 s.
- Start 3: same (black 3-5), control 12.9 s. A real Esc ~5 s in (timing approximate): nothing, state waitForInput, control normal.
- W + Mouse X in one start: position unchanged under the cover, yaw 290.18 at control, W walks at control (886.31 -> ...), 1.5 s axis after -> yaw 60.8.
- C / Shift / Space / Tab not redone on this head (code of that part unchanged in my read? not verified): see the round-3 head result.
So the sweep is visible (new), but the cover is still not steady from click to control: ~3 s of pure black in the middle of every start, then the logo fades back in.

Likely code: the cover drawing (src/Game/LoadingLook.cs / NewGameStart.cs): it is not drawn during the game's own scene switch / black LoadCam phase (vanilla: black 3.75-4.4 s).

Clean-up: Release pair back byte for byte (83e34742..., 07d6e105...), Slot saves 42 files md5 equal to before, uploads off as found (SendRuns false), temp spot removed + reloaded, game closed. The game launched by the coordinator (cave at -682,104,1100 with InfiniteEnergy) was closed for the redeploy; InfiniteEnergy lived only in that process.
