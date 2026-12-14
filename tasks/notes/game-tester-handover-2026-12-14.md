# Game-tester hand-over (2026-12-14, stopped for the author's weekly limit)

Branch: claude/project-thread-jffaxj. Earlier hand-over: game-tester-handover-2026-12-13c.md on
claude/project-thread-5f7umk (its "How (what worked)" list still applies).

## Done this session (all reported to the coordinator)
- Run 34, PR 34 recheck at b258eea8: PASS. The red delta on its pad is 4.8-5.9:1 at 1080 and
  4.3-5.6:1 at 1366. Weak spot: on the yellow current-row band it is 3.5-4.8:1.
- Run 35, PR 41 at e8fd6a70: FAIL, with faults F1-F5 (pr-checks-run35.md).
- Run 36, PR 39 at a2aaba7a: PASS, with 4 minor UI faults (pr-checks-run36.md).
- Run 37, the v0.24.469 smoke (T-0754): PASS (pr-checks-run37.md). The draft evidence line is in
  the note: T-0754 was not on this branch, so record it on main.
- T-0751 filed: on the attempt report, the GAME row overflows at 1280 wide.
- Run 38, PR 41 recheck at 8b3ea19b: stopped early; every fault fix passes, items left below (pr-checks-run38.md).

## Queue left, in this order
1. PR 41 recheck at 8b3ea19b (or newer). Run 38 passed F1, F2, F4 and F5, the free timer (run,
   split, undo, stop, hide, and hiding when a spot is armed), and the run file alone at 1680, 1366
   and 1024.
   Still left:
   - whether the show/hide key toggles the splits panel after a spot is armed (two shots taken,
     not inspected)
   - the mock comparison
   - e2e --smoke with the practice file
   - 1024 with the practice file
   - F3 still closes the window on a resolution change (T-0755).
   The on-screen merge notice was never seen, though its log line is there. It is shown during
   module init and may expire before the title screen (RunUploadModule.cs ~129), so it is a
   possible fault.
2. I-0110: a click closed the overlay window once (inbox entry). Try to reproduce it, and file a
   task with the repro if it triggers.
3. PR 39 recheck at 7a6a0681 (branch claude/project-thread-64kuvf):
   - the wrapped LAYOUT buttons at 1080 and 768
   - the gap under LAYOUT
   - the Inputs block seeded near the bottom of the screen
   - the Total playtime tick on the finish-screen sample
   - Action names on a key
   - the Live delta row and its hover tip on the Timer page
   - I-0143, the window closing on a resolution change with the blur left behind: note how the
     resolution was changed and capture the BepInEx log lines, especially any "Module ... disabled"
     or "PauseEntry:" line. T-0755 in PR 41 is likely the same cause.
4. PR 43 (new 100% tab, T-0752), at its own head (it stacks on PR 39). Bind the missing-list key in
   Settings > Keys first, because it has no default. The PR body lists the checks.
5. PR 44 (T-0756 fresh start on upgrade, T-0757 placed values, T-0758 delta dash, plus a hidden
   Next split for comparisons with no time):
   - T-0756: back up the config and upgrade from an older config. Only the HUD, timer, finish
     screen and keys reset; the old profiles land in the backup folder; the on-screen message shows.
   - Run it on the run37 install (old config with ShowSpeed = true) and confirm there is no Speed
     line after the first launch.
6. PR 45 (Updates tab, T-0760, checker accepted at 4fc5c347; it stacks on PR 41): every state
   against mock rev 5 (docs/mocks/T-0712-updates.html on PR 36's branch), a restart during a run,
   1024x768, and the box width with DOWNLOAD AND RESTART.

## New lessons
- Steam sticks at "App Running" after nearly every close. `steam.exe -shutdown` and a cold start
  clear it, and e2e then passes.
- For a fresh-install check, delete com.deter.forestoverlay.cfg as well as config/ForestOverlay/hud/.
  An old cfg carries ShowSpeed = true into the new Default profile.
- With the practice file loaded, no official run starts. Check not-valid / official-run items on a
  run-file-only install.
- HUD value settings in hud/*.txt are read at startup only.
- update_game says "up to date" when a Dev build of the same version is installed. Fetch the
  release asset by its URL instead.
